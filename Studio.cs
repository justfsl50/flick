using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class Studio : Form
{
    readonly Settings options;
    readonly Switch enabled=new Switch();
    readonly Label context=new Label{TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
    Profile inherited;
    readonly Chip[] modes=new Chip[3];
    readonly TextBox[] boxes=new TextBox[11];
    readonly Pad pad=new Pad();
    Chord demo;
    Point start;
    Command highlight;
    Profile current;
    string message="Hold right to begin";
    int previous=-1;
    public bool Saved;
    public Action OpenPocket;
    readonly Chip swap=new Chip(), edit=new Chip(), reset=new Chip();
    readonly Row[] rows=new Row[11];
    bool editing;
    void EditActions(bool value){
        editing=value;
        edit.Text=value?"View actions":"Customize";
        reset.Visible=value;
        for(int i=1;i<=10;i++){
            rows[i].Input.Visible=value;
            rows[i].Invalidate();
        }
        Invalidate();
    }
    string WheelLabel(){
        if(current==null || (current.Map[6]=="" && current.Map[7]==""))return "Off";
        var defaults=current.Template();
        if(current.Map[6]!=defaults.Map[6] || current.Map[7]!=defaults.Map[7])return "Custom";
        return current.UsesBrowser || current.App=="explorer" || Profile.Editor(current.App) || current.App=="WindowsTerminal"?"App tabs":"App action";
    }
    void RefreshWheel(){
        swap.Text=options.WindowsFirst?"Windows first":"Tabs first";
        pad.Invalidate();Invalidate();
    }
    static readonly string[] names={"","Up or two left clicks","Upper left","Down or three left clicks","Left","Right","App scroll up","App scroll down","Upper right","Lower left","Lower right"};
    static readonly string[] hints={"Hold right and pause to see the compass.","Drag the floating handle to any edge.","Gestures work with all overlays hidden."};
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
        g.DrawIcon(Icon,new Rectangle(27,20,31,31));
        Style.Label(g,"Flick",new Rectangle(64,12,110,44),28,Style.Ink,true);
        Style.Label(g,"Practice",new Rectangle(26,76,250,30),20,Style.Ink,true);
        Style.Label(g,"Hold right here. No shortcuts will run.",new Rectangle(26,106,395,24),14,Style.Muted);
        Style.Label(g,"Gestures",new Rectangle(439,76,244,30),20,Style.Ink,true);
        string helper=editing?(current!=null && current.App=="@shell"?"Right-click a field to choose a system action.":"Press keys in a field or right-click for actions."):"Switch apps to see their gestures here.";
        Style.Label(g,helper,new Rectangle(439,106,414,24),14,Style.Muted);
        Style.Fill(g,new Rectangle(435,142,417,384),18,Style.Surface);
        Style.Fill(g,new Rectangle(434,15,420,40),12,Style.Gray);
        Style.Fill(g,new Rectangle(28,555,380,40),12,Style.Gray);
        Style.Label(g,hints[(int)options.Display],new Rectangle(28,596,380,28),13,Style.Muted,false,true);
        Style.Label(g,"Scrolling",new Rectangle(27,443,220,32),17,Style.Ink,true);
        string local=WheelLabel();
        string one=options.WindowsFirst?"Windows":local, two=options.WindowsFirst?local:"Windows";
        Style.Label(g,"Hold right and scroll",new Rectangle(27,483,245,24),14,Style.Muted);
        Style.Label(g,one,new Rectangle(305,483,105,24),14,Style.Ink,true);
        Style.Label(g,"Hold right, tap left, then scroll",new Rectangle(27,511,265,24),14,Style.Muted);
        Style.Label(g,two,new Rectangle(305,511,105,24),14,Style.Ink,true);
        using(var pen=new Pen(Style.Gray))g.DrawLine(pen,28,65,851,65);
    }
    public Studio(Settings settings){
        Style.Dark(this);options=settings;Text="Flick 1.4.0   /   Mouse gestures";BackColor=Style.Paper;Font=Style.Font(14,false);DoubleBuffered=true;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(880,641);
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        Place(context,448,19,392,32,"");
        context.BackColor=Style.Gray;context.ForeColor=Style.Ink;
        context.AccessibleName="Automatic gesture target";
        Place(enabled,744,74,108,32,"Enable gestures");
        int[] ids={1,3,5,4,2,8,9,10,6,7};
        for(int k=0;k<ids.Length;k++){
            int i=ids[k];var row=rows[i]=new Row(i,names[i]);boxes[i]=row.Input;
            Place(row,439,149+k*37,407,37,"");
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
        Group(modes,33,558,123,Enum.GetNames(typeof(Mode)),delegate(int i){
            options.Display=(Mode)i;SelectGroup(modes,i);Invalidate();
        });
        SelectGroup(modes,(int)options.Display);
        Place(edit,601,74,129,32,"Customize");edit.Chosen=true;
        edit.Click+=delegate{EditActions(!editing);};
        Place(reset,432,580,132,40,"Reset actions");
        reset.Click+=delegate{var p=current.Template();p.App=current.App;p.Browser=current.Browser;p.Enabled=enabled.Checked;LoadProfile(p);};
        var guide=new Chip{Chosen=true};Place(guide,175,17,112,36,"Quick start");
        guide.Click+=delegate{ShowGuide();};
        var pocket=new Chip{Chosen=true};Place(pocket,297,17,110,36,"Pocket");
        pocket.Click+=delegate{if(OpenPocket!=null)OpenPocket();};
        swap.Chosen=true;Place(swap,271,442,137,35,"");
        swap.Click+=delegate{options.WindowsFirst=!options.WindowsFirst;demo=null;RefreshWheel();};
        RefreshWheel();
        Place(pad,28,142,380,286,"");pad.TabStop=true;pad.AccessibleName="Gesture playground";
        pad.Paint+=delegate(object sender,PaintEventArgs e){
            var g=e.Graphics;Style.Landscape(g,380,286);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            if(current!=null)Glass.Draw(g,new Point(190,133),.94f,current,highlight);
            Style.Label(g,message,new Rectangle(5,246,370,29),14,Color.White,true,true);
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
            Report(demo.Finish(e.X-start.X,e.Y-start.Y,56));
        };
        pad.MouseWheel+=delegate(object sender,MouseEventArgs e){if(demo!=null){ Report(demo.Scroll(e.Delta));if(demo.WindowMode && highlight!=Command.None)message="Switch windows";pad.Invalidate(); }};
        pad.MouseUp+=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Left && demo!=null){pad.Capture=true;return;}
            if(e.Button!=MouseButtons.Right || demo==null)return;
            if(!demo.Scrolled)Report(demo.Finish(e.X-start.X,e.Y-start.Y,56));
            demo=null;pad.Capture=false;
        };
        Deactivate+=delegate{demo=null;pad.Capture=false;};
        var save=new Chip{Primary=true};Place(save,716,580,136,40,"Save & close");save.UseMnemonic=false;
        var cancel=new Chip();Place(cancel,617,580,89,40,"Cancel");cancel.Click+=delegate{Close();};
        var updates=new CheckBox{Checked=options.CheckUpdates,AutoSize=false};
        Place(updates,440,539,410,30,"Check GitHub for updates on launch");
        updates.CheckedChanged+=delegate{options.CheckUpdates=updates.Checked;};
        CancelButton=cancel;Follow("@shell");EditActions(false);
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
                    Follow(p.App);EditActions(true);boxes[i].Focus();
                    MessageBox.Show(this,"Use a shortcut like Ctrl+W or F11, or clear the field.",names[i]);return;
                }
            }
            Saved=true;Close();
        };
    }
    public void ShowGuide(){using(var guide=new Guide(options.WindowsFirst))guide.ShowDialog(this);}
    void Report(Command c){
        highlight=c;message=c==Command.None?"No action":names[(int)c]+"   /   "+current.Label(c);pad.Invalidate();
    }
    // Keep inferred bindings temporary until the user actually edits one.
    void Store(){
        if(current==null)return;
        current.Enabled=enabled.Checked;
        if(previous>=0){options.Profiles[previous]=current;return;}
        if(current.Enabled==inherited.Enabled && String.Join("|",current.Map)==String.Join("|",inherited.Map))return;
        previous=options.Profiles.Length;
        Array.Resize(ref options.Profiles,previous+1);
        options.Profiles[previous]=current;
    }
    internal void Follow(string app){
        if(String.IsNullOrEmpty(app) || Settings.Blocked(app) ||
           (current!=null && String.Equals(current.App,app,StringComparison.OrdinalIgnoreCase)))return;
        Store();
        var p=options.Find(app);
        previous=Array.IndexOf(options.Profiles,p);
        if(p==null){
            inherited=options.Find(Profile.IsBrowser(app)?"@browsers":"@all");
            p=new Profile(app,inherited.Enabled,String.Join("|",inherited.Map)){Browser=inherited.UsesBrowser};
        }
        if(editing)EditActions(false);
        context.Text="Automatic   /   "+p.Title;
        LoadProfile(p);Invalidate();
    }
    void LoadProfile(Profile p){
        current=p;enabled.Checked=p.Enabled;
        for(int i=1;i<=10;i++){
            boxes[i].ReadOnly=p.App=="@shell";boxes[i].Text=p.Map[i];rows[i].Describe(p.Label((Command)i));
        }
        highlight=Command.None;message="Hold right to begin";pad.Invalidate();Invalidate();
    }
}
