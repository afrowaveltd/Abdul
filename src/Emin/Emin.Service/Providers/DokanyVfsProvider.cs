namespace Emin.Service.Providers;

using DokanNet;
using DokanNet.Logging;
using DokanNet.Native;
using Emin.Service.Operations;
using Microsoft.Extensions.Logging;

public class DokanyVfsProvider : IVfsProvider
{
    private readonly DokanVfsOperations _operations;
    private readonly ILogger<DokanyVfsProvider> _logger;
    private readonly string _mountPoint;
    private Dokan? _dokan;
    private DokanInstance? _instance;
    private Task? _mountTask;
    private CancellationTokenSource? _cts;

    public DokanyVfsProvider(DokanVfsOperations operations, ILogger<DokanyVfsProvider> logger, EminConfig config)
    {
        _operations = operations;
        _logger = logger;
        _mountPoint = $"{config.DriveLetter}:\\";
        MountPoint = _mountPoint;
    }

    public bool IsMounted => _instance?.IsFileSystemRunning() ?? false;
    public string MountPoint { get; }

    private bool TryInitDokan()
    {
        if (_dokan is not null) return true;
        try
        {
            _dokan = new Dokan(new NullLogger());
            return true;
        }
        catch (DllNotFoundException ex)
        {
            _logger.LogError(ex,
                "Dokan2 driver DLL not found. Please install Dokan2 from https://github.com/dokan-dev/dokany/releases");
            return false;
        }
    }

    public async Task MountAsync(string mountPoint, CancellationToken ct)
    {
        if (!TryInitDokan())
        {
            _logger.LogWarning("Skipping mount — Dokan2 driver is not available.");
            return;
        }

        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var dokanLogger = new NullLogger();

        _mountTask = Task.Run(() =>
        {
            try
            {
                var options = new DOKAN_OPTIONS
                {
                    Version = (ushort)_dokan!.Version,
                    MountPoint = _mountPoint,
                    Options = DokanOptions.FixedDrive,
                };

                _instance = new DokanInstanceBuilder(_dokan)
                    .ConfigureLogger(() => dokanLogger)
                    .ConfigureOptions(builderOptions =>
                    {
                        builderOptions.Version = options.Version;
                        builderOptions.MountPoint = options.MountPoint;
                        builderOptions.Options = options.Options;
                    })
                    .Build(_operations);

                _instance.WaitForFileSystemClosed(uint.MaxValue);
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

        try
        {
            if (_instance is not null)
            {
                _instance.Dispose();
                _instance = null;
            }

            var driveLetter = _mountPoint.Length > 0 ? _mountPoint[0] : 'Z';
            _dokan?.Unmount(driveLetter);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Dokany unmount failed for {MountPoint}", _mountPoint);
        }

        if (_mountTask is not null)
        {
            await Task.WhenAny(_mountTask, Task.Delay(5000, ct));
        }
    }
}