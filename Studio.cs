using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class ProfilePicker : ComboBox {
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(m.Msg==15 && IsHandleCreated){
            using(var g=Graphics.FromHwnd(Handle))
            using(var pen=new Pen(Style.Muted,1.5f)){
                using(var brush=new SolidBrush(Style.Surface))g.FillRectangle(brush,Width-23,0,23,Height);
                int x=Width-14,y=Height/2;
                g.DrawLines(pen,new[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});
            }
        }
    }
}
sealed class Studio : Form
{
    readonly Settings options;
    readonly Switch enabled=new Switch();
    readonly ComboBox profiles=new ProfilePicker();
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
    readonly Chip swap=new Chip();
    void RefreshWheel(){
        swap.Text=options.WindowsFirst?"Windows first":"Tabs first";
        pad.Invalidate();Invalidate();
    }
    static readonly string[] names={"","Up or double-click","Upper left","Down or triple-click","Left","Right","App scroll up","App scroll down","Upper right","Lower left","Lower right"};
    static readonly string[] hints={"Hold right to reveal the compass.","Drag the floating handle to any edge.","Gestures work with all overlays hidden."};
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
        Style.Label(g,"Hold right here to try a gesture safely.",new Rectangle(26,106,395,24),14,Style.Muted);
        Style.Label(g,"App gestures",new Rectangle(439,76,244,30),20,Style.Ink,true);
        Style.Label(g,"Select a field and press keys, or right-click for actions.",new Rectangle(439,106,414,24),14,Style.Muted);
        Style.Fill(g,new Rectangle(435,142,417,384),18,Style.Surface);
        Style.Fill(g,new Rectangle(434,15,420,40),12,Style.Gray);
        Style.Fill(g,new Rectangle(28,555,380,40),12,Style.Gray);
        Style.Label(g,hints[(int)options.Display],new Rectangle(28,596,380,28),13,Style.Muted,false,true);
        Style.Label(g,"Scrolling",new Rectangle(27,443,220,32),17,Style.Ink,true);
        string local=current==null || current.UsesBrowser || current.App=="explorer" || current.App=="Code"?"App tabs":
            current.Map[6]=="" && current.Map[7]==""?"Off":"App action";
        string one=options.WindowsFirst?"Windows":local, two=options.WindowsFirst?local:"Windows";
        Style.Label(g,"Hold right and scroll",new Rectangle(27,483,245,24),14,Style.Muted);
        Style.Label(g,one,new Rectangle(305,483,105,24),14,Style.Ink,true);
        Style.Label(g,"Hold right, tap left, then scroll",new Rectangle(27,511,265,24),14,Style.Muted);
        Style.Label(g,two,new Rectangle(305,511,105,24),14,Style.Ink,true);
        using(var pen=new Pen(Style.Gray))g.DrawLine(pen,28,65,851,65);
    }
    public Studio(Settings settings){
        Style.Dark(this);options=settings;Text="Flick 1.1   /   Mouse gestures";BackColor=Style.Paper;Font=Style.Font(14,false);DoubleBuffered=true;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(880,641);
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        Place(profiles,446,21,245,28,"");
        profiles.ForeColor=Style.Ink;profiles.BackColor=Style.Surface;
        profiles.DrawMode=DrawMode.OwnerDrawFixed;profiles.ItemHeight=22;
        profiles.DrawItem+=delegate(object sender,DrawItemEventArgs e){
            e.Graphics.Clear((e.State&DrawItemState.Selected)!=0?Style.Gray:Style.Surface);
            if(e.Index>=0)Style.Label(e.Graphics,"  "+profiles.Items[e.Index],e.Bounds,14,Style.Ink,true);
        };profiles.DropDownStyle=ComboBoxStyle.DropDownList;profiles.FlatStyle=FlatStyle.Flat;
        profiles.AccessibleName="Application profile";
        foreach(var p in options.Profiles)profiles.Items.Add(p.Title);
        profiles.SelectedIndexChanged+=delegate{SelectApp(profiles.SelectedIndex);};
        var add=new Chip{Chosen=true};Place(add,700,18,146,34,"+ Add application");
        add.Click+=delegate{AddProfile();};
        Place(enabled,744,74,108,32,"Enable profile");
        int[] ids={1,3,5,4,2,8,9,10,6,7};
        for(int k=0;k<ids.Length;k++){
            int i=ids[k];var row=new Row(i,names[i]);boxes[i]=row.Input;
            Place(row,439,149+k*37,407,37,"");
            var actions=new ContextMenuStrip{BackColor=Style.Surface,ForeColor=Style.Ink,ShowImageMargin=false,Renderer=new DarkMenu()};
            foreach(string item in Profile.SystemActions){
                if(Settings.WindowAction(item) && (i==6 || i==7))continue;string value=item;
                actions.Items.Add(value,null,delegate{row.Input.Text=value;});
            }
            actions.Items.Add(new ToolStripSeparator());
            actions.Items.Add("Disable gesture",null,delegate{row.Input.Clear();});
            row.Input.ContextMenuStrip=actions;
            row.Input.Disposed+=delegate{actions.Dispose();};
            row.Input.TextChanged+=delegate{if(current!=null){current.Map[i]=boxes[i].Text.Trim();pad.Invalidate();Invalidate();}};
        }
        Group(modes,33,558,123,Enum.GetNames(typeof(Mode)),delegate(int i){
            options.Display=(Mode)i;SelectGroup(modes,i);Invalidate();
        });
        SelectGroup(modes,(int)options.Display);
        var reset=new Chip();Place(reset,432,580,132,40,"Reset profile");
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
        CancelButton=cancel;profiles.SelectedIndex=0;
        save.Click+=delegate{
            current.Enabled=enabled.Checked;
            for(int index=0;index<options.Profiles.Length;index++)for(int i=1;i<=10;i++){
                var p=options.Profiles[index];
                try{
                    if((i==6||i==7) && Settings.WindowAction(p.Map[i]))throw new FormatException();
                    if(p.Map[i]=="Duplicate URL" && !p.UsesBrowser)throw new FormatException();
                    Profile.KeysFor(p.Map[i]);
                }catch(FormatException){
                    profiles.SelectedIndex=index;boxes[i].Focus();
                    MessageBox.Show(this,"Use a shortcut like Ctrl+W or F11, or clear the field.",names[i]);return;
                }
            }
            Saved=true;Close();
        };
    }
    public void ShowGuide(){using(var guide=new Guide(options.WindowsFirst))guide.ShowDialog(this);}
    void Report(Command c){
        highlight=c;message=c==Command.None?"No action":names[(int)c]+"   ·   "+current.Label(c);pad.Invalidate();
    }
    void AddProfile(){
        using(var pick=new OpenFileDialog{Filter="Windows application (*.exe)|*.exe",Title="Choose an application (matched by executable name)"}){
            if(pick.ShowDialog(this)!=DialogResult.OK)return;
            string app=System.IO.Path.GetFileNameWithoutExtension(pick.FileName);
            if(Settings.Blocked(app) || app.StartsWith("@")){MessageBox.Show(this,"Flick excludes this application.");return;}
            var existing=options.Find(app);
            if(existing!=null){profiles.SelectedIndex=Array.IndexOf(options.Profiles,existing);return;}
            var preset=MessageBox.Show(this,"Use browser gestures for "+app+"? Choose No for Windows controls. Disable the added profile to exclude this app.", "New profile",MessageBoxButtons.YesNoCancel);
            if(preset==DialogResult.Cancel)return;
            bool browser=preset==DialogResult.Yes;
            var p=Profile.Defaults(browser?"@browsers":"@all");
            p.App=app;p.Browser=browser;
            Array.Resize(ref options.Profiles,options.Profiles.Length+1);
            options.Profiles[options.Profiles.Length-1]=p;
            profiles.Items.Add(p.Title);profiles.SelectedIndex=profiles.Items.Count-1;
        }
    }
    void SelectApp(int i){
        if(previous>=0)current.Enabled=enabled.Checked;
        previous=i;LoadProfile(options.Profiles[i]);Invalidate();
    }
    void LoadProfile(Profile p){
        current=options.Profiles[previous]=p;enabled.Checked=p.Enabled;
        for(int i=1;i<=10;i++)boxes[i].Text=p.Map[i];
        highlight=Command.None;message="Hold right to begin";pad.Invalidate();
    }
}
