using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.Panels;

public enum ActivePanel { Left, Right }

public partial class DualPanelViewModel : ObservableObject
{
    public PanelViewModel LeftPanel { get; } = new();
    public PanelViewModel RightPanel { get; } = new();

    private ActivePanel _activePanel = ActivePanel.Left;
    private bool _isConnected;

    public ActivePanel ActivePanel
    {
        get => _activePanel;
        set => SetProperty(ref _activePanel, value);
    }

    public bool IsConnected
    {
        get => _isConnected;
        set => SetProperty(ref _isConnected, value);
    }

    public PanelViewModel Active => ActivePanel == ActivePanel.Left ? LeftPanel : RightPanel;
    public PanelViewModel Inactive => ActivePanel == ActivePanel.Left ? RightPanel : LeftPanel;

    [RelayCommand]
    private void SwapPanels()
    {
        var leftPath = LeftPanel.CurrentPath;
        var rightPath = RightPanel.CurrentPath;
        LeftPanel.NavigateTo(rightPath);
        RightPanel.NavigateTo(leftPath);
    }

    [RelayCommand]
    private void ToggleActive()
    {
        ActivePanel = ActivePanel == ActivePanel.Left ? ActivePanel.Right : ActivePanel.Left;
    }

    [RelayCommand]
    private void CopyActiveToInactive()
    {
    }

    [RelayCommand]
    private void MoveActiveToInactive()
    {
    }

    [RelayCommand]
    private void CompareDirectories()
    {
    }
}