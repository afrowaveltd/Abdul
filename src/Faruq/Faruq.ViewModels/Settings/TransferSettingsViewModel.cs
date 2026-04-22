using CommunityToolkit.Mvvm.ComponentModel;
using Faruq.Core.Protocol;

namespace Faruq.ViewModels.Settings;

public partial class TransferSettingsViewModel : ObservableObject
{
    private int _defaultChunkSize = 262144;
    private int _maxConcurrentTransfers = 3;
    private bool _compressionEnabled = true;
    private int _minCompressionSavingsPercent = 10;
    private int _bufferWindowChunks = 32;
    private TransportMode _defaultTransportMode = TransportMode.SignalR;

    public int DefaultChunkSize
    {
        get => _defaultChunkSize;
        set => SetProperty(ref _defaultChunkSize, value);
    }

    public int MaxConcurrentTransfers
    {
        get => _maxConcurrentTransfers;
        set => SetProperty(ref _maxConcurrentTransfers, value);
    }

    public bool CompressionEnabled
    {
        get => _compressionEnabled;
        set => SetProperty(ref _compressionEnabled, value);
    }

    public int MinCompressionSavingsPercent
    {
        get => _minCompressionSavingsPercent;
        set => SetProperty(ref _minCompressionSavingsPercent, value);
    }

    public int BufferWindowChunks
    {
        get => _bufferWindowChunks;
        set => SetProperty(ref _bufferWindowChunks, value);
    }

    public TransportMode DefaultTransportMode
    {
        get => _defaultTransportMode;
        set => SetProperty(ref _defaultTransportMode, value);
    }

    public void ResetToDefaults()
    {
        DefaultChunkSize = 262144;
        MaxConcurrentTransfers = 3;
        CompressionEnabled = true;
        MinCompressionSavingsPercent = 10;
        BufferWindowChunks = 32;
        DefaultTransportMode = TransportMode.SignalR;
    }
}