namespace Babel.Hub.Services;

public interface ILdapAuthService
{
    Task<LdapAuthResult> AuthenticateAsync(string username, string password);
    Task<List<string>> GetUserGroupsAsync(string username);
    Task<bool> IsMemberOfAsync(string username, string group);
    Task<LdapUserInfo?> GetUserInfoAsync(string username);
}

public class LdapAuthResult
{
    public bool Success { get; set; }
    public string? Username { get; set; }
    public string? DistinguishedName { get; set; }
    public string? ErrorMessage { get; set; }
}

public class LdapUserInfo
{
    public string Username { get; set; } = string.Empty;
    public string DistinguishedName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Groups { get; set; } = [];
    public bool IsAdmin { get; set; }
}