using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class Art
{
    public static Color Ink = Color.FromArgb(16, 16, 18), Panel = Color.FromArgb(28, 28, 31), Mint = Color.FromArgb(10, 132, 255);
    public static GraphicsPath Round(Rectangle r, int d)
    {
        var path = new GraphicsPath();
        int maxD = Math.Min(r.Width, r.Height);
        if (d <= 0 || maxD <= 0) {
            path.AddRectangle(r);
            return path;
        }
        if (d > maxD) d = maxD;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
    public static void Text(Graphics g, string text, Rectangle r, Color color, float size)
    {
        using (var font = new Font("Segoe UI Semibold", size, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(color))
        using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            g.DrawString(text, font, b, r, fmt);
    }
}

class Overlay : Form
{
    readonly bool pass;
    public Overlay(bool transparent)
    {
        pass = transparent; TopMost = true; ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true; BackColor = Art.Ink; StartPosition = FormStartPosition.Manual;
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000080 | (pass ? 0x80020 : 0); return p; } }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } base.WndProc(ref m); }
}

// Delay only the hint. The gesture recognizer never waits for this timer.
sealed class CompassDelay
{
    public const int DelayMs = 300;
    int token, stillSince;
    Point anchor;
    bool tracking;
    public bool Ready(int gesture, int start, int now, Point origin, Point pointer, float scale)
    {
        return Ready(gesture, start, now, origin, pointer, scale, DelayMs);
    }
    public bool Ready(int gesture, int start, int now, Point origin, Point pointer, float scale, int delayMs)
    {
        if (!tracking || token != gesture) {
            tracking = true; token = gesture; stillSince = start; anchor = origin;
        }
        if (Math.Max(Math.Abs(pointer.X - anchor.X), Math.Abs(pointer.Y - anchor.Y)) > 7 * scale) {
            anchor = pointer; stillSince = now;
        }
        return unchecked((uint)(now - stillSince)) >= (uint)Math.Max(0, delayMs);
    }
}

sealed class Radar : Layer
{
    const uint GetClientAreaAnimation = 0x1042;
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    static extern bool SystemParametersInfo(uint action, uint parameter, out int value, uint flags);

    public readonly CompassDelay Delay = new CompassDelay();
    readonly List<Point> points = new List<Point>();
    public Profile Profile;
    public Command Selection;
    public bool CancelOnRelease;
    public Point Center;
    public float Zoom;

    public static bool WindowsAnimationsEnabled()
    {
        int enabled;
        return SystemParametersInfo(GetClientAreaAnimation, 0, out enabled, 0) && enabled != 0;
    }

    public void StartTrail(Point start, bool enabled)
    {
        points.Clear();
        if (enabled) points.Add(start);
    }

    public bool Track(Point pointer)
    {
        if (points.Count == 0 || points[points.Count - 1] == pointer) return false;
        points.Add(pointer);
        if (points.Count > 14) points.RemoveAt(0);
        return true;
    }

    public void Clear()
    {
        Hide();
        points.Clear();
    }

    protected override void PaintLayer(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 1; i < points.Count; i++) {
            int alpha = 28 + 185 * i / points.Count;
            Color c = CancelOnRelease ? Color.FromArgb(alpha, 255, 69, 58) : Color.FromArgb(alpha, 64, 156, 255);
            using (var p = new Pen(c, Zoom * (1.2f + 2.0f * i / points.Count))) {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLine(p, points[i - 1], points[i]);
            }
        }
        Glass.Draw(g, Center, Zoom, Profile, Selection, CancelOnRelease);
    }
}

sealed class Preview : Overlay
{
    [StructLayout(LayoutKind.Sequential)]
    struct Props
    {
        public uint flags; public int left, top, right, bottom, sx, sy, ex, ey; public byte opacity;
        public int visible, client;
    }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr id);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr id, ref Props props);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, System.Text.StringBuilder b, int n);
    IntPtr thumb, source;
    string caption;

    public Preview() : base(true) { Opacity = .96; }

    public void RefreshTab(IntPtr h, Rectangle area, float zoom)
    {
        var b = new System.Text.StringBuilder(200); GetWindowText(h, b, b.Capacity);
        if (caption != b.ToString()) { caption = b.ToString(); Invalidate(); }
        if (Visible) return;
        source = h;
        int w = Math.Min(area.Width - 16, (int)(328 * zoom)), head = (int)(38 * zoom);
        int height = Math.Min(area.Height / 2, (w - 16) * area.Height / area.Width);
        Bounds = new Rectangle(area.Left + (area.Width - w) / 2, area.Top + 14, w, height + head + 10);
        Show();
        if (DwmRegisterThumbnail(Handle, source, out thumb) == 0) {
            var p = new Props { flags = 9, left = 8, top = head, right = w - 8, bottom = head + height, visible = 1 };
            if (DwmUpdateThumbnailProperties(thumb, ref p) == 0) return;
        }
        Height = head;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var pen = new Pen(Style.Edge, 1f))
            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        using (var bar = new SolidBrush(Style.Accent))
            g.FillRectangle(bar, 12, 16, 4, 10);
        Style.Label(g, caption ?? "", new Rectangle(24, 0, Width - 36, Math.Min(Height, 38)), 12.5f, Style.Ink, true);
    }

    public void Clear()
    {
        if (thumb != IntPtr.Zero) DwmUnregisterThumbnail(thumb);
        thumb = IntPtr.Zero;
        Hide();
        caption = "";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Clear();
        base.Dispose(disposing);
    }
}

sealed class Toast : Overlay
{
    public Toast() : base(false) { Cursor = Cursors.Hand; Opacity = .90; }
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Width > 1 && Height > 1) {
            using (var path = Art.Round(ClientRectangle, Height)) Region = new Region(path);
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Style.GlassCard(g, new Rectangle(0, 0, Width - 1, Height - 1), Height, true);
        using (var dot = new SolidBrush(Style.Accent))
            g.FillEllipse(dot, 16, (Height - 7) / 2, 7, 7);
        Style.Label(g, "Reopen tab", new Rectangle(30, 0, Width - 122, Height), 12.5f, Style.Ink, true);
        var keyPill = new Rectangle(Width - 94, (Height - 22) / 2, 82, 22);
        Style.FillAndStroke(g, keyPill, 6, Style.Elevated, Style.Edge, 1f);
        Style.Label(g, "Ctrl+Shift+T", keyPill, 10f, Style.Muted, true, true);
    }
}
