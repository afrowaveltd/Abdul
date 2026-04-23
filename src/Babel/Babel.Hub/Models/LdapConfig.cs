namespace Babel.Hub.Models;

public class LdapConfig
{
    public string Server { get; set; } = "dc.afrowave.local";
    public int Port { get; set; } = 389;
    public string Domain { get; set; } = "AFROWAVE";
    public string SearchBase { get; set; } = "DC=afrowave,DC=local";
    public string BindDnPrefix { get; set; } = "CN=";
    public string ServiceAccountDn { get; set; } = "";
    public string ServiceAccountPassword { get; set; } = "";
    public bool UseTls { get; set; } = false;
    public string AdminGroup { get; set; } = "nas_admins";
    public string DefaultPolicy { get; set; } = "DomainUserIsAdmin";
}