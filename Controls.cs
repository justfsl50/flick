using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Style
{
    public static Color Ink=Color.FromArgb(244,245,248),Muted=Color.FromArgb(187,191,202),
        Blue=Color.FromArgb(153,200,255),Paper=Color.FromArgb(20,21,24),Gray=Color.FromArgb(47,49,55),
        Surface=Color.FromArgb(29,31,36),Edge=Color.FromArgb(77,77,77),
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
    public int Nav=-1;
    public bool Primary,Chosen,Segment;
    bool hovered;
    public Chip(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;DoubleBuffered=true;}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hovered=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hovered=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(BackColor);
        var rect=new Rectangle(1,1,Width-2,Height-3);
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        if(Nav>=0){
            if(Chosen || hovered)Style.Fill(g,rect,16,Chosen?Color.FromArgb(40,49,63):Style.Gray);
            Color ink=Chosen?Style.Blue:hovered?Style.Ink:Style.Muted;
            var state=g.Save();g.TranslateTransform(24,Height/2);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var p=new Pen(ink,1.65f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
                if(Nav==0){g.DrawLines(p,new[]{new Point(-8,6),new Point(0,-5),new Point(7,4)});g.DrawEllipse(p,5,3,4,4);}
                if(Nav==1){g.DrawEllipse(p,-8,-8,16,16);g.DrawPolygon(p,new[]{new Point(-2,-4),new Point(4,0),new Point(-2,4)});}
                if(Nav==2){for(int j=-1;j<=1;j++){int x=j==0?-3:3;g.DrawLine(p,-8,j*6,x-2,j*6);g.DrawEllipse(p,x-2,j*6-2,4,4);g.DrawLine(p,x+2,j*6,8,j*6);}}
                if(Nav==3){g.DrawRectangle(p,-8,-4,16,11);g.DrawLine(p,-5,-8,5,-8);g.DrawLines(p,new[]{new Point(-3,0),new Point(0,3),new Point(3,0)});}
                if(Nav==4){g.DrawEllipse(p,-8,-8,16,16);Style.Label(g,"?",new Rectangle(-8,-10,16,19),13,ink,true,true);}
            }
            g.Restore(state);
            Style.Label(g,Text,new Rectangle(43,0,Width-45,Height),16,ink,Chosen);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,rect);
            return;
        }
        if(Chosen)Style.Fill(g,new Rectangle(1,2,Width-2,Height-2),10,Color.FromArgb(26,28,44,68));
        if(Primary || Chosen || hovered)Style.Fill(g,rect,Segment?10:12,Primary?(hovered?Color.FromArgb(188,216,251):Style.Blue):Chosen?(hovered?Style.Edge:Segment?Color.FromArgb(46,62,82):Color.FromArgb(57,57,57)):Style.Gray);
        Style.Label(g,Text,rect,Segment?15:16,Primary?Style.Paper:Chosen?(Segment?Style.Blue:Style.Ink):Style.Muted,true,true);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(4,4,Width-8,Height-8));
    }
}
sealed class Switch : CheckBox
{
    public Switch(){Cursor=Cursors.Hand;DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(BackColor);
        Style.Label(g,Checked?"Enabled":"Disabled",new Rectangle(0,0,65,Height),14,Style.Muted);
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
    readonly Chip edit=new Chip{Chosen=true};
    readonly Label editorHint=new Label();
    const string shortcutHint="Press a shortcut or right-click for actions. Delete clears.";
    const string windowsHint="Choose a Windows action from the menu.";
    public Command Action;
    public string Caption;
    string description;
    public void Describe(string value){
        description=value;
        AccessibleName=Caption+", "+value;
        edit.Text=Input.Text.Length==0?"Assign":"Edit";
        edit.AccessibleDescription=Input.Text.Length==0?"Unassigned":Input.Text;
        Invalidate();
    }
    public void SetEditing(bool editing)
    {
        Input.Visible=editorHint.Visible=editing;
        edit.Visible=!editing;
        editorHint.Text=Input.AccessibleDescription=Input.ReadOnly?windowsHint:shortcutHint;
    }
    public Row(int id,string caption){
        Action=(Command)id;Caption=caption;DoubleBuffered=true;
        Input.BorderStyle=BorderStyle.None;Input.Font=Style.Font(15,true);Input.TextAlign=HorizontalAlignment.Center;
        Input.ForeColor=Style.Ink;Input.AccessibleName=caption+" shortcut";Input.BackColor=Style.Paper;
        Input.Bounds=new Rectangle(348,7,178,22);Input.MaxLength=38;
        Input.GotFocus+=delegate{Input.SelectAll();Invalidate();};Input.LostFocus+=delegate{Invalidate();};
        edit.AccessibleName="Edit "+caption+" shortcut";
        edit.BackColor=Style.Paper;edit.Bounds=new Rectangle(463,13,70,34);
        edit.Click+=delegate{OnClick(EventArgs.Empty);};
        editorHint.Font=Style.Font(12,false);editorHint.ForeColor=Style.Ink;
        editorHint.BackColor=Style.Surface;editorHint.Bounds=new Rectangle(341,31,197,29);
        Controls.Add(Input);Controls.Add(editorHint);Controls.Add(edit);
        MouseEnter+=delegate{hover=true;Invalidate();};MouseLeave+=delegate{hover=false;Invalidate();};
        SetEditing(false);
    }
    bool hover;
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Style.Paper);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        if(hover || Input.Visible || Focused)Style.Fill(g,ClientRectangle,16,Style.Surface);
        int id=(int)Action;
        var t=g.Save();g.TranslateTransform(24,30);
        g.RotateTransform(new float[]{0,0,-45,180,-90,90,0,180,45,-135,135}[id]);
        using(var p=new Pen(Style.Blue,2){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
            g.DrawLine(p,0,8,0,-8);g.DrawLines(p,new[]{new Point(-6,-2),new Point(0,-8),new Point(6,-2)});
        }
        g.Restore(t);
        Style.Label(g,Caption,new Rectangle(45,0,120,60),16,Style.Muted);
        Style.Label(g,description=="Off"?"Unassigned":description,new Rectangle(171,0,162,60),17,description=="Off"?Style.Muted:Style.Ink,true);
        if(Input.Visible){
            var field=new Rectangle(339,3,196,27);
            Style.Fill(g,field,8,Style.Paper);
            if(Input.Focused)using(var pen=new Pen(Style.Blue,1.5f))using(var p=Art.Round(field,8))g.DrawPath(pen,p);
        }else{
            string key=Input.Text;
            if(Profile.SystemAction(key) || key=="Duplicate URL")key="System";
            Style.Label(g,key,new Rectangle(335,0,119,60),14,Style.Ink,true,true);
        }
        using(var p=new Pen(Style.Gray))g.DrawLine(p,10,60,535,60);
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
            if(key==Keys.OemOpenBrackets)name="[";if(key==Keys.OemCloseBrackets)name="]";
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
