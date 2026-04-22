using System.IO.Hashing;
using K4os.Compression.LZ4;

namespace Faruq.Core.Chunking;

public class ChunkReader
{
    private readonly Stream _stream;
    private readonly int _chunkSize;
    private readonly Guid _transferId;

    public long FileSize { get; }
    public int TotalChunks { get; }
    public int ChunkSize => _chunkSize;
    public Guid TransferId => _transferId;

    public ChunkReader(Stream stream, int chunkSize, Guid transferId)
    {
        _stream = stream;
        _chunkSize = chunkSize;
        _transferId = transferId;
        FileSize = stream.Length;
        TotalChunks = (int)Math.Ceiling((double)FileSize / _chunkSize);
    }

    public ChunkPacket ReadChunk(int sequence)
    {
        if (sequence < 1 || sequence > TotalChunks)
            throw new ArgumentOutOfRangeException(nameof(sequence));

        var offset = (long)(sequence - 1) * _chunkSize;
        _stream.Position = offset;

        var isLast = sequence == TotalChunks;
        var remaining = FileSize - offset;
        var readSize = (int)Math.Min(remaining, _chunkSize);
        var rawPayload = new byte[readSize];
        var bytesRead = _stream.Read(rawPayload, 0, readSize);
        if (bytesRead < readSize)
            Array.Resize(ref rawPayload, bytesRead);

        var crc = Crc32.HashToUInt32(rawPayload.AsSpan());
        var compressedPayload = new byte[LZ4Codec.MaximumOutputSize(rawPayload.Length)];
        var compressedSize = LZ4Codec.Encode(rawPayload, compressedPayload, LZ4Level.L00_FAST);

        byte[] finalPayload;
        var flags = ChunkFlags.None;

        if (isLast)
            flags |= ChunkFlags.LastChunk;

        if (compressedSize > 0 && compressedSize < rawPayload.Length * 0.9)
        {
            Array.Resize(ref compressedPayload, compressedSize);
            finalPayload = compressedPayload;
            flags |= ChunkFlags.Compressed;
        }
        else
        {
            finalPayload = rawPayload;
        }

        return new ChunkPacket
        {
            TransferId = _transferId,
            Sequence = (uint)sequence,
            TotalChunks = (uint)TotalChunks,
            PayloadLength = (uint)finalPayload.Length,
            CRC32 = crc,
            Flags = flags,
            Payload = finalPayload,
        };
    }

    public List<ChunkPacket> ReadChunks(int startSequence, int count)
    {
        var packets = new List<ChunkPacket>(count);
        for (var i = 0; i < count; i++)
        {
            var seq = startSequence + i;
            if (seq > TotalChunks)
                break;
            packets.Add(ReadChunk(seq));
        }
        return packets;
    }
}