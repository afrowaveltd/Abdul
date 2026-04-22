using System.Collections.Concurrent;
using Faruq.Core.Eventing;
using Faruq.Core.Models;
using Faruq.Core.Protocol;

namespace Babel.Hub.Services;

public class TransferOrchestrator : ITransferOrchestrator
{
    private readonly ConcurrentDictionary<Guid, TransferInfo> _transfers = new();
    private readonly IClientRegistry _clientRegistry;
    private readonly EventAggregator _eventAggregator;

    public TransferOrchestrator(IClientRegistry clientRegistry, EventAggregator eventAggregator)
    {
        _clientRegistry = clientRegistry;
        _eventAggregator = eventAggregator;
    }

    public Task<TransferReady> InitiateTransfer(TransferInitRequest request, string requesterConnectionId)
    {
        var fileClient = _clientRegistry.GetByClientId(request.FileClientId);

        var transfer = new TransferInfo
        {
            TransferId = request.TransferId,
            Direction = request.Direction,
            SourceClientId = request.Direction == TransferDirection.Download
                ? request.FileClientId
                : _clientRegistry.GetByConnectionId(requesterConnectionId)?.ClientId ?? string.Empty,
            DestinationClientId = request.Direction == TransferDirection.Download
                ? _clientRegistry.GetByConnectionId(requesterConnectionId)?.ClientId ?? string.Empty
                : request.FileClientId,
            FilePath = request.FilePath,
            FileSize = request.FileSize ?? 0,
            Status = TransferStatus.Preparing,
        };

        _transfers[transfer.TransferId] = transfer;

        _eventAggregator.Publish(MonitorEvent.Create("TransferOrchestrator", "TransferInitiated", Level.Info)
            .WithPayload("TransferId", transfer.TransferId.ToString())
            .WithPayload("SourceClientId", transfer.SourceClientId)
            .WithPayload("DestinationClientId", transfer.DestinationClientId)
            .WithPayload("FileSize", transfer.FileSize.ToString()));

        var ready = new TransferReady
        {
            TransferId = transfer.TransferId,
            FileSize = transfer.FileSize,
            TotalChunks = transfer.TotalChunks,
            Hash = transfer.Hash,
            AvailableChunks = (1, transfer.TotalChunks),
        };

        transfer.Status = TransferStatus.Active;
        transfer.StartedAt = DateTimeOffset.UtcNow;

        return Task.FromResult(ready);
    }

    public Task<TransferReady> ResumeTransfer(TransferResumeRequest request)
    {
        if (!_transfers.TryGetValue(request.TransferId, out var transfer))
            throw new InvalidOperationException($"Transfer {request.TransferId} not found");

        transfer.Status = TransferStatus.Active;

        _eventAggregator.Publish(MonitorEvent.Create("TransferOrchestrator", "TransferResumed", Level.Info)
            .WithPayload("TransferId", transfer.TransferId.ToString()));

        var ready = new TransferReady
        {
            TransferId = transfer.TransferId,
            FileSize = transfer.FileSize,
            TotalChunks = request.TotalChunks,
            Hash = request.Hash,
            AvailableChunks = (request.LastAckedChunk + 1, request.TotalChunks),
        };

        return Task.FromResult(ready);
    }

    public Task CancelTransfer(Guid transferId)
    {
        if (_transfers.TryGetValue(transferId, out var transfer))
        {
            transfer.Status = TransferStatus.Cancelled;
            transfer.CompletedAt = DateTimeOffset.UtcNow;

            _eventAggregator.Publish(MonitorEvent.Create("TransferOrchestrator", "TransferCancelled", Level.Info)
                .WithPayload("TransferId", transferId.ToString()));
        }

        return Task.CompletedTask;
    }

    public Task PauseTransfer(Guid transferId)
    {
        if (_transfers.TryGetValue(transferId, out var transfer))
        {
            transfer.Status = TransferStatus.Paused;

            _eventAggregator.Publish(MonitorEvent.Create("TransferOrchestrator", "TransferPaused", Level.Info)
                .WithPayload("TransferId", transferId.ToString()));
        }

        return Task.CompletedTask;
    }

    public IEnumerable<TransferInfo> GetActiveTransfers() =>
        _transfers.Values.Where(t => t.Status is TransferStatus.Active or TransferStatus.Preparing or TransferStatus.Paused);

    public TransferInfo? GetTransfer(Guid transferId)
    {
        _transfers.TryGetValue(transferId, out var transfer);
        return transfer;
    }
}