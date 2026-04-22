using Faruq.Core.Protocol;
using Microsoft.AspNetCore.SignalR.Client;

namespace Atlas.Service.Connection;

public interface IConnectionManager
{
    Task<ConnectResponse> ConnectAsync(string hubUrl, ConnectRequest request);
    Task DisconnectAsync();
    bool IsConnected { get; }
    HubConnection Connection { get; }
    Task ReconnectAsync();
    event EventHandler? ConnectionLost;
    event EventHandler? ConnectionRestored;
}