using System;
using System.Drawing;
using System.Windows.Forms;

sealed partial class Flick
{
#if FLICK_SMOKE
    Settings options=new Settings();
#else
    Settings options=Settings.Load();
#endif
    readonly Radar radar=new Radar();
    readonly Toast toast=new Toast();
    readonly Preview preview=new Preview();
    readonly ModeCue modeCue=new ModeCue();
    readonly ToolStripMenuItem[] choices=new ToolStripMenuItem[3];
    ToolStripMenuItem trailMenu, previewMenu, undoMenu;
    Profile active;
    Rectangle area;
    Studio studio;
    QuickAssign quickAssign;
    bool dragging, trayTipShown, applyingSettings;
    Point initial;
    int began,undoTime;
    IntPtr undoWindow;
    bool Pill {get{return options.Display==Mode.Floating || !anywhere.Checked;}}
    bool Save()
    {
#if !FLICK_SMOKE
        if(applyingSettings)return true;
        options.Close=close.Checked;options.Wheel=wheel.Checked;options.Anywhere=anywhere.Checked;
        try{options.Save();return true;}catch(Exception ex){
            tray.ShowBalloonTip(4000,"Cannot save settings",ex.Message,ToolTipIcon.Warning);
            return false;
        }
#else
        return true;
#endif
    }
    void SelectMode(Mode m)
    {
        options.Display=m;
        for(int i=0;i<3;i++)choices[i].Checked=i==(int)m;
        if(m!=Mode.Floating)anywhere.Checked=true;
        CancelGesture();Save();
    }
    void FirstRun(){
        bool openSettings=false;
        bool wasFirst=!options.GuideSeen;
        using(var guide=new Guide(options.WindowsFirst,options.DragThreshold,options.ShowSetupAtLaunch,true)){
            guide.TopMost=true;
            guide.Shown+=delegate{
                guide.BeginInvoke((Action)delegate{
                    if(!guide.IsDisposed){BringToFrontWindow(guide);guide.TopMost=false;}
                });
            };
            guide.ShowDialog();
            options.ShowSetupAtLaunch=guide.ShowAtLaunch;
            openSettings=guide.WantsSettings;
        }
        options.GuideSeen=true;Save();
        if(openSettings){
            OpenStudio();
        }else if(wasFirst && !trayTipShown){
            trayTipShown=true;
            tray.ShowBalloonTip(4000,"Flick is running in the system tray","Right-click the Flick icon for settings, or hold right-click + press E in any app to assign a key.",ToolTipIcon.Info);
        }
    }
    void OpenQuickAssign(string app, Profile prof, Command direction, Point anchor){
        if(quickAssign!=null && !quickAssign.IsDisposed){BringToFrontWindow(quickAssign);return;}
        CancelGesture();Hide();
        string targetApp=String.IsNullOrWhiteSpace(app)?lastApp:app;
        var screenBounds=Screen.FromPoint(anchor).WorkingArea;
        var form=quickAssign=new QuickAssign(options,targetApp,prof,direction,anchor,screenBounds);
        form.FormClosed+=delegate{
            quickAssign=null;
            if(form.Saved){
                Save();
                checkedWindow=observed=IntPtr.Zero;focusEpoch++;
            }
            if(form.OpenAllSettings)OpenStudio(form.TargetApp);
        };
        form.Show();BringToFrontWindow(form);
    }
    void OpenStudio(string initialApp=null)
    {
        if(studio!=null && !studio.IsDisposed){
            if(!String.IsNullOrEmpty(initialApp))studio.Follow(initialApp,suggested);
            BringToFrontWindow(studio);return;
        }
        CancelGesture();Hide();
        var copy=new Settings{
            Display=options.Display,
            Anywhere=anywhere.Checked,
            WindowsFirst=options.WindowsFirst,
            CheckUpdates=options.CheckUpdates,
            Trails=options.Trails,
            Preview=options.Preview,
            Undo=options.Undo,
            Close=close.Checked,
            Wheel=wheel.Checked,
            DragThreshold=options.DragThreshold,
            CompassDelayMs=options.CompassDelayMs,
            GuideSeen=options.GuideSeen,
            ShowSetupAtLaunch=options.ShowSetupAtLaunch,
            QuickAssignHotkey=options.QuickAssignHotkey,
            Theme=options.Theme,
            ExcludedApps=options.ExcludedApps==null?new string[0]:(string[])options.ExcludedApps.Clone()
        };
        copy.Profiles=new Profile[options.Profiles.Length];
        for(int i=0;i<options.Profiles.Length;i++){
            var p=options.Profiles[i];
            copy.Profiles[i]=p.Snapshot();
        }
        var form=studio=new Studio(copy);
        form.Follow(String.IsNullOrEmpty(initialApp)?lastApp:initialApp,suggested);
        form.OpenPocket=OpenPocket;
        form.CheckForUpdates=delegate{CheckUpdates(true);};
        form.OnThemeChanged=RefreshTheme;
        form.ActiveAppName=lastApp;
        form.QuickAssignHotkeyError=quickHotkeyError;
        form.FormClosed+=delegate{
            studio=null;
            if(form.Saved){
                copy.Anywhere=(copy.Display!=Mode.Floating) || anywhere.Checked;
                copy.Welcomed=true;
#if !FLICK_SMOKE
                try{
                    copy.Save();
                }catch(Exception ex){
                    tray.ShowBalloonTip(5000,"Cannot save settings","Previous settings were preserved. "+ex.Message,ToolTipIcon.Warning);
                    Style.SetTheme(options.Theme);RefreshTheme();
                    checkedWindow=observed=IntPtr.Zero;focusEpoch++;
                    return;
                }
#endif
                applyingSettings=true;
                try{
                    options.Profiles=copy.Profiles;
                    options.WindowsFirst=copy.WindowsFirst;
                    options.Trails=copy.Trails;
                    options.Preview=copy.Preview;
                    options.Undo=copy.Undo;
                    options.DragThreshold=copy.DragThreshold;
                    options.CompassDelayMs=copy.CompassDelayMs;
                    options.Welcomed=true;
                    options.CheckUpdates=copy.CheckUpdates;
                    options.ShowSetupAtLaunch=copy.ShowSetupAtLaunch;
                    options.ExcludedApps=copy.ExcludedApps==null?new string[0]:(string[])copy.ExcludedApps.Clone();
                    options.QuickAssignHotkey=copy.QuickAssignHotkey;
                    options.Theme=copy.Theme;
                    options.Display=copy.Display;
                    options.Anywhere=copy.Anywhere;
                    options.Close=copy.Close;
                    options.Wheel=copy.Wheel;
                    if(trailMenu!=null)trailMenu.Checked=copy.Trails;
                    if(previewMenu!=null)previewMenu.Checked=copy.Preview;
                    if(undoMenu!=null)undoMenu.Checked=copy.Undo;
                    close.Checked=copy.Close;
                    wheel.Checked=copy.Wheel;
                    for(int i=0;i<3;i++)choices[i].Checked=i==(int)copy.Display;
                    anywhere.Checked=copy.Anywhere;
                }finally{
                    applyingSettings=false;
                }
                Style.SetTheme(options.Theme);RefreshTheme();
                ApplyQuickAssignHotkey(options.QuickAssignHotkey);
                CancelGesture();
            }else{
                Style.SetTheme(options.Theme);RefreshTheme();
            }
            checkedWindow=observed=IntPtr.Zero;focusEpoch++;
        };
        form.Show();BringToFrontWindow(form);
    }
    void Setup()
    {
        var mode=new ToolStripMenuItem("Display");mode.DropDown.Renderer=new DarkMenu();mode.DropDown.BackColor=Style.Surface;
        menu.Items.Add(mode);
        foreach(Mode m in Enum.GetValues(typeof(Mode))){
            Mode selected=m;
            var item=new ToolStripMenuItem(m.ToString());
            choices[(int)m]=item;item.Checked=options.Display==m;
            item.Click+=delegate{SelectMode(selected);};mode.DropDownItems.Add(item);
        }
        trailMenu=Toggle("Gesture trail",options.Trails);
        trailMenu.CheckedChanged+=delegate{
            if(options.Trails==trailMenu.Checked)return;
            options.Trails=trailMenu.Checked;Save();
        };
        previewMenu=Toggle("Live tab preview",options.Preview);
        previewMenu.CheckedChanged+=delegate{
            if(options.Preview==previewMenu.Checked)return;
            options.Preview=previewMenu.Checked;Save();
        };
        undoMenu=Toggle("Undo notification",options.Undo);
        undoMenu.CheckedChanged+=delegate{
            if(options.Undo==undoMenu.Checked)return;
            options.Undo=undoMenu.Checked;Save();
        };
        anywhere.CheckedChanged+=delegate{
            if(applyingSettings)return;
            if(!anywhere.Checked)SelectMode(Mode.Floating);
            Save();
        };
        close.CheckedChanged+=delegate{Save();};wheel.CheckedChanged+=delegate{Save();};
        toast.Click+=delegate{
            toast.Hide();
            if(target==undoWindow && unchecked((uint)(Environment.TickCount-undoTime))<4500)Run(Command.Restore);
        };
    }
    void ResetVisuals()
    {
        SetCompassEditKey(false);
        CancelSwitch();radar.Clear();preview.Clear();toast.Hide();modeCue.Hide();dragging=false;
    }
    void Feedback(Command c)
    {
        if(active==null)return;
        if(c==Command.Close && options.Undo && options.Display!=Mode.Invisible &&
           active.UsesBrowser && active.Map[3]=="Ctrl+W" && active.Map[2]=="Ctrl+Shift+T"){
            undoWindow=target;undoTime=Environment.TickCount;
            int tw=(int)(244*scale),th=(int)(40*scale);
            toast.SetZoom(scale);
            toast.Bounds=new Rectangle(area.Left+(area.Width-tw)/2,area.Bottom-(int)(74*scale),tw,th);toast.Show();
        }
        if((c==Command.Previous || c==Command.Next) && options.Display!=Mode.Invisible && options.Preview && chord!=null)
            preview.RefreshTab(target,area,scale,active.UsesBrowser);
    }
    void DrawGesture()
    {
        if(toast.Visible && unchecked((uint)(Environment.TickCount-undoTime))>4500)toast.Hide();
        if(preview.Visible && !switching){
            if(chord==null)preview.Clear();else preview.RefreshTab(target,area,scale,active!=null && active.UsesBrowser);
        }
        if(options.Display==Mode.Invisible){if(modeCue.Visible)modeCue.Hide();SetCompassEditKey(false);return;}
        if(chord!=null && chord.ScrollReady && !switching && wheel.Checked && active!=null){
            bool willSwitchWindows=chord.Scrolled ? chord.WindowMode : !options.WindowsFirst;
            if(willSwitchWindows){
                modeCue.ShowCue(origin,area,scale,"Windows","Scroll to switch",false);
            }else{
                bool hasScroll=!String.IsNullOrEmpty(active.Map[6]) || !String.IsNullOrEmpty(active.Map[7]);
                if(hasScroll){
                    string title=active.UsesBrowser?"Tabs":"App items";
                    string detail=!String.IsNullOrEmpty(active.Map[7])?active.Label(Command.Next):active.Label(Command.Previous);
                    modeCue.ShowCue(origin,area,scale,title,detail,false);
                }else{
                    modeCue.ShowCue(origin,area,scale,"No scroll binding",active.Title,true);
                }
            }
        }else if(modeCue.Visible){
            modeCue.Hide();
        }
        if(chord==null || !chord.Plain){
            if(radar.Visible){SetCompassEditKey(false);radar.Clear();}
            return;
        }
        var p=Cursor.Position;
        if(!Inside(p)){SetCompassEditKey(false);radar.Clear();return;}
        if(!radar.Visible){
            if(!radar.Delay.Ready(generation,began,Environment.TickCount,origin,p,scale,options.CompassDelayMs))return;
            radar.Profile=active;radar.Zoom=Math.Min(scale,Math.Min(area.Width,area.Height)/170f);
            string appLabel=active!=null?active.Title:"";
            radar.HintText=String.IsNullOrEmpty(appLabel)||appLabel.Length>13?"E  \u00B7  Assign key":appLabel+"  \u00B7  E assign";
            int sizeW=Math.Min((int)(214*scale),area.Width);
            int extraH=(int)(34*radar.Zoom);
            int sizeH=Math.Min((int)(208*scale)+extraH,area.Height);
            int left=Math.Max(area.Left,Math.Min(area.Right-sizeW,origin.X-sizeW/2));
            int top=Math.Max(area.Top,Math.Min(area.Bottom-sizeH,origin.Y-(int)(104*scale)));
            radar.Bounds=new Rectangle(left,top,sizeW,sizeH);
            int r=(int)(85*radar.Zoom);
            int bottomPad=sizeH>=r*2+extraH?extraH:0;
            radar.Center=new Point(Math.Max(r,Math.Min(sizeW-r,origin.X-radar.Left)),Math.Max(r,Math.Min(sizeH-r-bottomPad,origin.Y-radar.Top)));
            radar.StartTrail(new Point(origin.X-radar.Left,origin.Y-radar.Top),options.Trails && Radar.WindowsAnimationsEnabled());
            radar.BeginReveal(Environment.TickCount,Radar.WindowsAnimationsEnabled());
        }
        int dx=p.X-origin.X,dy=p.Y-origin.Y;
        int threshold=(int)(options.DragThreshold*scale);
        var oldAction=radar.Selection;
        bool wasCancelling=radar.CancelOnRelease;
        radar.Selection=Gestures.Direction(dx,dy,threshold);
        radar.CancelOnRelease=chord.ReturnedToOrigin(dx,dy,threshold);
        bool moved=Math.Abs(dx)+Math.Abs(dy)>6 && radar.Track(new Point(p.X-radar.Left,p.Y-radar.Top));
        bool animating=radar.UpdateReveal(Environment.TickCount);
        if(!radar.Visible){radar.Show();SetCompassEditKey(true);radar.Present();}
        else if(moved || animating || wasCancelling!=radar.CancelOnRelease || oldAction!=radar.Selection)radar.Present();
    }
    Rectangle Docked()
    {
        int w=(int)(20*scale),len=Math.Min((int)(104*scale),Math.Min(area.Width,area.Height)/2);
        bool side=options.Edge<2;
        int x=side?(options.Edge==0?area.Left:area.Right-w):area.Left+(area.Width-len)*options.Offset/1000;
        int y=!side?(options.Edge==2?area.Top:area.Bottom-w):area.Top+(area.Height-len)*options.Offset/1000;
        return new Rectangle(x,y,side?w:len,side?len:w);
    }
    void Snap(Point p)
    {
        int[] distance={Math.Abs(p.X-area.Left),Math.Abs(area.Right-p.X),Math.Abs(p.Y-area.Top),Math.Abs(area.Bottom-p.Y)};
        int edge=0;for(int i=1;i<4;i++)if(distance[i]<distance[edge])edge=i;
        options.Edge=edge;
        var bounds=Docked();
        int v=edge<2?(p.Y-area.Top-bounds.Height/2)*1000/Math.Max(1,area.Height-bounds.Height):(p.X-area.Left-bounds.Width/2)*1000/Math.Max(1,area.Width-bounds.Width);
        options.Offset=Math.Max(0,Math.Min(1000,v));Bounds=Docked();Save();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if(held!=MouseButtons.Left)return;
        var p=Cursor.Position;
        if(!dragging && Math.Max(Math.Abs(p.X-initial.X),Math.Abs(p.Y-initial.Y))<7*scale)return;
        dragging=true;Location=new Point(p.X-start.X,p.Y-start.Y);
    }
}
