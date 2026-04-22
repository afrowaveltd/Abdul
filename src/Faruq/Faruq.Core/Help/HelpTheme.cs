namespace Faruq.Core.Help;

public class HelpTheme
{
    public string Name { get; set; } = "default";
    public string BackgroundColor { get; set; } = "#1e1e2e";
    public string ForegroundColor { get; set; } = "#cdd6f4";
    public string AccentColor { get; set; } = "#89b4fa";
    public string HeadingColor { get; set; } = "#f9e2af";
    public string CodeBackgroundColor { get; set; } = "#313244";
    public string LinkColor { get; set; } = "#89dceb";
    public string BorderColor { get; set; } = "#45475a";
    public string FontFamily { get; set; } = "JetBrains Mono, Consolas, monospace";
    public int FontSize { get; set; } = 14;
    public int MaxWidth { get; set; } = 800;
    public int PaddingPx { get; set; } = 16;
    public int BorderRadiusPx { get; set; } = 8;
}