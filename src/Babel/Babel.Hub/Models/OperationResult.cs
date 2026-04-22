namespace Babel.Hub.Models;

public class OperationResult
{
    public bool Success { get; set; }
    public string Error { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
}