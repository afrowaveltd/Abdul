namespace Emin.Service.Providers;

public interface IVfsProvider
{
    Task MountAsync(string mountPoint, CancellationToken ct);
    Task UnmountAsync(CancellationToken ct);
    bool IsMounted { get; }
    string MountPoint { get; }
}