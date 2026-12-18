using System;
using System.Drawing;
using System.Windows.Forms;

sealed class Pad : Panel { public Pad(){DoubleBuffered=true;SetStyle(ControlStyles.Selectable,true);} }
sealed class Studio : Form
{
    readonly Settings options;
    readonly ComboBox apps=new ComboBox(),modes=new ComboBox();
    readonly CheckBox enabled=new CheckBox();
    readonly TextBox[] boxes=new TextBox[11];
    readonly Label result=new Label();
    readonly Panel pad=new Pad();
    Chord demo;
    Point start;
    Command highlight;
    Profile current;
    int previous=-1;
    public bool Saved;
    static readonly string[] names={"","Up / two clicks","Upper left","Down / three clicks","Left","Right","Wheel up","Wheel down","Upper right","Lower left","Lower right"};
    T Place<T>(T c,int x,int y,int w,int h,string label) where T:Control
    {
        c.Bounds=new Rectangle(x,y,w,h); c.Text=label; c.ForeColor=Color.White;
        c.BackColor=c is Label || c is CheckBox ? Art.Ink:Art.Panel;
        Controls.Add(c);return c;
    }
    public Studio(Settings settings)
    {
        options=settings;Text="Flick 0.3   /   Studio";BackColor=Art.Ink;Font=new Font("Segoe UI",10);
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(814,604);
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
        Place(new Label(),24,20,290,35,"FLICK    /    SHORTCUTS").ForeColor=Art.Mint;
        Place(new Label(),395,20,300,35,"PLAYGROUND    /    SAFE MODE").ForeColor=Art.Mint;
        Place(apps,24,62,175,30,"");apps.DropDownStyle=ComboBoxStyle.DropDownList;
        apps.Items.AddRange(new object[]{"Brave","VS Code","File Explorer"});
        Place(enabled,215,61,140,28,"Enable profile");
        for(int i=1;i<=10;i++){
            Place(new Label(),24,110+(i-1)*34,156,26,names[i]);
            boxes[i]=Place(new TextBox(),181,107+(i-1)*34,170,28,"");
            boxes[i].BorderStyle=BorderStyle.FixedSingle;
        }
        Place(new Label(),24,456,340,58,"Use Ctrl+Shift+T, Alt+Left or F11. Blank disables a gesture. Save to apply all profiles.");
        Place(modes,24,535,160,32,"");modes.DropDownStyle=ComboBoxStyle.DropDownList;
        modes.Items.AddRange(Enum.GetNames(typeof(Mode)));modes.SelectedIndex=(int)settings.Display;
        var reset=Place(new Button(),194,531,157,36,"Reset profile");
        reset.Click+=delegate{LoadProfile(Profile.Defaults(current.App));};
        Place(new Label(),395,60,400,50,"Hold right here. Drag, scroll or click left twice or three times. No shortcuts are sent.");
        Place(pad,395,115,392,330,"");pad.TabStop=true;
        Place(result,396,461,390,58,"Start at the center of the compass.").ForeColor=Art.Mint;
        pad.Paint+=delegate(object sender,PaintEventArgs e){Art.Compass(e.Graphics,new Point(196,165),1,current,highlight);};
        pad.MouseDown+=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Right){
                pad.Focus();start=e.Location;demo=new Chord();pad.Capture=true;highlight=Command.None;
                UpdateDraft();result.Text="Listening...";pad.Invalidate();
            }else if(e.Button==MouseButtons.Left && demo!=null)demo.Tap(Environment.TickCount,SystemInformation.DoubleClickTime);
        };
        pad.MouseMove+=delegate(object sender,MouseEventArgs e){
            if(demo==null)return;
            highlight=demo.Finish(e.X-start.X,e.Y-start.Y,56);pad.Invalidate();
        };
        pad.MouseWheel+=delegate(object sender,MouseEventArgs e){if(demo!=null)Report(demo.Scroll(e.Delta));};
        pad.MouseUp+=delegate(object sender,MouseEventArgs e){
            if(e.Button!=MouseButtons.Right || demo==null)return;
            var c=demo.Finish(e.X-start.X,e.Y-start.Y,56);
            if(!demo.Scrolled) Report(c);
            demo=null;pad.Capture=false;
        };
        Deactivate+=delegate{demo=null;pad.Capture=false;};
        var save=Place(new Button(),637,531,150,36,"Save changes");
        save.BackColor=Art.Mint;save.ForeColor=Art.Ink;save.FlatStyle=FlatStyle.Flat;
        Place(new Button(),515,531,110,36,"Cancel").Click+=delegate{Close();};
        apps.SelectedIndexChanged+=delegate{
            if(previous>=0)UpdateDraft();
            previous=apps.SelectedIndex;LoadProfile(options.Profiles[previous]);
        };
        apps.SelectedIndex=0;
        save.Click+=delegate{
            UpdateDraft();
            foreach(var p in options.Profiles)for(int i=1;i<=10;i++){
                try{
                    if(p.Map[i]=="Duplicate URL" && p.App!="brave")throw new FormatException();
                    Profile.KeysFor(p.Map[i]);
                }catch(FormatException){
                    MessageBox.Show("Check "+p.App+" / "+names[i]+". Use a shortcut such as Ctrl+W, or clear it.");return;
                }
            }
            options.Display=(Mode)modes.SelectedIndex;Saved=true;Close();
        };
    }
    void Report(Command c)
    {
        highlight=c;pad.Invalidate();
        result.Text=c==Command.None?"No action":names[(int)c]+"    /    "+current.Label(c)+"    "+current.Map[(int)c];
    }
    void LoadProfile(Profile p)
    {
        current=options.Profiles[previous]=p;enabled.Checked=p.Enabled;
        for(int i=1;i<=10;i++)boxes[i].Text=p.Map[i];
        highlight=Command.None;pad.Invalidate();
    }
    void UpdateDraft()
    {
        current.Enabled=enabled.Checked;
        for(int i=1;i<=10;i++)current.Map[i]=boxes[i].Text.Trim();
    }
}

