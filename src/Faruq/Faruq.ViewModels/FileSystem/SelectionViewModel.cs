using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.FileSystem;

public partial class SelectionViewModel : ObservableObject
{
    public HashSet<string> SelectedPaths { get; } = [];

    [RelayCommand]
    private void SelectAll(IEnumerable<FileEntryViewModel> files)
    {
        SelectedPaths.Clear();
        foreach (var file in files)
        {
            file.IsSelected = true;
            SelectedPaths.Add(file.Path);
        }
    }

    [RelayCommand]
    private void SelectNone(IEnumerable<FileEntryViewModel> files)
    {
        SelectedPaths.Clear();
        foreach (var file in files)
            file.IsSelected = false;
    }

    [RelayCommand]
    private void InvertSelection(IEnumerable<FileEntryViewModel> files)
    {
        SelectedPaths.Clear();
        foreach (var file in files)
        {
            file.IsSelected = !file.IsSelected;
            if (file.IsSelected)
                SelectedPaths.Add(file.Path);
        }
    }

    [RelayCommand]
    private void SelectByPattern(string pattern)
    {
    }

    public void ApplySelectByPattern(string pattern, IEnumerable<FileEntryViewModel> files)
    {
        foreach (var file in files)
        {
            var match = Like(pattern, file.Name);
            file.IsSelected = match;
            if (match)
                SelectedPaths.Add(file.Path);
            else
                SelectedPaths.Remove(file.Path);
        }
    }

    private static bool Like(string pattern, string name)
    {
        var regexPattern = "^" + System.Text.RegularExpressions.Regex.Escape(pattern)
            .Replace("\\*", ".*")
            .Replace("\\?", ".") + "$";
        return System.Text.RegularExpressions.Regex.IsMatch(name, regexPattern,
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
}