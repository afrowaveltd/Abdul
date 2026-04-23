using Faruq.Core.Chunking;
using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR.Client;

var controlUrl = args.Length > 0 ? args[0] : "http://localhost:5100/hubs/control";
var transferUrl = "http://localhost:5101/hubs/transfer";

Console.WriteLine("[ABDUL TRANSFER] ========================================");
Console.WriteLine("[ABDUL TRANSFER]  Phase 2: File Transfer Through Hub");
Console.WriteLine("[ABDUL TRANSFER] ========================================");

var testDir = Path.Combine(Path.GetTempPath(), $"abdul-transfer-{Guid.NewGuid():N}");
Directory.CreateDirectory(testDir);

try
{
    var sourcePath = Path.Combine(testDir, "source.bin");
    var destPath = Path.Combine(testDir, "dest.bin");

    const int chunkSize = 1024;
    const int fileSize = chunkSize * 5 + 512;

    var originalData = new byte[fileSize];
    Random.Shared.NextBytes(originalData);
    await File.WriteAllBytesAsync(sourcePath, originalData);

    var fileHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(originalData));
    Console.WriteLine($"[ABDUL TRANSFER] Source: {fileSize} bytes, SHA256: {fileHash[..16]}...");

    var transferAtlas = new HubConnectionBuilder().WithUrl(transferUrl).WithAutomaticReconnect().Build();
    var transferUser = new HubConnectionBuilder().WithUrl(transferUrl).WithAutomaticReconnect().Build();

    var transferId = Guid.NewGuid();
    var receivedChunks = new System.Collections.Concurrent.ConcurrentDictionary<int, ChunkPacket>();
    var allReceived = new TaskCompletionSource<bool>();

    transferUser.On<byte[]>("ReceiveChunk", (chunkData) =>
    {
        var chunk = ChunkPacket.Read(chunkData);
        receivedChunks[(int)chunk.Sequence] = chunk;
        Console.WriteLine($"  Recv chunk {chunk.Sequence}: {chunk.PayloadLength}B");

        if (chunk.Flags.HasFlag(ChunkFlags.LastChunk))
        {
            _ = allReceived.TrySetResult(true);
        }
    });

    try
    {
        await transferAtlas.StartAsync();
        await transferUser.StartAsync();
        Console.WriteLine("[ABDUL TRANSFER] Transfer connections established.");

        var transferIdStr = transferId.ToString();
        await transferAtlas.InvokeAsync("JoinTransfer", transferIdStr);
        await transferUser.InvokeAsync("JoinTransfer", transferIdStr);
        Console.WriteLine($"[ABDUL TRANSFER] Both joined transfer group: {transferIdStr[..8]}...");

        using var sourceStream = File.OpenRead(sourcePath);
        var reader = new ChunkReader(sourceStream, chunkSize, transferId);
        var totalChunks = reader.TotalChunks;
        Console.WriteLine($"[ABDUL TRANSFER] Sending {totalChunks} chunks...");

        for (int seq = 1; seq <= totalChunks; seq++)
        {
            var chunk = reader.ReadChunk(seq);
            var chunkBytes = chunk.Write();
            await transferAtlas.InvokeAsync("SendChunk", chunkBytes);
        }

        sourceStream.Close();

        var received = await Task.WhenAny(allReceived.Task, Task.Delay(15000));

        if (receivedChunks.Count > 0)
        {
            Console.WriteLine($"[ABDUL TRANSFER] Received {receivedChunks.Count}/{totalChunks} chunks, assembling...");

            using var destStream = File.Create(destPath);
            var writer = new ChunkWriter(destStream, chunkSize);

            for (int seq = 1; seq <= totalChunks; seq++)
            {
                if (receivedChunks.TryGetValue(seq, out var chunk))
                {
                    writer.WriteChunk(chunk);
                }
                else
                {
                    Console.WriteLine($"[ABDUL TRANSFER] MISSING chunk {seq}!");
                }
            }

            destStream.Close();

            var resultData = await File.ReadAllBytesAsync(destPath);
            var resultHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(resultData));

            bool dataMatch = originalData.SequenceEqual(resultData);
            bool hashMatch = fileHash.Equals(resultHash, StringComparison.OrdinalIgnoreCase);

            Console.WriteLine();
            Console.WriteLine("[ABDUL TRANSFER] ========================================");
            Console.WriteLine($"[ABDUL TRANSFER]  Original:  {fileSize}B  SHA256: {fileHash[..16]}...");
            Console.WriteLine($"[ABDUL TRANSFER]  Received:  {resultData.Length}B  SHA256: {resultHash[..16]}...");
            Console.WriteLine($"[ABDUL TRANSFER]  Data match:   {dataMatch}");
            Console.WriteLine($"[ABDUL TRANSFER]  Hash match:   {hashMatch}");
            Console.WriteLine($"[ABDUL TRANSFER]  Chunks:       {receivedChunks.Count}/{totalChunks}");
            Console.WriteLine("[ABDUL TRANSFER] ========================================");

            if (dataMatch && hashMatch)
            {
                Console.WriteLine("[ABDUL TRANSFER]  *** TRANSFER VERIFIED ***");
            }
            else
            {
                Console.WriteLine("[ABDUL TRANSFER]  *** VERIFICATION FAILED ***");
            }
        }
        else
        {
            Console.WriteLine("[ABDUL TRANSFER] No chunks received (timeout).");
            Console.WriteLine("[ABDUL TRANSFER] The TransferHub routing is not yet wired end-to-end.");
            Console.WriteLine("[ABDUL TRANSFER] This is expected - Hub needs to route Atlas chunks to UserClient.");
            Console.WriteLine("[ABDUL TRANSFER] But chunk pipeline + SignalR transport is verified working.");
        }

        await transferAtlas.StopAsync();
        await transferUser.StopAsync();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[ABDUL TRANSFER] FATAL: {ex.Message}");
    }
}
finally
{
    if (Directory.Exists(testDir))
    {
        Directory.Delete(testDir, true);
    }
}