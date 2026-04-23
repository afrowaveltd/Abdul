#r "nuget: Microsoft.AspNetCore.SignalR.Client, 10.0.7"

using Microsoft.AspNetCore.SignalR.Client;
using Faruq.Core.Protocol;
using System;
using System.Threading.Tasks;

var hubUrl = args.Length > 0 ? args[0] : "http://localhost:5100/hubs/control";

Console.WriteLine($"[ABDUL TEST] Connecting to: {hubUrl}");

var connection = new HubConnectionBuilder()
    .WithUrl(hubUrl)
    .WithAutomaticReconnect()
    .Build();

connection.Closed += async (error) =>
{
    Console.WriteLine($"[ABDUL TEST] Connection closed: {error?.Message ?? "no error"}");
};

connection.Reconnecting += async (error) =>
{
    Console.WriteLine($"[ABDUL TEST] Reconnecting: {error?.Message}");
};

connection.Reconnected += async (connectionId) =>
{
    Console.WriteLine($"[ABDUL TEST] Reconnected: {connectionId}");
};

try
{
    await connection.StartAsync();
    Console.WriteLine($"[ABDUL TEST] Connected! ConnectionId: {connection.ConnectionId}");
    Console.WriteLine($"[ABDUL TEST] State: {connection.State}");

    var request = new ConnectRequest
    {
        ClientId = "test-client-01",
        ClientType = ClientType.UserClient,
        Version = "0.1.0",
        Capabilities = new Capabilities
        {
            TransportModes = new List<TransportMode> { TransportMode.SignalR },
            MaxChunkSize = 262144,
            MaxBufferSize = 67108864,
            SupportsResume = true,
            Compression = new List<CompressionAlgorithm> { CompressionAlgorithm.LZ4, CompressionAlgorithm.None }
        }
    };

    Console.WriteLine("[ABDUL TEST] Sending Connect handshake...");
    var response = await connection.InvokeAsync<ConnectResponse>("Connect", request);
    
    Console.WriteLine($"[ABDUL TEST] Handshake response:");
    Console.WriteLine($"  SessionId: {response.SessionId}");
    Console.WriteLine($"  AssignedMode: {response.AssignedMode}");
    Console.WriteLine($"  ChunkSize: {response.ChunkSize}");
    Console.WriteLine($"  BufferCapacity: {response.BufferCapacity}");
    Console.WriteLine($"  HeartbeatInterval: {response.HeartbeatIntervalSec}s");
    Console.WriteLine($"  Compression: {response.Compression}");

    Console.WriteLine("[ABDUL TEST] SUCCESS! Handshake completed.");
    
    await connection.StopAsync();
    Console.WriteLine("[ABDUL TEST] Disconnected cleanly.");
}
catch (Exception ex)
{
    Console.WriteLine($"[ABDUL TEST] FAILED: {ex.Message}");
    Console.WriteLine($"[ABDUL TEST] Stack: {ex.StackTrace}");
}