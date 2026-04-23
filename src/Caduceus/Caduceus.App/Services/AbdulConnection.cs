using Faruq.Core.Models;
using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR.Client;

namespace Caduceus.App.Services;

public class AbdulConnection : IAsyncDisposable
{
    private HubConnection? _connection;
    private Guid _sessionId;

    public HubConnection? Connection => _connection;
    public bool IsConnected => _connection?.State == HubConnectionState.Connected;
    public Guid SessionId => _sessionId;
    public string HubUrl { get; private set; } = string.Empty;

    public event Action<bool>? ConnectionStateChanged;

    public async Task ConnectAsync(string hubUrl, string username, string password, CancellationToken ct = default)
    {
        HubUrl = hubUrl;

        _connection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options =>
            {
                options.Headers["X-Username"] = username;
                options.Headers["X-Password"] = password;
            })
            .WithAutomaticReconnect(new[] { TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10) })
            .Build();

        _connection.Reconnecting += _ => { ConnectionStateChanged?.Invoke(false); return Task.CompletedTask; };
        _connection.Reconnected += _ => { ConnectionStateChanged?.Invoke(true); return Task.CompletedTask; };
        _connection.Closed += _ => { ConnectionStateChanged?.Invoke(false); return Task.CompletedTask; };

        await _connection.StartAsync(ct);

        var request = new ConnectRequest
        {
            ClientId = $"{username}@{Environment.MachineName}",
            ClientType = ClientType.UserClient,
            Version = "1.0.0",
            Capabilities = new Capabilities
            {
                TransportModes = [TransportMode.SignalR],
                MaxChunkSize = 262144,
                MaxBufferSize = 16777216,
                SupportsResume = true,
                Compression = [Compression.None, Compression.LZ4],
            }
        };

        var response = await _connection.InvokeAsync<ConnectResponse>("Connect", request, ct);
        _sessionId = response.SessionId;

        ConnectionStateChanged?.Invoke(true);
    }

    public async Task<List<FileEntry>> ListDirectoryAsync(string path, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        var entries = await _connection.InvokeAsync<List<FileEntry>>("ListDirectory", path, ct);
        return entries ?? [];
    }

    public async Task<FileEntry?> GetFileInfoAsync(string path, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        return await _connection.InvokeAsync<FileEntry?>("GetFileInfo", path, ct);
    }

    public async Task<TransferReady> InitiateTransferAsync(TransferInitRequest request, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        return await _connection.InvokeAsync<TransferReady>("InitiateTransfer", request, ct);
    }

    public async Task CancelTransferAsync(Guid transferId, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        await _connection.InvokeAsync("CancelTransfer", transferId, ct);
    }

    public async Task<FsOperationResult> CreateDirectoryAsync(string path, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        return await _connection.InvokeAsync<FsOperationResult>("CreateDirectory", path, ct);
    }

    public async Task<FsOperationResult> DeleteAsync(string path, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        return await _connection.InvokeAsync<FsOperationResult>("Delete", path, ct);
    }

    public async Task<FsOperationResult> MoveAsync(string fromPath, string toPath, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        return await _connection.InvokeAsync<FsOperationResult>("Move", fromPath, toPath, ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }
}