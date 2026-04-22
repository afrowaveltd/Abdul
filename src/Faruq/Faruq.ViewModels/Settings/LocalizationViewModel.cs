using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Faruq.ViewModels.Settings;

public partial class LocalizationViewModel : ObservableObject
{
    public ObservableCollection<LocaleInfo> AvailableLocales { get; } = [];

    private LocaleInfo? _selectedLocale;
    private bool _isAutoTranslateEnabled;

    public LocaleInfo? SelectedLocale
    {
        get => _selectedLocale;
        set => SetProperty(ref _selectedLocale, value);
    }

    public bool IsAutoTranslateEnabled
    {
        get => _isAutoTranslateEnabled;
        set => SetProperty(ref _isAutoTranslateEnabled, value);
    }

    [RelayCommand]
    private void ChangeLocale(LocaleInfo locale)
    {
        SelectedLocale = locale;
    }

    public LocalizationViewModel()
    {
        AvailableLocales.Add(new LocaleInfo { Code = "en", Name = "English" });
        AvailableLocales.Add(new LocaleInfo { Code = "ar", Name = "العربية" });
        AvailableLocales.Add(new LocaleInfo { Code = "fr", Name = "Français" });
        AvailableLocales.Add(new LocaleInfo { Code = "sw", Name = "Kiswahili" });
        SelectedLocale = AvailableLocales.First();
    }
}

public class LocaleInfo
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}