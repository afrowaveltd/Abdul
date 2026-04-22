using Babel.Hub.Models;
using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR;

namespace Babel.Hub.Hubs;

public class TransferHub : Microsoft.AspNetCore.SignalR.Hub
{
    public async Task SendChunk(byte[] chunkData)
    {
        var transferId = Context.Items.TryGetValue("CurrentTransferId", out var tid)
            ? tid?.ToString() ?? string.Empty
            : string.Empty;

        if (!string.IsNullOrEmpty(transferId))
        {
            await Clients.Group($"transfer-{transferId}").SendAsync("ReceiveChunk", chunkData);
        }
    }

    public async Task ReportBufferStatus(BufferStatus status)
    {
        await Clients.Group($"transfer-{status.TransferId}").SendAsync("OnBufferStatus", status);
    }

    public async Task BatchAcknowledgement(BatchAcknowledgement ack)
    {
        await Clients.Group($"transfer-{ack.TransferId}").SendAsync("ReceiveAcknowledgement", ack);
    }

    public async Task RequestChunks(string transferId, int startSequence, int count)
    {
        await Clients.Group($"transfer-{transferId}").SendAsync("RequestChunks", transferId, startSequence, count);
    }

    public override async Task OnConnectedAsync()
    {
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await base.OnDisconnectedAsync(exception);
    }
}