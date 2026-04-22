using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.Transfer;

public partial class TransferManagerViewModel : ObservableObject
{
    public ObservableCollection<TransferItemViewModel> ActiveTransfers { get; } = [];
    public ObservableCollection<TransferItemViewModel> QueuedTransfers { get; } = [];
    public ObservableCollection<TransferItemViewModel> CompletedTransfers { get; } = [];

    public int TotalActiveCount => ActiveTransfers.Count;

    public long TotalBytesPerSecond => (long)ActiveTransfers.Sum(t => t.Speed);

    [RelayCommand]
    private void CancelTransfer(Guid transferId)
    {
        var item = ActiveTransfers.FirstOrDefault(t => t.TransferId == transferId);
        if (item is not null)
            item.Status = Faruq.Core.Models.TransferStatus.Cancelled;
    }

    [RelayCommand]
    private void PauseTransfer(Guid transferId)
    {
        var item = ActiveTransfers.FirstOrDefault(t => t.TransferId == transferId);
        if (item is not null && item.IsPausable)
            item.Status = Faruq.Core.Models.TransferStatus.Paused;
    }

    [RelayCommand]
    private void ResumeTransfer(Guid transferId)
    {
        var item = QueuedTransfers.FirstOrDefault(t => t.TransferId == transferId)
            ?? ActiveTransfers.FirstOrDefault(t => t.TransferId == transferId);
        if (item is not null && item.Status == Faruq.Core.Models.TransferStatus.Paused)
            item.Status = Faruq.Core.Models.TransferStatus.Active;
    }

    [RelayCommand]
    private void RetryTransfer(Guid transferId)
    {
        var item = CompletedTransfers.FirstOrDefault(t => t.TransferId == transferId);
        if (item is not null && item.IsRetriable)
        {
            item.Status = Faruq.Core.Models.TransferStatus.Pending;
            CompletedTransfers.Remove(item);
            QueuedTransfers.Add(item);
        }
    }

    [RelayCommand]
    private void ClearCompleted()
    {
        CompletedTransfers.Clear();
    }
}