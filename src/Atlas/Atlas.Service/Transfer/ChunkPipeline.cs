using System.IO.Hashing;
using Faruq.Core.Chunking;
using Faruq.Core.Eventing;
using Faruq.Core.Protocol;
using K4os.Compression.LZ4;
using Microsoft.AspNetCore.SignalR.Client;

namespace Atlas.Service.Transfer;

public class ChunkPipeline
{
    private readonly HubConnection _hubConnection;
    private readonly int _chunkSize;
    private readonly Guid _transferId;
    private readonly SlidingWindowBuffer _windowBuffer;
    private readonly EventAggregator _eventAggregator;
    private int _maxRetries = 3;

    public ChunkPipeline(HubConnection hubConnection, int chunkSize, Guid transferId, EventAggregator eventAggregator)
    {
        _hubConnection = hubConnection;
        _chunkSize = chunkSize;
        _transferId = transferId;
        _windowBuffer = new SlidingWindowBuffer(64, chunkSize);
        _eventAggregator = eventAggregator;
    }

    public async Task StartTransferAsync(Stream source, long fileSize, CancellationToken ct)
    {
        _eventAggregator.Publish(MonitorEvent.Create("ChunkPipeline", "TransferStarted", Level.Info)
            .WithPayload("TransferId", _transferId));

        var progress = 0L;
        var chunkReader = new ChunkReader(source, _chunkSize, _transferId);
        var totalChunks = chunkReader.TotalChunks;
        var nextSequence = 1;

        _hubConnection.On<BatchAcknowledgement>("BatchAcknowledgement", async ack =>
        {
            var retryChunks = _windowBuffer.Acknowledge(ack.AckSequenceStart, ack.AckSequenceEnd, ack.MissingSequences);

            var retryCount = new Dictionary<int, int>();
            foreach (var chunk in retryChunks)
            {
                var seq = (int)chunk.Sequence;
                var retries = retryCount.GetValueOrDefault(seq, 0);
                if (retries >= _maxRetries)
                    continue;

                retryCount[seq] = retries + 1;
                chunk.Flags &= ~ChunkFlags.RetryMarker;
                chunk.Flags |= ChunkFlags.RetryMarker;
                await _hubConnection.SendAsync("SendChunk", chunk, ct);
            }
        });

        await _hubConnection.SendAsync("TransferStart", new TransferStart
        {
            TransferId = _transferId,
            FileSize = fileSize,
            TotalChunks = totalChunks,
            Hash = string.Empty,
            ChunkSize = _chunkSize
        }, ct);

        while (nextSequence <= totalChunks && !ct.IsCancellationRequested)
        {
            var (windowStart, windowCount) = _windowBuffer.GetFreeWindow();
            if (windowCount == 0)
            {
                await Task.Delay(50, ct);
                continue;
            }

            var chunksToSend = Math.Min(windowCount, totalChunks - nextSequence + 1);
            for (var i = 0; i < chunksToSend; i++)
            {
                var chunk = chunkReader.ReadChunk(nextSequence);
                _windowBuffer.AddSent(nextSequence, chunk);
                await _hubConnection.SendAsync("SendChunk", chunk, ct);
                progress += chunk.PayloadLength;
                nextSequence++;
            }
        }

        _eventAggregator.Publish(MonitorEvent.Create("ChunkPipeline", "TransferCompleted", Level.Info)
            .WithPayload("TransferId", _transferId)
            .WithPayload("BytesSent", progress));
    }
}