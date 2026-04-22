namespace Faruq.Core.Models;

public class SecurityPrincipal
{
    public string Name { get; set; } = string.Empty;
    public AccessMask AccessMask { get; set; }

    public bool CanRead => AccessMask.HasFlag(AccessMask.Read);
    public bool CanWrite => AccessMask.HasFlag(AccessMask.Write);
    public bool CanExecute => AccessMask.HasFlag(AccessMask.Execute);
    public bool IsAdmin => AccessMask.HasFlag(AccessMask.Admin);
}

[Flags]
public enum AccessMask
{
    None = 0,
    Read = 1 << 0,
    Write = 1 << 1,
    Execute = 1 << 2,
    Admin = 1 << 3,
}

public class PermissionsInfo
{
    public string? UnixMode { get; set; }
    public SecurityPrincipal Owner { get; set; } = new();
    public SecurityPrincipal Group { get; set; } = new();

    public static PermissionsInfo ParseUnixMode(string mode)
    {
        var result = new PermissionsInfo { UnixMode = mode };
        if (mode.Length < 9)
            return result;

        result.Owner = ParseTriple(mode.AsSpan()[..3]);
        result.Group = ParseTriple(mode.AsSpan()[3..6]);

        return result;
    }

    private static SecurityPrincipal ParseTriple(ReadOnlySpan<char> triple)
    {
        var mask = AccessMask.None;
        if (triple[0] == 'r') mask |= AccessMask.Read;
        if (triple[1] == 'w') mask |= AccessMask.Write;
        if (triple[2] == 'x' || triple[2] == 's' || triple[2] == 'S') mask |= AccessMask.Execute;
        return new SecurityPrincipal { Name = string.Empty, AccessMask = mask };
    }
}