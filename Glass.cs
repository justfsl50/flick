using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Glass
{
    static void Lens(Graphics g)
    {
        var bounds = new Rectangle(-74, -74, 148, 148);
        using (var shadow = new SolidBrush(Color.FromArgb(44, 0, 0, 0)))
            g.FillEllipse(shadow, -76, -73, 152, 152);
        using (var fill = new LinearGradientBrush(bounds, Color.FromArgb(232, 35, 43, 57),
            Color.FromArgb(246, 15, 20, 29), 78))
            g.FillEllipse(fill, bounds);
        using (var edge = new Pen(Color.FromArgb(140, 205, 220, 245), 1))
            g.DrawEllipse(edge, bounds);
    }

    static void Caption(Graphics g, string label, Rectangle bounds, Color color, float size)
    {
        using (var font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(color))
        using (var format = new StringFormat {
            Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter })
            g.DrawString(label, font, brush, bounds, format);
    }

    static string DirectionLabel(string label)
    {
        switch (label) {
            case "Close tab or window": return "Close";
            case "Reopen closed tab": return "Reopen tab";
            case "Previous channel": return "Prev channel";
            case "Previous chat": return "Prev chat";
            case "Previous tab": return "Prev tab";
            case "Previous track": return "Prev track";
            case "Clipboard history": return "Clips";
            case "Find in chat": return "Find";
            case "Volume up": return "Vol +";
            case "Volume down": return "Vol \u2212";
            case "Screenshot": return "Snip";
            case "Play/pause": return "Play / pause";
            case "Command palette": case "Commands": return "Cmds";
            case "Duplicate": return "Copy tab";
        }
        return label;
    }

    static string WrapShortcut(string label)
    {
        return label.Replace("+", "+\u200B");
    }

    public static void Draw(Graphics g, Point center, float scale, Profile profile, Command selected, bool cancelOnRelease=false)
    {
        var state = g.Save();
        g.TranslateTransform(center.X, center.Y);
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        Lens(g);

        bool haveActions = false;
        string selection = null;
        for (int i = 0; i < Gestures.Compass.Length; i++) {
            var command = Gestures.Compass[i];
            bool assigned = !String.IsNullOrWhiteSpace(profile.Map[(int)command]);
            bool on = selected == command;
            haveActions |= assigned;

            double angle = i * Math.PI / 4;
            int x = (int)Math.Round(52 * Math.Cos(angle));
            int y = (int)Math.Round(52 * Math.Sin(angle));
            var tile = new Rectangle(x - 21, y - 14, 42, 28);
            if (on) {
                using (var path = Art.Round(tile, 12)) {
                    if (assigned) {
                        using (var fill = new SolidBrush(Art.Mint))
                            g.FillPath(fill, path);
                    } else {
                        using (var border = new Pen(Color.FromArgb(169, 204, 214, 231), 1))
                            g.DrawPath(border, path);
                    }
                }
            }

            if (assigned) {
                string label = profile.Label(command);
                if (on) selection = label;
                string caption = DirectionLabel(label);
                bool chord = caption.IndexOf('+') > 0 && caption.IndexOf(' ') < 0;
                if (chord) caption = WrapShortcut(caption);
                if(caption=="Forward")tile.Inflate(2,0);
                Caption(g, caption, tile, on ? Art.Ink : Color.White, chord || caption=="Forward" ? 9 : 10);
            } else {
                using (var dash = new Pen(Color.FromArgb(on ? 220 : 120, 190, 205, 227), 1.5f))
                    g.DrawLine(dash, x - 4, y, x + 4, y);
                if (on) selection = "Off";
            }
        }

        using (var divider = new Pen(Color.FromArgb(72, 190, 205, 227), 1))
            g.DrawEllipse(divider, -31, -31, 62, 62);

        var centerText = new Rectangle(-30, -23, 60, 46);
        if (cancelOnRelease) {
            Caption(g, "Release\nto cancel", centerText, Color.White, 11);
        } else if (!haveActions) {
            Caption(g, "No drag\nactions", centerText, Color.White, 12);
        } else if (selection != null) {
            Caption(g, WrapShortcut(selection), centerText, Color.White, selection.Length > 9 ? 11 : 12);
        } else {
            using (var dot = new SolidBrush(Color.FromArgb(190, 217, 228, 246)))
                g.FillEllipse(dot, -2, -2, 4, 4);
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
