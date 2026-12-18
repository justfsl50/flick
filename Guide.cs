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
    int step, taps, selected;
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
                chord=new Chord(windowsFirst);taps=0;done=false;selected=1;
                Status("Holding right. "+(step<2?(NeedsTap?"Tap left once, then scroll.":"Scroll the wheel."):(step==2?"Drag up or click left twice.":"Drag down or click left three times.")));
            }else if(e.Button==MouseButtons.Left && chord!=null && !chord.Scrolled){
                chord.Tap(Environment.TickCount,SystemInformation.DoubleClickTime);taps++;
                Status(taps+" left click"+(taps==1?"":"s")+(step<2&&NeedsTap?"   /   Scroll now":""));
            }
        };
        practice.MouseMove+=delegate(object s,MouseEventArgs e){
            if(step<2 || chord==null || chord.Scrolled || taps>0)return;
            var gesture=chord.Finish(e.X-start.X,e.Y-start.Y,56);
            done=gesture==(step==2?Command.Open:Command.Close);
            Status(done?"Release right to finish.":step==2?"Move straight up.":"Move straight down.");
        };
        practice.MouseWheel+=delegate(object s,MouseEventArgs e){
            if(chord==null)return;
            Command direction=chord.Scroll(e.Delta);
            if(direction!=Command.None){
                selected=(selected+(direction==Command.Previous?2:1))%3;
                done=step<2 && chord.WindowMode==(step==0);
                Status((chord.WindowMode?"Window switch":"Tab switch")+" detected. Release right.");
            }
        };
        practice.MouseUp+=delegate(object s,MouseEventArgs e){
            if(e.Button==MouseButtons.Left && chord!=null){practice.Capture=true;return;}
            if(e.Button!=MouseButtons.Right||chord==null)return;
            if(!chord.Scrolled){
                var c=chord.Finish(e.X-start.X,e.Y-start.Y,56);
                done=(step==2&&c==Command.Open)||(step==3&&c==Command.Close);
            }
            if(done && step>=2)selected=step==2?3:0;
            chord=null;practice.Capture=false;
            string result=step<2?(step==0?"Window ":"Tab ")+(selected+1)+" selected.":step==2?"New tab opened.":"Tab closed.";
            Status(done?"Got it. "+result:step<2?(NeedsTap?"Tap left once before scrolling.":"Scroll while holding only right."):"Start in the middle and drag straight "+(step==2?"up.":"down."));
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
        step=n;selected=1;chord=null;taps=0;done=false;practice.Capture=false;
        heading.Text=titles[n];
        instruction.Text=n<2
            ?"Hold right over the preview. "+(NeedsTap?"Tap left once, then scroll.":"Scroll the wheel.")+"\nRelease right to choose the highlighted "+(n==0?"window.":"tab.")
            :"Hold right in the middle. Drag "+(n==2?"up":"down")+" and release.\nOr hold right and click left "+(n==2?"twice.":"three times.");
        back.Visible=n>0;next.Text=n==3?"Finish":"Next";
        Status("Practice here. Your real windows and tabs stay put.");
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
        // A local simulation gives immediate feedback without desktop input.
        int count=3;
        if(step>=2 && done && chord==null)count=step==2?4:2;
        int gap=8, width=(486-gap*(count-1))/count;
        for(int i=0;i<count;i++){
            bool active=i==selected;
            int left=22+i*(width+gap);
            Rectangle tile=new Rectangle(left,24,width,step==0?84:40);
            Style.Fill(g,tile,12,active?Style.Blue:Style.Gray);
            Style.Label(g,(step==0?"Window ":"Tab ")+(i+1),tile,15,
                        active?Style.Paper:Style.Ink,true,true);
        }
        if(step!=0){
            Style.Fill(g,new Rectangle(22,70,486,38),10,Style.Paper);
            Style.Label(g,step==1?"Switch tabs":step==2?"Drag up":"Drag down",
                        new Rectangle(22,70,486,38),14,Style.Muted,false,true);
        }
        string tip=done && chord==null?"Try again or continue":chord==null?"Hold right here":
            step>=2?(done?"Release right":step==2?"Move up":"Move down"):
            NeedsTap && taps==0?"Tap left once":"Scroll the wheel";
        Style.Label(g,tip,new Rectangle(22,114,486,32),14,Style.Ink,true,true);
    }
}
