using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed partial class Flick
{
    const int MoveMessage=0x200, LeftDown=0x201, LeftUp=0x202, RightDown=0x204, RightUp=0x205, Wheel=0x20A;
    const int MiddleDown=0x207, XDown=0x20B, HorizontalWheel=0x20E;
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
    bool stopHookPending;
    int generation;

    bool CancelRequested()
    {
        if((chord==null && !switching) || (GetAsyncKeyState((int)Keys.Escape) & 0x8001)==0)return false;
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
        stopHookPending = false;
        if (hook != IntPtr.Zero) return;
        callback = Filter;
        hook = SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
        if (hook == IntPtr.Zero)
        {
            anywhere.Checked = false;
            tray.ShowBalloonTip(4000,"Flick","Mouse gestures unavailable. The strip still works.",ToolTipIcon.Warning);
        }
    }

    void StopHook(bool force=false)
    {
        if (hook == IntPtr.Zero) return;
        CancelChord();
        if (!force && (consumeRightUp || consumeLeftUp))
        {
            stopHookPending = true;
            return;
        }
        UnhookWindowsHookEx(hook);
        hook = IntPtr.Zero;
        stopHookPending = consumeRightUp = consumeLeftUp = false;
    }

    bool Inside(Point p, bool foregroundVerified=false)
    {
        return target != IntPtr.Zero && (foregroundVerified || GetForegroundWindow() == target) &&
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
            if(switching || GetForegroundWindow()!=window || ModifierKeys!=Keys.None)return;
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

    void DispatchScrollSteps(int steps, bool windowsOnly)
    {
        if (steps == 0) return;
        int count = Math.Min(5, Math.Abs(steps));
        Command direction = steps > 0 ? Command.Previous : Command.Next;
        for (int i = 0; i < count; i++) QueueAction(direction, false, windowsOnly);
    }

    IntPtr Filter(int code, IntPtr msg, IntPtr data)
    {
        int m = msg.ToInt32();
        if (code >= 0 && ((m == MoveMessage && chord!=null && !switching) || m == RightDown || m == RightUp ||
            m == LeftDown || m == LeftUp || m == Wheel || m == MiddleDown ||
            m == XDown || m == HorizontalWheel) && (Marshal.ReadInt32(data,12) & 1) == 0)
        {
            try
            {
                // Swallow releases only for presses we consumed, including
                // after Escape or a focus loss invalidates the active chord.
                bool paired=(m==RightUp && consumeRightUp) || (m==LeftUp && consumeLeftUp);
                if(m==RightDown || m==RightUp)consumeRightUp=false;
                if(m==LeftDown || m==LeftUp)consumeLeftUp=false;
                bool handled=false;
                try { if(!stopHookPending) handled=HandleMouse(m,data); }
                catch (Exception) { CancelChord(); }
                if(m==RightDown)consumeRightUp=handled;
                if(m==LeftDown)consumeLeftUp=handled;
                if(stopHookPending && !consumeRightUp && !consumeLeftUp)StopHook();
                if(handled || paired)return (IntPtr)1;
            }
            catch (Exception) { CancelChord(); }
        }
        return CallNextHookEx(hook,code,msg,data);
    }

    bool HandleMouse(int m, IntPtr data)
    {
        if(CancelRequested())return false;
        // A tilt wheel or touchpad can emit horizontal events before or during
        // vertical scrolling. Swallow them while a right-hold or commit is active.
        if(m==HorizontalWheel){
            if(chord!=null || switching)return true;
            return false;
        }
        if(m==MiddleDown || m==XDown){
            // Never send Escape during commit-pending state after RightUp.
            if(switching && chord==null){CommitSwitch();return false;}
            if(chord!=null || switching)CancelChord();
            return false;
        }
        if(switching){
            if(m==RightUp){
                chord=null;leftHeld=false;
                int captured=generation;
                BeginInvoke((Action)delegate{if(captured==generation)CommitSwitch();});
                return true;
            }
            if(m==Wheel && chord!=null){
                if(!wheel.Checked){CancelChord();return false;}
                int steps=chord.ScrollSteps((short)(Marshal.ReadInt32(data,8)>>16));
                DispatchScrollSteps(steps,true);
                return true;
            }
            if(m==LeftUp && leftHeld){leftHeld=false;return true;}
            // Let a left-click on a window thumbnail commit/activate it instead of sending Escape.
            if(m==LeftDown){CommitSwitch();chord=null;leftHeld=false;return false;}
            if(m==RightDown){CommitSwitch();chord=null;leftHeld=false;return false;}
        }
        if (m != RightDown && chord == null) return false;
        if (pause.Checked || menu.Visible || !anywhere.Checked || GetForegroundWindow()!=target)
        {
            CancelChord();
            return false;
        }
        Point p = new Point(Marshal.ReadInt32(data),Marshal.ReadInt32(data,4));
        if (m == MoveMessage)
        {
            if (chord.Scrolled) return false;
            if (ModifierKeys != Keys.None) CancelChord();
            else chord.Move(p.X-origin.X,p.Y-origin.Y,(int)(options.DragThreshold*scale));
            return false;
        }
        if (m == RightDown)
        {
            if (ModifierKeys != Keys.None || (MouseButtons & ~MouseButtons.Right)!=0 ||
                held != MouseButtons.None || !Inside(p,true)) return false;
            if(toast.Visible && toast.Bounds.Contains(p))return false;
            generation++;CancelSwitch();began=Environment.TickCount;radar.Clear();toast.Hide();modeCue.Hide();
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
            bool cancel = leftHeld || !Inside(p,true) || ModifierKeys != Keys.None;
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
                QueueAction(finished.Finish(dx,dy,(int)(options.DragThreshold*scale)),click);
            }
            return true;
        }
        if (m == Wheel)
        {
            // The right press established ownership. A tab preview or popup
            // under the pointer must not terminate this hold. Focus is checked above.
            if (!wheel.Checked || ModifierKeys!=Keys.None) { CancelChord(); return false; }
            int steps = chord.ScrollSteps((short)(Marshal.ReadInt32(data,8)>>16));
            DispatchScrollSteps(steps,chord.WindowMode);
            return true;
        }
        if (m == LeftDown)
        {
            if (!Inside(p,true) || ModifierKeys!=Keys.None) { CancelChord(); return false; }
            leftHeld = true;
            chord.Tap(Environment.TickCount,SystemInformation.DoubleClickTime);
        }
        if (m == LeftUp) leftHeld = false;
        return true;
    }
}
