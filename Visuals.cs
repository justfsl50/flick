using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class Art
{
    public static Color Ink=Color.FromArgb(16,20,29), Panel=Color.FromArgb(34,41,54), Mint=Color.FromArgb(184,213,255);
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
// Delay only the hint. The gesture recognizer never waits for this timer.
sealed class CompassDelay
{
    public const int DelayMs=300;
    int token,stillSince;
    Point anchor;
    bool tracking;
    public bool Ready(int gesture,int start,int now,Point origin,Point pointer,float scale)
    {
        if(!tracking || token!=gesture){
            tracking=true;token=gesture;stillSince=start;anchor=origin;
        }
        if(Math.Max(Math.Abs(pointer.X-anchor.X),Math.Abs(pointer.Y-anchor.Y))>7*scale){
            anchor=pointer;stillSince=now;
        }
        return unchecked((uint)(now-stillSince))>=DelayMs;
    }
}
sealed class Radar : Layer
{
    const uint GetClientAreaAnimation=0x1042;
    [DllImport("user32.dll", EntryPoint="SystemParametersInfoW")]
    static extern bool SystemParametersInfo(uint action,uint parameter,out int value,uint flags);

    public readonly CompassDelay Delay=new CompassDelay();
    readonly List<Point> points=new List<Point>();
    public Profile Profile;
    public Command Selection;
    public bool CancelOnRelease;
    public Point Center;
    public float Zoom;
    public static bool WindowsAnimationsEnabled()
    {
        int enabled;
        return SystemParametersInfo(GetClientAreaAnimation,0,out enabled,0) && enabled!=0;
    }
    public void StartTrail(Point start,bool enabled)
    {
        points.Clear();
        if(enabled)points.Add(start);
    }
    public bool Track(Point pointer)
    {
        if(points.Count==0 || points[points.Count-1]==pointer)return false;
        points.Add(pointer);
        if(points.Count>14)points.RemoveAt(0);
        return true;
    }
    public void Clear()
    {
        Hide();
        points.Clear();
    }
    protected override void PaintLayer(Graphics g)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        for(int i=1;i<points.Count;i++){
            using(var p=new Pen(Color.FromArgb(35+172*i/points.Count,146,196,255),Zoom*(1+2f*i/points.Count))){
                p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,points[i-1],points[i]);
            }
        }
        Glass.Draw(g,Center,Zoom,Profile,Selection,CancelOnRelease);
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
    public Toast():base(false){Cursor=Cursors.Hand;Opacity=.94;}
    protected override void OnPaint(PaintEventArgs e){Style.Label(e.Graphics,"Reopen closed tab",ClientRectangle,14,Color.White,true,true);}
}
