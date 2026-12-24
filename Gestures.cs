using System;
using System.Drawing;

public enum Command { None, Open, Restore, Close, Back, Forward, Previous, Next, Duplicate, History, Fullscreen }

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
        return Command.Close;
    }

    public Command Expire(int now)
    {
        if (clicks == 0 || unchecked((uint)(now - last)) <= interval) return Command.None;
        int count = clicks;
        clicks = 0;
        return count == 2 ? Command.Open : Command.None;
    }

    public int ScrollSteps(int amount)
    {
        if (amount == 0) return 0;
        clicks = 0;
        if (delta != 0 && Math.Sign(amount) != Math.Sign(delta)) {
            if (Math.Abs(amount) >= 30) delta = 0;
            else return 0;
        }
        delta += amount;
        if (Math.Abs(delta) < 120) return 0;
        int steps = delta / 120;
        delta %= 120;
        return steps;
    }

    public Command Scroll(int amount)
    {
        int steps = ScrollSteps(amount);
        if (steps == 0) return Command.None;
        return steps > 0 ? Command.Previous : Command.Next;
    }

    public static Command Drag(int dx, int dy, int threshold)
    {
        int x = Math.Abs(dx), y = Math.Abs(dy);
        if (y >= threshold && y > x * 2) return dy < 0 ? Command.Open : Command.Close;
        if (x >= threshold && x > y * 2) return dx < 0 ? Command.Back : Command.Forward;
        return Command.None;
    }

    public static readonly Command[] Compass={Command.Forward,Command.Fullscreen,Command.Close,Command.History,Command.Back,Command.Restore,Command.Open,Command.Duplicate};
    public static Command Direction(int dx,int dy,int threshold)
    {
        if((long)dx*dx+(long)dy*dy < (long)threshold*threshold) return Command.None;
        double sector=Math.Atan2(dy,dx)*4/Math.PI;
        int nearest=(int)Math.Round(sector);
        if(Math.Abs(nearest-sector)>.44) return Command.None;
        return Compass[(nearest+8)%8];
    }


}

// A held right button delimits one gesture. Decide on release so a double
// cannot open a tab before the user finishes a triple.
sealed class Chord
{
    int count, last;
    bool scrolled, cancelled, dragged, hadDirection;
    int travel;
    Command direction;
    readonly Gestures wheel = new Gestures(0);
    readonly bool windowsFirst;
    bool windowMode;
    public Chord(bool preferWindows=false){windowsFirst=preferWindows;}
    public bool WindowMode {get{return scrolled && windowMode;}}
    public bool Scrolled {get{return scrolled;}}
    public bool ScrollReady { get { return scrolled || (count == 1 && !cancelled); } }
    public bool Plain { get { return count == 0 && !scrolled && !cancelled; } }

    public void Move(int dx,int dy,int threshold)
    {
        // Once the wheel owns this hold, pointer drift cannot start a drag.
        if(scrolled)return;
        travel = Math.Max(travel, Math.Max(Math.Abs(dx), Math.Abs(dy)));
        long distance = (long)dx*dx + (long)dy*dy;
        if (distance < (long)(threshold/2)*(threshold/2)) direction = Command.None;
        if (distance < (long)threshold*threshold) return;
        dragged = true;
        direction = Gestures.Direction(dx,dy,threshold);
        hadDirection |= direction != Command.None;
    }

    public bool ReturnedToOrigin(int dx,int dy,int threshold)
    {
        int radius = threshold / 2;
        return Plain && hadDirection && (long)dx*dx + (long)dy*dy < (long)radius*radius;
    }

    public bool IsClick(int dx,int dy,int tolerance)
    {
        return Plain && travel < tolerance && Math.Max(Math.Abs(dx),Math.Abs(dy)) < tolerance;
    }

    public void Tap(int now, int timeout)
    {
        if(scrolled)return;
        if ((count > 0 && unchecked((uint)(now-last)) > timeout)) cancelled = true;
        last = now;
        count++;
    }

    public int ScrollSteps(int delta)
    {
        if(delta==0)return 0;
        if(!scrolled)windowMode=windowsFirst ? count==0 : count==1;
        scrolled = true;
        if (count > 1 || cancelled || (count == 0 && dragged)) return 0;
        return wheel.ScrollSteps(delta);
    }

    public Command Scroll(int delta)
    {
        int steps = ScrollSteps(delta);
        if (steps == 0) return Command.None;
        return steps > 0 ? Command.Previous : Command.Next;
    }

    public Command Finish(int dx, int dy, int threshold)
    {
        if (cancelled || scrolled) return Command.None;
        if (count == 0)
        {
            // A different sector must be reached during movement before release.
            Command current = Gestures.Direction(dx,dy,threshold);
            return direction == Command.None || current == direction ? current : Command.None;
        }
        if (travel > threshold/3 || Math.Max(Math.Abs(dx),Math.Abs(dy)) > threshold/3) return Command.None;
        return count == 2 ? Command.Open : count == 3 ? Command.Close : Command.None;
    }
}
