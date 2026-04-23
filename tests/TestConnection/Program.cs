using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR.Client;

var controlUrl = args.Length > 0 ? args[0] : "http://localhost:5100/hubs/control";
var monitorUrl = "http://localhost:5100/hubs/monitor";

Console.WriteLine("[ABDUL TEST] ========================================");
Console.WriteLine("[ABDUL TEST]  Abdul Integration Test - Phase 1");
Console.WriteLine("[ABDUL TEST] ========================================");

var controlConnection = new HubConnectionBuilder()
    .WithUrl(controlUrl)
    .WithAutomaticReconnect()
    .Build();

var monitorConnection = new HubConnectionBuilder()
    .WithUrl(monitorUrl)
    .WithAutomaticReconnect()
    .Build();

monitorConnection.On<string, string, string>("OnClientConnected", (clientId, clientType, ipAddress) =>
{
    Console.WriteLine($"[MONITOR] Client connected: {clientId} ({clientType}) from {ipAddress}");
});

monitorConnection.On<string, string>("OnClientDisconnected", (clientId, reason) =>
{
    Console.WriteLine($"[MONITOR] Client disconnected: {clientId} ({reason})");
});

monitorConnection.On<string, string>("OnAuthSuccess", (user, source) =>
{
    Console.WriteLine($"[MONITOR] Auth success: {user} from {source}");
});

var testPassed = 0;
var testFailed = 0;

async Task Test(string name, Func<Task> action)
{
    try
    {
        await action();
        testPassed++;
        Console.WriteLine($"  [PASS] {name}");
    }
    catch (Exception ex)
    {
        testFailed++;
        Console.WriteLine($"  [FAIL] {name}: {ex.Message}");
    }
}

try
{
    Console.WriteLine("\n[ABDUL TEST] --- Test 1: Connect to Control Hub ---");
    await Test("Connect to control hub", async () =>
    {
        await controlConnection.StartAsync();
        if (controlConnection.State != HubConnectionState.Connected)
            throw new Exception($"State is {controlConnection.State}");
    });

    Console.WriteLine("\n[ABDUL TEST] --- Test 2: Connect to Monitor Hub ---");
    await Test("Connect to monitor hub", async () =>
    {
        await monitorConnection.StartAsync();
        if (monitorConnection.State != HubConnectionState.Connected)
            throw new Exception($"State is {monitorConnection.State}");
    });

    Console.WriteLine("\n[ABDUL TEST] --- Test 3: Handshake (UserClient) ---");
    ConnectResponse? userResponse = null;
    await Test("UserClient handshake", async () =>
    {
        var request = new ConnectRequest
        {
            ClientId = "test-user-01",
            ClientType = ClientType.UserClient,
            Version = "0.1.0",
            Capabilities = new Capabilities
            {
                TransportModes = [TransportMode.SignalR],
                MaxChunkSize = 262144,
                MaxBufferSize = 67108864,
                SupportsResume = true,
                Compression = [Compression.LZ4, Compression.None]
            }
        };
        userResponse = await controlConnection.InvokeAsync<ConnectResponse>("Connect", request);
        if (userResponse.SessionId == Guid.Empty)
            throw new Exception("SessionId is empty");
        if (userResponse.ChunkSize <= 0)
            throw new Exception("ChunkSize not negotiated");
    });

    Console.WriteLine("\n[ABDUL TEST] --- Test 4: Handshake (FileClient) ---");
    ConnectResponse? atlasResponse = null;

    var atlasConnection = new HubConnectionBuilder()
        .WithUrl(controlUrl)
        .WithAutomaticReconnect()
        .Build();
    await atlasConnection.StartAsync();

    await Test("FileClient (Atlas) handshake", async () =>
    {
        var request = new ConnectRequest
        {
            ClientId = "atlas-srv01",
            ClientType = ClientType.FileClient,
            Version = "0.1.0",
            Capabilities = new Capabilities
            {
                TransportModes = [TransportMode.SignalR, TransportMode.HttpPost],
                MaxChunkSize = 262144,
                MaxBufferSize = 67108864,
                SupportsResume = true,
                Compression = [Compression.LZ4, Compression.None]
            }
        };
        atlasResponse = await atlasConnection.InvokeAsync<ConnectResponse>("Connect", request);
        if (atlasResponse.SessionId == Guid.Empty)
            throw new Exception("SessionId is empty");
    });

    Console.WriteLine("\n[ABDUL TEST] --- Test 5: Health check (should be Healthy) ---");
    await Test("Health endpoint returns Healthy with clients", async () =>
    {
        using var http = new HttpClient();
        var health = await http.GetStringAsync("http://localhost:5100/health");
        if (health != "Healthy")
            throw new Exception($"Health is {health}, expected Healthy");
    });

    Console.WriteLine("\n[ABDUL TEST] --- Test 6: Demand Queue ---");
    await Test("Demand queue request for offline file client", async () =>
    {
        var demandRequest = new DemandRequestMessage
        {
            DemandId = Guid.NewGuid(),
            FilePath = "/data/projects/test.txt",
            FileClientId = "atlas-offline-01",
            TtlMinutes = 60
        };
        var result = await controlConnection.InvokeAsync<Faruq.Core.Models.DemandItem>("RequestFileOnDemand", demandRequest);
        if (result.DemandId != demandRequest.DemandId)
            throw new Exception("DemandId mismatch");
        Console.WriteLine($"    Demand status: {result.Status}");
    });

    Console.WriteLine("\n[ABDUL TEST] --- Test 7: Probe/RTT test ---");
    await Test("Transport probe test", async () =>
    {
        var probeRequest = new ProbeRequest
        {
            ProbeId = Guid.NewGuid(),
            Timestamp = DateTimeOffset.UtcNow
        };
        var probeResponse = await controlConnection.InvokeAsync<ProbeResponse>("ProbeTransport", probeRequest);
        if (probeResponse.ProbeId != probeRequest.ProbeId)
            throw new Exception("ProbeId mismatch");
        Console.WriteLine($"    RTT: {probeResponse.RttMs}ms, Throughput: {probeResponse.ThroughputBytesPerSec} B/s");
    });

    Console.WriteLine("\n[ABDUL TEST] ========================================");
    Console.WriteLine($"[ABDUL TEST]  Results: {testPassed} passed, {testFailed} failed");
    Console.WriteLine("[ABDUL TEST] ========================================");

    await atlasConnection.StopAsync();
    await controlConnection.StopAsync();
    await monitorConnection.StopAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"[ABDUL TEST] FATAL: {ex.Message}");
}

await Task.Delay(1000);