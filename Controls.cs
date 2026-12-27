using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

interface IThemeAware
{
    void ApplyTheme();
}

static class Style
{
    // "Quiet Precision" design tokens: neutral charcoal (Dark) / calm ceramic (Light)
    // with restrained violet accents and crisp 1px hairlines.
    static ThemeMode themeMode = ThemeMode.System;
    static bool isLight = ResolveSystemLight();

    public static ThemeMode Theme { get { return themeMode; } }
    public static bool IsLight { get { return isLight; } }

    public static bool SetTheme(ThemeMode mode)
    {
        bool prev = isLight;
        themeMode = mode;
        isLight = mode == ThemeMode.Light ? true : mode == ThemeMode.Dark ? false : ResolveSystemLight();
        return isLight != prev;
    }

    public static bool RefreshSystemTheme()
    {
        if (themeMode != ThemeMode.System) return false;
        bool prev = isLight;
        isLight = ResolveSystemLight();
        return isLight != prev;
    }

    public static void RefreshOpenForms()
    {
        var open = new List<Form>();
        foreach (Form f in Application.OpenForms) open.Add(f);
        for (int i = 0; i < open.Count; i++) {
            var f = open[i];
            if (f == null || f.IsDisposed) continue;
            var aware = f as IThemeAware;
            if (aware != null) aware.ApplyTheme();
        }
    }

    static bool ResolveSystemLight()
    {
#if FLICK_SMOKE
        return false;
#else
        try {
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false)) {
                if (key == null) return false;
                object val = key.GetValue("AppsUseLightTheme");
                return val != null && Convert.ToInt32(val) == 1;
            }
        } catch (Exception) {
            return false;
        }
#endif
    }

    // Semantic surface & border tokens
    public static Color Paper { get { return isLight ? Color.FromArgb(246, 246, 249) : Color.FromArgb(18, 18, 21); } }
    public static Color Rail { get { return isLight ? Color.FromArgb(238, 238, 243) : Color.FromArgb(22, 22, 26); } }
    public static Color Surface { get { return isLight ? Color.FromArgb(255, 255, 255) : Color.FromArgb(27, 27, 32); } }
    public static Color SurfaceHover { get { return isLight ? Color.FromArgb(242, 242, 247) : Color.FromArgb(33, 33, 40); } }
    public static Color Elevated { get { return isLight ? Color.FromArgb(234, 234, 242) : Color.FromArgb(39, 39, 47); } }
    public static Color InputBg { get { return isLight ? Color.FromArgb(239, 239, 244) : Color.FromArgb(15, 15, 18); } }
    public static Color Gray { get { return isLight ? Color.FromArgb(224, 224, 232) : Color.FromArgb(42, 42, 50); } }
    public static Color Edge { get { return isLight ? Color.FromArgb(202, 202, 214) : Color.FromArgb(58, 58, 70); } }
    public static Color Hairline { get { return isLight ? Color.FromArgb(22, 20, 20, 32) : Color.FromArgb(24, 255, 255, 255); } }
    public static Color GridLine { get { return isLight ? Color.FromArgb(18, 20, 20, 32) : Color.FromArgb(14, 255, 255, 255); } }

    // Semantic ink tokens
    public static Color Ink { get { return isLight ? Color.FromArgb(20, 20, 26) : Color.FromArgb(243, 243, 246); } }
    public static Color Muted { get { return isLight ? Color.FromArgb(90, 90, 104) : Color.FromArgb(160, 160, 173); } }
    public static Color Subtle { get { return isLight ? Color.FromArgb(106, 106, 122) : Color.FromArgb(136, 136, 152); } }

    // Restrained violet accent tokens (Dark button fill #6E52E8 gives 5.20:1 contrast with white text)
    public static Color Accent { get { return isLight ? Color.FromArgb(103, 73, 230) : Color.FromArgb(110, 82, 232); } }
    public static Color AccentHover { get { return isLight ? Color.FromArgb(88, 59, 212) : Color.FromArgb(120, 92, 236); } }
    public static Color AccentPressed { get { return isLight ? Color.FromArgb(74, 48, 188) : Color.FromArgb(92, 66, 212); } }
    public static Color AccentTint { get { return isLight ? Color.FromArgb(240, 237, 255) : Color.FromArgb(32, 28, 54); } }
    public static Color AccentTintHover { get { return isLight ? Color.FromArgb(230, 224, 255) : Color.FromArgb(42, 36, 70); } }
    public static Color AccentBorder { get { return isLight ? Color.FromArgb(164, 146, 242) : Color.FromArgb(118, 96, 218); } }
    public static Color FocusRing { get { return isLight ? Color.FromArgb(103, 73, 230) : Color.FromArgb(164, 146, 255); } }
    public static Color Blue { get { return isLight ? Color.FromArgb(86, 56, 208) : Color.FromArgb(178, 162, 255); } }

    // Status & keycap tokens
    public static Color Success { get { return isLight ? Color.FromArgb(18, 118, 67) : Color.FromArgb(61, 214, 140); } }
    public static Color SuccessTint { get { return isLight ? Color.FromArgb(230, 247, 238) : Color.FromArgb(20, 46, 34); } }
    public static Color Danger { get { return isLight ? Color.FromArgb(194, 40, 46) : Color.FromArgb(245, 92, 98); } }
    public static Color DangerTint { get { return isLight ? Color.FromArgb(253, 237, 238) : Color.FromArgb(52, 24, 28); } }
    public static Color DangerPressed { get { return isLight ? Color.FromArgb(249, 220, 222) : Color.FromArgb(68, 28, 32); } }
    public static Color KeyCapShadow { get { return isLight ? Color.FromArgb(216, 216, 226) : Color.FromArgb(10, 10, 13); } }
    public static Color KeyCapInk { get { return isLight ? Color.FromArgb(34, 34, 44) : Color.FromArgb(232, 232, 240); } }
    public static Color OnAccent { get { return Color.White; } }

    static readonly string DisplayRegular;
    static readonly string DisplaySemi;
    static readonly bool DisplaySemiBoldFlag;
    static readonly string TextRegular;
    static readonly string TextSemi;
    static readonly bool TextSemiBoldFlag;
    static readonly string MonoFamily;

    static Style()
    {
        var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try {
            using (var col = new InstalledFontCollection()) {
                FontFamily[] fams = col.Families;
                for (int i = 0; i < fams.Length; i++) installed.Add(fams[i].Name);
            }
        } catch (Exception) { }

        DisplayRegular = installed.Contains("Segoe UI Variable Display") ? "Segoe UI Variable Display" : "Segoe UI";
        if (installed.Contains("Segoe UI Variable Display Semib")) {
            DisplaySemi = "Segoe UI Variable Display Semib";
            DisplaySemiBoldFlag = false;
        } else if (installed.Contains("Segoe UI Semibold")) {
            DisplaySemi = "Segoe UI Semibold";
            DisplaySemiBoldFlag = false;
        } else {
            DisplaySemi = DisplayRegular;
            DisplaySemiBoldFlag = true;
        }

        TextRegular = installed.Contains("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
        if (installed.Contains("Segoe UI Variable Text Semib")) {
            TextSemi = "Segoe UI Variable Text Semib";
            TextSemiBoldFlag = false;
        } else if (installed.Contains("Segoe UI Semibold")) {
            TextSemi = "Segoe UI Semibold";
            TextSemiBoldFlag = false;
        } else {
            TextSemi = TextRegular;
            TextSemiBoldFlag = true;
        }

        MonoFamily = installed.Contains("Cascadia Mono") ? "Cascadia Mono" : "Consolas";
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int key, ref int value, int size);
    [DllImport("user32.dll")]
    static extern uint GetDpiForWindow(IntPtr h);

    public static float DpiScale(Control c)
    {
        try {
            if (c != null && c.IsHandleCreated) {
                uint dpi = GetDpiForWindow(c.Handle);
                if (dpi >= 72 && dpi <= 480) return Math.Max(1f, Math.Min(2.5f, dpi / 96f));
            }
        } catch (EntryPointNotFoundException) { }
        catch (Exception) { }
        try {
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
                return Math.Max(1f, Math.Min(2.5f, g.DpiX / 96f));
        } catch (Exception) { return 1f; }
    }

    static int ColorRef(Color c)
    {
        return c.R | (c.G << 8) | (c.B << 16);
    }

    public static void ApplyChromeNow(Form f)
    {
        if (f == null || f.IsDisposed) return;
        f.ForeColor = Ink;
        if (!f.IsHandleCreated) return;
        try {
            int dark = isLight ? 0 : 1;
            if (DwmSetWindowAttribute(f.Handle, 20, ref dark, 4) != 0)
                DwmSetWindowAttribute(f.Handle, 19, ref dark, 4);
            // Windows 11 rounded corners, hairline border, matching caption & Mica backdrop.
            int corner = 2;
            DwmSetWindowAttribute(f.Handle, 33, ref corner, 4);
            int border = ColorRef(Edge);
            DwmSetWindowAttribute(f.Handle, 34, ref border, 4);
            int caption = ColorRef(Rail);
            DwmSetWindowAttribute(f.Handle, 35, ref caption, 4);
            int text = ColorRef(Ink);
            DwmSetWindowAttribute(f.Handle, 36, ref text, 4);
            int backdrop = 2; // DWMSBT_MAINWINDOW (Mica)
            DwmSetWindowAttribute(f.Handle, 38, ref backdrop, 4);
        } catch (Exception) { }
    }

    public static void ApplyChrome(Form f)
    {
        if (f == null) return;
        f.ForeColor = Ink;
        if (f.IsHandleCreated) ApplyChromeNow(f);
        f.HandleCreated += delegate { ApplyChromeNow(f); };
    }

    public static void Dark(Form f)
    {
        ApplyChrome(f);
    }

    public static Color Lerp(Color a, Color b, float t)
    {
        if (t <= 0f) return a;
        if (t >= 1f) return b;
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    public static void DrawFocusRing(Graphics g, Rectangle rect, int radius)
    {
        if (rect.Width <= 2 || rect.Height <= 2) return;
        Stroke(g, rect, radius, FocusRing, 1.8f);
    }

    public static void GlassCard(Graphics g, Rectangle rect, int d, bool elevated = false)
    {
        if (rect.Width <= 1 || rect.Height <= 1) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color fill = elevated ? Elevated : Surface;
        Color border = elevated ? Edge : Gray;
        FillAndStroke(g, rect, d, fill, border, 1f);
        if (!isLight) {
            int inset = Math.Max(4, d / 2);
            if (rect.Width > inset * 2 + 2) {
                using (var pen = new Pen(Color.FromArgb(20, 255, 255, 255), 1f))
                    g.DrawLine(pen, rect.X + inset, rect.Y + 1, rect.Right - inset, rect.Y + 1);
            }
        }
    }

    static readonly Dictionary<int, Font> FontCache = new Dictionary<int, Font>();
    static readonly object FontGate = new object();
    static Icon cachedAppIcon;
    public static readonly StringFormat LeftFormat = new StringFormat {
        Alignment = StringAlignment.Near,
        LineAlignment = StringAlignment.Center,
        Trimming = StringTrimming.EllipsisCharacter,
        FormatFlags = StringFormatFlags.NoWrap
    };
    public static readonly StringFormat CenterFormat = new StringFormat {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        Trimming = StringTrimming.EllipsisCharacter,
        FormatFlags = StringFormatFlags.NoWrap
    };

    static Icon cachedPausedIcon;
    public static Icon AppIcon {
        get {
            if (cachedAppIcon == null) {
                try { cachedAppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
                catch (Exception) { }
            }
            return cachedAppIcon;
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon AppIconPaused {
        get {
            if (cachedPausedIcon != null) return cachedPausedIcon;
            try {
                using (var bmp = new Bitmap(32, 32)) {
                    using (var g = Graphics.FromImage(bmp)) {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.Clear(Color.Transparent);
                        // Dimmed neutral slate badge so paused state reads clearly at 16px in the tray.
                        using (var bg = new SolidBrush(Color.FromArgb(238, 32, 32, 40)))
                            g.FillEllipse(bg, 1, 1, 30, 30);
                        using (var rim = new Pen(Color.FromArgb(190, 150, 150, 168), 2.2f))
                            g.DrawEllipse(rim, 3, 3, 26, 26);
                        // Crisp amber pause bars centered.
                        using (var bar = new SolidBrush(Color.FromArgb(245, 185, 66))) {
                            g.FillRectangle(bar, 10, 9, 4.5f, 14);
                            g.FillRectangle(bar, 17.5f, 9, 4.5f, 14);
                        }
                    }
                    IntPtr hIcon = bmp.GetHicon();
                    try {
                        using (var temp = Icon.FromHandle(hIcon))
                            cachedPausedIcon = (Icon)temp.Clone();
                    } finally {
                        DestroyIcon(hIcon);
                    }
                }
            } catch (Exception) {
                return AppIcon;
            }
            return cachedPausedIcon;
        }
    }

    static float QuantizeFontSize(float size)
    {
        float clamped = Math.Max(6f, Math.Min(72f, size));
        return (float)Math.Round(clamped * 2f) / 2f;
    }

    public static Font Font(float size, bool semibold)
    {
        float q = QuantizeFontSize(size);
        bool display = q >= 18f;
        int key = ((int)Math.Round(q * 2f) << 3) | (display ? 4 : 0) | (semibold ? 1 : 0);
        lock (FontGate) {
            Font f;
            if (!FontCache.TryGetValue(key, out f)) {
                string family = display ? (semibold ? DisplaySemi : DisplayRegular) : (semibold ? TextSemi : TextRegular);
                FontStyle style = semibold && (display ? DisplaySemiBoldFlag : TextSemiBoldFlag) ? FontStyle.Bold : FontStyle.Regular;
                f = new Font(family, q, style, GraphicsUnit.Pixel);
                FontCache[key] = f;
            }
            return f;
        }
    }

    public static Font Mono(float size, bool bold)
    {
        float q = QuantizeFontSize(size);
        int key = ((int)Math.Round(q * 2f) << 3) | (bold ? 3 : 2);
        lock (FontGate) {
            Font f;
            if (!FontCache.TryGetValue(key, out f)) {
                f = new Font(MonoFamily, q, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
                FontCache[key] = f;
            }
            return f;
        }
    }

    public static void Label(Graphics g, string text, Rectangle r, float size, Color color, bool bold = false, bool centered = false)
    {
        using (var b = new SolidBrush(color))
            g.DrawString(text, Font(size, bold), b, r, centered ? CenterFormat : LeftFormat);
    }

    public static void Fill(Graphics g, Rectangle rect, int d, Color color)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Art.Round(rect, d))
        using (var b = new SolidBrush(color))
            g.FillPath(b, path);
    }

    public static void Stroke(Graphics g, Rectangle rect, int d, Color color, float width = 1f)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Art.Round(rect, d))
        using (var p = new Pen(color, width))
            g.DrawPath(p, path);
    }

    public static void FillAndStroke(Graphics g, Rectangle rect, int d, Color fill, Color border, float width = 1f)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Art.Round(rect, d)) {
            using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            using (var p = new Pen(border, width)) g.DrawPath(p, path);
        }
    }

    public static void KeyCaps(Graphics g, string shortcut, Rectangle area, bool rightAlign, bool active)
    {
        if (String.IsNullOrWhiteSpace(shortcut)) {
            Label(g, "Unassigned", area, 12.5f, Subtle, false, rightAlign);
            return;
        }
        float ks = Math.Max(1f, Math.Min(1.5f, area.Height / 58f));
        bool isSystem = Profile.SystemAction(shortcut) || shortcut == "Duplicate URL";
        if (isSystem) {
            var f = Font(11.5f * ks, true);
            int w = Math.Min(area.Width, (int)Math.Ceiling(g.MeasureString(shortcut, f).Width) + (int)(20 * ks));
            int h = (int)(25 * ks);
            int x = rightAlign ? area.Right - w : area.X;
            int y = area.Y + (area.Height - h) / 2;
            var pill = new Rectangle(x, y, w, h);
            FillAndStroke(g, pill, (int)(6 * ks), AccentTint, AccentBorder, 1f);
            using (var b = new SolidBrush(Blue))
                g.DrawString(shortcut, f, b, pill, CenterFormat);
            return;
        }
        string[] parts = shortcut.Split('+');
        int gap = Math.Max(3, (int)((parts.Length >= 3 ? 3.5f : 5f) * ks));
        int total = 0;
        int[] widths = new int[parts.Length];
        Font mf = null;
        for (int attempt = 0; attempt < 2; attempt++) {
            float padX = (parts.Length >= 3 ? 10f : 14f) * ks;
            float minW = (parts.Length >= 3 ? 21f : 26f) * ks;
            mf = Mono(Math.Max(9.5f, 11.5f * ks), true);
            gap = Math.Max(3, (int)((parts.Length >= 3 ? 3.5f : 5f) * ks));
            total = 0;
            for (int i = 0; i < parts.Length; i++) {
                string token = parts[i].Trim();
                int tw = Math.Max((int)minW, (int)Math.Ceiling(g.MeasureString(token, mf).Width + padX));
                widths[i] = tw;
                total += tw;
            }
            total += gap * (parts.Length - 1);
            if (attempt == 0 && total > area.Width && total > 0) {
                ks = Math.Max(0.76f, ks * ((float)area.Width / total) * 0.98f);
                continue;
            }
            break;
        }
        int px = rightAlign ? Math.Max(area.X, area.Right - total) : area.X;
        int ph = (int)(25 * Math.Max(0.9f, ks));
        int py = area.Y + (area.Height - ph) / 2;
        using (var brush = new SolidBrush(active ? Ink : KeyCapInk)) {
            for (int i = 0; i < parts.Length; i++) {
                int avail = area.Right - px;
                if (avail < 12) break;
                int w = Math.Min(widths[i], avail);
                var cap = new Rectangle(px, py, w, ph);
                Fill(g, new Rectangle(px, py + 1, w, ph), (int)(6 * ks), KeyCapShadow);
                FillAndStroke(g, cap, (int)(6 * ks), active ? Elevated : Surface, active ? AccentBorder : Edge, 1f);
                g.DrawString(parts[i].Trim(), mf, brush, cap, CenterFormat);
                px += w + gap;
            }
        }
    }

    static readonly float[] DirectionAngles = { 0, 0, -45, 180, -90, 90, 0, 180, 45, -135, 135 };

    public static void DrawDirectionIcon(Graphics g, int commandId, int cx, int cy, float size, Color color, float strokeWidth = 1.65f)
    {
        var state = g.Save();
        g.TranslateTransform(cx, cy);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = new Pen(color, strokeWidth) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) {
            if (commandId == 6 || commandId == 7) {
                float s = size * 0.85f;
                var body = new Rectangle((int)(-s * 0.45f), (int)(-s * 0.65f), (int)(s * 0.9f), (int)(s * 1.3f));
                using (var path = Art.Round(body, 6)) g.DrawPath(p, path);
                float dy = commandId == 6 ? -s * 0.16f : s * 0.16f;
                float wing = commandId == 6 ? s * 0.18f : -s * 0.18f;
                g.DrawLine(p, 0, -s * 0.3f, 0, s * 0.05f);
                g.DrawLine(p, -s * 0.22f, dy + wing, 0, dy);
                g.DrawLine(p, 0, dy, s * 0.22f, dy + wing);
            } else {
                g.RotateTransform(DirectionAngles[commandId]);
                float r = size * 0.56f;
                g.DrawLine(p, 0, r, 0, -r);
                g.DrawLine(p, -r * 0.68f, -r * 0.24f, 0, -r);
                g.DrawLine(p, 0, -r, r * 0.68f, -r * 0.24f);
            }
        }
        g.Restore(state);
    }

    public static void DrawAppBadge(Graphics g, int x, int y, int size)
    {
        var box = new Rectangle(x, y, size, size);
        int radius = Math.Max(6, (int)Math.Round(size * 0.48f));
        FillAndStroke(g, box, radius, Surface, Edge, 1f);
        float cx = x + size / 2f;
        float cy = y + size / 2f;
        float r = size * 0.30f;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var ring = new Pen(Gray, 1.5f))
            g.DrawEllipse(ring, cx - r, cy - r, r * 2, r * 2);
        using (var arc = new Pen(Accent, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(arc, cx - r, cy - r, r * 2, r * 2, -135, 90);
        using (var dot = new SolidBrush(Ink))
            g.FillEllipse(dot, cx - 2.2f, cy - 2.2f, 4.4f, 4.4f);
    }
}

sealed class Chip : Button
{
    public int Nav = -1;
    public bool Primary, Chosen, Segment, Danger, Compact;
    bool hovered, pressed;
    float hoverT, hoverFrom, hoverTarget;
    int hoverStart;
    Timer hoverTimer;
    const int HoverDurationMs = 90;

    public Chip()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Default;
        DoubleBuffered = true;
    }

    void StartHoverAnim(float target)
    {
        hoverTarget = target;
        if (!Visible || !IsHandleCreated || !Radar.WindowsAnimationsEnabled()) {
            if (hoverTimer != null) hoverTimer.Stop();
            hoverT = target;
            Invalidate();
            return;
        }
        if (hoverTimer == null) {
            hoverTimer = new Timer { Interval = 15 };
            hoverTimer.Tick += delegate {
                float raw = unchecked((uint)(Environment.TickCount - hoverStart)) / (float)HoverDurationMs;
                if (raw >= 1f) {
                    hoverT = hoverTarget;
                    hoverTimer.Stop();
                } else {
                    float ease = 1f - (1f - raw) * (1f - raw) * (1f - raw);
                    hoverT = hoverFrom + (hoverTarget - hoverFrom) * ease;
                }
                Invalidate();
            };
        }
        hoverFrom = hoverT;
        hoverStart = Environment.TickCount;
        hoverTimer.Start();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; StartHoverAnim(1f); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; pressed = false; StartHoverAnim(0f); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void Dispose(bool disposing)
    {
        if (disposing && hoverTimer != null) {
            hoverTimer.Stop();
            hoverTimer.Dispose();
            hoverTimer = null;
        }
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        var rect = new Rectangle(1, 1, Width - 3, Height - 3);

        if (Nav >= 0) {
            float navUi = Math.Max(1f, Math.Min(2.0f, Height / 40f));
            int pad2 = (int)Math.Round(2 * navUi);
            int navRadius = (int)Math.Round(8 * navUi);
            if (Chosen) {
                Style.Fill(g, rect, navRadius, Style.AccentTint);
                int barH = (int)Math.Round(18 * navUi);
                Style.Fill(g, new Rectangle(pad2, (Height - barH) / 2, Math.Max(3, (int)Math.Round(3 * navUi)), barH), 3, Style.Accent);
            } else if (hoverT > 0.01f) {
                Style.Fill(g, rect, navRadius, Color.FromArgb((int)(255 * hoverT), Style.SurfaceHover));
            }
            Color ink = Chosen ? Style.Ink : hovered ? Style.Ink : Style.Muted;
            Color iconInk = Chosen ? Style.Blue : hovered ? Style.Ink : Style.Subtle;
            var state = g.Save();
            g.TranslateTransform(22f * navUi, Height / 2f);
            g.ScaleTransform(navUi, navUi);
            using (var p = new Pen(iconInk, 1.55f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) {
                if (Nav == 0) {
                    // Gestures: compass crosshair
                    g.DrawEllipse(p, -7, -7, 14, 14);
                    g.DrawLine(p, 0, -4, 0, 4);
                    g.DrawLine(p, -4, 0, 4, 0);
                } else if (Nav == 1) {
                    // Practice: play triangle in frame
                    g.DrawEllipse(p, -7, -7, 14, 14);
                    g.DrawPolygon(p, new[] { new Point(-2, -3), new Point(3, 0), new Point(-2, 3) });
                } else if (Nav == 2) {
                    // Preferences: horizontal sliders
                    for (int j = -1; j <= 1; j++) {
                        int x = j == 0 ? -3 : 2;
                        g.DrawLine(p, -7, j * 5, x - 2, j * 5);
                        g.DrawEllipse(p, x - 2, j * 5 - 2, 4, 4);
                        g.DrawLine(p, x + 2, j * 5, 7, j * 5);
                    }
                } else if (Nav == 3) {
                    // Pocket: tray inbox
                    g.DrawRectangle(p, -7, -3, 14, 9);
                    g.DrawLine(p, -4, -7, 4, -7);
                    g.DrawLines(p, new[] { new Point(-3, 0), new Point(0, 3), new Point(3, 0) });
                } else if (Nav == 4) {
                    // Quick start: question circle
                    g.DrawEllipse(p, -7, -7, 14, 14);
                    Style.Label(g, "?", new Rectangle(-7, -8, 14, 16), 11, iconInk, true, true);
                } else if (Nav == 5) {
                    // About: info circle
                    g.DrawEllipse(p, -7, -7, 14, 14);
                    g.DrawLine(p, 0, -1, 0, 4);
                    using (var dot = new SolidBrush(iconInk))
                        g.FillEllipse(dot, -1.2f, -4.6f, 2.4f, 2.4f);
                }
            }
            g.Restore(state);
            int labelX = (int)Math.Round(39 * navUi);
            Style.Label(g, Text, new Rectangle(labelX, 0, Math.Max(10, Width - labelX - (int)Math.Round(4 * navUi)), Height), 13.5f * navUi, ink, Chosen);
            if (Focused && ShowFocusCues) Style.DrawFocusRing(g, new Rectangle(2, 2, Width - 5, Height - 5), navRadius);
            return;
        }

        Color fill, border, textColor;
        if (Primary) {
            fill = !Enabled ? Style.Gray : pressed ? Style.AccentPressed : Style.Lerp(Style.Accent, Style.AccentHover, hoverT);
            border = !Enabled ? Style.Gray : fill;
            textColor = !Enabled ? Style.Subtle : Style.OnAccent;
        } else if (Danger) {
            fill = pressed ? Style.DangerPressed : Style.Lerp(Style.Surface, Style.DangerTint, hoverT);
            border = hovered || pressed ? Style.Danger : Style.Gray;
            textColor = hovered || pressed ? Style.Danger : Style.Muted;
        } else if (Segment) {
            fill = Chosen ? (pressed ? Style.SurfaceHover : Style.Elevated)
                : pressed ? Style.SurfaceHover
                : hoverT > 0.01f ? Color.FromArgb((int)(255 * hoverT), Style.SurfaceHover)
                : Color.Transparent;
            border = Chosen ? Style.Edge : Color.Transparent;
            textColor = Chosen ? Style.Ink : hovered || pressed ? Style.Ink : Style.Muted;
        } else if (Chosen) {
            fill = pressed ? Style.AccentTintHover : Style.Lerp(Style.AccentTint, Style.AccentTintHover, hoverT);
            border = hovered || pressed ? Style.Accent : Style.AccentBorder;
            textColor = Style.Blue;
        } else {
            fill = pressed ? Style.Elevated
                : hoverT > 0.01f ? Color.FromArgb((int)(255 * hoverT), Style.SurfaceHover)
                : Color.Transparent;
            border = pressed ? Style.AccentBorder : Style.Lerp(Style.Gray, Style.Edge, hoverT);
            textColor = hovered || pressed ? Style.Ink : Style.Muted;
        }

        int radius = Segment ? 6 : 8;
        if (fill.A > 0 && border.A > 0)
            Style.FillAndStroke(g, rect, radius, fill, border, 1f);
        else if (fill.A > 0)
            Style.Fill(g, rect, radius, fill);
        else if (border.A > 0)
            Style.Stroke(g, rect, radius, border, 1f);

        float ui = Math.Max(1f, Height / 36f);
        if (Compact) ui = Math.Max(1f, Height / 32f);
        float fontSize = (Compact ? 12.2f : Segment ? 13f : 13.5f) * Math.Min(2.0f, ui);
        var textRect = pressed && Enabled ? new Rectangle(rect.X, rect.Y + 1, rect.Width, rect.Height) : rect;
        Style.Label(g, Text, textRect, fontSize, textColor, Primary || Chosen || Segment, true);
        if (Focused && ShowFocusCues) Style.DrawFocusRing(g, rect, radius);
    }
}

sealed class Switch : CheckBox
{
    public float UiScale = 1f;
    float pos, fromPos, targetPos;
    int animStart;
    readonly Timer anim = new Timer { Interval = 15 };
    const int DurationMs = 140;

    public Switch()
    {
        Cursor = Cursors.Default;
        DoubleBuffered = true;
        pos = targetPos = 0f;
        anim.Tick += delegate {
            float raw = unchecked((uint)(Environment.TickCount - animStart)) / (float)DurationMs;
            if (raw >= 1f) {
                pos = targetPos;
                anim.Stop();
            } else {
                float ease = 1f - (1f - raw) * (1f - raw) * (1f - raw);
                pos = fromPos + (targetPos - fromPos) * ease;
            }
            Invalidate();
        };
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        float next = Checked ? 1f : 0f;
        targetPos = next;
        if (!Visible || !IsHandleCreated || !Radar.WindowsAnimationsEnabled()) {
            anim.Stop();
            pos = next;
            Invalidate();
            return;
        }
        // Interruptible: animate smoothly from the live presentation position.
        fromPos = pos;
        animStart = Environment.TickCount;
        anim.Start();
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { anim.Stop(); anim.Dispose(); }
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        float s = Math.Max(1f, UiScale);
        int trackW = (int)(44 * s);
        int trackH = (int)(24 * s);
        int tx = Width - trackW - 2;
        int ty = (Height - trackH) / 2;
        Style.Label(g, Checked ? "Active" : "Paused", new Rectangle(0, 0, tx - (int)(10 * s), Height), 13.5f * s, Checked ? Style.Success : Style.Subtle, true);
        var track = new Rectangle(tx, ty, trackW, trackH);
        Color trackFill = Style.Lerp(Style.Elevated, Style.Accent, pos);
        Color trackBorder = Style.Lerp(Style.Edge, Style.Accent, pos);
        Style.FillAndStroke(g, track, trackH, trackFill, trackBorder, 1f);
        int knobSize = trackH - (int)(6 * s);
        int pad = (trackH - knobSize) / 2;
        float kx = tx + pad + (trackW - knobSize - pad * 2) * pos;
        Color offKnob = Style.IsLight ? Style.Surface : Style.Muted;
        using (var knob = new SolidBrush(Style.Lerp(offKnob, Style.OnAccent, pos)))
            g.FillEllipse(knob, kx, ty + pad, knobSize, knobSize);
        if (Focused && ShowFocusCues) Style.DrawFocusRing(g, new Rectangle(track.X - 2, track.Y - 2, track.Width + 4, track.Height + 4), trackH + 4);
    }
}

sealed class Pad : Panel
{
    public Pad()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.Selectable, true);
        Cursor = Cursors.Cross;
    }
}

sealed class Row : Panel
{
    public readonly TextBox Input = new ShortcutBox();
    readonly Chip edit = new Chip { Chosen = true, Compact = true };
    readonly Label editorHint = new Label();
    const string shortcutHint = "Press shortcut or right-click. Delete clears.";
    const string windowsHint = "Right-click to choose a Windows action.";
    public Command Action;
    public string Caption;
    public float UiScale = 1f;
    string description;
    bool hover;

    public bool ExternalHighlight;
    public int GestureX { get { return (int)(48 * UiScale); } }
    public int ActionX { get { return Math.Max((int)(122 * UiScale), Math.Min((int)(142 * UiScale), Width / 4)); } }
    public int BindingRight { get { return Width - (int)(66 * UiScale); } }

    public void Describe(string value)
    {
        description = value;
        AccessibleName = Caption + ", " + value;
        edit.Text = Input.Text.Length == 0 ? "Assign" : "Edit";
        edit.AccessibleDescription = Input.Text.Length == 0 ? "Unassigned" : Input.Text;
        Invalidate();
    }

    public void SetEditing(bool editing)
    {
        Input.Visible = editorHint.Visible = editing;
        edit.Visible = !editing;
        editorHint.Text = Input.AccessibleDescription = Input.ReadOnly ? windowsHint : shortcutHint;
        LayoutRow();
        Invalidate();
    }

    public void ApplyTheme()
    {
        BackColor = Style.Paper;
        Input.BackColor = Style.InputBg;
        Input.ForeColor = Style.Ink;
        editorHint.ForeColor = Style.Muted;
        editorHint.BackColor = Style.Surface;
        edit.BackColor = hover || ExternalHighlight || Input.Visible || Focused ? Style.Surface : Style.Paper;
        edit.Invalidate();
        Invalidate();
    }

    public void LayoutRow()
    {
        float s = Math.Max(1f, UiScale);
        int editW = (int)(54 * s), editH = (int)(30 * s);
        edit.Bounds = new Rectangle(Width - editW - (int)(8 * s), (Height - editH) / 2, editW, editH);
        int fieldW = Math.Max((int)(190 * s), Math.Min((int)(264 * s), Width / 2 - (int)(12 * s)));
        int fieldX = Width - fieldW - (int)(8 * s);
        int inputH = (int)(20 * s);
        Input.Font = Style.Mono(13f * s, true);
        Input.Bounds = new Rectangle(fieldX + (int)(10 * s), (int)(10 * s), fieldW - (int)(20 * s), inputH);
        editorHint.Font = Style.Font(11f * s, false);
        editorHint.Bounds = new Rectangle(fieldX - (int)(8 * s), (int)(34 * s), fieldW + (int)(8 * s), Math.Max((int)(18 * s), Height - (int)(38 * s)));
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        LayoutRow();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        edit.BackColor = Style.Surface;
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        edit.BackColor = hover || ExternalHighlight || Input.Visible ? Style.Surface : Style.Paper;
        Invalidate();
    }

    public Row(int id, string caption)
    {
        Action = (Command)id;
        Caption = caption;
        DoubleBuffered = true;
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Default;
        Input.BorderStyle = BorderStyle.None;
        Input.Font = Style.Mono(13f, true);
        Input.TextAlign = HorizontalAlignment.Center;
        Input.ForeColor = Style.Ink;
        Input.AccessibleName = caption + " shortcut";
        Input.BackColor = Style.InputBg;
        Input.MaxLength = 38;
        Input.GotFocus += delegate { Input.SelectAll(); Invalidate(); };
        Input.LostFocus += delegate { Invalidate(); };

        edit.AccessibleName = "Edit " + caption + " shortcut";
        edit.BackColor = Style.Paper;
        edit.Click += delegate { OnClick(EventArgs.Empty); };

        editorHint.ForeColor = Style.Muted;
        editorHint.BackColor = Style.Surface;
        editorHint.TextAlign = ContentAlignment.MiddleCenter;

        Controls.Add(Input);
        Controls.Add(editorHint);
        Controls.Add(edit);
        MouseEnter += delegate { hover = true; edit.BackColor = Style.Surface; Invalidate(); };
        MouseLeave += delegate { hover = false; edit.BackColor = Input.Visible || Focused || ExternalHighlight ? Style.Surface : Style.Paper; Invalidate(); };
        LayoutRow();
        SetEditing(false);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        float s = Math.Max(1f, UiScale);
        bool active = hover || ExternalHighlight || Input.Visible || Focused;
        var cardRect = new Rectangle(0, 2, Width - 1, Height - 4);
        int cardRadius = (int)(10 * s);
        if (active) {
            Color border = Input.Visible || ExternalHighlight ? Style.AccentBorder : Style.Edge;
            Style.FillAndStroke(g, cardRect, cardRadius, Style.Surface, border, 1f);
        }

        // Direction badge keycap
        int badgeSize = (int)(32 * s);
        var badge = new Rectangle((int)(8 * s), (Height - badgeSize) / 2, badgeSize, badgeSize);
        bool assigned = Input.Text.Length > 0;
        Style.FillAndStroke(g, badge, (int)(8 * s), active ? Style.Elevated : Style.Surface, assigned && active ? Style.AccentBorder : Style.Edge, 1f);
        Style.DrawDirectionIcon(g, (int)Action, badge.X + badgeSize / 2, badge.Y + badgeSize / 2, 13.5f * s, assigned ? Style.Blue : Style.Subtle, 1.8f);

        int gx = GestureX;
        int ax = ActionX;
        Style.Label(g, Caption, new Rectangle(gx, 0, Math.Max(66, ax - gx - 4), Height), 12.5f * s, Style.Muted, false);

        int capRight = BindingRight;
        int fieldW = Math.Max((int)(190 * s), Math.Min((int)(264 * s), Width / 2 - (int)(12 * s)));
        int fieldX = Width - fieldW - (int)(8 * s);
        int capsLeft = Math.Max(ax + (int)(106 * s), capRight - (int)(178 * s));
        int actionW = Math.Max(64, (Input.Visible ? fieldX : capsLeft) - ax - 6);
        Style.Label(g, description == "Off" ? "Unassigned" : description, new Rectangle(ax, 0, actionW, Height), 13.5f * s, description == "Off" ? Style.Subtle : Style.Ink, true);

        if (Input.Visible) {
            var field = new Rectangle(fieldX, (int)(6 * s), fieldW, (int)(28 * s));
            Style.FillAndStroke(g, field, (int)(7 * s), Style.InputBg, Input.Focused ? Style.FocusRing : Style.Edge, Input.Focused ? 1.8f : 1.1f);
        } else {
            Style.KeyCaps(g, Input.Text, new Rectangle(capsLeft, 0, Math.Max(56, capRight - capsLeft - (int)(8 * s)), Height), true, active);
        }

        if (!active) {
            using (var p = new Pen(Style.Hairline))
                g.DrawLine(p, (int)(10 * s), Height - 1, Width - (int)(10 * s), Height - 1);
        } else if (Focused && ShowFocusCues && !Input.Visible) {
            Style.DrawFocusRing(g, new Rectangle(1, 3, Width - 3, Height - 6), cardRadius);
        }
    }
}

sealed class ShortcutBox : TextBox
{
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        // Printable text is never a gesture. Accept only validated key chords.
        if (!Char.IsControl(e.KeyChar)) e.Handled = true;
        base.OnKeyPress(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys data)
    {
        if (ReadOnly) return base.ProcessCmdKey(ref msg, data);
        Keys key = data & Keys.KeyCode;
        if (data == Keys.Back || data == Keys.Delete) { Clear(); return true; }
        if ((data & (Keys.Alt | Keys.Control)) != 0 || (key >= Keys.F1 && key <= Keys.F16)) {
            string name = key.ToString();
            if (key >= Keys.D0 && key <= Keys.D9) name = name.Substring(1);
            if (key == Keys.OemOpenBrackets) name = "[";
            if (key == Keys.OemCloseBrackets) name = "]";
            if (key == Keys.OemPipe || key == Keys.Oem5) name = "\\";
            if (key == Keys.OemQuestion) name = "/";
            if (key == Keys.Oemcomma) name = ",";
            if (key == Keys.OemPeriod) name = ".";
            if (key == Keys.Prior) name = "PageUp";
            if (key == Keys.Next) name = "PageDown";
            if (key == Keys.Return) name = "Enter";
            if (key == Keys.Back) name = "Backspace";
            if (key == Keys.Escape) name = "Esc";
            string shortcut = ((data & Keys.Control) != 0 ? "Ctrl+" : "") + ((data & Keys.Shift) != 0 ? "Shift+" : "") + ((data & Keys.Alt) != 0 ? "Alt+" : "") + name;
            try { Profile.KeysFor(shortcut); Text = shortcut; SelectAll(); return true; }
            catch (FormatException) { }
        }
        return base.ProcessCmdKey(ref msg, data);
    }
}

sealed class DarkMenu : ToolStripProfessionalRenderer
{
    public DarkMenu() : base(new Palette()) { RoundedEdges = false; }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        e.Graphics.Clear(Style.Surface);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using (var pen = new Pen(Style.Edge))
            e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.Item.Selected && e.Item.Enabled) {
            var r = new Rectangle(4, 1, e.Item.Width - 8, e.Item.Height - 2);
            Style.Fill(e.Graphics, r, 5, Style.Accent);
        } else {
            using (var brush = new SolidBrush(Style.Surface))
                e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
        }
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        int y = e.Item.Height / 2;
        using (var pen = new Pen(Style.Gray))
            e.Graphics.DrawLine(pen, 10, y, e.Item.Width - 10, y);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = e.Item.Selected ? Style.OnAccent : Style.Muted;
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Selected && e.Item.Enabled ? Style.OnAccent : e.Item.Enabled ? Style.Ink : Style.Subtle;
        TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, e.TextColor, e.TextFormat);
    }

    sealed class Palette : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Style.Surface; } }
        public override Color ImageMarginGradientBegin { get { return Style.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return Style.Surface; } }
        public override Color ImageMarginGradientEnd { get { return Style.Surface; } }
        public override Color MenuItemSelected { get { return Style.Accent; } }
        public override Color MenuItemBorder { get { return Style.Accent; } }
        public override Color MenuBorder { get { return Style.Edge; } }
    }
}

sealed class DarkCheck : CheckBox
{
    bool hovered, pressed;
    public DarkCheck()
    {
        Cursor = Cursors.Default;
        DoubleBuffered = true;
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; pressed = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        int sz = Math.Max(15, Math.Min(18, Height - 6));
        int by = (Height - sz) / 2;
        var box = new Rectangle(1, by, sz, sz);
        Color fill = Checked ? (pressed ? Style.AccentPressed : hovered ? Style.AccentHover : Style.Accent) : (hovered ? Style.Elevated : Style.InputBg);
        Color border = Checked ? fill : (hovered || Focused ? Style.AccentBorder : Style.Edge);
        Style.FillAndStroke(g, box, 5, fill, border, 1.2f);
        if (Checked) {
            using (var pen = new Pen(Style.OnAccent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) {
                g.DrawLines(pen, new[] {
                    new PointF(box.X + sz * 0.24f, box.Y + sz * 0.52f),
                    new PointF(box.X + sz * 0.43f, box.Y + sz * 0.72f),
                    new PointF(box.X + sz * 0.77f, box.Y + sz * 0.30f)
                });
            }
        }
        int tx = sz + 10;
        using (var br = new SolidBrush(Enabled ? (hovered || Checked ? Style.Ink : ForeColor) : Style.Subtle))
            g.DrawString(Text, Font, br, new RectangleF(tx, 0, Math.Max(10, Width - tx), Height), Style.LeftFormat);
        if (Focused && ShowFocusCues) Style.DrawFocusRing(g, new Rectangle(box.X - 1, box.Y - 1, box.Width + 2, box.Height + 2), 6);
    }
}

sealed class DarkRadio : RadioButton
{
    bool hovered;
    public DarkRadio()
    {
        Cursor = Cursors.Default;
        DoubleBuffered = true;
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        int sz = Math.Max(15, Math.Min(18, Height - 8));
        int by = (Height - sz) / 2;
        var ring = new Rectangle(1, by, sz, sz);
        Color fill = Checked ? Style.Accent : (hovered ? Style.Elevated : Style.InputBg);
        Color border = Checked ? Style.Accent : (hovered || Focused ? Style.AccentBorder : Style.Edge);
        Style.FillAndStroke(g, ring, sz, fill, border, 1.2f);
        if (Checked) {
            float dot = sz * 0.40f;
            using (var b = new SolidBrush(Style.OnAccent))
                g.FillEllipse(b, ring.X + (sz - dot) / 2f, ring.Y + (sz - dot) / 2f, dot, dot);
        }
        int tx = sz + 10;
        using (var br = new SolidBrush(Enabled ? (Checked || hovered ? Style.Ink : Style.Muted) : Style.Subtle))
            g.DrawString(Text, Font, br, new RectangleF(tx, 0, Math.Max(10, Width - tx), Height), Style.LeftFormat);
        if (Focused && ShowFocusCues) Style.DrawFocusRing(g, new Rectangle(ring.X - 1, ring.Y - 1, ring.Width + 2, ring.Height + 2), sz + 2);
    }
}
