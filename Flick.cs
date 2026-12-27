using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Flick Gesture Control")]
[assembly: System.Reflection.AssemblyProduct("Flick Gesture Control")]
[assembly: System.Reflection.AssemblyDescription("Right-click mouse gestures and radial compass for Windows apps.")]
[assembly: System.Reflection.AssemblyCompany("Faisal Ansari")]
[assembly: System.Reflection.AssemblyCopyright("Copyright \u00A9 2026 Faisal Ansari")]
[assembly: System.Reflection.AssemblyVersion("1.10.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.10.0.0")]
[assembly: System.Resources.NeutralResourcesLanguage("en-US")]
[assembly: ComVisible(false)]

sealed partial class Flick : Form
{
#if FLICK_SMOKE
    static IntPtr GetForegroundWindow(){return new IntPtr(42);}
    internal static void BringToFrontWindow(Form f){if(f!=null && !f.IsDisposed){f.Activate();f.BringToFront();}}
#else
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int nCmdShow);
    internal static void BringToFrontWindow(Form f){
        if(f==null || f.IsDisposed)return;
        try {
            if(!f.IsHandleCreated)f.CreateControl();
            if(f.WindowState==FormWindowState.Minimized)ShowWindow(f.Handle,9); // SW_RESTORE
            bool wasTop=f.TopMost;
            f.TopMost=true;
            f.BringToFront();
            f.Activate();
            SetForegroundWindow(f.Handle);
            if(!wasTop)f.TopMost=false;
        } catch(Exception) {}
    }
#endif
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Rectangle rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point point);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    static extern int GetClassName(IntPtr h, System.Text.StringBuilder name, int size);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    const int WmHotkey=0x0312, QuickAssignHotKeyId=1, EditHotKeyId=2;
    const uint ModAlt=0x0001, ModControl=0x0002, ModNoRepeat=0x4000;
#if !FLICK_SMOKE
    bool quickHotkeyRegistered, editHotkeyRegistered;
#endif

    const int IdleInterval=64;
    readonly Timer clock = new Timer { Interval = IdleInterval };
    readonly Gestures gestures = new Gestures(Math.Min(SystemInformation.DoubleClickTime, 390));
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip{BackColor=Style.Surface,ForeColor=Style.Ink,Renderer=new DarkMenu()};
    readonly ToolStripMenuItem pause, close, wheel, assignItem, excludeItem, resumeItem;
    DateTime? pausedUntilUtc;
    string quickHotkeyError;
    string lastTrayText = "";
    bool lastTrayPaused;
    IntPtr target, checkedWindow;
    int checkedPid;
    bool eligible, hover,fullAllowed;
    readonly System.Threading.EventWaitHandle reopen=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\Flick.Open.1");
    Pocket pocket;
    void OpenPocket(){
        if(pocket==null || pocket.IsDisposed)pocket=new Pocket();
        pocket.Show();pocket.Activate();
    }
    internal static string FormatRemaining(TimeSpan left){
        if(left.TotalSeconds<=0)return "0m";
        if(left.TotalSeconds<60)return "<1m";
        int mins=(int)Math.Ceiling(left.TotalMinutes);
        if(mins<60)return mins+"m";
        int h=mins/60, m=mins%60;
        return m==0?h+"h":h+"h "+m+"m";
    }
    void SetTimedPause(int minutes){
        if(minutes<0){
            pausedUntilUtc=null;
            pause.Checked=false;
        }else if(minutes==0){
            pausedUntilUtc=null;
            pause.Checked=true;
        }else{
            pausedUntilUtc=DateTime.UtcNow.AddMinutes(minutes);
            pause.Checked=true;
        }
        CancelGesture();
        UpdateTrayStatus();
    }
    void CheckTimedPause(){
        if(!pausedUntilUtc.HasValue)return;
        if(!pause.Checked){pausedUntilUtc=null;UpdateTrayStatus();return;}
        if(DateTime.UtcNow>=pausedUntilUtc.Value){
            pausedUntilUtc=null;
            pause.Checked=false;
            CancelGesture();
        }
        UpdateTrayStatus();
    }
    void UpdateTrayStatus(){
        bool isPaused=pause.Checked;
        string tip;
        if(!isPaused){
            tip="Flick "+Settings.AppVersion+" \u2014 Right-click for options";
        }else if(pausedUntilUtc.HasValue){
            TimeSpan rem=pausedUntilUtc.Value-DateTime.UtcNow;
            tip="Flick \u2014 Paused ("+FormatRemaining(rem)+" left)";
        }else{
            tip="Flick \u2014 Paused until resumed";
        }
        if(tip.Length>63)tip=tip.Substring(0,63);
        if(isPaused!=lastTrayPaused){
            lastTrayPaused=isPaused;
            tray.Icon=isPaused?Style.AppIconPaused:Style.AppIcon;
        }
        if(tip!=lastTrayText){
            lastTrayText=tip;
            tray.Text=tip;
        }
    }
    void ApplyQuickAssignHotkey(string chord){
        quickHotkeyError=null;
#if !FLICK_SMOKE
        if(quickHotkeyRegistered && IsHandleCreated){
            UnregisterHotKey(Handle,QuickAssignHotKeyId);
            quickHotkeyRegistered=false;
        }
        if(String.IsNullOrWhiteSpace(chord))return;
        uint mods,vk;
        if(!Settings.ParseHotKey(chord,out mods,out vk)){
            quickHotkeyError="Invalid shortcut: "+chord;
            return;
        }
        if(!IsHandleCreated)return;
        quickHotkeyRegistered=RegisterHotKey(Handle,QuickAssignHotKeyId,mods|ModNoRepeat,vk);
        if(!quickHotkeyRegistered){
            quickHotkeyError=chord+" is already in use by another app.";
            try{tray.ShowBalloonTip(4000,"Flick shortcut conflict",quickHotkeyError+" Use Hold right-click + E or the tray menu.",ToolTipIcon.Warning);}catch(Exception){}
        }
#else
        if(!String.IsNullOrWhiteSpace(chord)){
            uint mods,vk;
            if(!Settings.ParseHotKey(chord,out mods,out vk))quickHotkeyError="Invalid shortcut: "+chord;
        }
#endif
    }
    void SetCompassEditKey(bool enabled){
#if !FLICK_SMOKE
        if(enabled==editHotkeyRegistered || !IsHandleCreated)return;
        if(enabled){
            editHotkeyRegistered=RegisterHotKey(Handle,EditHotKeyId,ModNoRepeat,(uint)Keys.E);
        }else{
            UnregisterHotKey(Handle,EditHotKeyId);
            editHotkeyRegistered=false;
        }
#endif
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

    internal void RefreshTheme()
    {
        BackColor = Style.Paper;
        menu.BackColor = Style.Surface;
        menu.ForeColor = Style.Ink;
        foreach (ToolStripItem item in menu.Items) {
            var mi = item as ToolStripMenuItem;
            if (mi != null && mi.HasDropDownItems) {
                mi.DropDown.BackColor = Style.Surface;
                mi.DropDown.ForeColor = Style.Ink;
            }
        }
        Invalidate();
        if (!preview.IsDisposed) { preview.BackColor = Style.Paper; preview.Invalidate(); }
        if (!modeCue.IsDisposed) { modeCue.BackColor = Style.Paper; modeCue.Invalidate(); }
        if (!toast.IsDisposed) { toast.BackColor = Style.Paper; toast.Invalidate(); }
        if (!radar.IsDisposed && radar.Visible) radar.Present();
        Style.RefreshOpenForms();
        if (studio != null && !studio.IsDisposed && !studio.Visible) studio.ApplyTheme();
        if (pocket != null && !pocket.IsDisposed && !pocket.Visible) pocket.ApplyTheme();
    }

    Flick()
    {
        Style.SetTheme(options.Theme);
        menu.BackColor = Style.Surface;
        menu.ForeColor = Style.Ink;
        Text = "Flick";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Style.Paper;
        StartPosition=FormStartPosition.Manual;
        Opacity=.95;
        menu.Items.Add("Flick   "+Settings.AppVersion).Enabled=false;
        assignItem=new ToolStripMenuItem("Assign key\u2026",null,delegate{
            var app=lastApp;var prof=suggested??active;var pt=Cursor.Position;
            BeginInvoke((Action)delegate{OpenQuickAssign(app,prof,Command.Open,pt);});
        });
        menu.Items.Add(assignItem);
        excludeItem=new ToolStripMenuItem("Disable Flick in this app",null,delegate{
            string app=Settings.NormalizeAppName(lastApp);
            if(app.Length==0 || app.StartsWith("@") || Settings.Blocked(app))return;
            bool wasExcluded=options.IsUserExcluded(app);
            if(wasExcluded)options.RemoveExcluded(app);
            else options.AddExcluded(app);
            if(!Save()){
                if(wasExcluded)options.AddExcluded(app);
                else options.RemoveExcluded(app);
                return;
            }
            CancelGesture();
            checkedWindow=observed=IntPtr.Zero;focusEpoch++;
        });
        menu.Items.Add(excludeItem);
        menu.Items.Add("Gesture settings",null,delegate{BeginInvoke((Action)delegate{OpenStudio();});});
        menu.Items.Add("Quick setup",null,delegate{BeginInvoke((Action)FirstRun);});
        menu.Items.Add("Pocket",null,delegate{BeginInvoke((Action)OpenPocket);});
        menu.Items.Add(new ToolStripSeparator());
        pause=Toggle("Pause gestures",false);
        pause.CheckedChanged+=delegate{
            if(!pause.Checked){pausedUntilUtc=null;if(clock.Interval>IdleInterval)clock.Interval=IdleInterval;}
            UpdateTrayStatus();
        };
        var pauseFor=new ToolStripMenuItem("Pause for");
        pauseFor.DropDown.Renderer=new DarkMenu();
        pauseFor.DropDown.BackColor=Style.Surface;
        pauseFor.DropDownItems.Add("15 minutes",null,delegate{SetTimedPause(15);});
        pauseFor.DropDownItems.Add("1 hour",null,delegate{SetTimedPause(60);});
        pauseFor.DropDownItems.Add("Until resumed",null,delegate{SetTimedPause(0);});
        pauseFor.DropDownItems.Add(new ToolStripSeparator());
        resumeItem=new ToolStripMenuItem("Resume now",null,delegate{SetTimedPause(-1);});
        pauseFor.DropDownItems.Add(resumeItem);
        menu.Items.Add(pauseFor);
        anywhere=Toggle("Gestures anywhere",options.Anywhere);
        close=Toggle("Allow down / triple-click",options.Close);
        wheel=Toggle("Wheel gestures",options.Wheel);
        Setup();
        if(!Settings.IsStoreBuild)
            menu.Items.Add("Check for updates",null,delegate{CheckUpdates(true);});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Quit Flick",null,delegate { Application.Exit(); });
        menu.Opening+=delegate{
            CheckTimedPause();
            var cur=options.Find(lastApp);
            string label=cur!=null?cur.Title:(String.IsNullOrEmpty(lastApp)||lastApp.StartsWith("@")?"this app":Profile.Defaults(lastApp).Title);
            string hk=String.IsNullOrWhiteSpace(options.QuickAssignHotkey)?"":"   "+options.QuickAssignHotkey;
            assignItem.Text="Assign key for "+label+"\u2026"+hk;
            string norm=Settings.NormalizeAppName(lastApp);
            bool canExclude=norm.Length>0 && !norm.StartsWith("@") && !Settings.Blocked(norm);
            excludeItem.Visible=canExclude;
            if(canExclude){
                excludeItem.Text=options.IsUserExcluded(norm)?"Re-enable Flick in "+label:"Disable Flick in "+label;
            }
            resumeItem.Enabled=pause.Checked;
        };
        tray.Icon = Style.AppIcon;
        UpdateTrayStatus();
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        tray.DoubleClick += delegate { OpenStudio(); };
        HookSystemSafety();
        clock.Tick += Tick;
        CreateHandle();
        ApplyQuickAssignHotkey(options.QuickAssignHotkey);
        clock.Start();
    }

#if !FLICK_STORE
    bool checking;
#endif
    void CheckUpdates(bool manual)
    {
#if !FLICK_STORE
        if(Settings.IsStoreBuild || checking)return;
        checking=true;
        try { System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072; } catch(Exception) {}
        var client=new System.Net.WebClient();
        client.Headers["User-Agent"]="Flick-Windows/"+Settings.AppVersion;
        client.DownloadStringCompleted+=delegate(object sender,System.Net.DownloadStringCompletedEventArgs args){
            checking=false;client.Dispose();if(IsDisposed)return;
            Version latest;
            string body=args.Cancelled || args.Error!=null || args.Result==null ? null : args.Result.Trim();
            if(body==null || !Version.TryParse(body,out latest)){
                if(manual)MessageBox.Show("GitHub is unavailable. Try again later.","Flick");return;
            }
            if(latest>new Version(Settings.AppVersion)){
                if(MessageBox.Show("Flick "+latest+" is available. Open the download page?","Flick",MessageBoxButtons.YesNo)==DialogResult.Yes)
                    Process.Start("https://github.com/justfsl50/flick#download");
            }else if(manual)MessageBox.Show("You have the latest version.","Flick");
        };
        try{
            client.DownloadStringAsync(new Uri("https://raw.githubusercontent.com/justfsl50/flick/main/VERSION"));
        }catch(Exception){
            checking=false;client.Dispose();
            if(manual)MessageBox.Show("GitHub is unavailable. Try again later.","Flick");
        }
#endif
    }

    string lastApp="@shell";
    IntPtr observed;
    Profile suggested;
    readonly System.Text.StringBuilder windowClass=new System.Text.StringBuilder(100);
    // Observe focus separately from pointer routing. Crossing the taskbar
    // to open the tray should never replace the user's editing target.
    volatile int focusEpoch;
    IntPtr lastShellObserved;
    void Observe(IntPtr h){
        if(h==observed || h==lastShellObserved || h==IntPtr.Zero)return;
        windowClass.Length=0;
        GetClassName(h,windowClass,windowClass.Capacity);
        string cls=windowClass.ToString();
        if(cls.StartsWith("Shell_")){lastShellObserved=h;return;}
        lastShellObserved=IntPtr.Zero;
        observed=h;int epoch=++focusEpoch;checkedWindow=IntPtr.Zero;
        int pid;GetWindowThreadProcessId(h,out pid);
        try{
            using(var process=Process.GetProcessById(pid)){
                string app=process.ProcessName;
                if(options.IsUserExcluded(app)){
                    lastApp=app;suggested=null;return;
                }
                var p=options.Context(app,cls);
                if(p==null || app=="ShellExperienceHost" || app=="StartMenuExperienceHost")return;
                suggested=null;
                if(p.App=="@all" && p.Enabled && !pause.Checked){
                    var baseSeed=InstalledApps.SuggestTemplate(app,app);
                    var seed=Shortcuts.FromMenu(h,app,baseSeed);
                    suggested=Shortcuts.Complete(seed);
                    Func<bool> live=delegate{return focusEpoch==epoch && GetForegroundWindow()==h;};
                    Discovery.Request(h,pid,seed,live,delegate(Profile result){
                        if(!IsHandleCreated || IsDisposed)return;
                        BeginInvoke((Action)delegate{
                            if(IsDisposed)return;
                            int owner;GetWindowThreadProcessId(h,out owner);
                            if(!live() || owner!=pid || pause.Checked || chord!=null || switching ||
                               held!=MouseButtons.None || options.Resolve(app,cls)!=p)return;
                            suggested=result;checkedWindow=IntPtr.Zero;
                            if(studio!=null && !studio.IsDisposed && studio.Visible)studio.Follow(app,result);
                        });
                    });
                }else if(p.App!="@shell" && p.Enabled && !pause.Checked && p.IsDefaultMap() && KeymapSync.Supports(p.App)){
                    var synced=p.Snapshot();
                    if(KeymapSync.HasCached(synced.App)){
                        if(KeymapSync.TryApplyCached(synced))suggested=synced;
                    }else{
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate{
                            bool changed=KeymapSync.ApplyForApp(synced);
                            if(!changed || !IsHandleCreated || IsDisposed)return;
                            try{
                                BeginInvoke((Action)delegate{
                                    if(IsDisposed || focusEpoch!=epoch || GetForegroundWindow()!=h ||
                                       pause.Checked || chord!=null || switching || held!=MouseButtons.None)return;
                                    suggested=synced;checkedWindow=IntPtr.Zero;
                                    if(studio!=null && !studio.IsDisposed && studio.Visible)studio.Follow(app,synced);
                                });
                            }catch(InvalidOperationException){}
                        });
                    }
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
        shellName.Length=0;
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
        windowClass.Length=0;
        GetClassName(h,windowClass,windowClass.Capacity);
        string cls=windowClass.ToString();

        try
        {
            using (var p = Process.GetProcessById(pid))
                {
                    string app=p.ProcessName;
                    active=options.Resolve(app,cls);
                    if(active!=null && observed==h && suggested!=null && String.Equals(suggested.App,app,StringComparison.OrdinalIgnoreCase) &&
                       (active.App=="@all" || active.IsDefaultMap()))
                        active=suggested;
                    eligible=active!=null;
                    fullAllowed=eligible && Settings.AllowFullWindow(app,cls,active.UsesBrowser);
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
    int lastGeometry, lastIdleEpoch = -1;
    IntPtr lastIdleFg, lastIdleChecked;
    void Tick(object sender, EventArgs args)
    {
        if(reopen.WaitOne(0)){OpenStudio();return;}
        CheckTimedPause();
        if(CancelRequested())return;
        int interval=chord!=null || switching || held!=MouseButtons.None ? 16 :
                     pause.Checked ? (pausedUntilUtc.HasValue ? 1000 : 5000) : Pill ? 32 : IdleInterval;
        if(clock.Interval!=interval)clock.Interval=interval;
        if(switching){
            if(pause.Checked || menu.Visible || SwitchExpired(consumeRightUp && chord!=null && chord.WindowMode,Environment.TickCount,lastSwitch))CancelChord();
            return;
        }
        IntPtr h = GetForegroundWindow();
        if(pause.Checked){observed=IntPtr.Zero;lastShellObserved=IntPtr.Zero;focusEpoch++;}else Observe(h);
        // Check focus every tick. Skip repeated window geometry and shell lookups
        // while stationary. Inside() still validates the actual target on press.
        var pointer=Cursor.Position;
        int now=Environment.TickCount;
        if(chord==null && h==lastIdleFg && focusEpoch==lastIdleEpoch && checkedWindow==lastIdleChecked &&
           !Pill && !pause.Checked && !menu.Visible && !radar.Visible &&
           !toast.Visible && !preview.Visible && !modeCue.Visible &&
           held==MouseButtons.None && pointer==idlePointer &&
           unchecked((uint)(now-lastGeometry))<500)return;
        lastIdleFg=h;lastIdleEpoch=focusEpoch;lastIdleChecked=checkedWindow;idlePointer=pointer;lastGeometry=now;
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
            !ClientToScreen(h,ref top) || r.Height < 250 || r.Width < 300)
        {
            StopHook();
            if (target!=IntPtr.Zero || Visible) { CancelGesture(); Hide(); }
            target = IntPtr.Zero;
            return;
        }
        var screenBounds = Screen.FromHandle(h).Bounds;
        var winRect = new Rectangle(top,r.Size);
        if (!fullAllowed && winRect.Contains(screenBounds))
        {
            StopHook();
            if (target!=IntPtr.Zero || Visible) { CancelGesture(); Hide(); }
            target = IntPtr.Zero;
            return;
        }
        if (target != h) { CancelGesture(); target = h; }
        scale = Math.Max(1f, GetDpiForWindow(h)/96f);
        var nextArea=Rectangle.Intersect(winRect,screenBounds);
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
        string raw=active.Map[(int)c];
        string keys=Profile.KeysFor(raw);
        if (keys == null || pause.Checked || menu.Visible ||
            (c == Command.Close && !close.Checked) || ModifierKeys != Keys.None ||
            target == IntPtr.Zero || GetForegroundWindow() != target || (shell==IntPtr.Zero && !Match(target))) return;
        if(shell!=IntPtr.Zero && !Profile.SystemAction(keys))return;
        try {
            if(Profile.SystemAction(keys)){ SystemGesture(keys); return; }
            if(c==Command.Previous || c==Command.Next){
                // SendWait pumps messages while Ctrl/Alt/Shift is down. A nested wheel
                // event can see that synthetic modifier and abort the gesture or zoom the app.
                if(TrySendChord(raw)){ Feedback(c); return; }
                return;
            }
            SendKeys.SendWait(keys);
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
        if (msg.Msg == WmHotkey)
        {
            int id = msg.WParam.ToInt32();
            if (id == EditHotKeyId && radar.Visible)
            {
                string app = lastApp;
                Profile prof = active ?? suggested;
                Command dir = radar.Selection == Command.None ? Command.Open : radar.Selection;
                Point pt = origin;
                CancelGesture();
                BeginInvoke((Action)delegate { OpenQuickAssign(app, prof, dir, pt); });
                msg.Result = IntPtr.Zero;
                return;
            }
            if (id == QuickAssignHotKeyId)
            {
                string app = lastApp;
                Profile prof = suggested ?? active;
                Point pt = Cursor.Position;
                BeginInvoke((Action)delegate { OpenQuickAssign(app, prof, Command.Open, pt); });
                msg.Result = IntPtr.Zero;
                return;
            }
        }
        if (msg.Msg == 0x20A && wheel.Checked && held == MouseButtons.None)
        {
            int steps = gestures.ScrollSteps((short)(msg.WParam.ToInt64() >> 16));
            int count = Math.Min(5, Math.Abs(steps));
            Command dir = steps > 0 ? Command.Previous : Command.Next;
            for (int i = 0; i < count; i++) Run(dir);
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
        Command c = Gestures.Drag(dx,dy,(int)(options.DragThreshold*scale));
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
        Style.FillAndStroke(g,new Rectangle(0,0,Width-1,Height-1),d,hover?Style.Elevated:Style.Surface,hover?Style.AccentBorder:Style.Edge,1f);
        bool side=Height>Width;
        float dot=Math.Max(3.5f,4f*scale);
        float step=10f*scale;
        using(var b=new SolidBrush(hover?Style.Accent:Style.Muted))
            for(int i=-1;i<=1;i++)g.FillEllipse(b,(Width-dot)/2f+(side?0:i*step),(Height-dot)/2f+(side?i*step:0),dot,dot);
    }
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if(Width>1 && Height>1){
            using(var path=Art.Round(ClientRectangle,Math.Min(Width,Height))){
                var old=Region;
                Region=new Region(path);
                if(old!=null)old.Dispose();
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) {
            SetCompassEditKey(false);
#if !FLICK_SMOKE
            if(quickHotkeyRegistered && IsHandleCreated){UnregisterHotKey(Handle,QuickAssignHotKeyId);quickHotkeyRegistered=false;}
#endif
            UnhookSystemSafety();
            CancelSwitch();
            reopen.Dispose();
            if(studio!=null && !studio.IsDisposed)studio.Dispose();
            if(quickAssign!=null && !quickAssign.IsDisposed)quickAssign.Dispose();
            if(pocket!=null && !pocket.IsDisposed)pocket.Dispose();
            StopHook(true);
            radar.Dispose();
            toast.Dispose();
            preview.Dispose();
            modeCue.Dispose();
            clock.Dispose();
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
        }
        base.Dispose(disposing);
    }

    [STAThread]
    static void Main(string[] args)
    {
        bool forceSetup = false;
        bool backgroundOnly = false;
        if (args != null) {
            foreach (string a in args) {
                if (String.Equals(a, "--setup", StringComparison.OrdinalIgnoreCase)) forceSetup = true;
                else if (String.Equals(a, "--background", StringComparison.OrdinalIgnoreCase) || String.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase)) backgroundOnly = true;
            }
        }
        bool first;
        using (var instance = new System.Threading.Mutex(true,@"Local\Flick.Brave.Gestures",out first))
        {
            try { SetProcessDpiAwarenessContext((IntPtr)(-4)); } catch (EntryPointNotFoundException) { }
            Application.EnableVisualStyles();
            Style.SetTheme(ThemeMode.System);
            if (!first)
            {
                System.Threading.EventWaitHandle signal;
                if(System.Threading.EventWaitHandle.TryOpenExisting(@"Local\Flick.Open.1",out signal)){
                    using(signal)signal.Set();return;
                }
                using(var wait=new Form{Text="Flick "+Settings.AppVersion,ClientSize=new Size(430,165),BackColor=Style.Paper,
                    FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,StartPosition=FormStartPosition.CenterScreen})
                using(var poll=new Timer{Interval=350})
                {
                    Style.Dark(wait);wait.Controls.Add(new Label{Text="Flick is already running",Font=Style.Font(17,true),ForeColor=Style.Ink,Bounds=new Rectangle(22,18,390,30)});
                    wait.Controls.Add(new Label{Text="Quit the running instance from the tray icon.\nThis window will switch to the new version automatically.",Font=Style.Font(12.5f,false),ForeColor=Style.Muted,Bounds=new Rectangle(22,52,390,46)});
                    var cancel=new Chip{Text="Cancel",Bounds=new Rectangle(312,112,96,34),BackColor=Style.Paper};
                    cancel.Click+=delegate{wait.Close();};wait.Controls.Add(cancel);
                    poll.Tick+=delegate{
                        try{if(!instance.WaitOne(0))return;}catch(System.Threading.AbandonedMutexException){}
                        poll.Stop();wait.DialogResult=DialogResult.OK;
                    };
                    poll.Start();if(wait.ShowDialog()!=DialogResult.OK)return;
                }
            }
            bool fromInstaller = Settings.ConsumeInstallerSetupFlag();
            using (var strip = new Flick()) {
                strip.BeginInvoke((Action)delegate{
                    if(!Settings.IsStoreBuild && strip.options.CheckUpdates)strip.CheckUpdates(false);
                    if(forceSetup || fromInstaller || !strip.options.GuideSeen || strip.options.ShowSetupAtLaunch)strip.FirstRun();
                    else if(!backgroundOnly)strip.OpenStudio();
                });
                Application.Run();
            }
        }
    }
}
