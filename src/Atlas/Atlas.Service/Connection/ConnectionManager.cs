using Atlas.Service.FileSystem;
using Faruq.Core.Eventing;
using Faruq.Core.Models;
using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR.Client;

namespace Atlas.Service.Connection;

public class ConnectionManager : IConnectionManager, IDisposable
{
    private readonly EventAggregator _eventAggregator;
    private readonly ILogger<ConnectionManager> _logger;
    private readonly IFileSystemProvider _fileSystemProvider;
    private HubConnection? _hubConnection;
    private readonly object _stateLock = new();
    private bool _isConnected;
    private CancellationTokenSource? _connectionCts;

    public HubConnection Connection => _hubConnection ?? throw new InvalidOperationException("Not connected");
    public bool IsConnected
    {
        get { lock (_stateLock) { return _isConnected; } }
    }

    public event EventHandler? ConnectionLost;
    public event EventHandler? ConnectionRestored;

    public ConnectionManager(EventAggregator eventAggregator, ILogger<ConnectionManager> logger, IFileSystemProvider fileSystemProvider)
    {
        _eventAggregator = eventAggregator;
        _logger = logger;
        _fileSystemProvider = fileSystemProvider;
    }

    public async Task<ConnectResponse> ConnectAsync(string hubUrl, ConnectRequest request)
    {
        _connectionCts = new CancellationTokenSource();
        var ct = _connectionCts.Token;

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(hubUrl)
            .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(16), TimeSpan.FromSeconds(30) })
            .Build();

        RegisterHandlers();

        _hubConnection.Reconnecting += _ =>
        {
            lock (_stateLock) { _isConnected = false; }
            ConnectionLost?.Invoke(this, EventArgs.Empty);
            _eventAggregator.Publish(MonitorEvent.Create("ConnectionManager", "Reconnecting", Level.Warning));
            return Task.CompletedTask;
        };

        _hubConnection.Reconnected += _ =>
        {
            lock (_stateLock) { _isConnected = true; }
            ConnectionRestored?.Invoke(this, EventArgs.Empty);
            _eventAggregator.Publish(MonitorEvent.Create("ConnectionManager", "Reconnected", Level.Info));
            return Task.CompletedTask;
        };

        _hubConnection.Closed += _ =>
        {
            lock (_stateLock) { _isConnected = false; }
            ConnectionLost?.Invoke(this, EventArgs.Empty);
            _eventAggregator.Publish(MonitorEvent.Create("ConnectionManager", "ConnectionLost", Level.Error));
            return Task.CompletedTask;
        };

        await _hubConnection.StartAsync(ct);

        var response = await _hubConnection.InvokeAsync<ConnectResponse>("Connect", request, ct);

        try
        {
            var probeRequest = new ProbeRequest();
            var probeResponse = await _hubConnection.InvokeAsync<ProbeResponse>("ProbeTransport", probeRequest, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("ProbeTransport failed: {Message}", ex.Message);
        }

        lock (_stateLock) { _isConnected = true; }
        ConnectionRestored?.Invoke(this, EventArgs.Empty);
        _eventAggregator.Publish(MonitorEvent.Create("ConnectionManager", "Connected", Level.Info)
            .WithPayload("SessionId", response.SessionId.ToString()));

        return response;
    }

    public async Task DisconnectAsync()
    {
        if (_hubConnection is not null)
        {
            try
            {
                await _hubConnection.StopAsync();
                await _hubConnection.DisposeAsync();
            }
            catch { }

            lock (_stateLock) { _isConnected = false; }
            ConnectionLost?.Invoke(this, EventArgs.Empty);
        }

        _connectionCts?.Cancel();
        _connectionCts?.Dispose();
        _connectionCts = null;
        _hubConnection = null;
    }

    public async Task ReconnectAsync()
    {
        if (_hubConnection is not null)
        {
            await _hubConnection.StopAsync();
            await _hubConnection.StartAsync();
            lock (_stateLock) { _isConnected = true; }
            ConnectionRestored?.Invoke(this, EventArgs.Empty);
        }
    }

    private void RegisterHandlers()
    {
        if (_hubConnection is null) return;

        _hubConnection.On<DemandRequestMessage>("PrepareOnDemandFile", async (request) =>
        {
            _eventAggregator.Publish(MonitorEvent.Create("ConnectionManager", "OnDemandFileRequested", Level.Info)
                .WithPayload("DemandId", request.DemandId.ToString())
                .WithPayload("FilePath", request.FilePath));

            var statusMessage = new DemandStatusMessage
            {
                DemandId = request.DemandId,
            };

            try
            {
                var fileInfo = await _fileSystemProvider.GetFileInfoAsync(request.FilePath);
                if (fileInfo is not null)
                {
                    statusMessage.Status = DemandStatus.AvailableOnHub;
                    statusMessage.CachedFilePath = request.FilePath;
                    statusMessage.FileSize = fileInfo.Size;
                }
                else
                {
                    statusMessage.Status = DemandStatus.Failed;
                    statusMessage.ErrorMessage = "File not found";
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("On-demand file check failed for {Path}: {Message}", request.FilePath, ex.Message);
                statusMessage.Status = DemandStatus.Failed;
                statusMessage.ErrorMessage = ex.Message;
            }

            try
            {
                if (_hubConnection is not null && IsConnected)
                {
                    await _hubConnection.SendAsync("OnDemandFileAvailable", statusMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Failed to send OnDemandFileAvailable: {Message}", ex.Message);
            }
        });
    }

    public void Dispose()
    {
        _connectionCts?.Cancel();
        _connectionCts?.Dispose();
        _hubConnection?.DisposeAsync().AsTask().Wait();
    }
}