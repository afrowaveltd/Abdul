namespace Faruq.Core.Help;

using System.Text.Json;

public enum HelpType
{
    Page,
    Tooltip,
    Contextual
}

public class HelpTopic
{
    public string TopicId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public HelpType Type { get; set; }
    public string[] Tags { get; set; } = [];
    public string[] RelatedTopics { get; set; } = [];
}

public class HelpEngine
{
    private readonly string _helpRoot;
    private readonly string _defaultLocale;
    private readonly Dictionary<string, Dictionary<string, string>> _cache = new();
    private readonly object _cacheLock = new();

    public event Action<string, string>? MissingHelpTopicDetected;

    public HelpEngine(string helpRoot, string defaultLocale = "en")
    {
        _helpRoot = helpRoot;
        _defaultLocale = defaultLocale;
    }

    public HelpTopic? GetTopic(string topicId, string? locale = null)
    {
        locale ??= _defaultLocale;

        var content = LoadMarkdown(topicId, locale);
        if (content is null && locale != _defaultLocale)
        {
            content = LoadMarkdown(topicId, _defaultLocale);
        }

        if (content is null)
        {
            MissingHelpTopicDetected?.Invoke(topicId, locale);
            return null;
        }

        return ParseHelpTopic(topicId, content);
    }

    public List<HelpTopic> SearchTopics(string query, string? locale = null)
    {
        locale ??= _defaultLocale;
        var results = new List<HelpTopic>();
        if (!Directory.Exists(_helpRoot)) return results;

        foreach (var topicDir in Directory.GetDirectories(_helpRoot))
        {
            var topicId = Path.GetFileName(topicDir);
            var topic = GetTopic(topicId, locale);
            if (topic is not null)
            {
                if (topic.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    topic.Content.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    topic.Tags.Any(t => t.Contains(query, StringComparison.OrdinalIgnoreCase)))
                {
                    results.Add(topic);
                }
            }
        }

        return results;
    }

    public List<string> GetAvailableTopics()
    {
        if (!Directory.Exists(_helpRoot)) return [];
        return Directory.GetDirectories(_helpRoot)
            .Select(Path.GetFileName)
            .Where(n => n is not null)
            .Cast<string>()
            .OrderBy(n => n)
            .ToList();
    }

    public List<string> GetAvailableLocales(string topicId)
    {
        var topicPath = Path.Combine(_helpRoot, topicId);
        if (!Directory.Exists(topicPath)) return [];
        return Directory.GetFiles(topicPath, "*.md")
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .OrderBy(n => n)
            .ToList();
    }

    public string RenderToHtml(HelpTopic topic)
    {
        return ConvertMarkdownToHtml(topic.Content);
    }

    public string RenderToPlainText(HelpTopic topic)
    {
        return StripMarkdownFormatting(topic.Content);
    }

    private string? LoadMarkdown(string topicId, string locale)
    {
        var cacheKey = $"{topicId}:{locale}";
        lock (_cacheLock)
        {
            if (_cache.TryGetValue(topicId, out var localeCache) && localeCache.TryGetValue(locale, out var cached))
            {
                return cached;
            }
        }

        var filePath = Path.Combine(_helpRoot, topicId, $"{locale}.md");
        if (!File.Exists(filePath)) return null;

        var content = File.ReadAllText(filePath);

        lock (_cacheLock)
        {
            if (!_cache.TryGetValue(topicId, out var localeCache))
            {
                localeCache = new Dictionary<string, string>();
                _cache[topicId] = localeCache;
            }
            localeCache[locale] = content;
        }

        return content;
    }

    private HelpTopic ParseHelpTopic(string topicId, string markdown)
    {
        var lines = markdown.Split('\n');
        var title = topicId;
        var type = HelpType.Page;
        var tags = new List<string>();
        var related = new List<string>();
        var contentStart = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.StartsWith("----"))
            {
                contentStart = i + 1;
                break;
            }

            if (line.StartsWith("# "))
            {
                title = line[2..].Trim();
            }
            else if (line.StartsWith("<!--type:", StringComparison.Ordinal))
            {
                var endIdx = line.IndexOf("-->", StringComparison.Ordinal);
                if (endIdx > 9)
                {
                    var typeStr = line[9..endIdx].Trim();
                    if (Enum.TryParse<HelpType>(typeStr, true, out var ht)) type = ht;
                }
            }
            else if (line.StartsWith("<!--tags:", StringComparison.Ordinal))
            {
                var endIdx = line.IndexOf("-->", StringComparison.Ordinal);
                if (endIdx > 9)
                {
                    var tagStr = line[9..endIdx].Trim();
                    tags.AddRange(tagStr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                }
            }
            else if (line.StartsWith("<!--related:", StringComparison.Ordinal))
            {
                var endIdx = line.IndexOf("-->", StringComparison.Ordinal);
                if (endIdx > 12)
                {
                    var relStr = line[12..endIdx].Trim();
                    related.AddRange(relStr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                }
            }

            contentStart = i + 1;
        }

        if (contentStart == 0) contentStart = lines.Length > 0 ? 1 : 0;

        var content = string.Join('\n', lines[contentStart..]);

        return new HelpTopic
        {
            TopicId = topicId,
            Title = title,
            Content = content.Trim(),
            Type = type,
            Tags = tags.ToArray(),
            RelatedTopics = related.ToArray()
        };
    }

    internal static string ConvertMarkdownToHtml(string markdown)
    {
        var html = markdown;
        html = System.Text.RegularExpressions.Regex.Replace(html, @"^### (.+)$", "<h3>$1</h3>", System.Text.RegularExpressions.RegexOptions.Multiline);
        html = System.Text.RegularExpressions.Regex.Replace(html, @"^## (.+)$", "<h2>$1</h2>", System.Text.RegularExpressions.RegexOptions.Multiline);
        html = System.Text.RegularExpressions.Regex.Replace(html, @"^# (.+)$", "<h1>$1</h1>", System.Text.RegularExpressions.RegexOptions.Multiline);
        html = System.Text.RegularExpressions.Regex.Replace(html, @"\*\*(.+?)\*\*", "<strong>$1</strong>");
        html = System.Text.RegularExpressions.Regex.Replace(html, @"\*(.+?)\*", "<em>$1</em>");
        html = System.Text.RegularExpressions.Regex.Replace(html, @"`(.+?)`", "<code>$1</code>");
        html = System.Text.RegularExpressions.Regex.Replace(html, @"^\- (.+)$", "<li>$1</li>", System.Text.RegularExpressions.RegexOptions.Multiline);
        html = System.Text.RegularExpressions.Regex.Replace(html, @"^\> (.+)$", "<blockquote>$1</blockquote>", System.Text.RegularExpressions.RegexOptions.Multiline);
        html = html.Replace("\n\n", "</p><p>");
        html = $"<p>{html}</p>";
        return html;
    }

    internal static string StripMarkdownFormatting(string markdown)
    {
        var text = markdown;
        text = System.Text.RegularExpressions.Regex.Replace(text, @"^#{1,3}\s+", "", System.Text.RegularExpressions.RegexOptions.Multiline);
        text = System.Text.RegularExpressions.Regex.Replace(text, @"\*\*(.+?)\*\*", "$1");
        text = System.Text.RegularExpressions.Regex.Replace(text, @"\*(.+?)\*", "$1");
        text = System.Text.RegularExpressions.Regex.Replace(text, @"`(.+?)`", "$1");
        text = System.Text.RegularExpressions.Regex.Replace(text, @"^\-\s+", "- ", System.Text.RegularExpressions.RegexOptions.Multiline);
        text = System.Text.RegularExpressions.Regex.Replace(text, @"^\>\s+", "", System.Text.RegularExpressions.RegexOptions.Multiline);
        return text.Trim();
    }
}