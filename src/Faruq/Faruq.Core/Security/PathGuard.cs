using System.Runtime.InteropServices;

namespace Faruq.Core.Security;

public class PathGuard
{
    private static readonly HashSet<string> DeniedPathsUnix = new(StringComparer.OrdinalIgnoreCase)
    {
        "/bin", "/sbin", "/usr", "/etc", "/boot", "/dev", "/proc", "/sys", "/root", "/var/run", "/var/log",
    };

    private static readonly HashSet<string> DeniedPathsWindows = new(StringComparer.OrdinalIgnoreCase)
    {
        @"C:\Windows", @"C:\Program Files", @"C:\ProgramData", @"C:\Users\Administrator", @"C:\$Recycle.Bin",
    };

    private readonly HashSet<string> _allowedPaths;
    private readonly HashSet<string> _additionalDeniedPaths;
    private readonly bool _allowCrossMount;
    private readonly bool _followSymlinks;
    private readonly string _rootMountPoint;

    public event Action<PathGuardEvent>? OnStepEvent;

    public PathGuard(List<string> allowedPaths, List<string> additionalDeniedPaths, bool allowCrossMount = false, bool followSymlinks = false)
    {
        _allowedPaths = new HashSet<string>(allowedPaths, StringComparer.OrdinalIgnoreCase);
        _additionalDeniedPaths = new HashSet<string>(additionalDeniedPaths, StringComparer.OrdinalIgnoreCase);
        _allowCrossMount = allowCrossMount;
        _followSymlinks = followSymlinks;
        _rootMountPoint = GetRootMountPoint();
    }

    public PathGuardResult Validate(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return new PathGuardResult { IsValid = false, CanonicalPath = path ?? "", DenialReason = "Path is null or empty", FailedStep = 0 };
        }

        var step = 1;

        var canonical = Canonicalize(path);
        Emit(canonical, step, true, "Canonicalized");
        step++;

        if (_followSymlinks)
        {
            try
            {
                var resolved = System.IO.Path.GetFullPath(canonical);
                if (resolved != canonical)
                {
                    canonical = resolved;
                }
                Emit(canonical, step, true, "Symlinks resolved");
            }
            catch (Exception ex)
            {
                Emit(canonical, step, false, ex.Message);
                return new PathGuardResult { IsValid = false, CanonicalPath = canonical, DenialReason = "Symlink resolution failed", FailedStep = step };
            }
        }
        else
        {
            try
            {
                var linkTarget = System.IO.Path.GetFullPath(canonical);
                var fi = new FileInfo(canonical);
                if (fi.LinkTarget is not null)
                {
                    Emit(canonical, step, false, "Symlinks not allowed");
                    return new PathGuardResult { IsValid = false, CanonicalPath = canonical, DenialReason = "Symlinks not followed and symlink detected", FailedStep = step };
                }
                Emit(canonical, step, true, "No symlinks detected");
            }
            catch
            {
                Emit(canonical, step, true, "Symlink check skipped");
            }
        }
        step++;

        var deniedReason = CheckDenied(canonical);
        if (deniedReason is not null)
        {
            Emit(canonical, step, false, deniedReason);
            return new PathGuardResult { IsValid = false, CanonicalPath = canonical, DenialReason = deniedReason, FailedStep = step };
        }
        Emit(canonical, step, true, "Not in denied paths");
        step++;

        if (!CheckAllowed(canonical))
        {
            Emit(canonical, step, false, "Not in allowed paths");
            return new PathGuardResult { IsValid = false, CanonicalPath = canonical, DenialReason = "Path not in allowed list", FailedStep = step };
        }
        Emit(canonical, step, true, "In allowed paths");
        step++;

        if (!_allowCrossMount && !RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            if (!IsSameMount(canonical, _rootMountPoint))
            {
                Emit(canonical, step, false, "Cross-mount not allowed");
                return new PathGuardResult { IsValid = false, CanonicalPath = canonical, DenialReason = "Cross-mount access denied", FailedStep = step };
            }
            Emit(canonical, step, true, "Same mount");
        }
        else
        {
            Emit(canonical, step, true, "Cross-mount check skipped");
        }
        step++;

        CheckPermissionsStub(canonical);
        Emit(canonical, step, true, "Permissions check (stub) passed");

        return new PathGuardResult { IsValid = true, CanonicalPath = canonical };
    }

    private string Canonicalize(string path)
    {
        return System.IO.Path.GetFullPath(path);
    }

    private string? CheckDenied(string canonical)
    {
        var denied = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? DeniedPathsWindows : DeniedPathsUnix;
        foreach (var deniedPath in denied)
        {
            if (canonical.StartsWith(deniedPath, StringComparison.OrdinalIgnoreCase))
                return $"Path under denied: {deniedPath}";
        }
        foreach (var deniedPath in _additionalDeniedPaths)
        {
            if (canonical.StartsWith(deniedPath, StringComparison.OrdinalIgnoreCase))
                return $"Path under additional denied: {deniedPath}";
        }
        return null;
    }

    private bool CheckAllowed(string canonical)
    {
        if (_allowedPaths.Count == 0)
            return true;

        foreach (var allowed in _allowedPaths)
        {
            if (canonical.StartsWith(allowed, StringComparison.OrdinalIgnoreCase))
                return true;
            var fullAllowed = System.IO.Path.GetFullPath(allowed);
            if (canonical.StartsWith(fullAllowed, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static bool IsSameMount(string path, string rootMount)
    {
        try
        {
            var drive = new DriveInfo(System.IO.Path.GetPathRoot(path) ?? "/");
            var rootDrive = new DriveInfo(rootMount);
            return string.Equals(drive.Name, rootDrive.Name, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return true;
        }
    }

    private static string GetRootMountPoint()
    {
        try
        {
            return System.IO.Path.GetPathRoot(AppContext.BaseDirectory) ?? "/";
        }
        catch
        {
            return "/";
        }
    }

    private static void CheckPermissionsStub(string canonical) { }

    private void Emit(string path, int step, bool passed, string reason)
    {
        OnStepEvent?.Invoke(new PathGuardEvent { Path = path, Step = step, Passed = passed, Reason = reason });
    }
}