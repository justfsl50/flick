using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class Studio : Form
{
    readonly Settings options;
    readonly Switch enabled=new Switch();
    int page,section;
    readonly Chip[] nav=new Chip[5], tabs=new Chip[3];
    readonly CheckBox updates=new CheckBox();
    readonly CheckBox trail=new CheckBox();
    readonly Panel scrollOrder=new Panel();
    readonly Label plainScroll=new Label(), tappedScroll=new Label();
    static readonly int[][] groups={new[]{1,3,4,5},new[]{2,8,9,10},new[]{6,7}};
    static readonly Color rail=Color.FromArgb(14,15,18);
    Profile inherited;
    readonly Chip[] modes=new Chip[3];
    readonly TextBox[] boxes=new TextBox[11];
    readonly Pad pad=new Pad();
    Chord demo;
    Point start;
    Command highlight;
    Profile current;
    string message="Hold the right button and move here";
    int previous=-1;
    public bool Saved;
    public Action OpenPocket;
    readonly Chip reset=new Chip();
    readonly Row[] rows=new Row[11];
    internal void Page(int value,int group=0,int active=0){
        page=value;section=group;
        demo=null;pad.Capture=false;highlight=Command.None;message="Hold the right button and move here";
        for(int i=0;i<3;i++){
            nav[i].Chosen=i==page;nav[i].Invalidate();
            tabs[i].Visible=page==0;tabs[i].Chosen=i==section;tabs[i].Invalidate();
            modes[i].Visible=page==2;
        }
        for(int i=1;i<=10;i++){
            int rank=Array.IndexOf(groups[section],i);
            var r=rows[i];r.Visible=page==0 && rank>=0;
            if(rank>=0)r.Top=193+rank*61;
            r.SetEditing(i==active);
            r.Invalidate();
        }
        scrollOrder.Visible=plainScroll.Visible=tappedScroll.Visible=trail.Visible=updates.Visible=page==2;
        enabled.Visible=reset.Visible=page==0;
        pad.Visible=page==1;pad.Invalidate();Invalidate();
    }
    void Edit(int id){
        Page(0,id==6||id==7?2:Array.IndexOf(groups[0],id)>=0?0:1,id);
        var box=boxes[id];box.Focus();box.SelectAll();
        if(box.ReadOnly)box.ContextMenuStrip.Show(box,0,box.Height);
    }
    void RefreshWheel(){
        const string windows="Switch windows";
        const string app="Switch tabs, chats or other app items";
        plainScroll.Text="Hold right and scroll: "+(options.WindowsFirst?windows:app);
        tappedScroll.Text="Hold right, tap left, then scroll: "+(options.WindowsFirst?app:windows);
        pad.Invalidate();Invalidate();
    }
    static readonly string[] names={"","Up","Upper left","Down","Left","Right","Scroll up","Scroll down","Upper right","Lower left","Lower right"};
    static readonly string[] hints={"Pause while holding right to see actions.","Drag the floating handle to any edge.","Gestures work with all overlays hidden."};
    void Place(Control c,int x,int y,int w,int h,string label){
        c.Bounds=new Rectangle(x,y,w,h);c.Text=label;c.BackColor=Style.Paper;Controls.Add(c);
    }
    void Group(Chip[] chips,int left,int top,int width,string[] labels,Action<int> action){
        for(int i=0;i<3;i++){
            int index=i;
            var b=chips[i]=new Chip{Segment=true};
            Place(b,left+width*i,top,width,34,labels[i]);b.BackColor=Style.Gray;
            b.Click+=delegate{action(index);};
        }
    }
    void SelectGroup(Chip[] chips,int index){
        for(int i=0;i<3;i++){chips[i].Chosen=i==index;chips[i].Invalidate();}
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Style.Paper);
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using(var brush=new SolidBrush(rail))g.FillRectangle(brush,0,0,196,Height);
        g.DrawIcon(Icon,new Rectangle(25,28,30,30));
        Style.Label(g,"Flick",new Rectangle(64,18,108,48),26,Style.Ink,true);
        Style.Label(g,"Version 1.9",new Rectangle(30,523,145,34),14,Style.Muted);
        using(var pen=new Pen(Style.Gray)){g.DrawLine(pen,196,0,196,Height);g.DrawLine(pen,232,495,774,495);g.DrawLine(pen,25,239,170,239);}
        if(current==null)return;
        string title=page==0?current.Title:page==1?"Practice":"Preferences";
        Style.Label(g,title,new Rectangle(232,26,435,50),31,Style.Ink,true);
        string source="Switch apps to see what each gesture does.";
        if(inherited!=null && previous<0 && !current.UsesBrowser)
            source=Array.TrueForAll(current.Map,String.IsNullOrEmpty)?"No app commands detected. Window switching still works.":"Shortcuts detected in this window.";
        if(!enabled.Checked)source="Gestures are paused for this app.";
        string subtitle=page==0?source:page==1?"Try a gesture in "+current.Title+". No shortcuts will run.":"These choices apply across apps.";
        Style.Label(g,subtitle,new Rectangle(233,77,544,32),17,Style.Muted);
        if(page==0){
            Style.Fill(g,new Rectangle(234,131,540,44),16,Style.Surface);
            string help=section==0?"Hold right and drag.":
                section==1?"Hold right and drag toward a corner.":options.WindowsFirst?"Hold right, click left once, then scroll.":"Hold right and scroll.";
            if(section!=2 && Array.TrueForAll(groups[section],i=>String.IsNullOrEmpty(current.Map[i])))
                help=options.WindowsFirst?"Hold right and scroll to switch windows.":"Hold right, tap left, then scroll to switch windows.";
            Style.Label(g,help,new Rectangle(234,442,547,42),16,Style.Muted);
            if(section==2){
                Style.Label(g,"Switch windows",new Rectangle(242,338,265,35),18,Style.Ink,true);
                Style.Label(g,options.WindowsFirst?"Hold right and scroll.":"Hold right, click left once, then scroll.",new Rectangle(242,377,520,37),17,Style.Muted);
            }
        }else if(page==2){
            Style.Label(g,"Gesture display",new Rectangle(233,116,540,30),18,Style.Ink,true);
            Style.Fill(g,new Rectangle(234,151,540,44),16,Style.Surface);
            Style.Label(g,hints[(int)options.Display],new Rectangle(233,194,542,30),16,Style.Muted);
            Style.Label(g,"Scroll order",new Rectangle(233,266,540,30),18,Style.Ink,true);
            using(var pen=new Pen(Style.Gray))g.DrawLine(pen,236,418,773,418);
        }else{
            Style.Label(g,"Hold right. Click left twice for Up or three times for Down.",new Rectangle(232,445,555,38),15,Style.Muted);
        }
    }
    public Studio(Settings settings){
        Style.Dark(this);options=settings;Text="Flick 1.9.1   /   Mouse gestures";BackColor=Style.Paper;Font=Style.Font(16,false);DoubleBuffered=true;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(812,576);
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        string[] links={"Gestures","Practice","Preferences","Pocket","Quick start"};
        for(int j=0;j<5;j++){
            int n=j;var button=nav[n]=new Chip{Nav=n};
            Place(button,14,n<3?88+n*46:258+(n-3)*46,168,42,links[n]);button.BackColor=rail;
            button.Click+=delegate{if(n<3)Page(n);else if(n==3){if(OpenPocket!=null)OpenPocket();}else ShowGuide();};
        }
        Group(tabs,237,136,178,new[]{"Directions","Diagonals","Scroll"},delegate(int n){Page(0,n);});
        Place(enabled,666,37,108,32,"Enable gestures");
        int[] ids={1,3,5,4,2,8,9,10,6,7};
        for(int k=0;k<ids.Length;k++){
            int i=ids[k];var row=rows[i]=new Row(i,names[i]);boxes[i]=row.Input;
            Place(row,232,193,545,61,"");
            row.Cursor=Cursors.Hand;
            row.Click+=delegate{Edit(i);};
            var actions=new ContextMenuStrip{BackColor=Style.Surface,ForeColor=Style.Ink,ShowImageMargin=false,Renderer=new DarkMenu()};
            var commands=new ToolStripMenuItem("App shortcuts");
            commands.DropDown.Renderer=new DarkMenu();commands.DropDown.BackColor=Style.Surface;
            actions.Items.Add(commands);
            actions.Opening+=delegate{
                commands.DropDownItems.Clear();
                commands.Visible=current.App!="@shell";
                foreach(var pair in Shortcuts.For(current)){
                    var preset=pair;
                    commands.DropDownItems.Add(pair[0]+"     "+pair[1],null,delegate{row.Input.Text=preset[1];});
                }
            };
            foreach(string item in Profile.SystemActions){
                if(Settings.WindowAction(item) && (i==6 || i==7))continue;string value=item;
                actions.Items.Add(value,null,delegate{row.Input.Text=value;});
            }
            actions.Items.Add(new ToolStripSeparator());
            actions.Items.Add("Disable gesture",null,delegate{row.Input.Clear();});
            row.Input.ContextMenuStrip=actions;
            row.Input.Disposed+=delegate{actions.Dispose();};
            row.Input.TextChanged+=delegate{if(current!=null){current.Map[i]=boxes[i].Text.Trim();row.Describe(current.Label((Command)i));pad.Invalidate();Invalidate();}};
        }
        Group(modes,237,156,178,Enum.GetNames(typeof(Mode)),delegate(int i){
            options.Display=(Mode)i;SelectGroup(modes,i);Invalidate();
        });
        SelectGroup(modes,(int)options.Display);
        Place(reset,222,516,144,39,"Reset gestures");
        reset.Click+=delegate{ResetProfile();};
        trail.ForeColor=Style.Ink;
        trail.Checked=options.Trails;
        trail.AccessibleDescription="Follow the pointer while dragging when Windows animations are enabled.";
        Place(trail,238,225,530,30,"Show gesture trail when Windows animations are enabled");
        trail.CheckedChanged+=delegate{options.Trails=trail.Checked;};
        Place(scrollOrder,233,299,540,36,"");
        scrollOrder.AccessibleName="Scroll order";
        for(int i=0;i<2;i++){
            bool windowsFirst=i==0;
            var choice=new RadioButton{
                Bounds=new Rectangle(5+i*176,0,168,34),
                ForeColor=Style.Ink,
                Text=windowsFirst?"Windows first":"App first",
                Checked=options.WindowsFirst==windowsFirst
            };
            scrollOrder.Controls.Add(choice);
            choice.CheckedChanged+=delegate{
                if(!choice.Checked)return;
                options.WindowsFirst=windowsFirst;
                RefreshWheel();
            };
        }
        plainScroll.ForeColor=tappedScroll.ForeColor=Style.Ink;
        plainScroll.TextAlign=tappedScroll.TextAlign=ContentAlignment.MiddleLeft;
        Place(plainScroll,238,339,533,28,"");
        Place(tappedScroll,238,370,533,28,"");
        RefreshWheel();
        Place(pad,234,132,540,302,"");pad.TabStop=true;pad.AccessibleName="Gesture playground";
        pad.Paint+=delegate(object sender,PaintEventArgs e){
            var g=e.Graphics;Style.Fill(g,pad.ClientRectangle,26,Style.Surface);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            if(current!=null)Glass.Draw(g,new Point(270,128),1.36f,current,highlight);
            Style.Label(g,message,new Rectangle(8,248,524,38),18,Color.White,true,true);
        };
        pad.MouseDown+=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Right){
                pad.Focus();start=e.Location;demo=new Chord(options.WindowsFirst);pad.Capture=true;highlight=Command.None;
                message="Move, scroll or click left";pad.Invalidate();
            }else if(e.Button==MouseButtons.Left && demo!=null){
                demo.Tap(Environment.TickCount,SystemInformation.DoubleClickTime);
                Report(demo.Finish(0,0,56));
            }
        };
        pad.MouseMove+=delegate(object sender,MouseEventArgs e){
            if(demo==null || demo.Scrolled)return;
            demo.Move(e.X-start.X,e.Y-start.Y,56);
            Report(demo.Finish(e.X-start.X,e.Y-start.Y,56));
        };
        pad.MouseWheel+=delegate(object sender,MouseEventArgs e){if(demo!=null){ Report(demo.Scroll(e.Delta));if(demo.WindowMode && highlight!=Command.None){message="Switch windows";pad.Invalidate();}pad.Invalidate(); }};
        pad.MouseUp+=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Left && demo!=null){pad.Capture=true;return;}
            if(e.Button!=MouseButtons.Right || demo==null)return;
            if(!demo.Scrolled)Report(demo.Finish(e.X-start.X,e.Y-start.Y,56));
            demo=null;pad.Capture=false;
        };
        Deactivate+=delegate{demo=null;pad.Capture=false;};
        var save=new Chip{Primary=true};Place(save,625,515,148,42,"Save & close");save.UseMnemonic=false;
        var cancel=new Chip();Place(cancel,525,515,88,42,"Cancel");cancel.Click+=delegate{Close();};
        updates.Checked=options.CheckUpdates;updates.AutoSize=false;
        Place(updates,238,430,510,40,"Check GitHub for updates on launch");
        updates.CheckedChanged+=delegate{options.CheckUpdates=updates.Checked;};
        CancelButton=cancel;Follow("@shell");Page(0);
        save.Click+=delegate{
            Store();
            for(int index=0;index<options.Profiles.Length;index++)for(int i=1;i<=10;i++){
                var p=options.Profiles[index];
                try{
                    if(p.App=="@shell" && p.Map[i]!="" && !Profile.SystemAction(p.Map[i]))throw new FormatException();
                    if((i==6||i==7) && Settings.WindowAction(p.Map[i]))throw new FormatException();
                    if(p.Map[i]=="Duplicate URL" && !p.UsesBrowser)throw new FormatException();
                    Profile.KeysFor(p.Map[i]);
                }catch(FormatException){
                    Follow(p.App);Edit(i);
                    MessageBox.Show(this,"Use a shortcut like Ctrl+W or F11, or clear the field.",names[i]);return;
                }
            }
            Saved=true;Close();
        };
    }
    public void ShowGuide(){using(var guide=new Guide(options.WindowsFirst))guide.ShowDialog(this);}
    void Report(Command c){
        highlight=c;
        message=c==Command.None?"Return to the center to cancel":names[(int)c]+"   /   "+current.Label(c);
        if(c!=Command.None && current.Map[(int)c]=="")message=names[(int)c]+" is unavailable in this app";
        if(c!=Command.None && !enabled.Checked)message="Gestures are off for "+current.Title;
        pad.Invalidate();
    }
    // Keep inferred bindings temporary until the user actually edits one.
    internal void ResetProfile(){
        // Dropping a saved exception lets the next focus event discover commands again.
        string app=current.App;
        if(previous>=0 && new Settings().Find(app)==null){
            var list=new System.Collections.Generic.List<Profile>(options.Profiles);
            list.RemoveAt(previous);options.Profiles=list.ToArray();previous=-1;
            inherited=options.Find(Profile.IsBrowser(app)?"@browsers":"@all");
        }
        var p=inherited==null?current.Template():inherited.Snapshot();
        p.App=app;p.Browser=current.Browser;p.Enabled=enabled.Checked;
        LoadProfile(p);Page(0,section);
    }
    void Store(){
        if(current==null)return;
        current.Enabled=enabled.Checked;
        if(previous>=0){options.Profiles[previous]=current;return;}
        if(current.Enabled==inherited.Enabled && String.Join("|",current.Map)==String.Join("|",inherited.Map))return;
        previous=options.Profiles.Length;
        Array.Resize(ref options.Profiles,previous+1);
        options.Profiles[previous]=current;
    }
    internal void Follow(string app,Profile suggested=null){
        if(String.IsNullOrEmpty(app) || Settings.Blocked(app) ||
           (current!=null && String.Equals(current.App,app,StringComparison.OrdinalIgnoreCase) && (suggested==null || suggested==inherited || previous>=0)))return;
        Store();
        inherited=suggested;
        var p=options.Find(app);
        previous=Array.IndexOf(options.Profiles,p);
        if(p==null){
            inherited=suggested??options.Find(Profile.IsBrowser(app)?"@browsers":"@all");
            p=inherited.Snapshot();p.App=app;p.Browser=inherited.UsesBrowser;
        }
        LoadProfile(p);Page(page,section);
    }
    void LoadProfile(Profile p){
        current=p;enabled.Checked=p.Enabled;
        for(int i=1;i<=10;i++){
            boxes[i].ReadOnly=p.App=="@shell";boxes[i].Text=p.Map[i];rows[i].Describe(p.Label((Command)i));
        }
        highlight=Command.None;message="Hold the right button and move here";pad.Invalidate();Invalidate();
    }
}
