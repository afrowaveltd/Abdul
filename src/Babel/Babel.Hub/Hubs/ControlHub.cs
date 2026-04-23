using Babel.Hub.Models;
using Babel.Hub.Services;
using Faruq.Core.Eventing;
using Faruq.Core.Models;
using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR;

namespace Babel.Hub.Hubs;

public class ControlHub : Microsoft.AspNetCore.SignalR.Hub
{
    private readonly IClientRegistry _clientRegistry;
    private readonly ITransferOrchestrator _transferOrchestrator;
    private readonly IDemandQueueService _demandQueueService;
    private readonly TransferStateManager _transferStateManager;
    private readonly IFileSystemService _fileSystemService;

    public ControlHub(IClientRegistry clientRegistry, ITransferOrchestrator transferOrchestrator, IDemandQueueService demandQueueService, TransferStateManager transferStateManager, IFileSystemService fileSystemService)
    {
        _clientRegistry = clientRegistry;
        _transferOrchestrator = transferOrchestrator;
        _demandQueueService = demandQueueService;
        _transferStateManager = transferStateManager;
        _fileSystemService = fileSystemService;
    }

    public async Task<ConnectResponse> Connect(ConnectRequest request)
    {
        var info = new ClientInfo
        {
            ClientId = request.ClientId,
            ClientType = request.ClientType,
            SessionId = Guid.NewGuid(),
            ConnectedAt = DateTimeOffset.UtcNow,
            Capabilities = request.Capabilities,
            IsOnline = true,
            IpAddress = Context.GetHttpContext()?.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            Hostname = Context.GetHttpContext()?.Request.Headers.Host.ToString() ?? string.Empty,
        };

        _clientRegistry.Register(Context.ConnectionId, info);

        await Clients.Caller.SendAsync("OnClientConnected", info);
        await Clients.Others.SendAsync("OnClientConnected", info);

        if (request.ClientType == ClientType.FileClient)
        {
            var pending = await _demandQueueService.GetPendingForFileClientAsync(request.ClientId);
            foreach (var demand in pending)
            {
                var demandMsg = new DemandRequestMessage
                {
                    DemandId = demand.DemandId,
                    FilePath = demand.FilePath,
                    FileClientId = demand.FileClientId,
                    TtlMinutes = 60,
                };
                await Clients.Caller.SendAsync("PrepareOnDemandFile", demandMsg);
            }
        }

        return new ConnectResponse
        {
            SessionId = info.SessionId,
            AssignedMode = AssignedMode.SignalR,
            ChunkSize = request.Capabilities.MaxChunkSize,
            BufferCapacity = request.Capabilities.MaxBufferSize,
            HeartbeatIntervalSec = 15,
            Compression = request.Capabilities.Compression.Contains(Faruq.Core.Protocol.Compression.LZ4)
                ? Faruq.Core.Protocol.Compression.LZ4
                : Faruq.Core.Protocol.Compression.None,
        };
    }

    public Task<ProbeResponse> ProbeTransport(ProbeRequest request)
    {
        var rtt = (DateTimeOffset.UtcNow - request.Timestamp).TotalMilliseconds;
        return Task.FromResult(new ProbeResponse
        {
            ProbeId = request.ProbeId,
            RttMs = rtt,
            ThroughputBytesPerSec = 50_000_000,
        });
    }

    public async Task<List<FileEntry>> ListDirectory(string path)
    {
        return await _fileSystemService.ListDirectoryAsync(path, Context.ConnectionId);
    }

    public async Task<FileEntry?> GetFileInfo(string path)
    {
        return await _fileSystemService.GetFileInfoAsync(path, Context.ConnectionId);
    }

    public async Task<FsOperationResult> CreateDirectory(string path)
    {
        var result = await _fileSystemService.CreateDirectoryAsync(path, Context.ConnectionId);
        return new FsOperationResult { Success = result.Success, Path = result.Path, Error = result.Error };
    }

    public async Task<FsOperationResult> Delete(string path)
    {
        var result = await _fileSystemService.DeleteAsync(path, Context.ConnectionId);
        return new FsOperationResult { Success = result.Success, Path = result.Path, Error = result.Error };
    }

    public async Task<FsOperationResult> Move(string fromPath, string toPath)
    {
        var result = await _fileSystemService.MoveAsync(fromPath, toPath, Context.ConnectionId);
        return new FsOperationResult { Success = result.Success, Path = result.Path, Error = result.Error };
    }

    public Task HandleFsResponse(FsResponse response)
    {
        return _fileSystemService.CompleteFsResponseAsync(response);
    }

    public async Task<TransferReady> InitiateTransfer(TransferInitRequest request)
    {
        var ready = await _transferOrchestrator.InitiateTransfer(request, Context.ConnectionId);

        await Clients.Caller.SendAsync("OnTransferStatusChanged", _transferOrchestrator.GetTransfer(ready.TransferId));

        return ready;
    }

    public async Task<TransferReady> ResumeTransfer(TransferResumeRequest request)
    {
        var ready = await _transferOrchestrator.ResumeTransfer(request);

        await Clients.Caller.SendAsync("OnTransferStatusChanged", _transferOrchestrator.GetTransfer(ready.TransferId));

        return ready;
    }

    public async Task CancelTransfer(string transferId)
    {
        await _transferOrchestrator.CancelTransfer(Guid.Parse(transferId));
        await Clients.Caller.SendAsync("OnTransferStatusChanged", _transferOrchestrator.GetTransfer(Guid.Parse(transferId)));
    }

    public async Task PauseTransfer(Guid transferId)
    {
        var state = _transferStateManager.GetOrCreate(transferId);
        state.LastChunkSequence = _transferOrchestrator.GetTransfer(transferId)?.CurrentSequence ?? state.LastChunkSequence;

        await _transferOrchestrator.PauseTransfer(transferId);
        _transferStateManager.UpdateStatus(transferId, TransferStatus.Paused);

        var pauseMsg = new TransferPauseMessage
        {
            TransferId = transferId,
            LastAckedChunk = state.LastChunkSequence,
        };

        var transfer = _transferOrchestrator.GetTransfer(transferId);
        if (transfer is not null)
        {
            var fileClient = _clientRegistry.GetByClientId(transfer.SourceClientId);
            if (fileClient is not null)
                await Clients.Group($"fileclient_{transfer.SourceClientId}").SendAsync("OnTransferPaused", pauseMsg);

            var destClient = _clientRegistry.GetByClientId(transfer.DestinationClientId);
            if (destClient is not null)
                await Clients.Group($"fileclient_{transfer.DestinationClientId}").SendAsync("OnTransferPaused", pauseMsg);
        }

        await Clients.Caller.SendAsync("OnTransferStatusChanged", _transferOrchestrator.GetTransfer(transferId));
    }

    public async Task ResumePausedTransfer(Guid transferId, int fromChunk)
    {
        await _transferOrchestrator.ResumeTransfer(new TransferResumeRequest
        {
            TransferId = transferId,
            LastAckedChunk = fromChunk,
            TotalChunks = _transferOrchestrator.GetTransfer(transferId)?.TotalChunks ?? fromChunk,
            Hash = _transferOrchestrator.GetTransfer(transferId)?.Hash ?? string.Empty,
        });

        _transferStateManager.UpdateStatus(transferId, TransferStatus.Active);

        var resumeMsg = new TransferResumeMessage
        {
            TransferId = transferId,
            ResumeFromChunk = fromChunk,
        };

        var transfer = _transferOrchestrator.GetTransfer(transferId);
        if (transfer is not null)
        {
            var fileClient = _clientRegistry.GetByClientId(transfer.SourceClientId);
            if (fileClient is not null)
                await Clients.Group($"fileclient_{transfer.SourceClientId}").SendAsync("OnTransferResumed", resumeMsg);

            var destClient = _clientRegistry.GetByClientId(transfer.DestinationClientId);
            if (destClient is not null)
                await Clients.Group($"fileclient_{transfer.DestinationClientId}").SendAsync("OnTransferResumed", resumeMsg);
        }

        await Clients.Caller.SendAsync("OnTransferStatusChanged", _transferOrchestrator.GetTransfer(transferId));
    }

    public async Task<DemandItem> RequestFileOnDemand(DemandRequestMessage request)
    {
        var demandRequest = new DemandRequest
        {
            DemandId = request.DemandId,
            FilePath = request.FilePath,
            FileClientId = request.FileClientId,
            RequesterClientId = Context.ConnectionId,
            RequestedAt = DateTimeOffset.UtcNow,
            DesiredTtl = TimeSpan.FromMinutes(request.TtlMinutes),
        };

        var item = await _demandQueueService.RequestAsync(demandRequest);

        var fileClient = _clientRegistry.GetByClientId(request.FileClientId);
        if (fileClient is not null)
        {
            await Clients.Group($"fileclient_{request.FileClientId}")
                .SendAsync("PrepareOnDemandFile", request);
        }

        return item;
    }

    public async Task<IEnumerable<DemandItem>> GetMyDemandRequests()
    {
        return await _demandQueueService.GetByRequesterAsync(Context.ConnectionId);
    }

    public async Task<IEnumerable<DemandItem>> GetPendingDemandRequests()
    {
        var clientInfo = _clientRegistry.GetByConnectionId(Context.ConnectionId);
        if (clientInfo is null) return Enumerable.Empty<DemandItem>();
        return await _demandQueueService.GetPendingForFileClientAsync(clientInfo.ClientId);
    }

    public async Task CancelDemandRequest(Guid demandId)
    {
        await _demandQueueService.CancelAsync(demandId);
    }

    public async Task OnDemandFileAvailable(DemandStatusMessage message)
    {
        var item = await _demandQueueService.GetByIdAsync(message.DemandId);
        if (item is null) return;

        if (message.Status == DemandStatus.AvailableOnHub)
        {
            await _demandQueueService.MarkAvailableAsync(
                message.DemandId,
                message.CachedFilePath ?? string.Empty,
                message.FileSize ?? 0,
                string.Empty);
        }
        else if (message.Status == DemandStatus.Failed)
        {
            await _demandQueueService.MarkFailedAsync(message.DemandId, message.ErrorMessage ?? "Unknown error");
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _clientRegistry.Unregister(Context.ConnectionId);
        await Clients.Others.SendAsync("OnClientDisconnected", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}