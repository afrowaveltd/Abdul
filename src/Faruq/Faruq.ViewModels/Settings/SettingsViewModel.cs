using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.Settings;

public partial class SettingsViewModel : ObservableObject
{
    public TransferSettingsViewModel Transfer { get; } = new();
    public DisplaySettingsViewModel Display { get; } = new();

    [RelayCommand]
    private void Save()
    {
    }

    [RelayCommand]
    private void ResetToDefaults()
    {
        Transfer.ResetToDefaults();
        Display.ResetToDefaults();
    }

    [RelayCommand]
    private void ExportConfig()
    {
    }

    [RelayCommand]
    private void ImportConfig()
    {
    }
}