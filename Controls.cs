using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Style
{
    public static Color Ink=Color.FromArgb(27,30,42),Muted=Color.FromArgb(93,101,124), Blue=Color.FromArgb(26,105,237),Paper=Color.FromArgb(248,249,252),Gray=Color.FromArgb(231,234,241);
    public static Font Font(float size,bool semibold){return new Font(semibold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel);}
    public static void Label(Graphics g,string text,Rectangle r,float size,Color color,bool bold=false,bool centered=false){
        using(var f=Font(size,bold))
        using(var b=new SolidBrush(color))
        using(var fmt=new StringFormat{Alignment=centered?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(text,f,b,r,fmt);
    }
    public static void Fill(Graphics g,Rectangle rect,int d,Color color){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Art.Round(rect,d))using(var b=new SolidBrush(color))g.FillPath(b,path);
    }
    public static void Landscape(Graphics g,int w,int h){
        var state=g.Save();g.ScaleTransform(w/380f,h/460f);g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Art.Round(new Rectangle(0,0,380,460),42)){
            g.SetClip(path,CombineMode.Intersect);
            using(var b=new LinearGradientBrush(new Rectangle(0,-1,380,462),Color.White,Color.Black,90)){
                b.InterpolationColors=new ColorBlend{Colors=new[]{Color.FromArgb(201,222,255),Color.FromArgb(215,219,255),Color.FromArgb(255,224,213),Color.FromArgb(105,147,230)},Positions=new[]{0f,.37f,.65f,1f}};
                g.FillRectangle(b,0,0,380,460);
            }
            for(int i=0;i<5;i++){
                int top=235+i*44;
                using(var wave=new GraphicsPath()){
                    wave.AddBezier(-10,top-35,142,top-122+40*i,194,top+152-28*i,390,top-118+18*i);
                    wave.AddLine(390,495,-10,495);wave.CloseFigure();
                    using(var b=new LinearGradientBrush(new Rectangle(0,80,380,420),Color.FromArgb(105+i*26,199-37*i,185-31*i,255-20*i),Color.FromArgb(200,40,96,192),65+i*13))
                        g.FillPath(b,wave);
                    using(var p=new Pen(Color.FromArgb(i>2?15:105,255,255,255),1))g.DrawPath(p,wave);
                }
            }
        }g.Restore(state);
    }
}
sealed class Chip : Button
{
    public bool Primary,Chosen,Segment;
    bool hovered;
    public Chip(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;DoubleBuffered=true;}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hovered=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hovered=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(BackColor);
        var rect=new Rectangle(1,1,Width-2,Height-3);
        if(Chosen)Style.Fill(g,new Rectangle(1,2,Width-2,Height-2),15,Color.FromArgb(26,28,44,68));
        if(Primary || Chosen || hovered)Style.Fill(g,rect,Segment?15:20,Primary?(hovered?Color.RoyalBlue:Style.Blue):Chosen?Color.White:Style.Gray);
        Style.Label(g,Text,rect,Segment?13:14,Primary?Color.White:Chosen?Style.Ink:Style.Muted,true,true);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(4,4,Width-8,Height-8));
    }
}
sealed class Switch : CheckBox
{
    public Switch(){Cursor=Cursors.Hand;DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(BackColor);
        Style.Label(g,Checked?"Enabled":"Disabled",new Rectangle(0,0,65,Height),13,Style.Muted);
        Style.Fill(g,new Rectangle(65,4,39,23),23,Checked?Style.Blue:Color.FromArgb(182,186,196));
        g.FillEllipse(Brushes.White,Checked?83:67,6,19,19);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
}
sealed class Pad : Panel {
    public Pad(){DoubleBuffered=true;SetStyle(ControlStyles.Selectable,true);Cursor=Cursors.Cross;}
}
sealed class Row : Panel
{
    public readonly TextBox Input=new ShortcutBox();
    public Command Action;
    public string Caption;
    public Row(int id,string caption){
        Action=(Command)id;Caption=caption;DoubleBuffered=true;
        Input.BorderStyle=BorderStyle.None;Input.Font=Style.Font(13,true);Input.TextAlign=HorizontalAlignment.Center;
        Input.ForeColor=Style.Ink;Input.AccessibleName=caption;Input.BackColor=Style.Paper;
        Input.Bounds=new Rectangle(245,10,145,20);Input.MaxLength=38;
        Input.GotFocus+=delegate{Input.SelectAll();Invalidate();};Input.LostFocus+=delegate{Invalidate();};
        Controls.Add(Input);
        Click+=delegate{Input.Focus();};
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Color.White);
        Glass.Icon(g,Action,22,18,.77f,Style.Muted);
        Style.Label(g,Caption,new Rectangle(42,0,194,35),14,Style.Ink,true);
        Style.Fill(g,new Rectangle(236,4,163,28),14,Style.Paper);
        if(Input.Focused)using(var pen=new Pen(Style.Blue,1.5f))using(var p=Art.Round(new Rectangle(236,4,163,28),14))g.DrawPath(pen,p);
        using(var p=new Pen(Style.Gray))g.DrawLine(p,42,36,399,36);
    }
}

sealed class ShortcutBox : TextBox
{
    protected override bool ProcessCmdKey(ref Message msg,Keys data)
    {
        Keys key=data&Keys.KeyCode;
        if(data==Keys.Back || data==Keys.Delete){Clear();return true;}
        if((data&(Keys.Alt|Keys.Control))!=0 || (key>=Keys.F1 && key<=Keys.F16)){
            string name=key.ToString();
            if(key>=Keys.D0 && key<=Keys.D9) name=name.Substring(1);
            if(key==Keys.Prior)name="PageUp";
            if(key==Keys.Next)name="PageDown";
            if(key==Keys.Return)name="Enter";
            if(key==Keys.Back)name="Backspace";
            if(key==Keys.Escape)name="Esc";
            string shortcut=((data&Keys.Control)!=0?"Ctrl+":"")+((data&Keys.Shift)!=0?"Shift+":"")+((data&Keys.Alt)!=0?"Alt+":"")+name;
            try{Profile.KeysFor(shortcut);Text=shortcut;SelectAll();return true;}catch(FormatException){}
        }
        return base.ProcessCmdKey(ref msg,data);
    }
}
