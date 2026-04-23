namespace Babel.Hub.Services;

using System.Collections.Concurrent;
using Faruq.Core.Models;

public class TransferStateManager
{
    private readonly ConcurrentDictionary<Guid, TransferState> _states = new();

    public TransferState GetOrCreate(Guid transferId)
    {
        return _states.GetOrAdd(transferId, id => new TransferState { TransferId = id });
    }

    public TransferState? Get(Guid transferId)
    {
        return _states.TryGetValue(transferId, out var state) ? state : null;
    }

    public void UpdateStatus(Guid transferId, TransferStatus status)
    {
        if (_states.TryGetValue(transferId, out var state))
        {
            state.Status = status;
            state.LastModified = DateTimeOffset.UtcNow;
        }
    }

    public void RecordChunk(Guid transferId, int sequence, bool success)
    {
        if (_states.TryGetValue(transferId, out var state))
        {
            if (success) state.AckedChunks.Add(sequence);
            else state.FailedChunks.Add(sequence);
            state.LastChunkSequence = sequence;
            state.LastModified = DateTimeOffset.UtcNow;
        }
    }

    public void Remove(Guid transferId)
    {
        _states.TryRemove(transferId, out _);
    }

    public IEnumerable<TransferState> GetAll() => _states.Values;
}

public class TransferState
{
    public Guid TransferId { get; set; }
    public TransferStatus Status { get; set; }
    public int LastChunkSequence { get; set; }
    public HashSet<int> AckedChunks { get; set; } = [];
    public HashSet<int> FailedChunks { get; set; } = [];
    public DateTimeOffset LastModified { get; set; } = DateTimeOffset.UtcNow;
    public long BytesTransferred { get; set; }
    public int RetryCount { get; set; }
}