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

        connection.On<string>("ListDirectory", async path =>
        {
            try
            {
                var entries = await _fileSystemProvider.ListDirectoryAsync(path);
                await connection.SendAsync("ListDirectoryResult", entries);
            }
            catch (Exception ex)
            {
                await connection.SendAsync("ListDirectoryError", ex.Message);
            }
        });

        connection.On<string>("GetFileInfo", async path =>
        {
            try
            {
                var entry = await _fileSystemProvider.GetFileInfoAsync(path);
                await connection.SendAsync("GetFileInfoResult", entry);
            }
            catch (Exception ex)
            {
                await connection.SendAsync("GetFileInfoError", ex.Message);
            }
        });

        connection.On<string>("CreateDirectory", async path =>
        {
            try
            {
                var result = await _fileSystemProvider.CreateDirectoryAsync(path);
                await connection.SendAsync("CreateDirectoryResult", result);
            }
            catch (Exception ex)
            {
                await connection.SendAsync("CreateDirectoryError", OperationResult.Fail(ex.Message));
            }
        });

        connection.On<string, bool>("Delete", async (path, recursive) =>
        {
            try
            {
                var result = await _fileSystemProvider.DeleteAsync(path, recursive);
                await connection.SendAsync("DeleteResult", result);
            }
            catch (Exception ex)
            {
                await connection.SendAsync("DeleteError", OperationResult.Fail(ex.Message));
            }
        });

        connection.On<string, string>("Move", async (fromPath, toPath) =>
        {
            try
            {
                var result = await _fileSystemProvider.MoveAsync(fromPath, toPath);
                await connection.SendAsync("MoveResult", result);
            }
            catch (Exception ex)
            {
                await connection.SendAsync("MoveError", OperationResult.Fail(ex.Message));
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