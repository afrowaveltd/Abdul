namespace Emin.Service.Operations;

using Faruq.Core.Models;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public class VfsOperations
{
    private readonly EminConfig _config;
    private readonly ILogger<VfsOperations> _logger;
    private HubConnection? _controlHub;
    private HubConnection? _transferHub;
    private readonly SemaphoreSlim _connectLock = new(1, 1);

    public VfsOperations(IOptions<EminConfig> config, ILogger<VfsOperations> logger)
    {
        _config = config.Value;
        _logger = logger;
    }

    public async Task EnsureConnectedAsync(CancellationToken ct)
    {
        if (_controlHub?.State == HubConnectionState.Connected)
        {
            return;
        }

        await _connectLock.WaitAsync(ct);
        try
        {
            if (_controlHub?.State == HubConnectionState.Connected)
            {
                return;
            }

            var controlUrl = _config.HubUrl;
            var transferUrl = controlUrl.Replace("/control", "/transfer");

            _controlHub = new HubConnectionBuilder()
                .WithUrl(controlUrl)
                .WithAutomaticReconnect()
                .Build();

            _transferHub = new HubConnectionBuilder()
                .WithUrl(transferUrl)
                .WithAutomaticReconnect()
                .Build();

            _controlHub.On<FileEntry>("FileChanged", entry =>
            {
                _logger.LogInformation("File changed notification: {Path}", entry.Path);
            });

            _controlHub.On<string>("DirectoryChanged", path =>
            {
                _logger.LogInformation("Directory changed notification: {Path}", path);
            });

            await Task.WhenAll(_controlHub.StartAsync(ct), _transferHub.StartAsync(ct));
            _logger.LogInformation("Connected to hubs: {ControlUrl}", controlUrl);
        }
        finally
        {
            _connectLock.Release();
        }
    }

    public async Task<List<FileEntry>> ListDirectoryAsync(string path)
    {
        try
        {
            await EnsureConnectedAsync(CancellationToken.None);
            var entries = await _controlHub!.InvokeAsync<List<FileEntry>>("ListDirectory", path);
            return entries ?? [];
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list directory: {Path}", path);
            return [];
        }
    }

    public async Task<FileEntry?> GetFileInfoAsync(string path)
    {
        try
        {
            await EnsureConnectedAsync(CancellationToken.None);
            return await _controlHub!.InvokeAsync<FileEntry?>("GetFileInfo", path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get file info: {Path}", path);
            return null;
        }
    }

    public async Task<Stream> ReadFileAsync(string path, long offset, int count)
    {
        try
        {
            await EnsureConnectedAsync(CancellationToken.None);
            var transferId = await _controlHub!.InvokeAsync<Guid>("RequestFileTransfer", path, offset, count);
            var chunkData = await _transferHub!.InvokeAsync<byte[]>("ReadChunk", transferId, offset, count);
            return new MemoryStream(chunkData ?? []);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read file: {Path} offset={Offset} count={Count}", path, offset, count);
            return Stream.Null;
        }
    }

    public async Task WriteFileAsync(string path, byte[] data, long offset)
    {
        try
        {
            await EnsureConnectedAsync(CancellationToken.None);
            var transferId = await _controlHub!.InvokeAsync<Guid>("RequestFileTransfer", path, offset, data.Length);
            await _transferHub!.InvokeAsync("WriteChunk", transferId, data, offset);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write file: {Path} offset={Offset}", path, offset);
        }
    }

    public async Task CreateDirectoryAsync(string path)
    {
        try
        {
            await EnsureConnectedAsync(CancellationToken.None);
            await _controlHub!.InvokeAsync("CreateDirectory", path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create directory: {Path}", path);
        }
    }

    public async Task DeleteAsync(string path)
    {
        try
        {
            await EnsureConnectedAsync(CancellationToken.None);
            await _controlHub!.InvokeAsync("Delete", path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete: {Path}", path);
        }
    }

    public async Task DisconnectAsync()
    {
        if (_controlHub is not null)
        {
            await _controlHub.DisposeAsync();
        }
        if (_transferHub is not null)
        {
            await _transferHub.DisposeAsync();
        }
        _controlHub = null;
        _transferHub = null;
    }
}