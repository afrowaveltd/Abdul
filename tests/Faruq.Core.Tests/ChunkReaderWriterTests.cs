using Faruq.Core.Chunking;
using System.Security.Cryptography;

namespace Faruq.Core.Tests;

public class ChunkReaderWriterTests : IDisposable
{
    private readonly string _testDir;

    public ChunkReaderWriterTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), $"abdul-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDir))
        {
            Directory.Delete(_testDir, true);
        }
    }

    [Fact]
    public async Task SmallFile_RoundTrip_PreservesContent()
    {
        var sourcePath = Path.Combine(_testDir, "source.bin");
        var destPath = Path.Combine(_testDir, "dest.bin");

        var originalData = new byte[500];
        Random.Shared.NextBytes(originalData);
        await File.WriteAllBytesAsync(sourcePath, originalData);

        var transferId = Guid.NewGuid();
        const int chunkSize = 256;

        using var sourceStream = File.OpenRead(sourcePath);
        var reader = new ChunkReader(sourceStream, chunkSize, transferId);

        Assert.Equal(500, reader.FileSize);
        Assert.Equal(2, reader.TotalChunks);

        using var destStream = File.Create(destPath);
        var writer = new ChunkWriter(destStream, chunkSize);

        for (int i = 1; i <= reader.TotalChunks; i++)
        {
            var chunk = reader.ReadChunk(i);
            writer.WriteChunk(chunk);
        }

        destStream.Close();
        sourceStream.Close();

        var resultData = await File.ReadAllBytesAsync(destPath);
        Assert.Equal(originalData, resultData);
    }

    [Fact]
    public async Task ExactChunkSizeFile_RoundTrip_PreservesContent()
    {
        var sourcePath = Path.Combine(_testDir, "exact.bin");
        var destPath = Path.Combine(_testDir, "exact-dest.bin");

        const int chunkSize = 256;
        var originalData = new byte[chunkSize];
        Random.Shared.NextBytes(originalData);
        await File.WriteAllBytesAsync(sourcePath, originalData);

        var transferId = Guid.NewGuid();

        using var sourceStream = File.OpenRead(sourcePath);
        var reader = new ChunkReader(sourceStream, chunkSize, transferId);
        Assert.Equal(1, reader.TotalChunks);

        using var destStream = File.Create(destPath);
        var writer = new ChunkWriter(destStream, chunkSize);

        var chunk = reader.ReadChunk(1);
        Assert.True(chunk.Flags.HasFlag(ChunkFlags.LastChunk));
        writer.WriteChunk(chunk);

        destStream.Close();
        sourceStream.Close();

        var resultData = await File.ReadAllBytesAsync(destPath);
        Assert.Equal(originalData, resultData);
    }

    [Fact]
    public async Task LargeFile_MultipleChunks_RoundTrip()
    {
        var sourcePath = Path.Combine(_testDir, "large.bin");
        var destPath = Path.Combine(_testDir, "large-dest.bin");

        const int chunkSize = 1024;
        const int totalSize = chunkSize * 10 + 512;

        var originalData = new byte[totalSize];
        Random.Shared.NextBytes(originalData);
        await File.WriteAllBytesAsync(sourcePath, originalData);

        var transferId = Guid.NewGuid();

        using var sourceStream = File.OpenRead(sourcePath);
        var reader = new ChunkReader(sourceStream, chunkSize, transferId);

        Assert.Equal(totalSize, reader.FileSize);
        Assert.Equal(11, reader.TotalChunks);

        using var destStream = File.Create(destPath);
        var writer = new ChunkWriter(destStream, chunkSize);

        var chunks = reader.ReadChunks(1, reader.TotalChunks);
        foreach (var chunk in chunks)
        {
            writer.WriteChunk(chunk);
        }

        destStream.Close();
        sourceStream.Close();

        var resultData = await File.ReadAllBytesAsync(destPath);
        Assert.Equal(originalData, resultData);
    }

    [Fact]
    public async Task OutOfOrderChunks_WriteCorrectly()
    {
        var sourcePath = Path.Combine(_testDir, "ooo.bin");
        var destPath = Path.Combine(_testDir, "ooo-dest.bin");

        const int chunkSize = 100;
        var originalData = new byte[350];
        Random.Shared.NextBytes(originalData);
        await File.WriteAllBytesAsync(sourcePath, originalData);

        var transferId = Guid.NewGuid();

        using var sourceStream = File.OpenRead(sourcePath);
        var reader = new ChunkReader(sourceStream, chunkSize, transferId);

        using var destStream = File.Create(destPath);
        var writer = new ChunkWriter(destStream, chunkSize);

        var chunks = reader.ReadChunks(1, reader.TotalChunks);

        writer.WriteChunk(chunks[2]);
        writer.WriteChunk(chunks[0]);
        writer.WriteChunk(chunks[3]);
        writer.WriteChunk(chunks[1]);

        destStream.Close();
        sourceStream.Close();

        var resultData = await File.ReadAllBytesAsync(destPath);
        Assert.Equal(originalData, resultData);
    }

    [Fact]
    public async Task CRC32_Mismatch_Throws()
    {
        var sourcePath = Path.Combine(_testDir, "crc.bin");
        var destPath = Path.Combine(_testDir, "crc-dest.bin");

        var originalData = new byte[200];
        Random.Shared.NextBytes(originalData);
        await File.WriteAllBytesAsync(sourcePath, originalData);

        var transferId = Guid.NewGuid();
        const int chunkSize = 256;

        using var sourceStream = File.OpenRead(sourcePath);
        var reader = new ChunkReader(sourceStream, chunkSize, transferId);

        using var destStream = File.Create(destPath);
        var writer = new ChunkWriter(destStream, chunkSize);

        var chunk = reader.ReadChunk(1);
        var tamperedPayload = (byte[])chunk.Payload.Clone();
        tamperedPayload[0] ^= 0xFF;

        var tamperedChunk = new ChunkPacket
        {
            TransferId = chunk.TransferId,
            Sequence = chunk.Sequence,
            TotalChunks = chunk.TotalChunks,
            PayloadLength = chunk.PayloadLength,
            CRC32 = chunk.CRC32,
            Flags = chunk.Flags,
            Payload = tamperedPayload
        };

        Assert.ThrowsAny<Exception>(() => writer.WriteChunk(tamperedChunk));
    }

    [Fact]
    public void SlidingWindowBuffer_TracksSentAndAcked()
    {
        var buffer = new SlidingWindowBuffer(windowSize: 4, chunkSize: 100);
        var transferId = Guid.NewGuid();

        for (int i = 1; i <= 4; i++)
        {
            var chunk = new ChunkPacket
            {
                TransferId = transferId,
            Sequence = (uint)i,
            TotalChunks = (uint)10,
            PayloadLength = (uint)100,
                CRC32 = 0,
                Flags = ChunkFlags.None,
                Payload = new byte[100]
            };
            buffer.AddSent(i, chunk);
        }

        Assert.Equal(4, buffer.UsedSlots);
        Assert.Equal(0, buffer.FreeSlots);

        var retryChunks = buffer.Acknowledge(1, 3, []);

        Assert.Empty(retryChunks);
        Assert.Equal(1, buffer.UsedSlots);
        Assert.Equal(3, buffer.FreeSlots);
    }

    [Fact]
    public void SlidingWindowBuffer_ReturnsMissingForRetry()
    {
        var buffer = new SlidingWindowBuffer(windowSize: 8, chunkSize: 100);
        var transferId = Guid.NewGuid();

        for (int i = 1; i <= 8; i++)
        {
            var chunk = new ChunkPacket
            {
                TransferId = transferId,
                Sequence = (uint)i,
                TotalChunks = (uint)20,
                PayloadLength = (uint)100,
                CRC32 = 0,
                Flags = ChunkFlags.None,
                Payload = new byte[100]
            };
            buffer.AddSent(i, chunk);
        }

        var retryChunks = buffer.Acknowledge(1, 8, [3, 5]);

        Assert.Equal(2, retryChunks.Count);
        Assert.Contains(retryChunks, c => c.Sequence == 3);
        Assert.Contains(retryChunks, c => c.Sequence == 5);
    }
}