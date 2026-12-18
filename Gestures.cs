using System;
using System.Drawing;

enum Command { None, Open, Restore, Close, Back, Forward, Previous, Next }

sealed class Gestures
{
    int clicks, last, delta;
    Point origin;
    readonly int interval;

    public Gestures(int milliseconds) { interval = milliseconds; }

    public void Reset() { clicks = delta = 0; }

    public Command Tap(Point point, int now, int tolerance)
    {
        if (clicks == 0 || unchecked((uint)(now - last)) > interval ||
            Math.Abs(point.X - origin.X) > tolerance || Math.Abs(point.Y - origin.Y) > tolerance)
        {
            clicks = 0;
            origin = point;
        }
        last = now;
        if (++clicks < 3) return Command.None;
        clicks = 0;
        return Command.Restore;
    }

    public Command Expire(int now)
    {
        if (clicks == 0 || unchecked((uint)(now - last)) <= interval) return Command.None;
        int count = clicks;
        clicks = 0;
        return count == 2 ? Command.Open : Command.None;
    }

    public Command Scroll(int amount)
    {
        clicks = 0;
        if (Math.Sign(amount) != Math.Sign(delta)) delta = 0;
        delta += amount;
        if (Math.Abs(delta) < 120) return Command.None;
        delta = 0;
        return amount > 0 ? Command.Previous : Command.Next;
    }

    public static Command Drag(int dx, int dy, int threshold)
    {
        int x = Math.Abs(dx), y = Math.Abs(dy);
        if (y >= threshold && y > x * 2) return dy < 0 ? Command.Open : Command.Close;
        if (x >= threshold && x > y * 2) return dx < 0 ? Command.Back : Command.Forward;
        return Command.None;
    }

    public static string Shortcut(Command cmd)
    {
        switch (cmd)
        {
            case Command.Open: return "^t";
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
