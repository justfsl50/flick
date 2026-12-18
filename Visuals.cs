using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class Art
{
    public static Color Ink=Color.FromArgb(16,20,29), Panel=Color.FromArgb(34,41,54), Mint=Color.FromArgb(91,239,201);
    public static GraphicsPath Round(Rectangle r,int d)
    {
        var path=new GraphicsPath();
        path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);
        path.CloseFigure();return path;
    }
    public static void Text(Graphics g,string text,Rectangle r,Color color,float size)
    {
        using(var font=new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))
        using(var fmt=new StringFormat {Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(text,font,b,r,fmt);
    }
    public static void Compass(Graphics g,Point center,float scale,Profile profile,Command selected)
    {
        var state=g.Save();g.TranslateTransform(center.X,center.Y);g.ScaleTransform(scale,scale);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var bg=new SolidBrush(Ink))g.FillEllipse(bg,-156,-156,312,312);
        using(var ring=new Pen(Panel,2))g.DrawEllipse(ring,-151,-151,302,302);
        for(int i=0;i<8;i++){
            var c=Gestures.Compass[i];bool on=c==selected;
            double a=i*Math.PI/4;
            var r=new Rectangle((int)(Math.Cos(a)*104)-44,(int)(Math.Sin(a)*104)-16,88,32);
            using(var path=Round(r,24))using(var brush=new SolidBrush(on?Mint:Panel))g.FillPath(brush,path);
            Text(g,profile.Label(c),r,on?Ink:Color.White,12);
        }
        Text(g,selected==Command.None?"FLICK":profile.Label(selected),new Rectangle(-56,-20,112,40),Mint,14);
        g.Restore(state);
    }
}
class Overlay : Form
{
    readonly bool pass;
    public Overlay(bool transparent)
    {
        pass=transparent;TopMost=true;ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;
        DoubleBuffered=true;BackColor=Art.Ink;StartPosition=FormStartPosition.Manual;
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08000080|(pass?0x80020:0);return p;}}
    protected override void WndProc(ref Message m){if(m.Msg==0x21){m.Result=(IntPtr)3;return;}base.WndProc(ref m);}
}
sealed class Radar : Overlay
{
    public readonly List<Point> Points=new List<Point>();
    public Profile Profile;
    public Command Selection;
    public bool Ring;
    public Point Center;
    public float Zoom;
    public Radar():base(true){BackColor=TransparencyKey=Color.Fuchsia;}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        if(Ring)Art.Compass(g,Center,Zoom,Profile,Selection);
        for(int i=1;i<Points.Count;i++){
            using(var p=new Pen(Color.FromArgb(25+65*i/Points.Count,100+140*i/Points.Count,100+105*i/Points.Count),Zoom*(1+4f*i/Points.Count))){
                p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,Points[i-1],Points[i]);
            }
        }
    }
}
sealed class Preview : Overlay
{
    [StructLayout(LayoutKind.Sequential)]struct Props{
        public uint flags;public int left,top,right,bottom,sx,sy,ex,ey;public byte opacity;
        public int visible,client;
    }
    [DllImport("dwmapi.dll")]static extern int DwmRegisterThumbnail(IntPtr dest,IntPtr src,out IntPtr id);
    [DllImport("dwmapi.dll")]static extern int DwmUpdateThumbnailProperties(IntPtr id,ref Props props);
    [DllImport("dwmapi.dll")]static extern int DwmUnregisterThumbnail(IntPtr id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,System.Text.StringBuilder b,int n);
    IntPtr thumb,source;
    string caption;
    public Preview():base(true){Opacity=.98;}
    public void RefreshTab(IntPtr h,Rectangle area,float zoom)
    {
        var b=new System.Text.StringBuilder(200);GetWindowText(h,b,b.Capacity);
        if(caption!=b.ToString()){caption=b.ToString();Invalidate();}
        if(Visible)return;
        source=h;
        int w=Math.Min(area.Width-16,(int)(320*zoom)),head=(int)(42*zoom);
        int height=Math.Min(area.Height/2,(w-16)*area.Height/area.Width);
        Bounds=new Rectangle(area.Left+(area.Width-w)/2,area.Top+12,w,height+head+8);
        Show();
        if(DwmRegisterThumbnail(Handle,source,out thumb)==0){
            var p=new Props{flags=9,left=8,top=head,right=w-8,bottom=head+height,visible=1};
            if(DwmUpdateThumbnailProperties(thumb,ref p)==0)return;
        }
        Height=head;
    }
    protected override void OnPaint(PaintEventArgs e){Art.Text(e.Graphics,caption,new Rectangle(6,0,Width-12,Math.Min(Height,42)),Art.Mint,13);}
    public void Clear(){if(thumb!=IntPtr.Zero)DwmUnregisterThumbnail(thumb);thumb=IntPtr.Zero;Hide();caption="";}
    protected override void Dispose(bool disposing){if(disposing)Clear();base.Dispose(disposing);}
}
sealed class Toast : Overlay
{
    public Toast():base(false){Cursor=Cursors.Hand;}
    protected override void OnPaint(PaintEventArgs e){Art.Text(e.Graphics,"Close sent     /     Undo",ClientRectangle,Art.Mint,14);}
}
