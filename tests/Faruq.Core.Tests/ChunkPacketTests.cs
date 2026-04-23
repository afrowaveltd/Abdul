using Faruq.Core.Chunking;
using System.Security.Cryptography;

namespace Faruq.Core.Tests;

public class ChunkPacketTests
{
    [Fact]
    public void Write_Read_RoundTrip_Produces_Same_Packet()
    {
        var transferId = Guid.NewGuid();
        var payload = new byte[100];
        Random.Shared.NextBytes(payload);

        var packet = new ChunkPacket
        {
            TransferId = transferId,
            Sequence = (uint)1,
            TotalChunks = (uint)10,
            PayloadLength = (uint)payload.Length,
            CRC32 = System.IO.Hashing.Crc32.HashToUInt32(payload),
            Flags = ChunkFlags.None,
            Payload = payload
        };

        var bytes = packet.Write();
        var read = ChunkPacket.Read(bytes);

        Assert.Equal(transferId, read.TransferId);
        Assert.Equal((uint)1, read.Sequence);
        Assert.Equal((uint)10, read.TotalChunks);
        Assert.Equal((uint)payload.Length, read.PayloadLength);
        Assert.Equal(packet.CRC32, read.CRC32);
        Assert.Equal(ChunkFlags.None, read.Flags);
        Assert.Equal(payload, read.Payload);
    }

    [Fact]
    public void HeaderSize_Is_36_Bytes()
    {
        Assert.Equal(36, ChunkPacket.HeaderSize);
    }

    [Fact]
    public void MagicBytes_Are_Correct()
    {
        var transferId = Guid.NewGuid();
        var payload = new byte[50];
        var packet = new ChunkPacket
        {
            TransferId = transferId,
            Sequence = (uint)1,
            TotalChunks = (uint)1,
            PayloadLength = (uint)payload.Length,
            CRC32 = System.IO.Hashing.Crc32.HashToUInt32(payload),
            Flags = ChunkFlags.LastChunk,
            Payload = payload
        };

        var bytes = packet.Write();
        Assert.Equal(0xAB, bytes[0]);
        Assert.Equal(0xD1, bytes[1]);
    }

    [Fact]
    public void Flags_Set_Correctly()
    {
        var payload = new byte[10];
        var packet = new ChunkPacket
        {
            TransferId = Guid.NewGuid(),
            Sequence = (uint)1,
            TotalChunks = (uint)1,
            PayloadLength = (uint)payload.Length,
            CRC32 = 0,
            Flags = ChunkFlags.Compressed | ChunkFlags.LastChunk,
            Payload = payload
        };

        var bytes = packet.Write();
        var read = ChunkPacket.Read(bytes);
        Assert.True(read.Flags.HasFlag(ChunkFlags.Compressed));
        Assert.True(read.Flags.HasFlag(ChunkFlags.LastChunk));
        Assert.False(read.Flags.HasFlag(ChunkFlags.RetryMarker));
    }
}