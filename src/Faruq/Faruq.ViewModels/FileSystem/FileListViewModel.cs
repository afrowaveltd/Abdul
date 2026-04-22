using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Faruq.Core.Models;
using Faruq.ViewModels.Panels;

namespace Faruq.ViewModels.FileSystem;

public partial class FileListViewModel : ObservableObject
{
    public ObservableCollection<FileEntryViewModel> Items { get; } = [];

    private FileEntryViewModel? _lastSelected;

    public ObservableCollection<FileEntryViewModel> SelectedItems { get; } = [];

    public FileEntryViewModel? LastSelected
    {
        get => _lastSelected;
        set => SetProperty(ref _lastSelected, value);
    }

    public void Sort(SortBy sortBy, SortDirection direction = SortDirection.Asc)
    {
        var sorted = direction == SortDirection.Asc
            ? sortBy switch
            {
                SortBy.Name => Items.OrderBy(f => f.Name),
                SortBy.Size => Items.OrderBy(f => f.Size),
                SortBy.Date => Items.OrderBy(f => f.Modified),
                SortBy.Extension => Items.OrderBy(f => f.Extension),
                _ => Items.OrderBy(f => f.Name)
            }
            : sortBy switch
            {
                SortBy.Name => Items.OrderByDescending(f => f.Name),
                SortBy.Size => Items.OrderByDescending(f => f.Size),
                SortBy.Date => Items.OrderByDescending(f => f.Modified),
                SortBy.Extension => Items.OrderByDescending(f => f.Extension),
                _ => Items.OrderByDescending(f => f.Name)
            };

        var result = sorted.ToList();
        Items.Clear();
        foreach (var item in result)
            Items.Add(item);
    }

    public void Filter(string pattern)
    {
    }

    public void GroupBy(SortBy groupBy)
    {
    }

    public void SetEntries(IEnumerable<FileEntry> entries)
    {
        Items.Clear();
        foreach (var entry in entries)
            Items.Add(new FileEntryViewModel(entry));
    }
}