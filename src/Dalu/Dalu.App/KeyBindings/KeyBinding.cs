namespace Dalu.App.KeyBindings;

public enum KeyAction
{
    View,
    Edit,
    Copy,
    Move,
    Mkdir,
    Delete,
    Quit,
    SwitchPanel,
    Open,
    NavigateUp,
    Select,
    SelectAll,
    Properties,
    Cancel
}

public class KeyBinding
{
    public ConsoleKey Key { get; init; }
    public ConsoleModifiers Modifiers { get; init; }
    public KeyAction Action { get; init; }

    public KeyBinding(ConsoleKey key, KeyAction action, ConsoleModifiers modifiers = 0)
    {
        Key = key;
        Action = action;
        Modifiers = modifiers;
    }

    public bool Matches(ConsoleKey key, ConsoleModifiers modifiers)
    {
        return Key == key && Modifiers == modifiers;
    }
}