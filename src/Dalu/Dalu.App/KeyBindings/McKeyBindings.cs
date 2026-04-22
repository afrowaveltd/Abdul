namespace Dalu.App.KeyBindings;

public static class McKeyBindings
{
    private static readonly List<KeyBinding> _bindings = BuildBindings();

    public static IReadOnlyList<KeyBinding> Bindings => _bindings;

    public static KeyAction? Resolve(ConsoleKey key, ConsoleModifiers modifiers)
    {
        var binding = _bindings.FirstOrDefault(b => b.Matches(key, modifiers));
        return binding?.Action;
    }

    private static List<KeyBinding> BuildBindings()
    {
        return
        [
            new(ConsoleKey.F3, KeyAction.View),
            new(ConsoleKey.F4, KeyAction.Edit),
            new(ConsoleKey.F5, KeyAction.Copy),
            new(ConsoleKey.F6, KeyAction.Move),
            new(ConsoleKey.F7, KeyAction.Mkdir),
            new(ConsoleKey.F8, KeyAction.Delete),
            new(ConsoleKey.F10, KeyAction.Quit),
            new(ConsoleKey.Tab, KeyAction.SwitchPanel),
            new(ConsoleKey.Enter, KeyAction.Open),
            new(ConsoleKey.Backspace, KeyAction.NavigateUp),
            new(ConsoleKey.Insert, KeyAction.Select),
            new(ConsoleKey.Multiply, KeyAction.SelectAll),
            new(ConsoleKey.A, KeyAction.SelectAll, ConsoleModifiers.Control),
            new(ConsoleKey.Enter, KeyAction.Properties, ConsoleModifiers.Alt),
            new(ConsoleKey.Escape, KeyAction.Cancel),
        ];
    }
}