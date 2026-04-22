using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Faruq.ViewModels.FileSystem;
using Faruq.ViewModels.Navigation;

namespace Faruq.ViewModels.Panels;

public enum SortBy { Name, Size, Date, Extension }
public enum SortDirection { Asc, Desc }

public partial class PanelViewModel : ObservableObject
{
    private string _currentPath = string.Empty;
    private SortBy _sortBy = SortBy.Name;
    private SortDirection _sortDirection = SortDirection.Asc;
    private string _filter = string.Empty;
    private bool _showHidden;
    private bool _isLoading;
    private string? _errorMessage;

    public string CurrentPath
    {
        get => _currentPath;
        set => SetProperty(ref _currentPath, value);
    }

    public BreadcrumbViewModel Breadcrumb { get; } = new();

    public ObservableCollection<FileEntryViewModel> Files { get; } = [];
    public ObservableCollection<FileEntryViewModel> SelectedFiles { get; } = [];

    public SortBy SortBy
    {
        get => _sortBy;
        set => SetProperty(ref _sortBy, value);
    }

    public SortDirection SortDirection
    {
        get => _sortDirection;
        set => SetProperty(ref _sortDirection, value);
    }

    public string Filter
    {
        get => _filter;
        set => SetProperty(ref _filter, value);
    }

    public bool ShowHidden
    {
        get => _showHidden;
        set => SetProperty(ref _showHidden, value);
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

    private List<FileEntryViewModel> _allFiles = [];

    [RelayCommand]
    public void NavigateTo(string path)
    {
        CurrentPath = path;
        Breadcrumb.Path = path;
    }

    [RelayCommand]
    private void NavigateUp()
    {
        var parent = System.IO.Path.GetDirectoryName(CurrentPath);
        if (parent is not null)
        {
            NavigateTo(parent);
        }
    }

    [RelayCommand]
    private void Refresh()
    {
        ApplyFilter();
        ApplySort();
    }

    [RelayCommand]
    private void SelectAll()
    {
        SelectedFiles.Clear();
        foreach (var file in Files)
        {
            file.IsSelected = true;
            SelectedFiles.Add(file);
        }
    }

    [RelayCommand]
    private void InvertSelection()
    {
        SelectedFiles.Clear();
        foreach (var file in Files)
        {
            file.IsSelected = !file.IsSelected;
            if (file.IsSelected)
                SelectedFiles.Add(file);
        }
    }

    [RelayCommand]
    private void Open()
    {
    }

    [RelayCommand]
    private void DeleteSelected()
    {
    }

    [RelayCommand]
    private void CreateFolder()
    {
    }

    public void SetFiles(IEnumerable<FileEntryViewModel> files)
    {
        _allFiles = files.ToList();
        ApplyFilter();
        ApplySort();
    }

    public void ApplySort()
    {
        var sorted = SortDirection == SortDirection.Asc
            ? SortBy switch
            {
                SortBy.Name => Files.OrderBy(f => f.Name),
                SortBy.Size => Files.OrderBy(f => f.Size),
                SortBy.Date => Files.OrderBy(f => f.Modified),
                SortBy.Extension => Files.OrderBy(f => f.Extension),
                _ => Files.OrderBy(f => f.Name)
            }
            : SortBy switch
            {
                SortBy.Name => Files.OrderByDescending(f => f.Name),
                SortBy.Size => Files.OrderByDescending(f => f.Size),
                SortBy.Date => Files.OrderByDescending(f => f.Modified),
                SortBy.Extension => Files.OrderByDescending(f => f.Extension),
                _ => Files.OrderByDescending(f => f.Name)
            };

        var result = sorted.ToList();
        Files.Clear();
        foreach (var file in result)
            Files.Add(file);
    }

    public void ApplyFilter()
    {
        var filtered = _allFiles.AsEnumerable();

        if (!ShowHidden)
        {
            filtered = filtered.Where(f => !f.Name.StartsWith('.'));
        }

        if (!string.IsNullOrWhiteSpace(Filter))
        {
            filtered = filtered.Where(f => f.Name.Contains(Filter, StringComparison.OrdinalIgnoreCase));
        }

        Files.Clear();
        foreach (var file in filtered)
            Files.Add(file);
    }
}