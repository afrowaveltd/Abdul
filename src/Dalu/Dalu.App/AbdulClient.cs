using Faruq.Core.Models;
using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR.Client;

namespace Dalu.App;

public class AbdulClient
{
    private HubConnection? _connection;
    private ConnectResponse? _session;

    public string HubUrl { get; }
    public Guid SessionId => _session?.SessionId ?? Guid.Empty;
    public int ChunkSize => _session?.ChunkSize ?? 0;
    public int BufferCapacity => _session?.BufferCapacity ?? 0;
    public AssignedMode AssignedMode => _session?.AssignedMode ?? AssignedMode.SignalR;
    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    public event Action<HubConnectionState>? ConnectionStateChanged;

    public AbdulClient(string hubUrl)
    {
        HubUrl = hubUrl;
    }

    public async Task<ConnectResponse> ConnectAsync(string clientId, ClientType clientType = ClientType.UserClient, CancellationToken ct = default)
    {
        _connection = new HubConnectionBuilder()
            .WithUrl(HubUrl)
            .WithAutomaticReconnect(new[] { TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15) })
            .Build();

        _connection.Reconnecting += _ =>
        {
            ConnectionStateChanged?.Invoke(HubConnectionState.Reconnecting);
            return Task.CompletedTask;
        };

        _connection.Reconnected += _ =>
        {
            ConnectionStateChanged?.Invoke(HubConnectionState.Connected);
            return Task.CompletedTask;
        };

        _connection.Closed += _ =>
        {
            ConnectionStateChanged?.Invoke(HubConnectionState.Disconnected);
            return Task.CompletedTask;
        };

        ConnectionStateChanged?.Invoke(HubConnectionState.Connecting);
        await _connection.StartAsync(ct);
        ConnectionStateChanged?.Invoke(HubConnectionState.Connected);

        var request = new ConnectRequest
        {
            ClientId = clientId,
            ClientType = clientType,
            Version = "1.0.0",
            Capabilities = new Capabilities
            {
                TransportModes = [TransportMode.SignalR],
                Compression = [Compression.None, Compression.LZ4],
                MaxChunkSize = 262144,
                MaxBufferSize = 16777216,
                SupportsResume = true,
            }
        };

        _session = await _connection.InvokeAsync<ConnectResponse>("Connect", request, ct);
        return _session;
    }

    public async Task<IReadOnlyList<FileEntry>> ListDirectoryAsync(string path, CancellationToken ct = default)
    {
        if (_connection is null || _connection.State != HubConnectionState.Connected)
            throw new InvalidOperationException("Not connected to hub.");

        var entries = await _connection.InvokeAsync<List<FileEntry>>("ListDirectory", path, ct);
        return entries ?? [];
    }

    public async Task<FileEntry> GetFileInfoAsync(string path, CancellationToken ct = default)
    {
        if (_connection is null || _connection.State != HubConnectionState.Connected)
            throw new InvalidOperationException("Not connected to hub.");

        return await _connection.InvokeAsync<FileEntry>("GetFileInfo", path, ct);
    }

    public async Task<TransferReady> InitiateTransferAsync(TransferInitRequest request, CancellationToken ct = default)
    {
        if (_connection is null || _connection.State != HubConnectionState.Connected)
            throw new InvalidOperationException("Not connected to hub.");

        return await _connection.InvokeAsync<TransferReady>("InitiateTransfer", request, ct);
    }

    public async Task<FsOperationResult> CreateDirectoryAsync(string path, CancellationToken ct = default)
    {
        if (_connection is null || _connection.State != HubConnectionState.Connected)
            throw new InvalidOperationException("Not connected to hub.");

        var result = await _connection.InvokeAsync<FsOperationResult>("CreateDirectory", path, ct);
        return result;
    }

    public async Task<FsOperationResult> DeleteAsync(string path, CancellationToken ct = default)
    {
        if (_connection is null || _connection.State != HubConnectionState.Connected)
            throw new InvalidOperationException("Not connected to hub.");

        var result = await _connection.InvokeAsync<FsOperationResult>("Delete", path, ct);
        return result;
    }

    public async Task<FsOperationResult> MoveAsync(string fromPath, string toPath, CancellationToken ct = default)
    {
        if (_connection is null || _connection.State != HubConnectionState.Connected)
            throw new InvalidOperationException("Not connected to hub.");

        var result = await _connection.InvokeAsync<FsOperationResult>("Move", fromPath, toPath, ct);
        return result;
    }

    public async Task DisconnectAsync()
    {
        if (_connection is not null)
        {
            await _connection.StopAsync();
            await _connection.DisposeAsync();
            _connection = null;
            _session = null;
            ConnectionStateChanged?.Invoke(HubConnectionState.Disconnected);
        }
    }
}