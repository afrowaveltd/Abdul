using System.Collections.Concurrent;
using Faruq.Core.Eventing;
using Faruq.Core.Models;
using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR;

namespace Babel.Hub.Services;

public class FileSystemService : IFileSystemService
{
    private readonly IClientRegistry _clientRegistry;
    private readonly IHubContext<Hubs.ControlHub> _hubContext;
    private readonly EventAggregator _eventAggregator;
    private readonly ConcurrentDictionary<Guid, PendingFsRequest> _pending = new();

    public FileSystemService(IClientRegistry clientRegistry, IHubContext<Hubs.ControlHub> hubContext, EventAggregator eventAggregator)
    {
        _clientRegistry = clientRegistry;
        _hubContext = hubContext;
        _eventAggregator = eventAggregator;
    }

    public async Task<List<FileEntry>> ListDirectoryAsync(string path, string callerConnectionId)
    {
        var (request, tcs) = CreateRequest("ListDirectory", path, null, callerConnectionId);
        var fileClientConnectionId = FindFileClientConnectionId(path);

        if (fileClientConnectionId is null)
        {
            _eventAggregator.Publish(MonitorEvent.Create("FileSystemService", "NoFileClient", Level.Warning)
                .WithPayload("Method", "ListDirectory")
                .WithPayload("Path", path));
            return [];
        }

        await _hubContext.Clients.Client(fileClientConnectionId).SendAsync("ExecuteFsRequest", request);
        var response = await tcs.Task;
        return response.Entries ?? [];
    }

    public async Task<FileEntry?> GetFileInfoAsync(string path, string callerConnectionId)
    {
        var (request, tcs) = CreateRequest("GetFileInfo", path, null, callerConnectionId);
        var fileClientConnectionId = FindFileClientConnectionId(path);

        if (fileClientConnectionId is null)
            return null;

        await _hubContext.Clients.Client(fileClientConnectionId).SendAsync("ExecuteFsRequest", request);
        var response = await tcs.Task;
        return response.FileInfo;
    }

    public async Task<FsOperationResult> CreateDirectoryAsync(string path, string callerConnectionId)
    {
        var (request, tcs) = CreateRequest("CreateDirectory", path, null, callerConnectionId);
        var fileClientConnectionId = FindFileClientConnectionId(path);

        if (fileClientConnectionId is null)
            return new FsOperationResult { Success = false, Path = path, Error = "No FileClient available for path" };

        await _hubContext.Clients.Client(fileClientConnectionId).SendAsync("ExecuteFsRequest", request);
        var response = await tcs.Task;
        return new FsOperationResult { Success = response.Success, Path = path, Error = response.ErrorMessage };
    }

    public async Task<FsOperationResult> DeleteAsync(string path, string callerConnectionId)
    {
        var (request, tcs) = CreateRequest("Delete", path, null, callerConnectionId);
        var fileClientConnectionId = FindFileClientConnectionId(path);

        if (fileClientConnectionId is null)
            return new FsOperationResult { Success = false, Path = path, Error = "No FileClient available for path" };

        await _hubContext.Clients.Client(fileClientConnectionId).SendAsync("ExecuteFsRequest", request);
        var response = await tcs.Task;
        return new FsOperationResult { Success = response.Success, Path = path, Error = response.ErrorMessage };
    }

    public async Task<FsOperationResult> MoveAsync(string fromPath, string toPath, string callerConnectionId)
    {
        var (request, tcs) = CreateRequest("Move", fromPath, toPath, callerConnectionId);
        var fileClientConnectionId = FindFileClientConnectionId(fromPath);

        if (fileClientConnectionId is null)
            return new FsOperationResult { Success = false, Path = fromPath, Error = "No FileClient available for path" };

        await _hubContext.Clients.Client(fileClientConnectionId).SendAsync("ExecuteFsRequest", request);
        var response = await tcs.Task;
        return new FsOperationResult { Success = response.Success, Path = toPath, Error = response.ErrorMessage };
    }

    public Task CompleteFsResponseAsync(FsResponse response)
    {
        if (_pending.TryRemove(response.RequestId, out var pending))
        {
            pending.Tcs.TrySetResult(response);

            _eventAggregator.Publish(MonitorEvent.Create("FileSystemService", "FsResponseReceived", Level.Info)
                .WithPayload("RequestId", response.RequestId.ToString())
                .WithPayload("Success", response.Success.ToString()));
        }

        return Task.CompletedTask;
    }

    private (FsRequest Request, TaskCompletionSource<FsResponse> Tcs) CreateRequest(
        string method, string path, string? destPath, string callerConnectionId)
    {
        var request = new FsRequest
        {
            Method = method,
            Path = path,
            DestinationPath = destPath,
            CallerConnectionId = callerConnectionId,
        };

        var tcs = new TaskCompletionSource<FsResponse>();
        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        cts.Token.Register(() =>
        {
            _pending.TryRemove(request.RequestId, out _);
            tcs.TrySetResult(new FsResponse
            {
                RequestId = request.RequestId,
                Success = false,
                ErrorMessage = "Request timed out",
            });
        });

        _pending[request.RequestId] = new PendingFsRequest(request, tcs, cts);

        return (request, tcs);
    }

    private string? FindFileClientConnectionId(string path)
    {
        var normalized = path.Replace('\\', '/').TrimEnd('/');
        var fileClients = _clientRegistry.GetByType(ClientType.FileClient);

        var bestMatch = fileClients
            .Where(fc => fc.AvailablePaths.Any(ap =>
            {
                var normalizedAp = ap.Replace('\\', '/').TrimEnd('/');
                return normalized.StartsWith(normalizedAp, StringComparison.OrdinalIgnoreCase);
            }))
            .OrderByDescending(fc =>
            {
                var match = fc.AvailablePaths
                    .Select(ap => ap.Replace('\\', '/').TrimEnd('/'))
                    .Where(ap => normalized.StartsWith(ap, StringComparison.OrdinalIgnoreCase))
                    .Max(ap => ap.Length);
                return match;
            })
            .FirstOrDefault();

        if (bestMatch is null) return null;

        return _clientRegistry.GetConnectionIdForClient(bestMatch.ClientId);
    }

    private record PendingFsRequest(FsRequest Request, TaskCompletionSource<FsResponse> Tcs, CancellationTokenSource Cts);
}