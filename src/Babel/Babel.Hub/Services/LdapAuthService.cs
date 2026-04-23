namespace Babel.Hub.Services;

using System.DirectoryServices.Protocols;
using Babel.Hub.Models;
using Faruq.Core.Eventing;
using Microsoft.Extensions.Options;

public class LdapAuthService : ILdapAuthService
{
    private readonly LdapConfig _config;
    private readonly EventAggregator _events;

    public LdapAuthService(IOptions<LdapConfig> config, EventAggregator events)
    {
        _config = config.Value;
        _events = events;
    }

    public async Task<LdapAuthResult> AuthenticateAsync(string username, string password)
    {
        return await Task.Run(() =>
        {
            try
            {
                using var connection = new LdapConnection(
                    new LdapDirectoryIdentifier(_config.Server, _config.Port),
                    new System.Net.NetworkCredential(
                        _config.UseTls ? $"{username}@{_config.Domain}" : $"{_config.BindDnPrefix}{username},{_config.SearchBase}",
                        password),
                    AuthType.Negotiate);

                connection.SessionOptions.SecureSocketLayer = _config.UseTls;
                connection.Bind();

                _events.Publish(MonitorEvent.Create("Babel", "AuthSuccess", Level.Info)
                    .WithPayload("user", username));

                return new LdapAuthResult { Success = true, Username = username };
            }
            catch (LdapException ex)
            {
                _events.Publish(MonitorEvent.Create("Babel", "AuthFailure", Level.Warning)
                    .WithPayload("user", username).WithPayload("reason", ex.Message));

                return new LdapAuthResult { Success = false, ErrorMessage = ex.Message, Username = username };
            }
        });
    }

    public async Task<List<string>> GetUserGroupsAsync(string username)
    {
        return await Task.Run(() =>
        {
            try
            {
                using var connection = new LdapConnection(new LdapDirectoryIdentifier(_config.Server, _config.Port));
                connection.Credential = new System.Net.NetworkCredential(_config.ServiceAccountDn, _config.ServiceAccountPassword);
                connection.Bind();

                var searchFilter = $"(&(objectClass=user)(sAMAccountName={username}))";
                var searchRequest = new SearchRequest(_config.SearchBase, searchFilter, System.DirectoryServices.Protocols.SearchScope.Subtree, ["memberOf"]);

                var response = (SearchResponse)connection.SendRequest(searchRequest);
                if (response.Entries.Count == 0) return [];

                var groups = new List<string>();
                var entry = response.Entries[0];
                for (int i = 0; i < entry.Attributes["memberOf"]?.Count; i++)
                {
                    var dn = entry.Attributes["memberOf"][i]?.ToString() ?? "";
                    var cn = dn.Split(',').FirstOrDefault()?.Replace("CN=", "") ?? "";
                    if (!string.IsNullOrEmpty(cn)) groups.Add(cn);
                }

                return groups;
            }
            catch
            {
                return [];
            }
        });
    }

    public async Task<bool> IsMemberOfAsync(string username, string group)
    {
        var groups = await GetUserGroupsAsync(username);
        return groups.Contains(group, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<LdapUserInfo?> GetUserInfoAsync(string username)
    {
        var groups = await GetUserGroupsAsync(username);
        return new LdapUserInfo
        {
            Username = username,
            Groups = groups,
            IsAdmin = groups.Contains("nas_admins", StringComparer.OrdinalIgnoreCase) ||
                      groups.Contains("Domain Admins", StringComparer.OrdinalIgnoreCase),
            DisplayName = username,
            DistinguishedName = $"{_config.BindDnPrefix}{username},{_config.SearchBase}"
        };
    }
}