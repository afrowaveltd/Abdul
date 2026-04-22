using CommunityToolkit.Mvvm.ComponentModel;

namespace Faruq.ViewModels.Settings;

public partial class DisplaySettingsViewModel : ObservableObject
{
    private bool _showHiddenFiles;
    private bool _showFileExtensions = true;
    private bool _showFileSizeInBinary;
    private string _iconTheme = "emoji";

    public bool ShowHiddenFiles
    {
        get => _showHiddenFiles;
        set => SetProperty(ref _showHiddenFiles, value);
    }

    public bool ShowFileExtensions
    {
        get => _showFileExtensions;
        set => SetProperty(ref _showFileExtensions, value);
    }

    public bool ShowFileSizeInBinary
    {
        get => _showFileSizeInBinary;
        set => SetProperty(ref _showFileSizeInBinary, value);
    }

    public string IconTheme
    {
        get => _iconTheme;
        set => SetProperty(ref _iconTheme, value);
    }

    public void ResetToDefaults()
    {
        ShowHiddenFiles = false;
        ShowFileExtensions = true;
        ShowFileSizeInBinary = false;
        IconTheme = "emoji";
    }
}