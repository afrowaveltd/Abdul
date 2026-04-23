using Babel.Hub.Models;
using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR;

namespace Babel.Hub.Hubs;

public class TransferHub : Microsoft.AspNetCore.SignalR.Hub
{
    public async Task JoinTransfer(string transferId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"transfer-{transferId}");
        Context.Items["CurrentTransferId"] = transferId;
    }

    public async Task LeaveTransfer(string transferId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"transfer-{transferId}");
        Context.Items.Remove("CurrentTransferId");
    }

    public async Task SendChunk(byte[] chunkData)
    {
        if (Context.Items.TryGetValue("CurrentTransferId", out var tid) && tid is string transferId && !string.IsNullOrEmpty(transferId))
        {
            await Clients.Group($"transfer-{transferId}").SendAsync("ReceiveChunk", chunkData);
        }
        else
        {
            await Clients.Others.SendAsync("ReceiveChunk", chunkData);
        }
    }

    public async Task ReportBufferStatus(BufferStatus status)
    {
        if (status.TransferId != Guid.Empty)
        {
            await Clients.Group($"transfer-{status.TransferId}").SendAsync("OnBufferStatus", status);
        }
    }

    public async Task BatchAcknowledgement(BatchAcknowledgement ack)
    {
        if (ack.TransferId != Guid.Empty)
        {
            await Clients.Group($"transfer-{ack.TransferId}").SendAsync("ReceiveAcknowledgement", ack);
        }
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