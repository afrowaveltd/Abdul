using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.Navigation;

public class BreadcrumbPart
{
    public string Name { get; init; } = string.Empty;
    public string Path { get; init; } = string.Empty;
}

public partial class BreadcrumbViewModel : ObservableObject
{
    public ObservableCollection<BreadcrumbPart> Parts { get; } = [];

    private string _path = string.Empty;

    public string Path
    {
        get => _path;
        set
        {
            SetProperty(ref _path, value);
            RebuildParts(value);
        }
    }

    [RelayCommand]
    private void NavigateToPart(BreadcrumbPart part)
    {
        Path = part.Path;
    }

    private void RebuildParts(string path)
    {
        Parts.Clear();
        if (string.IsNullOrEmpty(path)) return;

        var parts = path.Split(System.IO.Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        var current = path.Contains(System.IO.Path.VolumeSeparatorChar)
            ? parts.FirstOrDefault() ?? string.Empty
            : string.Empty;

        foreach (var part in parts)
        {
            current = string.IsNullOrEmpty(current)
                ? part
                : System.IO.Path.Combine(current, part);

            Parts.Add(new BreadcrumbPart { Name = part, Path = current });
        }
    }
}