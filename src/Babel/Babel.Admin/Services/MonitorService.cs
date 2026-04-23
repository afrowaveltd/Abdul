using Microsoft.AspNetCore.SignalR.Client;

namespace Babel.Admin.Services;

public class MonitorService : IAsyncDisposable
{
    private HubConnection? _hubConnection;
    private readonly CircularBuffer<MonitorEventRecord> _events = new(500);
    private readonly object _lock = new();

    public bool IsConnected => _hubConnection?.State == HubConnectionState.Connected;
    public int EventCount { get { lock (_lock) { return _events.Count; } } }
    public int ConnectedClients { get; private set; }
    public int ActiveTransfers { get; private set; }
    public double CacheUsageMb { get; private set; }
    public TimeSpan SystemUptime { get; private set; }
    public event Action? OnChange;

    public async Task ConnectAsync(CancellationToken ct = default)
    {
        if (_hubConnection is not null)
            return;

        _hubConnection = new HubConnectionBuilder()
            .WithUrl("http://localhost:5102/hubs/monitor")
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