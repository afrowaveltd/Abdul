using Atlas.Service.Connection;
using Atlas.Service.FileSystem;
using Atlas.Service.Transfer;
using Atlas.Config;
using Faruq.Core.Eventing;
using Faruq.Core.Models;
using Faruq.Core.Protocol;
using Faruq.Core.Security;
using Microsoft.AspNetCore.SignalR.Client;

namespace Atlas.Service;

public class AtlasWorker : BackgroundService
{
    private readonly ILogger<AtlasWorker> _logger;
    private readonly IFileSystemProvider _fileSystemProvider;
    private readonly IConnectionManager _connectionManager;
    private readonly PathGuard _pathGuard;
    private readonly AtlasConfig _config;
    private readonly EventAggregator _eventAggregator;
    private readonly List<IDisposable> _watchSubscriptions = new();
    private readonly List<IDisposable> _eventSubscriptions = new();
    private CancellationTokenSource? _workerCts;

    public AtlasWorker(
        ILogger<AtlasWorker> logger,
        IFileSystemProvider fileSystemProvider,
        IConnectionManager connectionManager,
        PathGuard pathGuard,
        AtlasConfig config,
        EventAggregator eventAggregator)
    {
        _logger = logger;
        _fileSystemProvider = fileSystemProvider;
        _connectionManager = connectionManager;
        _pathGuard = pathGuard;
        _config = config;
        _eventAggregator = eventAggregator;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _workerCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var ct = _workerCts.Token;

        _eventAggregator.Publish(MonitorEvent.Create("AtlasWorker", "Starting", Level.Info));

        try
        {
            var connectRequest = new ConnectRequest
            {
                ClientId = _config.Id,
                ClientType = ClientType.FileClient,
                Capabilities = new Capabilities
                {
                    MaxChunkSize = _config.Transfer.DefaultChunkSize,
                    Compression = [Faruq.Core.Protocol.Compression.LZ4]
                }
            };

            var response = await _connectionManager.ConnectAsync(_config.HubUrl, connectRequest);
            _logger.LogInformation("Connected with session {SessionId}", response.SessionId);

            RegisterHubHandlers();

            foreach (var allowedPath in _config.FileSystem.AllowedPaths)
            {
                if (!_config.FileSystem.WatchChanges) continue;
                try
                {
                    var observable = _fileSystemProvider.WatchChanges(allowedPath);
                    var subscription = observable.Subscribe(new ActionObserver<FileSystemChange>(change =>
                    {
                        try
                        {
                            if (_connectionManager.IsConnected)
                            {
                                _connectionManager.Connection.SendAsync("FileSystemChange", change, ct);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning("Failed to forward file change: {Message}", ex.Message);
                        }
                    }));
                    _watchSubscriptions.Add(subscription);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Failed to watch path {Path}: {Message}", allowedPath, ex.Message);
                }
            }

            var eventSub = _eventAggregator.Subscribe(evt =>
            {
                try
                {
                    if (_connectionManager.IsConnected)
                    {
                        _connectionManager.Connection.SendAsync("MonitorEvent", evt, ct);
                    }
                }
                catch { }
            });
            _eventSubscriptions.Add(eventSub);

            _eventAggregator.Publish(MonitorEvent.Create("AtlasWorker", "Started", Level.Info));

            await Task.Delay(Timeout.Infinite, ct);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("AtlasWorker shutting down");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AtlasWorker failed");
            _eventAggregator.Publish(MonitorEvent.Create("AtlasWorker", "FatalError", Level.Error)
                .WithPayload("Error", ex.Message));
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _eventAggregator.Publish(MonitorEvent.Create("AtlasWorker", "Stopping", Level.Info));

        _workerCts?.Cancel();

        foreach (var sub in _watchSubscriptions)
            sub.Dispose();
        _watchSubscriptions.Clear();

        foreach (var sub in _eventSubscriptions)
            sub.Dispose();
        _eventSubscriptions.Clear();

        await _connectionManager.DisconnectAsync();

        _eventAggregator.Publish(MonitorEvent.Create("AtlasWorker", "Stopped", Level.Info));

        await base.StopAsync(cancellationToken);
    }

    private void RegisterHubHandlers()
    {
        if (!_connectionManager.IsConnected) return;
        var connection = _connectionManager.Connection;

        connection.On<FsRequest>("ExecuteFsRequest", async request =>
        {
            try
            {
                var response = await ExecuteFsRequest(request);
                if (_connectionManager.IsConnected)
                {
                    await connection.InvokeAsync("HandleFsResponse", response, _workerCts?.Token ?? CancellationToken.None);
                }
            }
            catch (Exception ex)
            {
                var errorResponse = new FsResponse
                {
                    RequestId = request.RequestId,
                    Success = false,
                    ErrorMessage = ex.Message,
                };
                if (_connectionManager.IsConnected)
                {
                    await connection.InvokeAsync("HandleFsResponse", errorResponse, _workerCts?.Token ?? CancellationToken.None);
                }
            }
        });

        connection.On<TransferInitRequest>("InitiateTransfer", async request =>
        {
            try
            {
                await HandleTransferRequest(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transfer failed for {TransferId}", request.TransferId);
            }
        });
    }

    private async Task<FsResponse> ExecuteFsRequest(FsRequest request)
    {
        var pathGuardResult = _pathGuard.Validate(request.Path);
        if (!pathGuardResult.IsValid)
        {
            return new FsResponse
            {
                RequestId = request.RequestId,
                Success = false,
                ErrorMessage = pathGuardResult.DenialReason ?? "Path validation failed",
            };
        }

        switch (request.Method)
        {
            case "ListDirectory":
            {
                var entries = await _fileSystemProvider.ListDirectoryAsync(request.Path);
                return new FsResponse
                {
                    RequestId = request.RequestId,
                    Success = true,
                    Entries = entries,
                };
            }
            case "GetFileInfo":
            {
                var entry = await _fileSystemProvider.GetFileInfoAsync(request.Path);
                return new FsResponse
                {
                    RequestId = request.RequestId,
                    Success = true,
                    FileInfo = entry,
                };
            }
            case "CreateDirectory":
            {
                var result = await _fileSystemProvider.CreateDirectoryAsync(request.Path);
                return new FsResponse
                {
                    RequestId = request.RequestId,
                    Success = result.Success,
                    ErrorMessage = result.ErrorMessage,
                };
            }
            case "Delete":
            {
                var result = await _fileSystemProvider.DeleteAsync(request.Path, recursive: true);
                return new FsResponse
                {
                    RequestId = request.RequestId,
                    Success = result.Success,
                    ErrorMessage = result.ErrorMessage,
                };
            }
            case "Move":
            {
                var destGuardResult = _pathGuard.Validate(request.DestinationPath ?? string.Empty);
                if (!destGuardResult.IsValid)
                {
                    return new FsResponse
                    {
                        RequestId = request.RequestId,
                        Success = false,
                        ErrorMessage = destGuardResult.DenialReason ?? "Destination path validation failed",
                    };
                }
                var result = await _fileSystemProvider.MoveAsync(request.Path, request.DestinationPath!);
                return new FsResponse
                {
                    RequestId = request.RequestId,
                    Success = result.Success,
                    ErrorMessage = result.ErrorMessage,
                };
            }
            default:
                return new FsResponse
                {
                    RequestId = request.RequestId,
                    Success = false,
                    ErrorMessage = $"Unknown method: {request.Method}",
                };
        }
    }

    private async Task HandleTransferRequest(TransferInitRequest request)
    {
        var ct = _workerCts?.Token ?? CancellationToken.None;

        if (request.Direction == TransferDirection.Download)
        {
            var stream = await _fileSystemProvider.OpenReadAsync(request.FilePath);
            var fileInfo = await _fileSystemProvider.GetFileInfoAsync(request.FilePath);
            var pipeline = new ChunkPipeline(
                _connectionManager.Connection,
                _config.Transfer.DefaultChunkSize,
                request.TransferId,
                _eventAggregator);
            await pipeline.StartTransferAsync(stream, fileInfo.Size, ct);
            await stream.DisposeAsync();
        }
        else
        {
            var stream = await _fileSystemProvider.OpenWriteAsync(request.DestinationPath ?? request.FilePath);
            var receiver = new ChunkReceiver(
                _connectionManager.Connection,
                _config.Transfer.DefaultChunkSize,
                _eventAggregator);
            await receiver.ReceiveTransferAsync(
                request.TransferId.ToString(),
                stream,
                request.FileSize ?? 0,
                0,
                string.Empty,
                ct);
            await stream.DisposeAsync();
        }
    }
}

internal class ActionObserver<T> : IObserver<T>
{
    private readonly Action<T> _onNext;
    private readonly Action<Exception>? _onError;
    private readonly Action? _onCompleted;

    public ActionObserver(Action<T> onNext, Action<Exception>? onError = null, Action? onCompleted = null)
    {
        _onNext = onNext;
        _onError = onError;
        _onCompleted = onCompleted;
    }

    public void OnCompleted() => _onCompleted?.Invoke();
    public void OnError(Exception error) => _onError?.Invoke(error);
    public void OnNext(T value) => _onNext(value);
}