using System.IO.Hashing;

namespace Faruq.Core.Chunking;

[Flags]
public enum ChunkFlags : byte
{
    None = 0,
    Compressed = 1 << 0,
    LastChunk = 1 << 1,
    RetryMarker = 1 << 2,
    Encrypted = 1 << 3,
    EndOfTransfer = 1 << 4,
    Error = 1 << 5,
    Reserved = 1 << 6,
    HasExtendedHeader = 1 << 7,
}

public class ChunkPacket
{
    public static readonly byte[] Magic = [0xAB, 0xD1];
    public static int HeaderSize => 36;

    public Guid TransferId { get; set; }
    public uint Sequence { get; set; }
    public uint TotalChunks { get; set; }
    public uint PayloadLength { get; set; }
    public uint CRC32 { get; set; }
    public ChunkFlags Flags { get; set; }
    public byte[] Payload { get; set; }

    public ChunkPacket()
    {
        TransferId = Guid.Empty;
        Sequence = 0;
        TotalChunks = 0;
        PayloadLength = 0;
        CRC32 = 0;
        Flags = ChunkFlags.None;
        Payload = [];
    }

    public static ChunkPacket Read(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderSize)
            throw new ArgumentException($"Data too short: {data.Length} bytes, expected at least {HeaderSize}");

        if (data[0] != Magic[0] || data[1] != Magic[1])
            throw new InvalidDataException("Invalid magic bytes");

        var transferId = new Guid(data[2..18]);
        var sequence = BitConverter.ToUInt32(data[18..22]);
        var totalChunks = BitConverter.ToUInt32(data[22..26]);
        var payloadLength = BitConverter.ToUInt32(data[26..30]);
        var crc32 = BitConverter.ToUInt32(data[30..34]);
        var flags = (ChunkFlags)data[34];
        var separator = data[35];

        if (separator != 0x00)
            throw new InvalidDataException("Invalid separator byte");

        if (data.Length < HeaderSize + payloadLength)
            throw new ArgumentException($"Data too short for payload: {data.Length}, expected {HeaderSize + payloadLength}");

        var payload = data[HeaderSize..(int)(HeaderSize + payloadLength)].ToArray();

        return new ChunkPacket
        {
            TransferId = transferId,
            Sequence = sequence,
            TotalChunks = totalChunks,
            PayloadLength = payloadLength,
            CRC32 = crc32,
            Flags = flags,
            Payload = payload,
        };
    }

    public byte[] Write()
    {
        var result = new byte[HeaderSize + PayloadLength];
        var span = result.AsSpan();

        Magic.AsSpan().CopyTo(span[..2]);
        TransferId.ToByteArray().CopyTo(span[2..18]);
        BitConverter.TryWriteBytes(span[18..22], Sequence);
        BitConverter.TryWriteBytes(span[22..26], TotalChunks);
        BitConverter.TryWriteBytes(span[26..30], PayloadLength);
        BitConverter.TryWriteBytes(span[30..34], CRC32);
        span[34] = (byte)Flags;
        span[35] = 0x00;

        Payload.CopyTo(span[HeaderSize..]);
        return result;
    }

    public bool Validate()
    {
        if (Payload.Length != PayloadLength)
            return false;

        var computed = Crc32.HashToUInt32(Payload.AsSpan());
        return computed == CRC32;
    }
}