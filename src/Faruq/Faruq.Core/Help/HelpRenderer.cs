namespace Faruq.Core.Help;

public class HelpRenderer
{
    private readonly HelpTheme _theme;

    public HelpRenderer(HelpTheme? theme = null)
    {
        _theme = theme ?? new HelpTheme();
    }

    public string RenderToFullPage(HelpTopic topic)
    {
        var html = HelpEngine.ConvertMarkdownToHtml(topic.Content);
        var escapedTitle = EscapeHtml(topic.Title);

        var relatedLinks = topic.RelatedTopics.Length > 0
            ? $"<div class=\"help-tags\"><strong>Related:</strong> {string.Join(", ", topic.RelatedTopics.Select(r => $"<a href=\"help://{r}\">{r}</a>"))}</div>"
            : "";

        return $@"<!DOCTYPE html>
<html lang=""en"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1"">
<title>{escapedTitle}</title>
<style>
  body {{ font-family: {_theme.FontFamily}; font-size: {_theme.FontSize}px; background: {_theme.BackgroundColor}; color: {_theme.ForegroundColor}; margin: 0; padding: {_theme.PaddingPx}px; max-width: {_theme.MaxWidth}px; margin-left: auto; margin-right: auto; }}
  h1 {{ color: {_theme.HeadingColor}; border-bottom: 1px solid {_theme.BorderColor}; padding-bottom: 8px; }}
  h2 {{ color: {_theme.HeadingColor}; }}
  h3 {{ color: {_theme.AccentColor}; }}
  a {{ color: {_theme.LinkColor}; }}
  code {{ background: {_theme.CodeBackgroundColor}; padding: 2px 6px; border-radius: 3px; }}
  pre {{ background: {_theme.CodeBackgroundColor}; padding: 12px; border-radius: {_theme.BorderRadiusPx}px; overflow-x: auto; }}
  pre code {{ background: none; padding: 0; }}
  blockquote {{ border-left: 3px solid {_theme.AccentColor}; margin-left: 0; padding-left: 12px; color: {_theme.ForegroundColor}cc; }}
  li {{ margin-bottom: 4px; }}
  .help-navigation {{ margin-bottom: 16px; }}
  .help-navigation a {{ margin-right: 8px; }}
  .help-type {{ display: inline-block; font-size: 11px; padding: 2px 8px; border-radius: 10px; background: {_theme.AccentColor}33; color: {_theme.AccentColor}; text-transform: uppercase; }}
  .help-tags {{ margin-top: 8px; }}
  .help-tag {{ display: inline-block; font-size: 11px; padding: 2px 6px; border-radius: 4px; background: {_theme.BorderColor}; color: {_theme.ForegroundColor}; margin-right: 4px; }}
</style>
</head>
<body>
<div class=""help-navigation"">
  <a href=""javascript:history.back()"">← Back</a>
</div>
{html}
{relatedLinks}
</body>
</html>";
    }

    public string RenderToTooltip(HelpTopic topic)
    {
        var html = HelpEngine.ConvertMarkdownToHtml(topic.Content);
        return $@"<div style=""font-family: {_theme.FontFamily}; font-size: 12px; background: {_theme.BackgroundColor}; color: {_theme.ForegroundColor}; padding: 8px; border-radius: 4px; border: 1px solid {_theme.BorderColor}; max-width: 300px;"">{html}</div>";
    }

    public string RenderToContextual(HelpTopic topic)
    {
        var html = HelpEngine.ConvertMarkdownToHtml(topic.Content);
        return $@"<div style=""font-family: {_theme.FontFamily}; font-size: 13px; background: {_theme.BackgroundColor}; color: {_theme.ForegroundColor}; padding: 12px; border-radius: {_theme.BorderRadiusPx}px; border: 1px solid {_theme.BorderColor}; max-width: 400px;"">{html}</div>";
    }

    private static string EscapeHtml(string text)
    {
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}