using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.Transfer;

public partial class TransferHistoryViewModel : ObservableObject
{
    public ObservableCollection<TransferItemViewModel> History { get; } = [];

    private string _filter = string.Empty;
    private string _searchTerm = string.Empty;

    public string Filter
    {
        get => _filter;
        set => SetProperty(ref _filter, value);
    }

    public string SearchTerm
    {
        get => _searchTerm;
        set => SetProperty(ref _searchTerm, value);
    }

    [RelayCommand]
    private void ClearHistory()
    {
        History.Clear();
    }

    [RelayCommand]
    private void ExportHistory()
    {
    }
}