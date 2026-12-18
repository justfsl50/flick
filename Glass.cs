using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Glass
{
    public static void Icon(Graphics g,Command c,float x,float y,float s,Color color)
    {
        var state=g.Save(); g.TranslateTransform(x,y);g.ScaleTransform(s,s);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var p=new Pen(color,1.9f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
            switch(c){
                case Command.Open:g.DrawLine(p,-8,0,8,0);g.DrawLine(p,0,-8,0,8);break;
                case Command.Close:g.DrawLine(p,-6,-6,6,6);g.DrawLine(p,-6,6,6,-6);break;
                case Command.Back: case Command.Forward:
                    if(c==Command.Back)g.ScaleTransform(-1,1);
                    g.DrawLine(p,-8,0,8,0);g.DrawLines(p,new[]{new Point(1,-7),new Point(8,0),new Point(1,7)});break;
                case Command.Restore:
                    g.DrawArc(p,-8,-8,16,16,210,292);
                    g.DrawLines(p,new[]{new Point(-8,-9),new Point(-8,-3),new Point(-2,-3)});break;
                case Command.Duplicate:
                    using(var path=Art.Round(new Rectangle(-3,-3,12,12),5))g.DrawPath(p,path);
                    using(var path=new GraphicsPath()){
                        path.AddLine(-7,3,-7,-5);path.AddArc(-7,-8,5,5,180,90);path.AddLine(-4,-8,3,-8);g.DrawPath(p,path);
                    }break;
                case Command.History:
                    g.DrawEllipse(p,-8,-8,16,16);g.DrawLines(p,new[]{new Point(0,-5),Point.Empty,new Point(4,2)});break;
                case Command.Fullscreen:
                    for(int i=0;i<4;i++){g.DrawLines(p,new[]{new Point(3,-8),new Point(8,-8),new Point(8,-3)});g.RotateTransform(90);}break;
                case Command.Next:case Command.Previous:
                    if(c==Command.Next)g.RotateTransform(180);
                    g.DrawLines(p,new[]{new Point(-6,1),new Point(0,-5),new Point(6,1)});g.DrawLine(p,0,-5,0,8);break;
            }
        }
        g.Restore(state);
    }
    static void Lens(Graphics g,int radius,int opacity)
    {
        int r=radius;
        var rect=new Rectangle(-r,-r,2*r,2*r);
        using(var wash=new LinearGradientBrush(rect,Color.FromArgb(opacity,62,62,61),Color.FromArgb(opacity+30,17,17,16),76))
            g.FillEllipse(wash,rect);
        using(var lighting=new LinearGradientBrush(rect,Color.FromArgb(200,255,255,255),Color.FromArgb(36,255,255,255),65)){
            lighting.InterpolationColors=new ColorBlend{
                Colors=new[]{Color.FromArgb(216,255,255,255),Color.FromArgb(56,247,251,255),Color.FromArgb(28,255,255,255),Color.FromArgb(161,240,250,255)},
                Positions=new[]{0f,.34f,.73f,1f}};
            using(var p=new Pen(lighting,1.25f))g.DrawEllipse(p,rect);
        }
    }
    static string Symbol(string value){
        switch(value){
            case "Task view":return "Tasks";
            case "Desktop":return "Desk";
            case "Screenshot":return "Snip";
            case "Volume up":return "Vol +";
            case "Volume down":return "Vol -";
            case "Left desktop":return "Desk <";
            case "Right desktop":return "Desk >";
            case "Prev window":case "Prev track":return "Prev";
            case "Next window":case "Next track":return "Next";
            case "Play/pause":return "Play";
            case "Clipboard history":return "Clips";
        }
        string[] parts=value.Split('+');return parts[parts.Length-1];
    }
    public static void Draw(Graphics g,Point center,float scale,Profile profile,Command selected)
    {
        var state=g.Save();g.TranslateTransform(center.X,center.Y);g.ScaleTransform(scale,scale);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        // A single translucent surface keeps text legible over both light
        // documents and dark editors. Unassigned directions stay empty.
        using(var shadow=new SolidBrush(Color.FromArgb(42,0,0,0)))
            g.FillEllipse(shadow,-96,-93,192,192);
        Lens(g,94,185);
        var defaults=profile.Template().Map;
        for(int i=0;i<8;i++){
            var c=Gestures.Compass[i];
            string binding=profile.Map[(int)c];
            if(String.IsNullOrEmpty(binding))continue;
            bool on=selected==c;
            double angle=i*Math.PI/4;
            float x=(float)Math.Cos(angle)*70,y=(float)Math.Sin(angle)*70;
            bool system=Profile.SystemAction(binding);
            bool custom=binding!=defaults[(int)c];
            if(on){
                using(var accent=new SolidBrush(binding=="Ctrl+W"?Color.FromArgb(255,169,160):Art.Mint))
                    g.FillEllipse(accent,x-21,y-21,42,42);
            }
            Color fg=on?Art.Ink:Color.FromArgb(244,255,255,255);
            if(system || custom){
                Art.Text(g,Symbol(binding),new Rectangle((int)x-21,(int)y-10,42,20),fg,10);
            }else if(binding=="Ctrl+P" || binding=="Ctrl+Shift+P"){
                // File search and command palette share a search glyph.
                using(var pen=new Pen(fg,1.8f){EndCap=LineCap.Round}){
                    g.DrawEllipse(pen,x-8,y-8,12,12);
                    g.DrawLine(pen,x+3,y+3,x+8,y+8);
                }
            }else Icon(g,c,x,y,1,fg);
        }
        using(var line=new Pen(Color.FromArgb(43,255,255,255),1))g.DrawEllipse(line,-46,-46,92,92);
        if(selected!=Command.None){
            string label=profile.Label(selected);
            string keys=profile.Map[(int)selected];
            if(String.IsNullOrEmpty(keys)){
                Art.Text(g,"Off",new Rectangle(-40,-11,80,22),Color.LightGray,12);
            }else{
                if(keys=="Duplicate URL")keys="Open URL";
                if(keys==label)keys="Release";
                if(label=="Clipboard history")label="Clipboard";
                Art.Text(g,label,new Rectangle(-44,-22,88,20),Color.White,label.Length>11?10:12);
                Art.Text(g,keys,new Rectangle(-44,4,88,18),Art.Mint,keys.Length>12?9:10);
            }
        }else{
            using(var p=new Pen(Color.FromArgb(159,255,255,255),1.3f))g.DrawEllipse(p,-8,-8,16,16);
            g.FillEllipse(Brushes.White,-2,-2,4,4);
        }
        g.Restore(state);
    }
}

// Per-pixel alpha for the click-through overlay. No screen capture or color key.
abstract class Layer : Overlay
{
    [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend {public byte op,flags,alpha,format;}
    [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr h,IntPtr screen,ref Point dst,ref Size size,IntPtr dc,ref Point src,int key,ref Blend blend,int flags);
    [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr h);
    [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr h);
    [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr bitmap);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr h);
    protected Layer():base(true){}
    protected abstract void PaintLayer(Graphics g);
    public bool Painted {get;private set;}
    public void Present()
    {
        using(var surface=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb)){
            using(var g=Graphics.FromImage(surface)){g.Clear(Color.Transparent);PaintLayer(g);}
            IntPtr dc=CreateCompatibleDC(IntPtr.Zero),bits=IntPtr.Zero,old=IntPtr.Zero;
            try{
                bits=surface.GetHbitmap(Color.FromArgb(0));old=SelectObject(dc,bits);
                var size=Size;var dst=Location;var src=Point.Empty;
                var blend=new Blend{alpha=255,format=1};
                Painted=UpdateLayeredWindow(Handle,IntPtr.Zero,ref dst,ref size,dc,ref src,0,ref blend,2); if(!Painted)
                    Hide();
            }finally{
                if(old!=IntPtr.Zero)SelectObject(dc,old);
                if(bits!=IntPtr.Zero)DeleteObject(bits);
                DeleteDC(dc);
            }
        }
    }
}
