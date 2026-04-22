using System.Collections.Concurrent;
using System.Text.Json;

namespace Faruq.Core.Localization;

public class LocaleManager
{
    private readonly string _localesPath;
    private readonly string _defaultLocale;
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, string>> _cache = new();

    public event Action<string, string>? MissingKeyDetected;

    public LocaleManager(string localesPath, string defaultLocale = "en")
    {
        _localesPath = localesPath;
        _defaultLocale = defaultLocale;
        Directory.CreateDirectory(_localesPath);
        EnsureDefaultLocale();
    }

    public string this[string key]
    {
        get
        {
            var currentLocale = GetCurrentLocale();
            if (TryGet(currentLocale, key, out var value))
                return value;

            MissingKeyDetected?.Invoke(key, currentLocale);

            if (currentLocale != _defaultLocale && TryGet(_defaultLocale, key, out var fallback))
                return fallback;

            EnsureKeyInDefault(key);
            return key;
        }
    }

    public void LoadLocale(string localeCode)
    {
        var filePath = System.IO.Path.Combine(_localesPath, $"{localeCode}.json");
        if (!File.Exists(filePath))
        {
            _cache[localeCode] = new ConcurrentDictionary<string, string>();
            return;
        }

        var json = File.ReadAllText(filePath);
        var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
        _cache[localeCode] = new ConcurrentDictionary<string, string>(dict);
    }

    public List<string> DetectMissingKeys()
    {
        var missing = new List<string>();
        if (!_cache.TryGetValue(_defaultLocale, out var defaultDict))
            return missing;

        var defaultKeys = defaultDict.Keys.ToHashSet();

        foreach (var kvp in _cache)
        {
            if (kvp.Key == _defaultLocale) continue;
            foreach (var key in defaultKeys)
            {
                if (!kvp.Value.ContainsKey(key))
                {
                    missing.Add($"{kvp.Key}:{key}");
                    kvp.Value.TryAdd(key, key);
                }
            }
            SaveLocale(kvp.Key, kvp.Value);
        }

        return missing;
    }

    public List<string> GetAvailableLocales()
    {
        var locales = new List<string>();
        foreach (var file in Directory.GetFiles(_localesPath, "*.json"))
        {
            var code = System.IO.Path.GetFileNameWithoutExtension(file);
            locales.Add(code);
        }
        return locales;
    }

    private string GetCurrentLocale() => _defaultLocale;

    private bool TryGet(string locale, string key, out string value)
    {
        if (!_cache.TryGetValue(locale, out var dict))
        {
            LoadLocale(locale);
            _cache.TryGetValue(locale, out dict);
        }

        if (dict is not null && dict.TryGetValue(key, out var v))
        {
            value = v;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private void EnsureKeyInDefault(string key)
    {
        if (!_cache.TryGetValue(_defaultLocale, out var dict))
        {
            dict = new ConcurrentDictionary<string, string>();
            _cache[_defaultLocale] = dict;
        }

        dict.TryAdd(key, key);
        SaveLocale(_defaultLocale, dict);
    }

    private void EnsureDefaultLocale()
    {
        var filePath = System.IO.Path.Combine(_localesPath, $"{_defaultLocale}.json");
        if (!File.Exists(filePath))
        {
            var dict = new ConcurrentDictionary<string, string>();
            _cache[_defaultLocale] = dict;
            SaveLocale(_defaultLocale, dict);
        }
        else
        {
            LoadLocale(_defaultLocale);
        }
    }

    private void SaveLocale(string localeCode, ConcurrentDictionary<string, string> dict)
    {
        var filePath = System.IO.Path.Combine(_localesPath, $"{localeCode}.json");
        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(dict, options);
        File.WriteAllText(filePath, json);
    }
}