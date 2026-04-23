using System.Text.Json;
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

        _connection.On<List<FileEntry>>("DirectoryListing", entries =>
        {
            _lastListedEntries = entries;
            _listTcs?.TrySetResult(entries);
        });

        _connection.On<FileEntry>("FileInfoEntry", entry =>
        {
            _lastFileInfo = entry;
            _fileInfoTcs?.TrySetResult(entry);
        });

        _connection.On<TransferReady>("TransferReady", ready =>
        {
            _lastTransferReady = ready;
            _transferTcs?.TrySetResult(ready);
        });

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

    private List<FileEntry>? _lastListedEntries;
    private TaskCompletionSource<List<FileEntry>>? _listTcs;
    private FileEntry? _lastFileInfo;
    private TaskCompletionSource<FileEntry>? _fileInfoTcs;
    private TransferReady? _lastTransferReady;
    private TaskCompletionSource<TransferReady>? _transferTcs;

    public async Task<List<FileEntry>> ListDirectoryAsync(string path, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        _listTcs = new TaskCompletionSource<List<FileEntry>>();
        await _connection.SendAsync("ListDirectory", path, ct);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(30));
        return await _listTcs.Task.WaitAsync(cts.Token);
    }

    public async Task<FileEntry> GetFileInfoAsync(string path, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        _fileInfoTcs = new TaskCompletionSource<FileEntry>();
        await _connection.SendAsync("GetFileInfo", path, ct);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(15));
        return await _fileInfoTcs.Task.WaitAsync(cts.Token);
    }

    public async Task<TransferReady> InitiateTransferAsync(TransferInitRequest request, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        _transferTcs = new TaskCompletionSource<TransferReady>();
        await _connection.SendAsync("InitiateTransfer", request, ct);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(60));
        return await _transferTcs.Task.WaitAsync(cts.Token);
    }

    public async Task CancelTransferAsync(Guid transferId, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_connection is null, this);
        await _connection.SendAsync("CancelTransfer", transferId, ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }
}