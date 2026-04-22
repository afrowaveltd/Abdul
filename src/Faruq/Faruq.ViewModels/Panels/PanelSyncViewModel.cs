using CommunityToolkit.Mvvm.ComponentModel;

namespace Faruq.ViewModels.Panels;

public enum SyncMode { None, Mirror, Follow }

public partial class PanelSyncViewModel : ObservableObject
{
    private SyncMode _syncMode;
    private readonly DualPanelViewModel _dualPanel;

    public PanelSyncViewModel(DualPanelViewModel dualPanel)
    {
        _dualPanel = dualPanel;
        _dualPanel.LeftPanel.PropertyChanged += OnLeftPanelChanged;
    }

    public SyncMode SyncMode
    {
        get => _syncMode;
        set => SetProperty(ref _syncMode, value);
    }

    private void OnLeftPanelChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (SyncMode != SyncMode.Follow) return;
        if (e.PropertyName != nameof(_dualPanel.LeftPanel.CurrentPath)) return;

        _dualPanel.RightPanel.NavigateTo(_dualPanel.LeftPanel.CurrentPath);
    }
}