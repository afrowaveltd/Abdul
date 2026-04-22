namespace Faruq.Core.Security;

public class PathGuardResult
{
    public bool IsValid { get; set; }
    public string CanonicalPath { get; set; } = string.Empty;
    public string? DenialReason { get; set; }
    public int? FailedStep { get; set; }
}