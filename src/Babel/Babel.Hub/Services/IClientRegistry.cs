using Faruq.Core.Models;
using Faruq.Core.Protocol;

namespace Babel.Hub.Services;

public interface IClientRegistry
{
    void Register(string connectionId, ClientInfo info);
    void Unregister(string connectionId);
    ClientInfo? GetByConnectionId(string connectionId);
    ClientInfo? GetByClientId(string clientId);
    string? GetConnectionIdForClient(string clientId);
    IEnumerable<ClientInfo> GetAll();
    IEnumerable<ClientInfo> GetByType(ClientType type);
    int GetOnlineCount { get; }
}