using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Faruq.ViewModels.FileSystem;

namespace Faruq.ViewModels.Navigation;

public partial class DirectoryViewModel : ObservableObject
{
    private string _currentPath = string.Empty;
    private FileEntryViewModel? _selectedFile;
    private bool _isLoading;
    private string? _errorMessage;

    public string CurrentPath
    {
        get => _currentPath;
        set => SetProperty(ref _currentPath, value);
    }

    public ObservableCollection<FileEntryViewModel> Files { get; } = [];

    public FileEntryViewModel? SelectedFile
    {
        get => _selectedFile;
        set => SetProperty(ref _selectedFile, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    private readonly Stack<string> _backHistory = new();
    private readonly Stack<string> _forwardHistory = new();

    public event Action<string>? NavigationChanged;

    [RelayCommand]
    private void NavigateTo(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;

        _backHistory.Push(CurrentPath);
        _forwardHistory.Clear();

        CurrentPath = path;
        NavigationChanged?.Invoke(path);
    }

    [RelayCommand]
    private void NavigateUp()
    {
        var parent = Path.GetDirectoryName(CurrentPath);
        if (parent is not null)
        {
            NavigateTo(parent);
        }
    }

    [RelayCommand]
    private void NavigateBack()
    {
        if (_backHistory.Count == 0) return;

        _forwardHistory.Push(CurrentPath);
        var previous = _backHistory.Pop();
        CurrentPath = previous;
        NavigationChanged?.Invoke(previous);
    }

    [RelayCommand]
    private void NavigateForward()
    {
        if (_forwardHistory.Count == 0) return;

        _backHistory.Push(CurrentPath);
        var next = _forwardHistory.Pop();
        CurrentPath = next;
        NavigationChanged?.Invoke(next);
    }

    [RelayCommand]
    private void Refresh()
    {
        NavigationChanged?.Invoke(CurrentPath);
    }
}