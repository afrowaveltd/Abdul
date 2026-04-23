using Microsoft.AspNetCore.SignalR.Client;

namespace Babel.Admin.Services;

public class MonitorService : IAsyncDisposable
{
    private HubConnection? _hubConnection;
    private readonly CircularBuffer<MonitorEventRecord> _events = new(500);
    private readonly object _lock = new();
    private readonly List<ClientRecord> _clients = new();
    private readonly List<TransferRecord> _transfers = new();
    private readonly string _hubUrl;

    public bool IsConnected => _hubConnection?.State == HubConnectionState.Connected;
    public int EventCount { get { lock (_lock) { return _events.Count; } } }
    public int ConnectedClients { get; private set; }
    public int ActiveTransfers { get; private set; }
    public double CacheUsageMb { get; private set; }
    public TimeSpan SystemUptime { get; private set; }
    public IReadOnlyList<ClientRecord> Clients { get { lock (_lock) { return _clients.ToList(); } } }
    public IReadOnlyList<TransferRecord> Transfers { get { lock (_lock) { return _transfers.ToList(); } } }
    public event Action? OnChange;

    public MonitorService(IConfiguration configuration)
    {
        _hubUrl = configuration["Abdul:Admin:MonitorHubUrl"] ?? "http://localhost:5102/hubs/monitor";
    }

    public async Task ConnectAsync(CancellationToken ct = default)
    {
        if (_hubConnection is not null)
            return;

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(_hubUrl)
            .WithAutomaticReconnect()
            .Build();

        RegisterHandlers();

        _hubConnection.Reconnected += _ => { NotifyStateChanged(); return Task.CompletedTask; };
        _hubConnection.Reconnecting += _ => { NotifyStateChanged(); return Task.CompletedTask; };
        _hubConnection.Closed += _ => { NotifyStateChanged(); return Task.CompletedTask; };

        await _hubConnection.StartAsync(ct);
        NotifyStateChanged();
    }

    private void RegisterHandlers()
    {
        Handle("FileOperation", "FileSystem");
        Handle("TransferStarted", "Transfer");
        Handle("TransferProgress", "Transfer");
        Handle("TransferCompleted", "Transfer");
        Handle("TransferFailed", "Transfer");
        Handle("ClientConnected", "Connection");
        Handle("ClientDisconnected", "Connection");
        Handle("AuthEvent", "Auth");
        Handle("CacheUpdated", "Custom");
        Handle("SystemHealth", "Custom");
        Handle("DemandQueued", "Custom");
        Handle("DemandProcessed", "Custom");

        _hubConnection!.On<int>("ConnectedClientsChanged", count =>
        {
            ConnectedClients = count;
            NotifyStateChanged();
        });

        _hubConnection!.On<int>("ActiveTransfersChanged", count =>
        {
            ActiveTransfers = count;
            NotifyStateChanged();
        });

        _hubConnection!.On<double>("CacheUsageUpdated", mb =>
        {
            CacheUsageMb = mb;
            NotifyStateChanged();
        });

        _hubConnection!.On<TimeSpan>("SystemUptimeUpdated", uptime =>
        {
            SystemUptime = uptime;
            NotifyStateChanged();
        });

        _hubConnection!.On<Dictionary<string, object>>("ClientConnected", payload =>
        {
            lock (_lock)
            {
                var clientId = GetStr(payload, "ClientId");
                var existing = _clients.FirstOrDefault(c => c.ClientId == clientId);
                if (existing is not null)
                {
                    _clients.Remove(existing);
                }
                _clients.Add(new ClientRecord
                {
                    ClientId = clientId,
                    ClientType = GetStr(payload, "ClientType"),
                    IpAddress = GetStr(payload, "IpAddress"),
                    ConnectedSince = DateTimeOffset.UtcNow,
                    Capabilities = GetStr(payload, "Capabilities"),
                    Groups = GetStr(payload, "Groups"),
                    Paths = GetStr(payload, "Paths"),
                    IsConnected = true
                });
            }

            var record = new MonitorEventRecord
            {
                Timestamp = DateTimeOffset.UtcNow,
                Source = GetStr(payload, "Source"),
                EventType = "Connection",
                Level = GetStr(payload, "Level"),
                Payload = payload
            };
            lock (_lock) { _events.Add(record); }
            NotifyStateChanged();
        });

        _hubConnection!.On<Dictionary<string, object>>("ClientDisconnected", payload =>
        {
            var clientId = GetStr(payload, "ClientId");
            lock (_lock)
            {
                var existing = _clients.FirstOrDefault(c => c.ClientId == clientId);
                if (existing is not null)
                {
                    _clients.Remove(existing);
                    _clients.Add(existing with { IsConnected = false, DisconnectedSince = DateTimeOffset.UtcNow });
                }
            }

            var record = new MonitorEventRecord
            {
                Timestamp = DateTimeOffset.UtcNow,
                Source = GetStr(payload, "Source"),
                EventType = "Connection",
                Level = GetStr(payload, "Level"),
                Payload = payload
            };
            lock (_lock) { _events.Add(record); }
            NotifyStateChanged();
        });

        _hubConnection!.On<Dictionary<string, object>>("TransferStarted", payload =>
        {
            lock (_lock)
            {
                var tid = GetStr(payload, "TransferId");
                var existing = _transfers.FirstOrDefault(t => t.TransferId == tid);
                if (existing is not null)
                {
                    _transfers.Remove(existing);
                }
                _transfers.Add(new TransferRecord
                {
                    TransferId = tid,
                    Source = GetStr(payload, "Source"),
                    Destination = GetStr(payload, "Destination"),
                    FileName = GetStr(payload, "FileName"),
                    Size = GetStr(payload, "Size"),
                    Progress = GetDouble(payload, "Progress"),
                    Speed = GetStr(payload, "Speed"),
                    Status = "Active",
                    ChunkProgress = GetStr(payload, "ChunkProgress"),
                    BufferMode = GetStr(payload, "BufferMode")
                });
            }

            var record = new MonitorEventRecord
            {
                Timestamp = DateTimeOffset.UtcNow,
                Source = GetStr(payload, "Source"),
                EventType = "Transfer",
                Level = GetStr(payload, "Level"),
                Payload = payload
            };
            lock (_lock) { _events.Add(record); }
            NotifyStateChanged();
        });

        _hubConnection!.On<Dictionary<string, object>>("TransferProgress", payload =>
        {
            var tid = GetStr(payload, "TransferId");
            lock (_lock)
            {
                var existing = _transfers.FirstOrDefault(t => t.TransferId == tid);
                if (existing is not null)
                {
                    _transfers.Remove(existing);
                    _transfers.Add(existing with
                    {
                        Progress = GetDouble(payload, "Progress"),
                        Speed = GetStr(payload, "Speed"),
                        ChunkProgress = GetStr(payload, "ChunkProgress")
                    });
                }
            }
            NotifyStateChanged();
        });

        _hubConnection!.On<Dictionary<string, object>>("TransferCompleted", payload =>
        {
            var tid = GetStr(payload, "TransferId");
            lock (_lock)
            {
                var existing = _transfers.FirstOrDefault(t => t.TransferId == tid);
                if (existing is not null)
                {
                    _transfers.Remove(existing);
                    _transfers.Add(existing with { Status = "Completed", Progress = 100 });
                }
            }

            var record = new MonitorEventRecord
            {
                Timestamp = DateTimeOffset.UtcNow,
                Source = GetStr(payload, "Source"),
                EventType = "Transfer",
                Level = GetStr(payload, "Level"),
                Payload = payload
            };
            lock (_lock) { _events.Add(record); }
            NotifyStateChanged();
        });

        _hubConnection!.On<Dictionary<string, object>>("TransferFailed", payload =>
        {
            var tid = GetStr(payload, "TransferId");
            lock (_lock)
            {
                var existing = _transfers.FirstOrDefault(t => t.TransferId == tid);
                if (existing is not null)
                {
                    _transfers.Remove(existing);
                    _transfers.Add(existing with { Status = "Failed" });
                }
            }

            var record = new MonitorEventRecord
            {
                Timestamp = DateTimeOffset.UtcNow,
                Source = GetStr(payload, "Source"),
                EventType = "Transfer",
                Level = GetStr(payload, "Level"),
                Payload = payload
            };
            lock (_lock) { _events.Add(record); }
            NotifyStateChanged();
        });
    }

    private void Handle(string methodName, string eventType)
    {
        _hubConnection!.On<Dictionary<string, object>>(methodName, payload =>
        {
            var record = new MonitorEventRecord
            {
                Timestamp = DateTimeOffset.UtcNow,
                Source = payload.TryGetValue("Source", out var s) ? s.ToString() ?? "Unknown" : "Unknown",
                EventType = eventType,
                Level = payload.TryGetValue("Level", out var l) ? l.ToString() ?? "Info" : "Info",
                Payload = payload
            };

            lock (_lock)
            {
                _events.Add(record);
            }

            NotifyStateChanged();
        });
    }

    private static string GetStr(Dictionary<string, object> dict, string key) =>
        dict.TryGetValue(key, out var val) ? val?.ToString() ?? "" : "";

    private static double GetDouble(Dictionary<string, object> dict, string key) =>
        dict.TryGetValue(key, out var val) && double.TryParse(val?.ToString(), out var d) ? d : 0;

    public async Task DisconnectAsync(CancellationToken ct = default)
    {
        if (_hubConnection is not null)
        {
            await _hubConnection.StopAsync(ct);
            await _hubConnection.DisposeAsync();
            _hubConnection = null;
        }
        NotifyStateChanged();
    }

    public List<MonitorEventRecord> GetRecentEvents()
    {
        lock (_lock)
        {
            return _events.ToList();
        }
    }

    public void ClearEvents()
    {
        lock (_lock)
        {
            _events.Clear();
        }
        NotifyStateChanged();
    }

    private void NotifyStateChanged() => OnChange?.Invoke();

    public async ValueTask DisposeAsync()
    {
        if (_hubConnection is not null)
        {
            await _hubConnection.DisposeAsync();
            _hubConnection = null;
        }
    }

    private class CircularBuffer<T>
    {
        private readonly T[] _buffer;
        private int _head;
        private int _tail;
        private int _count;
        private readonly int _capacity;

        public CircularBuffer(int capacity)
        {
            _capacity = capacity;
            _buffer = new T[capacity];
            _head = 0;
            _tail = 0;
            _count = 0;
        }

        public int Count => _count;

        public void Add(T item)
        {
            _buffer[_head] = item;
            _head = (_head + 1) % _capacity;
            if (_count == _capacity)
            {
                _tail = (_tail + 1) % _capacity;
            }
            else
            {
                _count++;
            }
        }

        public void Clear()
        {
            _head = 0;
            _tail = 0;
            _count = 0;
        }

        public List<T> ToList()
        {
            var result = new List<T>(_count);
            for (int i = 0; i < _count; i++)
            {
                var idx = (_tail + i) % _capacity;
                result.Add(_buffer[idx]);
            }
            return result;
        }
    }
}

public record ClientRecord
{
    public string ClientId { get; init; } = "";
    public string ClientType { get; init; } = "";
    public string IpAddress { get; init; } = "";
    public DateTimeOffset ConnectedSince { get; init; }
    public DateTimeOffset? DisconnectedSince { get; init; }
    public string Capabilities { get; init; } = "";
    public string Groups { get; init; } = "";
    public string Paths { get; init; } = "";
    public bool IsConnected { get; init; } = true;
}

public record TransferRecord
{
    public string TransferId { get; init; } = "";
    public string Source { get; init; } = "";
    public string Destination { get; init; } = "";
    public string FileName { get; init; } = "";
    public string Size { get; init; } = "";
    public double Progress { get; init; }
    public string Speed { get; init; } = "";
    public string Status { get; init; } = "Active";
    public string ChunkProgress { get; init; } = "";
    public string BufferMode { get; init; } = "";
}