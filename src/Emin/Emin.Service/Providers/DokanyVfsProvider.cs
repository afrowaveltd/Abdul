namespace Emin.Service.Providers;

using DokanNet;
using DokanNet.Logging;
using Emin.Service.Operations;
using Microsoft.Extensions.Logging;

public class DokanyVfsProvider : IVfsProvider
{
    private readonly DokanVfsOperations _operations;
    private readonly ILogger<DokanyVfsProvider> _logger;
    private readonly string _mountPoint;
    private Task? _mountTask;
    private CancellationTokenSource? _cts;

    public DokanyVfsProvider(DokanVfsOperations operations, ILogger<DokanyVfsProvider> logger, EminConfig config)
    {
        _operations = operations;
        _logger = logger;
        _mountPoint = $"{config.DriveLetter}:\\";
        MountPoint = _mountPoint;
    }

    public bool IsMounted => _mountTask is not null && !_mountTask.IsCompleted;
    public string MountPoint { get; }

    public async Task MountAsync(string mountPoint, CancellationToken ct)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var dokanLogger = new NullLogger();

        _mountTask = Task.Run(() =>
        {
            try
            {
                Dokan.Mount(_operations, _mountPoint, DokanOptions.FixedDrive | DokanOptions.CaseSensitive, false, 5, TimeSpan.FromSeconds(20), null, 512, 512, dokanLogger);
            }
            catch (DokanException ex)
            {
                _logger.LogError(ex, "Dokany mount failed at {MountPoint}", _mountPoint);
            }
        }, _cts.Token);

        await Task.CompletedTask;
    }

    public async Task UnmountAsync(CancellationToken ct)
    {
        _cts?.Cancel();
        if (_mountTask is not null)
        {
            await Task.WhenAny(_mountTask, Task.Delay(5000, ct));
        }

        try
        {
            var driveLetter = _mountPoint.Length > 0 ? _mountPoint[0] : 'Z';
            Dokan.Unmount(driveLetter);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Dokany unmount failed for {MountPoint}", _mountPoint);
        }
    }
}