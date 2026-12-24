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
    bool dragging;
    Point initial;
    int began,undoTime;
    IntPtr undoWindow;
    bool Pill {get{return options.Display==Mode.Floating || !anywhere.Checked;}}
    void Save()
    {
#if !FLICK_SMOKE
        options.Close=close.Checked;options.Wheel=wheel.Checked;options.Anywhere=anywhere.Checked;
        try{options.Save();}catch(Exception ex){tray.ShowBalloonTip(4000,"Cannot save settings",ex.Message,ToolTipIcon.Warning);}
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
        // The walkthrough is self-contained. Return directly to the user's app.
        using(var guide=new Guide(options.WindowsFirst,options.DragThreshold)){
            guide.StartPosition=FormStartPosition.CenterScreen;
            guide.ShowDialog();
        }
        options.GuideSeen=true;Save();
    }
    void OpenStudio()
    {
        if(studio!=null && !studio.IsDisposed){studio.WindowState=FormWindowState.Normal;studio.Activate();return;}
        CancelGesture();Hide();
        var copy=new Settings{
            Display=options.Display,
            WindowsFirst=options.WindowsFirst,
            CheckUpdates=options.CheckUpdates,
            Trails=options.Trails,
            Preview=options.Preview,
            Undo=options.Undo,
            Close=close.Checked,
            Wheel=wheel.Checked,
            DragThreshold=options.DragThreshold,
            CompassDelayMs=options.CompassDelayMs
        };
        copy.Profiles=new Profile[options.Profiles.Length];
        for(int i=0;i<options.Profiles.Length;i++){
            var p=options.Profiles[i];
            copy.Profiles[i]=p.Snapshot();
        }
        var form=studio=new Studio(copy);
        form.Follow(lastApp,suggested);
        form.OpenPocket=OpenPocket;
        form.FormClosed+=delegate{
            if(form.Saved){
                options.Profiles=copy.Profiles;
                options.WindowsFirst=copy.WindowsFirst;
                options.Trails=copy.Trails;if(trailMenu!=null)trailMenu.Checked=copy.Trails;
                options.Preview=copy.Preview;if(previewMenu!=null)previewMenu.Checked=copy.Preview;
                options.Undo=copy.Undo;if(undoMenu!=null)undoMenu.Checked=copy.Undo;
                close.Checked=copy.Close;
                wheel.Checked=copy.Wheel;
                options.DragThreshold=copy.DragThreshold;
                options.CompassDelayMs=copy.CompassDelayMs;
                options.Welcomed=true;
                options.CheckUpdates=copy.CheckUpdates;
                SelectMode(copy.Display);
            }
            studio=null;checkedWindow=observed=IntPtr.Zero;focusEpoch++;
        };
        form.Show();form.Activate();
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
        CancelSwitch();radar.Clear();preview.Clear();toast.Hide();modeCue.Hide();dragging=false;
    }
    void Feedback(Command c)
    {
        if(c==Command.Close && options.Undo && options.Display!=Mode.Invisible &&
           active.UsesBrowser && active.Map[3]=="Ctrl+W" && active.Map[2]=="Ctrl+Shift+T"){
            undoWindow=target;undoTime=Environment.TickCount;
            int tw=(int)(244*scale),th=(int)(40*scale);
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
        if(options.Display==Mode.Invisible){if(modeCue.Visible)modeCue.Hide();return;}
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
            if(radar.Visible)radar.Clear();
            return;
        }
        var p=Cursor.Position;
        if(!Inside(p)){radar.Clear();return;}
        if(!radar.Visible){
            if(!radar.Delay.Ready(generation,began,Environment.TickCount,origin,p,scale,options.CompassDelayMs))return;
            radar.Profile=active;radar.Zoom=Math.Min(scale,Math.Min(area.Width,area.Height)/170f);
            int size=Math.Min((int)(208*scale),Math.Min(area.Width,area.Height));
            radar.Bounds=new Rectangle(Math.Max(area.Left,Math.Min(area.Right-size,origin.X-size/2)),Math.Max(area.Top,Math.Min(area.Bottom-size,origin.Y-size/2)),size,size);
            int r=(int)(85*radar.Zoom);
            radar.Center=new Point(Math.Max(r,Math.Min(size-r,origin.X-radar.Left)),Math.Max(r,Math.Min(size-r,origin.Y-radar.Top)));
            radar.StartTrail(new Point(origin.X-radar.Left,origin.Y-radar.Top),options.Trails && Radar.WindowsAnimationsEnabled());
        }
        int dx=p.X-origin.X,dy=p.Y-origin.Y;
        int threshold=(int)(options.DragThreshold*scale);
        var oldAction=radar.Selection;
        bool wasCancelling=radar.CancelOnRelease;
        radar.Selection=Gestures.Direction(dx,dy,threshold);
        radar.CancelOnRelease=chord.ReturnedToOrigin(dx,dy,threshold);
        bool moved=Math.Abs(dx)+Math.Abs(dy)>6 && radar.Track(new Point(p.X-radar.Left,p.Y-radar.Top));
        if(!radar.Visible){radar.Show();radar.Present();}
        else if(moved || wasCancelling!=radar.CancelOnRelease || oldAction!=radar.Selection)radar.Present();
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
