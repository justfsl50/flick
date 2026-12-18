using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Style
{
    public static Color Ink=Color.FromArgb(239,239,236),Muted=Color.FromArgb(178,179,178),
        Blue=Color.FromArgb(151,195,249),Paper=Color.FromArgb(20,20,20),Gray=Color.FromArgb(47,47,47),
        Surface=Color.FromArgb(31,31,31),Edge=Color.FromArgb(77,77,77),
        Lilac=Color.FromArgb(205,178,246),Gold=Color.FromArgb(244,202,134);
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int key,ref int value,int size);
    public static void Dark(Form f){
        f.ForeColor=Ink;
        f.HandleCreated+=delegate{int on=1;if(DwmSetWindowAttribute(f.Handle,20,ref on,4)!=0)DwmSetWindowAttribute(f.Handle,19,ref on,4);};
    }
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
        Style.Fill(g,new Rectangle(0,0,w,h),22,Color.FromArgb(32,32,31));
        using(var dots=new SolidBrush(Color.FromArgb(63,63,60)))
            for(int x=13;x<w;x+=16)for(int y=18;y<h-10;y+=16)g.FillEllipse(dots,x,y,1.5f,1.5f);
        using(var pen=new Pen(Style.Blue,2)){
            g.DrawArc(pen,61,19,258,258,224,44);
            g.DrawLine(pen,181,14,190,19);g.DrawLine(pen,190,19,182,26);
        }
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
        if(Chosen)Style.Fill(g,new Rectangle(1,2,Width-2,Height-2),10,Color.FromArgb(26,28,44,68));
        if(Primary || Chosen || hovered)Style.Fill(g,rect,Segment?10:12,Primary?(hovered?Color.FromArgb(188,216,251):Style.Blue):Chosen?(hovered?Style.Edge:Color.FromArgb(57,57,57)):Style.Gray);
        Style.Label(g,Text,rect,Segment?13:14,Primary?Style.Paper:Chosen?Style.Ink:Style.Muted,true,true);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(4,4,Width-8,Height-8));
    }
}
sealed class Switch : CheckBox
{
    public Switch(){Cursor=Cursors.Hand;DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(BackColor);
        Style.Label(g,Checked?"Enabled":"Disabled",new Rectangle(0,0,65,Height),13,Style.Muted);
        Style.Fill(g,new Rectangle(65,4,39,23),23,Checked?Style.Blue:Style.Edge);
        g.FillEllipse(Brushes.Black,Checked?83:67,6,19,19);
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
    string description;
    public void Describe(string value){
        description=value;
        AccessibleName=Caption+", "+value;
        Invalidate();
    }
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
        var g=e.Graphics;g.Clear(Style.Surface);
        if(!Input.Visible){
            Style.Label(g,Caption,new Rectangle(12,0,207,35),14,Style.Muted);
            Style.Label(g,description??"Off",new Rectangle(228,0,171,35),14,description=="Off"?Style.Muted:Style.Ink,true);
            using(var line=new Pen(Style.Gray))g.DrawLine(line,12,36,395,36);
            return;
        }
        Glass.Icon(g,Action,22,18,.77f,Style.Muted);
        Style.Label(g,Caption,new Rectangle(42,0,194,35),14,Style.Ink,true);
        Style.Fill(g,new Rectangle(236,4,163,28),14,Style.Paper);
        if(Input.Focused)using(var pen=new Pen(Style.Blue,1.5f))using(var p=Art.Round(new Rectangle(236,4,163,28),14))g.DrawPath(pen,p);
        using(var p=new Pen(Style.Gray))g.DrawLine(p,42,36,399,36);
    }
}

sealed class ShortcutBox : TextBox
{
    protected override void OnKeyPress(KeyPressEventArgs e){
        // Printable text is never a gesture. Accept only validated key chords.
        if(!Char.IsControl(e.KeyChar))e.Handled=true;
        base.OnKeyPress(e);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys data)
    {
        if(ReadOnly)return base.ProcessCmdKey(ref msg,data);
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

sealed class DarkMenu : ToolStripProfessionalRenderer {
    public DarkMenu():base(new Palette()){RoundedEdges=false;}
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Style.Surface);}
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
        using(var brush=new SolidBrush(e.Item.Selected?Style.Blue:Style.Surface))e.Graphics.FillRectangle(brush,new Rectangle(Point.Empty,e.Item.Size));
    }
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){
        e.ArrowColor=e.Item.Selected?Style.Paper:Style.Ink;base.OnRenderArrow(e);
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
        e.TextColor=e.Item.Selected?Style.Paper:e.Item.Enabled?Style.Ink:Style.Muted;
        TextRenderer.DrawText(e.Graphics,e.Text,e.TextFont,e.TextRectangle,e.TextColor,e.TextFormat);
    }
    sealed class Palette:ProfessionalColorTable{
        public override Color ToolStripDropDownBackground{get{return Style.Surface;}}
        public override Color ImageMarginGradientBegin{get{return Style.Surface;}}
        public override Color ImageMarginGradientMiddle{get{return Style.Surface;}}
        public override Color ImageMarginGradientEnd{get{return Style.Surface;}}
        public override Color MenuItemSelected{get{return Style.Edge;}}
        public override Color MenuItemBorder{get{return Style.Edge;}}
        public override Color MenuBorder{get{return Style.Gray;}}
    }
}
