using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class Studio : Form
{
    readonly Settings options;
    readonly Switch enabled=new Switch();
    readonly ComboBox profiles=new ComboBox();
    readonly Chip[] modes=new Chip[3];
    readonly TextBox[] boxes=new TextBox[11];
    readonly Pad pad=new Pad();
    Chord demo;
    Point start;
    Command highlight;
    Profile current;
    string message="Ready to practice";
    int previous=-1;
    public bool Saved;
    static readonly string[] names={"","Up or double-click","Upper left","Down or triple-click","Left","Right","Scroll up","Scroll down","Upper right","Lower left","Lower right"};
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
        g.DrawIcon(Icon,new Rectangle(28,23,32,32));Style.Label(g,"Flick",new Rectangle(64,17,140,42),30,Style.Ink,true);
        Style.Label(g,"Practice",new Rectangle(26,71,210,35),20,Style.Ink,true);
        Style.Label(g,"Shortcuts",new Rectangle(439,71,216,35),20,Style.Ink,true);
        Style.Label(g,"Test gestures without changing tabs.",new Rectangle(26,103,396,26),14,Style.Muted);
        Style.Label(g,"Press a shortcut or right-click a field for system actions.",new Rectangle(439,103,414,26),14,Style.Muted);
        Style.Fill(g,new Rectangle(435,142,417,384),28,Color.White);
        Style.Fill(g,new Rectangle(434,20,420,40),20,Style.Gray);
        Style.Fill(g,new Rectangle(28,534,380,40),20,Style.Gray);
        Style.Label(g,hints[(int)options.Display],new Rectangle(28,579,380,28),13,Style.Muted,false,true);
        using(var pen=new Pen(Style.Gray))g.DrawLine(pen,28,65,851,65);
    }
    public Studio(Settings settings){
        options=settings;Text="Flick 0.5   /   Gesture settings";BackColor=Style.Paper;Font=Style.Font(14,false);DoubleBuffered=true;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(880,624);
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        Place(profiles,446,27,245,28,"");
        profiles.DropDownStyle=ComboBoxStyle.DropDownList;profiles.FlatStyle=FlatStyle.Flat;
        profiles.AccessibleName="Application profile";
        foreach(var p in options.Profiles)profiles.Items.Add(p.Title);
        profiles.SelectedIndexChanged+=delegate{SelectApp(profiles.SelectedIndex);};
        var add=new Chip{Chosen=true};Place(add,700,23,146,34,"+ Add application");
        add.Click+=delegate{AddProfile();};
        Place(enabled,744,74,108,32,"Enable profile");
        int[] ids={1,3,5,4,2,8,9,10,6,7};
        for(int k=0;k<ids.Length;k++){
            int i=ids[k];var row=new Row(i,names[i]);boxes[i]=row.Input;
            Place(row,439,149+k*37,407,37,"");
            var actions=new ContextMenuStrip();
            foreach(string item in Profile.SystemActions){
                string value=item;
                actions.Items.Add(value,null,delegate{row.Input.Text=value;});
            }
            actions.Items.Add(new ToolStripSeparator());
            actions.Items.Add("Disable gesture",null,delegate{row.Input.Clear();});
            row.Input.ContextMenuStrip=actions;
            row.Input.Disposed+=delegate{actions.Dispose();};
            row.Input.TextChanged+=delegate{if(current!=null){current.Map[i]=boxes[i].Text.Trim();pad.Invalidate();}};
        }
        Group(modes,33,537,123,Enum.GetNames(typeof(Mode)),delegate(int i){
            options.Display=(Mode)i;SelectGroup(modes,i);Invalidate();
        });
        SelectGroup(modes,(int)options.Display);
        var reset=new Chip();Place(reset,432,550,132,40,"Reset profile");
        reset.Click+=delegate{var p=current.Template();p.App=current.App;p.Browser=current.Browser;p.Enabled=enabled.Checked;LoadProfile(p);};
        Place(pad,28,142,380,380,"");pad.TabStop=true;pad.AccessibleName="Gesture playground";
        pad.Paint+=delegate(object sender,PaintEventArgs e){
            var g=e.Graphics;Style.Landscape(g,380,380);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Style.Label(g,"Hold right and drag from the center",new Rectangle(6,15,368,30),14,Style.Ink,true,true);
            if(current!=null)Glass.Draw(g,new Point(190,181),1.07f,current,highlight);
            Style.Label(g,message,new Rectangle(5,314,370,29),16,Color.White,true,true);
            Style.Label(g,"You can also scroll or click left while holding right.",new Rectangle(5,340,370,25),13,Color.White,false,true);
        };
        pad.MouseDown+=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Right){
                pad.Focus();start=e.Location;demo=new Chord();pad.Capture=true;highlight=Command.None;
                message="Move in any direction";pad.Invalidate();
            }else if(e.Button==MouseButtons.Left && demo!=null){
                demo.Tap(Environment.TickCount,SystemInformation.DoubleClickTime);
                Report(demo.Finish(0,0,56));
            }
        };
        pad.MouseMove+=delegate(object sender,MouseEventArgs e){
            if(demo==null || demo.Scrolled)return;
            Report(demo.Finish(e.X-start.X,e.Y-start.Y,56));
        };
        pad.MouseWheel+=delegate(object sender,MouseEventArgs e){if(demo!=null){ Report(demo.Scroll(e.Delta));if(demo.WindowMode)message="Switch windows"; }};
        pad.MouseUp+=delegate(object sender,MouseEventArgs e){
            if(e.Button!=MouseButtons.Right || demo==null)return;
            if(!demo.Scrolled)Report(demo.Finish(e.X-start.X,e.Y-start.Y,56));
            demo=null;pad.Capture=false;
        };
        Deactivate+=delegate{demo=null;pad.Capture=false;};
        var save=new Chip{Primary=true};Place(save,716,550,136,40,"Save & close");save.UseMnemonic=false;
        var cancel=new Chip();Place(cancel,617,550,89,40,"Cancel");cancel.Click+=delegate{Close();};
        CancelButton=cancel;profiles.SelectedIndex=0;
        save.Click+=delegate{
            current.Enabled=enabled.Checked;
            for(int index=0;index<options.Profiles.Length;index++)for(int i=1;i<=10;i++){
                var p=options.Profiles[index];
                try{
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
        previous=i;LoadProfile(options.Profiles[i]);
    }
    void LoadProfile(Profile p){
        current=options.Profiles[previous]=p;enabled.Checked=p.Enabled;
        for(int i=1;i<=10;i++)boxes[i].Text=p.Map[i];
        highlight=Command.None;message="Ready to practice";pad.Invalidate();
    }
}
