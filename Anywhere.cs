using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed partial class Flick
{
    const int MoveMessage=0x200, LeftDown=0x201, LeftUp=0x202, RightDown=0x204, RightUp=0x205, Wheel=0x20A;
    delegate IntPtr MouseProc(int code, IntPtr message, IntPtr data);
    [DllImport("user32.dll",SetLastError=true)]
    static extern IntPtr SetWindowsHookEx(int type, MouseProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr msg,IntPtr data);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

    ToolStripMenuItem anywhere;
    MouseProc callback;
    IntPtr hook;
    Chord chord;
    Point origin;
    bool leftHeld, consumeRightUp, consumeLeftUp;
    int generation;

    bool CancelRequested()
    {
        if((chord==null && !switching) || GetAsyncKeyState((int)Keys.Escape)>=0)return false;
        // Escape has already reached the OS. Release Alt without sending a
        // second Escape to the app underneath the task switcher.
        CommitSwitch();
        CancelGesture();
        return true;
    }

    void CancelChord()
    {
        CancelSwitch();
        generation++;
        chord = null;
        leftHeld = false;
    }

    void StartHook()
    {
        if (hook != IntPtr.Zero) return;
        callback = Filter;
        hook = SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
        if (hook == IntPtr.Zero)
        {
            anywhere.Checked = false;
            tray.ShowBalloonTip(4000,"Flick","Mouse gestures unavailable. The strip still works.",ToolTipIcon.Warning);
        }
    }

    void StopHook()
    {
        consumeRightUp=consumeLeftUp=false;
        if (hook == IntPtr.Zero) return;
        UnhookWindowsHookEx(hook);
        hook = IntPtr.Zero;
        CancelChord();
    }

    bool Inside(Point p)
    {
        return target != IntPtr.Zero && GetForegroundWindow() == target &&
            (!Visible || !Bounds.Contains(p)) && GetAncestor(WindowFromPoint(p),2) == (shell==IntPtr.Zero?target:shell);
    }

    // Dispatch outside the mouse callback. Never send a stale command to another app.
    void QueueAction(Command command, bool context, bool windowsOnly=false)
    {
        if (command == Command.None && !context) return;
        int token = generation;
        IntPtr window = target;
        IntPtr surface=shell;
        Profile mapping=active;
        Point down=origin;
        BeginInvoke((Action)delegate {
            if(token!=generation || window!=target || surface!=shell || active!=mapping ||
                !anywhere.Checked || pause.Checked || menu.Visible)return;
            if(windowsOnly){
                Cycle(command==Command.Next?1:-1);
                return;
            }
            if(switching || GetForegroundWindow()!=window)return;
            if (!context) Run(command);
            else if (MouseButtons == MouseButtons.None && ModifierKeys==Keys.None)
            {
                Point here=Cursor.Position;
                if(!Inside(here) || Math.Max(Math.Abs(here.X-down.X),Math.Abs(here.Y-down.Y))>=12*scale)return;
                // Replay an ordinary right click. Ignore generated events in Filter.
                mouse_event(8,0,0,0,UIntPtr.Zero);
                mouse_event(16,0,0,0,UIntPtr.Zero);
            }
        });
    }

    IntPtr Filter(int code, IntPtr msg, IntPtr data)
    {
        int m = msg.ToInt32();
        if(code>=0 && m==MoveMessage && chord!=null && (Marshal.ReadInt32(data,12)&1)==0)
            chord.Move(Marshal.ReadInt32(data)-origin.X,Marshal.ReadInt32(data,4)-origin.Y,(int)(56*scale));
        if (code >= 0 && (m == RightDown || m == RightUp || m == LeftDown ||
            m == LeftUp || m == Wheel) && (Marshal.ReadInt32(data,12) & 1) == 0)
        {
            try
            {
                // Swallow releases only for presses we consumed, including
                // after Escape or a focus loss invalidates the active chord.
                bool paired=(m==RightUp && consumeRightUp) || (m==LeftUp && consumeLeftUp);
                if(m==RightDown || m==RightUp)consumeRightUp=false;
                if(m==LeftDown || m==LeftUp)consumeLeftUp=false;
                bool handled=HandleMouse(m,data);
                if(m==RightDown)consumeRightUp=handled;
                if(m==LeftDown)consumeLeftUp=handled;
                if(handled || paired)return (IntPtr)1;
            }
            catch (Exception) { CancelChord(); }
        }
        return CallNextHookEx(hook,code,msg,data);
    }

    bool HandleMouse(int m, IntPtr data)
    {
        if(CancelRequested())return false;
        if(switching){
            if(m==RightUp){
                chord=null;leftHeld=false;
                int captured=generation;
                BeginInvoke((Action)delegate{if(captured==generation)CommitSwitch();});
                return true;
            }
            if(m==Wheel && chord!=null){
                var direction=chord.Scroll((short)(Marshal.ReadInt32(data,8)>>16));
                QueueAction(direction,false,true);
                return true;
            }
            if(m==LeftUp && leftHeld){leftHeld=false;return true;}
            if(m==LeftDown || m==RightDown){CancelChord();return false;}
        }
        if (m != RightDown && chord == null) return false;
        if (pause.Checked || menu.Visible || !anywhere.Checked || GetForegroundWindow()!=target)
        {
            CancelChord();
            return false;
        }
        Point p = new Point(Marshal.ReadInt32(data),Marshal.ReadInt32(data,4));
        if (m == RightDown)
        {
            if (ModifierKeys != Keys.None || (MouseButtons & ~MouseButtons.Right)!=0 ||
                held != MouseButtons.None || !Inside(p)) return false;
            if(toast.Visible && toast.Bounds.Contains(p))return false;
            generation++;CancelSwitch();began=Environment.TickCount;fade=0;radar.Hide();radar.Points.Clear();toast.Hide();
            origin = p;
            gestures.Reset();
            chord = new Chord(options.WindowsFirst);
            if(clock.Interval!=16)clock.Interval=16;
            return true;
        }
        if (m == RightUp)
        {
            Chord finished = chord;
            chord = null;
            bool cancel = leftHeld || !Inside(p) || ModifierKeys != Keys.None;
            leftHeld = false;
            if(finished.Scrolled){
                int token=generation;
                BeginInvoke((Action)delegate{
                    if(token!=generation)return;
                    if(cancel && !finished.WindowMode)CancelSwitch();
                    else CommitSwitch();
                });
                return true;
            }
            if (!cancel)
            {
                int dx = p.X-origin.X, dy = p.Y-origin.Y;
                bool click = finished.IsClick(dx,dy,(int)(9*scale));
                QueueAction(finished.Finish(dx,dy,(int)(56*scale)),click);
            }
            return true;
        }
        if (m == Wheel)
        {
            if (!wheel.Checked) { CancelChord(); return false; }
            Command c = chord.Scroll((short)(Marshal.ReadInt32(data,8)>>16));
            if (Inside(p) && ModifierKeys==Keys.None) QueueAction(c,false,chord.WindowMode);
            return true;
        }
        if (m == LeftDown)
        {
            leftHeld = true;
            chord.Tap(Environment.TickCount,SystemInformation.DoubleClickTime);
        }
        if (m == LeftUp) leftHeld = false;
        return true;
    }
}
