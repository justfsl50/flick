static partial class WindowsKeys
{
    public static string Shortcut(Command cmd)
    {
        switch (cmd)
        {
            case Command.Duplicate: return "%d%{ENTER}"; case Command.History: return "^h"; case Command.Fullscreen: return "{F11}"; case Command.Open: return "^t";
            case Command.Restore: return "^+t";
            case Command.Close: return "^w";
            case Command.Next: return "^{PGDN}";
            case Command.Previous: return "^{PGUP}";
            case Command.Back: return "%{LEFT}";
            case Command.Forward: return "%{RIGHT}";
            default: return null;
        }
    }
}
