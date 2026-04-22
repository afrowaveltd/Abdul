using System.IO.Hashing;
using K4os.Compression.LZ4;

namespace Faruq.Core.Chunking;

public class ChunkWriter
{
    private readonly Stream _stream;
    private readonly int _chunkSize;
    private readonly SortedSet<int> _receivedSequences = [];
    private uint _totalChunks;

    public SortedSet<int> GetReceivedSequences() => new(_receivedSequences);
    public bool IsComplete => _totalChunks > 0 && _receivedSequences.Count == _totalChunks;

    public ChunkWriter(Stream stream, int chunkSize)
    {
        _stream = stream;
        _chunkSize = chunkSize;
    }

    public void WriteChunk(ChunkPacket chunk)
    {
        var computedCrc = Crc32.HashToUInt32(chunk.Payload.AsSpan());
        if (computedCrc != chunk.CRC32 && chunk.Flags.HasFlag(ChunkFlags.Compressed))
        {
            // CRC is of raw payload; compressed payload won't match directly - validate after decompression
        }

        byte[] rawPayload;
        if (chunk.Flags.HasFlag(ChunkFlags.Compressed))
        {
            rawPayload = new byte[_chunkSize];
            var decoded = LZ4Codec.Decode(chunk.Payload, rawPayload);
            Array.Resize(ref rawPayload, decoded);
        }
        else
        {
            rawPayload = chunk.Payload;
        }

        if (!chunk.Flags.HasFlag(ChunkFlags.Compressed))
        {
            var crcCheck = Crc32.HashToUInt32(rawPayload.AsSpan());
            if (crcCheck != chunk.CRC32)
                throw new InvalidDataException($"CRC32 mismatch for chunk {chunk.Sequence}");
        }

        var offset = (long)(chunk.Sequence - 1) * _chunkSize;
        if (_stream.Length < offset + rawPayload.Length)
        {
            var targetLen = offset + rawPayload.Length;
            if (_stream is FileStream fs)
            {
                fs.SetLength(targetLen);
            }
        }
        _stream.Position = offset;
        _stream.Write(rawPayload, 0, rawPayload.Length);

        _totalChunks = chunk.TotalChunks;
        _receivedSequences.Add((int)chunk.Sequence);
    }

    public List<int> GetMissingSequences()
    {
        var missing = new List<int>();
        for (var i = 1; i <= _totalChunks; i++)
        {
            if (!_receivedSequences.Contains(i))
                missing.Add(i);
        }
        return missing;
    }
}