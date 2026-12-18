using System;
using System.Drawing;
class Tests
{
    static int checks;
    static void Check(Command expected, Command actual)
    {
        checks++;
        if (actual != expected) throw new Exception("Check " + checks + " got " + actual);
    }
    static void Main()
    {
        var g = new Gestures(350);
        Point p = Point.Empty;
        Check(Command.None, g.Tap(p,0,5));
        Check(Command.None, g.Expire(351));
        g.Tap(p,500,5);
        g.Tap(p,650,5);
        Check(Command.None, g.Expire(980));
        Check(Command.Open, g.Expire(1001));
        Check(Command.None, g.Expire(1010));
        g.Tap(p,1100,5);
        g.Tap(p,1200,5);
        Check(Command.Restore, g.Tap(p,1300,5));
        Check(Command.None, g.Expire(1800));
        g.Tap(p,2000,5);
        g.Tap(new Point(0,25),2100,5);
        Check(Command.None, g.Expire(2600));
        g.Tap(p,2700,5);
        g.Tap(p,2800,5);
        g.Reset();
        Check(Command.None, g.Expire(3500));
        Check(Command.None, g.Scroll(60));
        Check(Command.Previous, g.Scroll(60));
        Check(Command.Next, g.Scroll(-120));
        Check(Command.None, Gestures.Drag(4,49,50));
        Check(Command.None, Gestures.Drag(61,70,50));
        Check(Command.Open, Gestures.Drag(0,-50,50));
        Check(Command.Close, Gestures.Drag(0,50,50));
        Check(Command.Back, Gestures.Drag(-60,0,50));
        Check(Command.Forward, Gestures.Drag(60,0,50));
        foreach (Command c in Enum.GetValues(typeof(Command)))
            if (c != Command.None && Gestures.Shortcut(c) == null) throw new Exception(c.ToString());
        Console.WriteLine("Passed " + checks + " gesture checks and all key mappings.");
    }
}
