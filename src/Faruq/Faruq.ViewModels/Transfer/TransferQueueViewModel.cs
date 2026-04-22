using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.Transfer;

public partial class TransferQueueViewModel : ObservableObject
{
    public ObservableCollection<TransferItemViewModel> Queue { get; } = [];

    private int _maxConcurrentTransfers = 3;
    private bool _autoStart = true;

    public int MaxConcurrentTransfers
    {
        get => _maxConcurrentTransfers;
        set => SetProperty(ref _maxConcurrentTransfers, value);
    }

    public bool AutoStart
    {
        get => _autoStart;
        set => SetProperty(ref _autoStart, value);
    }

    [RelayCommand]
    private void StartNext()
    {
        var next = Queue.FirstOrDefault(t =>
            t.Status == Faruq.Core.Models.TransferStatus.Pending);
        if (next is not null)
        {
            next.Status = Faruq.Core.Models.TransferStatus.Active;
        }
    }

    [RelayCommand]
    private void Reorder()
    {
    }
}