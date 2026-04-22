using CommunityToolkit.Mvvm.ComponentModel;
using Faruq.Core.Models;
using Faruq.Core.Protocol;

namespace Faruq.ViewModels.Transfer;

public partial class TransferItemViewModel : ObservableObject
{
    private TransferStatus _status = TransferStatus.Pending;
    private long _bytesTransferred;
    private double _speed;
    private TimeSpan? _remainingTime;

    public Guid TransferId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string SourcePath { get; init; } = string.Empty;
    public string DestinationPath { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public BufferMode BufferMode { get; init; }
    public int ChunkSize { get; init; }
    public CompressionAlgorithm CompressionAlgorithm { get; init; }

    public long BytesTransferred
    {
        get => _bytesTransferred;
        set => SetProperty(ref _bytesTransferred, value);
    }

    public double ProgressPercent => FileSize > 0
        ? Math.Min(100.0, Math.Round((double)BytesTransferred / FileSize * 100, 2))
        : 0;

    public TransferStatus Status
    {
        get => _status;
        set
        {
            SetProperty(ref _status, value);
            OnPropertyChanged(nameof(IsCancellable));
            OnPropertyChanged(nameof(IsPausable));
            OnPropertyChanged(nameof(IsRetriable));
        }
    }

    public double Speed
    {
        get => _speed;
        set => SetProperty(ref _speed, value);
    }

    public TimeSpan? RemainingTime
    {
        get => _remainingTime;
        set => SetProperty(ref _remainingTime, value);
    }

    public bool IsCancellable => Status is TransferStatus.Pending or TransferStatus.Active or TransferStatus.Paused;
    public bool IsPausable => Status is TransferStatus.Active;
    public bool IsRetriable => Status is TransferStatus.Failed;
}