using Spectre.Console;
using Spectre.Console.Rendering;

namespace Dalu.App.Views;

public static class StatusBarView
{
    public static IRenderable RenderFunctionKeys()
    {
        var keys = new[]
        {
            ("F3", "View"),
            ("F4", "Edit"),
            ("F5", "Copy"),
            ("F6", "Move"),
            ("F7", "Mkdir"),
            ("F8", "Del"),
            ("F10", "Quit"),
        };

        var columns = keys.Select(k =>
            new Markup($"[bold yellow]{k.Item1}[/][dim]={k.Item2}[/]")).ToArray();

        return new Columns(columns);
    }
}