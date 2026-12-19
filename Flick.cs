using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.9.0.0")]
[assembly: System.Reflection.AssemblyProduct("Flick")]

sealed partial class Flick : Form
{
#if FLICK_SMOKE
    static IntPtr GetForegroundWindow(){return new IntPtr(42);}
#else
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
#endif
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Rectangle rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point point);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    static extern int GetClassName(IntPtr h, System.Text.StringBuilder name, int size);

    const int IdleInterval=64;
    readonly Timer clock = new Timer { Interval = IdleInterval };
    readonly Gestures gestures = new Gestures(Math.Min(SystemInformation.DoubleClickTime, 390));
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip{BackColor=Style.Surface,ForeColor=Style.Ink,Renderer=new DarkMenu()};
    readonly ToolStripMenuItem pause, close, wheel;
    IntPtr target, checkedWindow;
    int checkedPid;
    bool eligible, hover,fullAllowed;
    readonly System.Threading.EventWaitHandle reopen=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\Flick.Open.1");
    Pocket pocket;
    void OpenPocket(){
        if(pocket==null || pocket.IsDisposed)pocket=new Pocket();
        pocket.Show();pocket.Activate();
    }
    Point start;
    MouseButtons held;
    float scale = 1;

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
            return cp;
        }
    }

    ToolStripMenuItem Toggle(string label, bool initial)
    {
        var item = new ToolStripMenuItem(label) { Checked = initial, CheckOnClick = true };
        item.CheckedChanged += delegate { CancelGesture(); };
        menu.Items.Add(item);
        return item;
    }

    Flick()
    {
        Text = "Flick";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(21,24,38);
        StartPosition=FormStartPosition.Manual;
        Opacity=.92;
        menu.Items.Add("Flick    /    1.9.0").Enabled=false;
        menu.Items.Add("Pocket",null,delegate{BeginInvoke((Action)OpenPocket);});
        menu.Items.Add("Gesture settings",null,delegate{BeginInvoke((Action)OpenStudio);});
        menu.Items.Add(new ToolStripSeparator());
        pause=Toggle("Pause",false);
        anywhere=Toggle("Gestures anywhere",options.Anywhere);
        close=Toggle("Allow down / triple-click",options.Close);
        wheel=Toggle("Wheel gestures",options.Wheel);
        Setup();
        menu.Items.Add("Check for updates",null,delegate{CheckUpdates(true);});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Quit Flick",null,delegate { Application.Exit(); });
        tray.Text = "Flick 1.9.0 | Right-click for gestures";
        tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        tray.DoubleClick += delegate { OpenStudio(); };
        clock.Tick += Tick;
        CreateHandle();
        clock.Start();
    }

    bool checking;
    void CheckUpdates(bool manual)
    {
        if(checking)return;
        checking=true;
        var client=new System.Net.WebClient();
        client.Headers["User-Agent"]="Flick-Windows/1.9";
        client.DownloadStringCompleted+=delegate(object sender,System.Net.DownloadStringCompletedEventArgs args){
            checking=false;client.Dispose();if(IsDisposed)return;
            Version latest;
            if(args.Cancelled || args.Error!=null || !Version.TryParse(args.Result.Trim(),out latest)){
                if(manual)MessageBox.Show("GitHub is unavailable. Try again later.","Flick");return;
            }
            if(latest>new Version(Application.ProductVersion.Split('+')[0])){
                if(MessageBox.Show("Flick "+latest+" is available. Open the download page?","Flick",MessageBoxButtons.YesNo)==DialogResult.Yes)
                    Process.Start("https://github.com/justfsl50/flick#download");
            }else if(manual)MessageBox.Show("You have the latest version.","Flick");
        };
        client.DownloadStringAsync(new Uri("https://raw.githubusercontent.com/justfsl50/flick/main/VERSION"));
    }

    string lastApp="@shell";
    IntPtr observed;
    Profile suggested;
    // Observe focus separately from pointer routing. Crossing the taskbar
    // to open the tray should never replace the user's editing target.
    volatile int focusEpoch;
    void Observe(IntPtr h){
        if(h==observed || h==IntPtr.Zero)return;
        observed=h;int epoch=++focusEpoch;checkedWindow=IntPtr.Zero;
        var name=new System.Text.StringBuilder(100);
        GetClassName(h,name,name.Capacity);
        string cls=name.ToString();
        if(cls.StartsWith("Shell_"))return;
        int pid;GetWindowThreadProcessId(h,out pid);
        try{
            using(var process=Process.GetProcessById(pid)){
                string app=process.ProcessName;
                var p=options.Context(app,cls);
                if(p==null || app=="ShellExperienceHost" || app=="StartMenuExperienceHost")return;
                suggested=null;
                if(p.App=="@all" && p.Enabled && !pause.Checked){
                    var seed=Shortcuts.FromMenu(h,app,p);
                    suggested=Shortcuts.Complete(seed);
                    Func<bool> live=delegate{return focusEpoch==epoch && GetForegroundWindow()==h;};
                    Discovery.Request(h,pid,seed,live,delegate(Profile result){
                        BeginInvoke((Action)delegate{
                            int owner;GetWindowThreadProcessId(h,out owner);
                            if(!live() || owner!=pid || pause.Checked || chord!=null || switching ||
                               held!=MouseButtons.None || options.Resolve(app,cls)!=p)return;
                            suggested=result;checkedWindow=IntPtr.Zero;
                            if(studio!=null && !studio.IsDisposed && studio.Visible)studio.Follow(app,result);
                        });
                    });
                }
                lastApp=p.App=="@shell"?"@shell":app;
                if(studio!=null && !studio.IsDisposed && studio.Visible)studio.Follow(lastApp,suggested);
            }
        }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
    }
    IntPtr shell;
    readonly System.Text.StringBuilder shellName=new System.Text.StringBuilder(100);
    IntPtr ShellAt(Point point){
        var root=GetAncestor(WindowFromPoint(point),2);
        if(root==IntPtr.Zero)return IntPtr.Zero;
        if(root==checkedWindow && eligible && active!=null && active.App!="@shell")return IntPtr.Zero;
        if(GetClassName(root,shellName,shellName.Capacity)==0)return IntPtr.Zero;
        return Settings.IsShell(shellName.ToString())?root:IntPtr.Zero;
    }
    bool Match(IntPtr h)
    {
        if (h == IntPtr.Zero || IsIconic(h)) return false;
        int pid;
        GetWindowThreadProcessId(h,out pid);
        if (h == checkedWindow && pid == checkedPid) return eligible;
        checkedWindow = h;
        checkedPid = pid;
        eligible = false;
        var name = new System.Text.StringBuilder(100);
        GetClassName(h,name,name.Capacity);

        try
        {
            using (var p = Process.GetProcessById(pid))
                {
                    string app=p.ProcessName;
                    active=options.Resolve(app,name.ToString());
                    if(active!=null && active.App=="@all" && observed==h && suggested!=null && suggested.App==app)
                        active=suggested;
                    eligible=active!=null;
                    fullAllowed=eligible && Settings.AllowFullWindow(app,name.ToString(),active.UsesBrowser);
                }
        }
        catch (ArgumentException) {}
        catch (InvalidOperationException) {}
        catch (System.ComponentModel.Win32Exception) {}
        return eligible;
    }

    void CancelGesture()
    {
        ResetVisuals();
        CancelChord();
        gestures.Reset();
        held = MouseButtons.None;
        if (Capture) Capture = false;
        Invalidate();
    }

    Point idlePointer;
    int lastGeometry;
    void Tick(object sender, EventArgs args)
    {
        if(reopen.WaitOne(0)){OpenStudio();return;}
        if(CancelRequested())return;
        int interval=chord!=null || switching || held!=MouseButtons.None ? 16 :
                     pause.Checked ? 250 : Pill ? 32 : IdleInterval;
        if(clock.Interval!=interval)clock.Interval=interval;
        if(switching){
            if(pause.Checked || menu.Visible || SwitchExpired(consumeRightUp && chord!=null && chord.WindowMode,Environment.TickCount,lastSwitch))CancelChord();
            return;
        }
        IntPtr h = GetForegroundWindow();
        if(pause.Checked){observed=IntPtr.Zero;focusEpoch++;}else Observe(h);
        // Check focus every tick. Skip repeated window geometry and shell lookups
        // while stationary. Inside() still validates the actual target on press.
        var pointer=Cursor.Position;
        int now=Environment.TickCount;
        if(chord==null && h==target && h!=IntPtr.Zero && hook!=IntPtr.Zero &&
           !Pill && !pause.Checked && !menu.Visible && !radar.Visible &&
           !toast.Visible && !preview.Visible && held==MouseButtons.None &&
           checkedWindow!=IntPtr.Zero && pointer==idlePointer &&
           unchecked((uint)(now-lastGeometry))<500)return;
        idlePointer=pointer;lastGeometry=now;
        // Bind to the shell under the pointer, without giving it foreground focus.
        // Never route a desktop shortcut to an unrelated foreground application.
        var nextShell=anywhere.Checked && !pause.Checked && !menu.Visible && h!=IntPtr.Zero
            ?(chord==null?ShellAt(pointer):shell):IntPtr.Zero;
        if(shell!=nextShell){
            CancelGesture();Hide();shell=nextShell;checkedWindow=IntPtr.Zero;target=IntPtr.Zero;
        }
        if(shell!=IntPtr.Zero){
            if(target!=h)CancelGesture();
            target=h;active=options.Find("@shell");
            if(active==null || !active.Enabled){StopHook();Hide();return;}
            scale=Math.Max(1f,GetDpiForWindow(shell)/96f);
            area=Screen.FromPoint(chord==null?Cursor.Position:origin).Bounds;
            DrawGesture();StartHook();return;
        }
        Rectangle r;
        Point top = Point.Empty;
        if (pause.Checked || menu.Visible || !Match(h) || !GetClientRect(h,out r) ||
            !ClientToScreen(h,ref top) || r.Height < 250 || r.Width < 300 || (!fullAllowed &&
            new Rectangle(top,r.Size).Contains(Screen.FromHandle(h).Bounds)))
        {
            StopHook();
            if (target!=IntPtr.Zero || Visible) { CancelGesture(); Hide(); }
            target = IntPtr.Zero;
            return;
        }
        if (target != h) { CancelGesture(); target = h; }
        scale = Math.Max(1f, GetDpiForWindow(h)/96f);
        var nextArea=Rectangle.Intersect(new Rectangle(top,r.Size),Screen.FromHandle(h).Bounds);
        if(nextArea.Width<300 || nextArea.Height<250){StopHook();CancelGesture();Hide();target=IntPtr.Zero;return;}
        if(area!=nextArea){if(chord==null || !chord.Scrolled)CancelGesture();area=nextArea;}
        if(Pill){
            if(!dragging && Bounds!=Docked())Bounds=Docked();
            if(!Visible)Show();
        }else if(Visible)Hide();
        DrawGesture();
        if (anywhere.Checked) StartHook(); else StopHook();
        if (held == MouseButtons.None) Run(gestures.Expire(Environment.TickCount));
    }

    void Run(Command c)
    {
        if(active==null || c==Command.None)return;
        string keys=Profile.KeysFor(active.Map[(int)c]);
        if (keys == null || pause.Checked || menu.Visible ||
            (c == Command.Close && !close.Checked) || ModifierKeys != Keys.None ||
            target == IntPtr.Zero || GetForegroundWindow() != target || (shell==IntPtr.Zero && !Match(target))) return;
        if(shell!=IntPtr.Zero && !Profile.SystemAction(keys))return;
        try {
            if(Profile.SystemAction(keys)){ SystemGesture(keys); return; }
            if((c==Command.Previous || c==Command.Next) && active.UsesBrowser &&
               (keys=="^{PGUP}" || keys=="^{PGDN}")){
                // SendWait pumps messages while Ctrl is down. A nested wheel event
                // can see that synthetic Ctrl and abort its own gesture.
                SendTabStep(keys=="^{PGDN}");
            }else SendKeys.SendWait(keys);
            Feedback(c);
        }
        catch (Exception ex)
        {
            pause.Checked = true;
            tray.ShowBalloonTip(3500,"Flick paused",ex.Message,ToolTipIcon.Warning);
        }
    }

    protected override void WndProc(ref Message msg)
    {
        if (msg.Msg == 0x21) { msg.Result = (IntPtr)3; return; } // MA_NOACTIVATE
        if (msg.Msg == 0x20A && wheel.Checked && held == MouseButtons.None)
        {
            Run(gestures.Scroll((short)(msg.WParam.ToInt64() >> 16)));
            msg.Result = IntPtr.Zero;
            return;
        }
        base.WndProc(ref msg);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
        if (e.Button == MouseButtons.Right) gestures.Reset();
        initial=Cursor.Position;dragging=false;
        start = e.Location;
        held = e.Button;
        Capture = true;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (held != e.Button) return;
        held = MouseButtons.None;
        Capture = false;
        Invalidate();
        if(dragging){dragging=false;gestures.Reset();Snap(Cursor.Position);return;}
        int dx = e.X-start.X, dy = e.Y-start.Y;
        if (Math.Max(Math.Abs(dx),Math.Abs(dy)) < 7*scale)
        {
            if (e.Button == MouseButtons.Right) menu.Show(Cursor.Position);
            else Run(gestures.Tap(e.Location,Environment.TickCount,(int)(9*scale)));
            return;
        }
        gestures.Reset();
        Command c = Gestures.Drag(dx,dy,(int)(56*scale));
        if (e.Button == MouseButtons.Left) c = c == Command.Back ? Command.Forward : Command.None;
        Run(c);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int d=Math.Min(Width,Height);
        using(var path=Art.Round(ClientRectangle,d)){
            using(var b=new SolidBrush(Art.Panel))g.FillPath(b,path);
        }
        bool side=Height>Width;
        using(var b=new SolidBrush(hover ? Color.White:Art.Mint))
            for(int i=-1;i<=1;i++)g.FillEllipse(b,Width/2-2+(side?0:i*10),Height/2-2+(side?i*10:0),4,4);
    }
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if(Width>1 && Height>1){
            using(var path=Art.Round(ClientRectangle,Math.Min(Width,Height)))Region=new Region(path);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { CancelSwitch();reopen.Dispose();if(pocket!=null)pocket.Dispose();StopHook(true); radar.Dispose(); toast.Dispose(); preview.Dispose(); clock.Dispose(); tray.Visible = false; tray.Dispose(); menu.Dispose(); }
        base.Dispose(disposing);
    }

    [STAThread]
    static void Main()
    {
        bool first;
        using (var instance = new System.Threading.Mutex(true,@"Local\Flick.Brave.Gestures",out first))
        {
            SetProcessDpiAwarenessContext((IntPtr)(-4));
            Application.EnableVisualStyles();
            if (!first)
            {
                System.Threading.EventWaitHandle signal;
                if(System.Threading.EventWaitHandle.TryOpenExisting(@"Local\Flick.Open.1",out signal)){
                    using(signal)signal.Set();return;
                }
                using(var wait=new Form{Text="Flick 1.9",ClientSize=new Size(430,165),BackColor=Style.Paper,
                    FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,StartPosition=FormStartPosition.CenterScreen})
                using(var poll=new Timer{Interval=350})
                {
                    Style.Dark(wait);wait.Controls.Add(new Label{Text="Flick is already running",Font=Style.Font(19,true),ForeColor=Style.Ink,Bounds=new Rectangle(20,16,395,32)});
                    wait.Controls.Add(new Label{Text="Right-click the Flick tray icon and choose Quit Flick.\nThis window will switch to the new version automatically.",Font=Style.Font(14,false),ForeColor=Style.Muted,Bounds=new Rectangle(21,53,395,50)});
                    var cancel=new Chip{Text="Cancel",Bounds=new Rectangle(310,112,98,36),BackColor=Style.Paper};
                    cancel.Click+=delegate{wait.Close();};wait.Controls.Add(cancel);
                    poll.Tick+=delegate{
                        try{if(!instance.WaitOne(0))return;}catch(System.Threading.AbandonedMutexException){}
                        poll.Stop();wait.DialogResult=DialogResult.OK;
                    };
                    poll.Start();if(wait.ShowDialog()!=DialogResult.OK)return;
                }
            }
            using (var strip = new Flick()) { strip.BeginInvoke((Action)delegate{if(strip.options.CheckUpdates)strip.CheckUpdates(false);if(!strip.options.GuideSeen)strip.FirstRun();}); Application.Run(); }
        }
    }
}
