using System.IO.Hashing;
using Faruq.Core.Chunking;
using Faruq.Core.Eventing;
using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR.Client;

namespace Atlas.Service.Transfer;

public class ChunkReceiver
{
    private readonly HubConnection _hubConnection;
    private readonly int _chunkSize;
    private readonly EventAggregator _eventAggregator;
    private readonly int _ackInterval;

    public ChunkReceiver(HubConnection hubConnection, int chunkSize, EventAggregator eventAggregator, int ackInterval = 16)
    {
        _hubConnection = hubConnection;
        _chunkSize = chunkSize;
        _eventAggregator = eventAggregator;
        _ackInterval = ackInterval;
    }

    public async Task ReceiveTransferAsync(string transferId, Stream destination, long fileSize, int totalChunks, string expectedHash, CancellationToken ct)
    {
        var guid = Guid.Parse(transferId);
        var chunkWriter = new ChunkWriter(destination, _chunkSize);
        var receivedCount = 0;
        var tcs = new TaskCompletionSource<bool>();
        var ackStart = 1;

        _eventAggregator.Publish(MonitorEvent.Create("ChunkReceiver", "ReceiveStarted", Level.Info)
            .WithPayload("TransferId", transferId));

        _hubConnection.On<ChunkPacket>("ReceiveChunk", async chunk =>
        {
            try
            {
                if (chunk.CRC32 != 0 && !chunk.Flags.HasFlag(ChunkFlags.Compressed))
                {
                    var computed = Crc32.HashToUInt32(chunk.Payload.AsSpan());
                    if (computed != chunk.CRC32)
                        throw new InvalidDataException($"CRC32 mismatch for chunk {chunk.Sequence}");
                }

                chunkWriter.WriteChunk(chunk);
                Interlocked.Increment(ref receivedCount);

                var current = Interlocked.CompareExchange(ref receivedCount, 0, 0);
                if (current - ackStart + 1 >= _ackInterval || current == totalChunks)
                {
                    var ack = new BatchAcknowledgement
                    {
                        TransferId = guid,
                        AckSequenceStart = ackStart,
                        AckSequenceEnd = current,
                        MissingSequences = chunkWriter.GetMissingSequences().ToArray()
                    };
                    ackStart = current + 1;
                    await _hubConnection.SendAsync("BatchAcknowledgement", ack, ct);
                }

                if (chunkWriter.IsComplete)
                {
                    await destination.FlushAsync(ct);
                    tcs.TrySetResult(true);
                }
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
        });

        _hubConnection.On<TransferError>("TransferError", error =>
        {
            tcs.TrySetException(new Exception(error.Reason));
            return Task.CompletedTask;
        });

        await tcs.Task;

        _eventAggregator.Publish(MonitorEvent.Create("ChunkReceiver", "ReceiveCompleted", Level.Info)
            .WithPayload("TransferId", transferId)
            .WithPayload("BytesReceived", fileSize));
    }
}