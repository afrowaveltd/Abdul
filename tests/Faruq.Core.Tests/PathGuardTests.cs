using Faruq.Core.Security;

namespace Faruq.Core.Tests;

public class PathGuardTests
{
    private static PathGuard CreateGuard(string[]? allowed = null, string[]? denied = null)
    {
        var allowedPaths = (allowed ?? ["C:\\Data\\Projects", "C:\\Data\\Shared"]).ToList();
        var deniedPaths = (denied ?? []).ToList();
        return new PathGuard(allowedPaths, deniedPaths, allowCrossMount: false, followSymlinks: false);
    }

    [Fact]
    public void AllowedPath_Windows_ReturnsValid()
    {
        var guard = CreateGuard();
        var result = guard.Validate("C:\\Data\\Projects\\myfile.txt");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void DeniedPath_WindowsSystem_ReturnsDenied()
    {
        var guard = CreateGuard();
        var result = guard.Validate("C:\\Windows\\System32\\config");
        Assert.False(result.IsValid);
        Assert.True(result.FailedStep >= 3);
    }

    [Fact]
    public void PathOutsideAllowed_ReturnsDenied()
    {
        var guard = CreateGuard();
        var result = guard.Validate("C:\\Users\\john\\Documents\\secret.txt");
        Assert.False(result.IsValid);
        Assert.Equal(4, result.FailedStep);
    }

    [Fact]
    public void PathTraversalAttempt_ReturnsDenied()
    {
        var guard = CreateGuard();
        var result = guard.Validate("C:\\Data\\Projects\\..\\..\\Windows\\System32");
        Assert.False(result.IsValid);
    }

    [Fact]
    public void AdditionalDeniedPath_ReturnsDenied()
    {
        var guard = CreateGuard(denied: ["C:\\Data\\Secret"]);
        var result = guard.Validate("C:\\Data\\Secret\\keys.pem");
        Assert.False(result.IsValid);
    }

    [Fact]
    public void ExactAllowedPath_ReturnsValid()
    {
        var guard = CreateGuard();
        var result = guard.Validate("C:\\Data\\Projects");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void PathGuard_EmitsEventOnDenial()
    {
        var events = new List<PathGuardEvent>();
        var guard = CreateGuard();
        guard.OnStepEvent += (e) => events.Add(e);

        guard.Validate("C:\\Windows\\System32");

        Assert.NotEmpty(events);
        Assert.True(events.Exists(e => !e.Passed));
    }

    [Fact]
    public void PathGuard_EmitsEventOnAllowance()
    {
        var events = new List<PathGuardEvent>();
        var guard = CreateGuard();
        guard.OnStepEvent += (e) => events.Add(e);

        guard.Validate("C:\\Data\\Projects\\readme.txt");

        Assert.NotEmpty(events);
        Assert.True(events.TrueForAll(e => e.Passed));
    }

    [Fact]
    public void EmptyPath_ReturnsDenied()
    {
        var guard = CreateGuard();
        var result = guard.Validate("");
        Assert.False(result.IsValid);
    }

    [Fact]
    public void NullPath_ReturnsDenied()
    {
        var guard = CreateGuard();
        var result = guard.Validate(null!);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void DeniedWindowsPaths_AllBlock()
    {
        var guard = CreateGuard();
        var deniedPaths = new[] { "C:\\Windows\\cmd.exe", "C:\\Program Files\\app", "C:\\ProgramData\\data", "C:\\Users\\Administrator\\file" };
        foreach (var path in deniedPaths)
        {
            var result = guard.Validate(path);
            Assert.False(result.IsValid, $"Path '{path}' should be denied");
        }
    }

    [Fact]
    public void SubdirectoryOfAllowed_IsAllowed()
    {
        var guard = CreateGuard();
        var result = guard.Validate("C:\\Data\\Projects\\subdir\\deep\\file.txt");
        Assert.True(result.IsValid);
    }
}