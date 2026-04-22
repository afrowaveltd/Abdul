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

    public ControlHub(IClientRegistry clientRegistry, ITransferOrchestrator transferOrchestrator, IDemandQueueService demandQueueService)
    {
        _clientRegistry = clientRegistry;
        _transferOrchestrator = transferOrchestrator;
        _demandQueueService = demandQueueService;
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

    public Task<List<FileEntry>> ListDirectory(string path)
    {
        var entries = new List<FileEntry>();
        return Task.FromResult(entries);
    }

    public Task<FileEntry?> GetFileInfo(string path)
    {
        return Task.FromResult<FileEntry?>(null);
    }

    public Task<OperationResult> CreateDirectory(string path)
    {
        return Task.FromResult(new OperationResult { Success = true, Path = path });
    }

    public Task<OperationResult> Delete(string path)
    {
        return Task.FromResult(new OperationResult { Success = true, Path = path });
    }

    public Task<OperationResult> Move(string fromPath, string toPath)
    {
        return Task.FromResult(new OperationResult { Success = true, Path = toPath });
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

    public async Task PauseTransfer(string transferId)
    {
        await _transferOrchestrator.PauseTransfer(Guid.Parse(transferId));
        await Clients.Caller.SendAsync("OnTransferStatusChanged", _transferOrchestrator.GetTransfer(Guid.Parse(transferId)));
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

    public override async Task OnConnectedAsync()
    {
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _clientRegistry.Unregister(Context.ConnectionId);
        await Clients.Others.SendAsync("OnClientDisconnected", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}