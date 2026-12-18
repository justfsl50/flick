using System;
using System.Drawing;
using System.Windows.Forms;

// The tutorial runs the same recognizer as the hook. It never dispatches input.
sealed class Guide : Form {
    readonly bool windowsFirst;
    readonly Pad practice=new Pad();
    readonly Chip next=new Chip{Primary=true}, back=new Chip();
    readonly Label heading=new Label(), instruction=new Label(), feedback=new Label();
    readonly string[] titles={"Switch windows","Switch browser tabs","Open a new tab","Close a tab"};
    int step, taps;
    bool done;
    Chord chord;
    Point start;
    public Guide(bool windows){
        windowsFirst=windows;
        Style.Dark(this);Text="Flick   /   Quick start";
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize=new Size(594,468);BackColor=Style.Paper;ForeColor=Style.Ink;
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
        StartPosition=FormStartPosition.CenterParent;DoubleBuffered=true;
        Set(heading,27,53,545,45,28,true);
        Set(instruction,29,101,545,46,16,false);
        practice.Bounds=new Rectangle(32,155,530,158);
        practice.AccessibleName="Practice here. No shortcuts will run.";
        Controls.Add(practice);
        Set(feedback,30,323,540,32,15,true);
        var tip=new Label();Set(tip,30,353,540,27,13,false);
        tip.Text="Double-click the tray icon for settings. Right-click it to pause or quit.";
        tip.ForeColor=Style.Muted;
        ButtonAt(next,425,137);ButtonAt(back,287,120);back.Text="Back";
        var skip=new Chip{Text="Skip guide"};ButtonAt(skip,20,110);
        skip.Click+=delegate{Close();};CancelButton=skip;AcceptButton=next;
        next.Click+=delegate{if(step==3)Close();else Page(step+1);};
        back.Click+=delegate{if(step>0)Page(step-1);};
        practice.Paint+=DrawMouse;
        practice.MouseDown+=delegate(object s,MouseEventArgs e){
            if(e.Button==MouseButtons.Right){
                practice.Focus();practice.Capture=true;start=e.Location;
                chord=new Chord(windowsFirst);taps=0;done=false;
                Status("Holding right. "+(step<2?(NeedsTap?"Tap left once, then scroll.":"Scroll the wheel."):"Click left "+(step==2?"twice.":"three times.")));
            }else if(e.Button==MouseButtons.Left && chord!=null && !chord.Scrolled){
                chord.Tap(Environment.TickCount,SystemInformation.DoubleClickTime);taps++;
                Status(taps+" left click"+(taps==1?"":"s")+(step<2&&NeedsTap?"   /   Scroll now":""));
            }
        };
        practice.MouseWheel+=delegate(object s,MouseEventArgs e){
            if(chord==null)return;
            if(chord.Scroll(e.Delta)!=Command.None){
                done=step<2 && chord.WindowMode==(step==0);
                Status((chord.WindowMode?"Window switch":"Tab switch")+" detected. Release right.");
            }
        };
        practice.MouseUp+=delegate(object s,MouseEventArgs e){
            if(e.Button==MouseButtons.Left && chord!=null){practice.Capture=true;return;}
            if(e.Button!=MouseButtons.Right||chord==null)return;
            if(!chord.Scrolled){
                var c=chord.Finish(e.X-start.X,e.Y-start.Y,56);
                done=(step==2&&taps==2&&c==Command.Open)||(step==3&&taps==3&&c==Command.Close);
            }
            chord=null;practice.Capture=false;
            Status(done?"Got it. "+titles[step]+" worked here.":"Try again. Keep right held until the last step.");
        };
        Deactivate+=delegate{if(chord!=null)Page(step);};
        Page(0);
    }
    bool NeedsTap { get{return (step==1)==windowsFirst;} }
    void Set(Label l,int x,int y,int w,int h,int size,bool bold){
        l.Bounds=new Rectangle(x,y,w,h);l.Font=Style.Font(size,bold);l.TextAlign=ContentAlignment.MiddleLeft;Controls.Add(l);
    }
    void ButtonAt(Chip c,int x,int width){
        c.Bounds=new Rectangle(x,403,width,39);c.BackColor=Style.Paper;Controls.Add(c);
    }
    void Status(string text){
        feedback.Text=text;feedback.ForeColor=done?Style.Blue:Style.Muted;practice.Invalidate();
    }
    void Page(int n){
        step=n;chord=null;taps=0;done=false;practice.Capture=false;
        heading.Text=titles[n];
        instruction.Text="Hold the right mouse button. "+(n<2?(NeedsTap?"Tap left once, then scroll.":"Scroll the wheel."):
            n==2?"Double-click left.":"Triple-click left.")+"\n"+
            (n==0?"Release right to select the window.":n==1?"Release right when you reach the tab you want.":n==2?"Release right to open the tab.":"Release right to close. In a browser, Ctrl+Shift+T reopens it.");
        back.Visible=n>0;next.Text=n==3?"Finish":"Next";
        Status("Try it in the box above. Your windows and tabs stay put.");
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);var g=e.Graphics;
        g.DrawIcon(Icon,new Rectangle(32,21,22,22));
        Style.Label(g,"Flick   /   Quick start",new Rectangle(62,16,250,32),14,Style.Muted,true);
        Style.Label(g,(step+1)+" of 4",new Rectangle(393,16,60,32),13,Style.Muted);
        for(int i=0;i<4;i++)Style.Fill(g,new Rectangle(445+30*i,30,26,4),4,i<=step?Style.Blue:Style.Gray);
        using(var p=new Pen(Style.Gray))g.DrawLine(p,32,389,562,389);
    }
    void DrawMouse(object s,PaintEventArgs e){
        var g=e.Graphics;g.Clear(Style.Paper);
        Style.Fill(g,practice.ClientRectangle,16,Style.Surface);
        Style.Fill(g,new Rectangle(73,18,84,122),78,Style.Edge);
        Style.Fill(g,new Rectangle(75,20,80,118),76,Style.Paper);
        Style.Fill(g,new Rectangle(117,25,30,50),28,chord==null?Style.Blue:Style.Ink);
        bool left=step>=2||NeedsTap;
        Style.Fill(g,new Rectangle(83,25,29,50),28,left?Style.Lilac:Style.Gray);
        Style.Fill(g,new Rectangle(108,33,14,33),14,Style.Paper);
        Style.Fill(g,new Rectangle(111,36,8,26),8,step<2?Style.Gold:Style.Gray);
        int y=step<2&&left?20:35;
        Line(g,y,"Hold right",Style.Blue);y+=31;
        if(left){Line(g,y,step<2?"Tap left once":step==2?"Click left twice":"Click left three times",Style.Lilac);y+=31;}
        if(step<2){Line(g,y,"Scroll",Style.Gold);y+=31;}
        Line(g,y,"Release right",Style.Muted);
    }
    static void Line(Graphics g,int y,string text,Color color){
        Style.Fill(g,new Rectangle(218,y+9,9,9),9,color);
        Style.Label(g,text,new Rectangle(239,y-2,261,30),16,Style.Ink,true);
    }
}
