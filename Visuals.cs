using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class Art
{
    public static Color Ink { get { return Style.Paper; } }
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
}

class Overlay : Form
{
    readonly bool pass;
    public Overlay(bool transparent)
    {
        pass = transparent; TopMost = true; ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true; BackColor = Style.Paper; StartPosition = FormStartPosition.Manual;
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
    public string HintText;
    public Point Center;
    public Point Pointer;
    public bool ShowPointer;
    public float Zoom;
    public float Reveal = 1f;
    int revealStart;
    bool revealing;

    public bool UpdateReveal(int nowMs)
    {
        if (!revealing) return false;
        float t = unchecked((uint)(nowMs - revealStart)) / 120f;
        if (t >= 1f) {
            Reveal = 1f;
            revealing = false;
            return true;
        }
        Reveal = 1f - (1f - t) * (1f - t) * (1f - t);
        return true;
    }

    public void BeginReveal(int nowMs, bool animate)
    {
        if (animate) {
            revealStart = nowMs;
            Reveal = 0.08f;
            revealing = true;
        } else {
            Reveal = 1f;
            revealing = false;
        }
    }

    public static bool WindowsAnimationsEnabled()
    {
        int enabled;
        return SystemParametersInfo(GetClientAreaAnimation, 0, out enabled, 0) && enabled != 0;
    }

    public void StartTrail(Point start, bool enabled)
    {
        points.Clear();
        Pointer = start;
        ShowPointer = false;
        if (enabled) points.Add(start);
    }

    public bool Track(Point pointer)
    {
        Pointer = pointer;
        ShowPointer = true;
        if (points.Count == 0 || points[points.Count - 1] == pointer) return false;
        points.Add(pointer);
        if (points.Count > 14) points.RemoveAt(0);
        return true;
    }

    public void Clear()
    {
        Hide();
        points.Clear();
        revealing = false;
        ShowPointer = false;
        Reveal = 1f;
    }

    protected override void PaintLayer(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float r = Math.Max(0f, Math.Min(1f, Reveal));
        float animZoom = Zoom * (0.90f + 0.10f * r);
        Color accent = CancelOnRelease ? Style.Danger : Style.Accent;

        // Live 1:1 elastic magnetic tether and anchor bead drawn BEHIND the glass
        // so sector labels and hub text are never obstructed.
        if (ShowPointer && points.Count > 1) {
            for (int i = 1; i < points.Count; i++) {
                int alpha = (int)((28 + 190 * i / points.Count) * r);
                Color c = Color.FromArgb(alpha, accent.R, accent.G, accent.B);
                using (var p = new Pen(c, Zoom * (1.2f + 2.2f * i / points.Count))) {
                    p.StartCap = p.EndCap = LineCap.Round;
                    g.DrawLine(p, points[i - 1], points[i]);
                }
            }
        }
        if (ShowPointer) {
            float br = 3.8f * Zoom;
            using (var halo = new SolidBrush(Color.FromArgb((int)(96 * r), accent.R, accent.G, accent.B)))
                g.FillEllipse(halo, Pointer.X - br * 1.9f, Pointer.Y - br * 1.9f, br * 3.8f, br * 3.8f);
            Color beadBase = Style.IsLight ? Style.Ink : Color.White;
            using (var bead = new SolidBrush(Color.FromArgb((int)(235 * r), beadBase.R, beadBase.G, beadBase.B)))
                g.FillEllipse(bead, Pointer.X - br, Pointer.Y - br, br * 2f, br * 2f);
        }

        Glass.Draw(g, Center, animZoom, Profile, Selection, CancelOnRelease);

        if (!String.IsNullOrEmpty(HintText) && !CancelOnRelease && r > 0.35f) {
            float pillTop = Center.Y + 86f * Zoom;
            if (pillTop + 23f * Zoom <= Height)
                Glass.DrawHintPill(g, Center.X, pillTop, Zoom, HintText);
        }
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
    readonly System.Text.StringBuilder titleBuf = new System.Text.StringBuilder(200);
    IntPtr thumb, thumbSource, thumbFailedSource;
    Rectangle lastArea;
    string caption;
    float headZoom = 1f;
    bool thumbActive;

    public Preview() : base(true) { Opacity = .94; }

    public void RefreshTab(IntPtr h, Rectangle area, float zoom, bool showThumbnail = true)
    {
        titleBuf.Length = 0;
        GetWindowText(h, titleBuf, titleBuf.Capacity);
        string text = titleBuf.ToString();
        if (caption != text) { caption = text; Invalidate(); }

        int head = (int)(36 * zoom);
        int w = Math.Min(area.Width - 16, (int)(328 * zoom));
        int topOffset = Math.Min(area.Height / 4, (int)(74 * zoom)); // Keep clear of browser tab strip & address bar
        int height = showThumbnail ? Math.Min(area.Height / 2, (w - 16) * area.Height / Math.Max(1, area.Width)) : 0;
        int totalH = showThumbnail ? height + head + 8 : head;
        var targetBounds = new Rectangle(area.Left + (area.Width - w) / 2, area.Top + topOffset, w, totalH);

        bool wantThumb = showThumbnail && thumbFailedSource != h;
        if (Visible && lastArea == area && thumbSource == h && thumbActive == wantThumb) return;
        if (thumbFailedSource != h) thumbFailedSource = IntPtr.Zero;
        lastArea = area;
        headZoom = zoom;
        thumbSource = h;
        thumbActive = wantThumb;

        if (thumb != IntPtr.Zero) { DwmUnregisterThumbnail(thumb); thumb = IntPtr.Zero; }
        Bounds = targetBounds;
        if (!Visible) Show();
        if (wantThumb) {
            if (DwmRegisterThumbnail(Handle, h, out thumb) == 0) {
                var p = new Props { flags = 9, left = 8, top = head, right = w - 8, bottom = head + height, visible = 1 };
                if (DwmUpdateThumbnailProperties(thumb, ref p) == 0) return;
                DwmUnregisterThumbnail(thumb);
                thumb = IntPtr.Zero;
            }
            thumbFailedSource = h;
        }
        Height = head;
        thumbActive = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        int head = Math.Min(Height, (int)(36 * headZoom));
        int barW = Math.Max(3, (int)(4 * headZoom));
        int barH = Math.Max(8, (int)(11 * headZoom));
        int pad = Math.Max(8, (int)(12 * headZoom));
        using (var pen = new Pen(Style.Edge, 1f))
            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        using (var bar = new SolidBrush(Style.Accent))
            g.FillRectangle(bar, pad, (head - barH) / 2, barW, barH);
        Style.Label(g, caption ?? "", new Rectangle(pad * 2, 0, Width - pad * 3, head), 12f * headZoom, Style.Ink, true);
    }

    public void Clear()
    {
        if (thumb != IntPtr.Zero) { DwmUnregisterThumbnail(thumb); thumb = IntPtr.Zero; }
        thumbSource = IntPtr.Zero;
        thumbFailedSource = IntPtr.Zero;
        lastArea = Rectangle.Empty;
        thumbActive = false;
        Hide();
        caption = "";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Clear();
        base.Dispose(disposing);
    }
}

sealed class ModeCue : Overlay
{
    string label = "";
    string sub = "";
    bool emptyWarning;
    float zoom = 1f;

    public ModeCue() : base(true) { Opacity = .92; }

    public void ShowCue(Point anchor, Rectangle area, float scale, string title, string detail, bool warning)
    {
        zoom = Math.Max(1f, scale);
        int w = (int)(186 * zoom);
        int h = (int)(36 * zoom);
        int x = Math.Max(area.Left + 8, Math.Min(area.Right - w - 8, anchor.X - w / 2));
        int y = Math.Max(area.Top + 8, anchor.Y - h - (int)(18 * zoom));
        if (y < area.Top + 8) y = Math.Min(area.Bottom - h - 8, anchor.Y + (int)(22 * zoom));

        bool changed = label != title || sub != detail || emptyWarning != warning;
        label = title;
        sub = detail;
        emptyWarning = warning;
        if (Bounds.Location != new Point(x, y) || Bounds.Size != new Size(w, h))
            Bounds = new Rectangle(x, y, w, h);
        if (!Visible) Show();
        if (changed) Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Width > 1 && Height > 1) {
            using (var path = Art.Round(ClientRectangle, Height)) {
                var old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Style.GlassCard(g, new Rectangle(0, 0, Width - 1, Height - 1), Height, true);
        int dotSize = Math.Max(6, (int)(7 * zoom));
        int pad = (int)(14 * zoom);
        using (var dot = new SolidBrush(emptyWarning ? Style.Subtle : Style.Accent))
            g.FillEllipse(dot, pad, (Height - dotSize) / 2, dotSize, dotSize);
        int textX = pad + dotSize + (int)(8 * zoom);
        if (String.IsNullOrEmpty(sub)) {
            Style.Label(g, label, new Rectangle(textX, 0, Width - textX - pad, Height), 11.5f * zoom, emptyWarning ? Style.Muted : Style.Ink, true);
        } else {
            int split = (int)(Width * 0.56f);
            Style.Label(g, label, new Rectangle(textX, 0, split - textX, Height), 11.5f * zoom, emptyWarning ? Style.Muted : Style.Ink, true);
            Style.Label(g, sub, new Rectangle(split, 0, Width - split - pad, Height), 10f * zoom, Style.Muted, false, true);
        }
    }
}

sealed class Toast : Overlay
{
    float zoom = 1f;
    public void SetZoom(float scale)
    {
        float next = Math.Max(1f, scale);
        if (Math.Abs(zoom - next) > 0.01f) { zoom = next; if (Visible) Invalidate(); }
    }
    public Toast() : base(false) { Cursor = Cursors.Hand; Opacity = .90; }
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Width > 1 && Height > 1) {
            using (var path = Art.Round(ClientRectangle, Height)) {
                var old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Style.GlassCard(g, new Rectangle(0, 0, Width - 1, Height - 1), Height, true);
        int dotSize = Math.Max(6, (int)(7 * zoom));
        int leftPad = (int)(16 * zoom);
        using (var dot = new SolidBrush(Style.Accent))
            g.FillEllipse(dot, leftPad, (Height - dotSize) / 2, dotSize, dotSize);
        int pillW = (int)(82 * zoom);
        int pillH = (int)(22 * zoom);
        int pillX = Width - pillW - (int)(12 * zoom);
        int textX = leftPad + dotSize + (int)(7 * zoom);
        Style.Label(g, "Reopen tab", new Rectangle(textX, 0, Math.Max(10, pillX - textX - (int)(6 * zoom)), Height), 12.5f * zoom, Style.Ink, true);
        var keyPill = new Rectangle(pillX, (Height - pillH) / 2, pillW, pillH);
        Style.FillAndStroke(g, keyPill, Math.Max(4, (int)(6 * zoom)), Style.Elevated, Style.Edge, 1f);
        Style.Label(g, "Ctrl+Shift+T", keyPill, 10f * zoom, Style.Muted, true, true);
    }
}
