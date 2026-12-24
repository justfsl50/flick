using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Style
{
    // Apple HIG Dark Mode obsidian palette with restrained System Blue accent.
    public static readonly Color
        Rail = Color.FromArgb(21, 21, 23),
        Paper = Color.FromArgb(16, 16, 18),
        Surface = Color.FromArgb(28, 28, 31),
        Elevated = Color.FromArgb(44, 44, 49),
        Gray = Color.FromArgb(44, 44, 50),
        Edge = Color.FromArgb(62, 62, 70),
        Ink = Color.FromArgb(245, 245, 247),
        Muted = Color.FromArgb(152, 152, 159),
        Subtle = Color.FromArgb(110, 110, 118),
        Accent = Color.FromArgb(10, 132, 255),
        AccentHover = Color.FromArgb(64, 156, 255),
        AccentTint = Color.FromArgb(22, 39, 59),
        AccentBorder = Color.FromArgb(42, 92, 148),
        Success = Color.FromArgb(48, 209, 88),
        SuccessTint = Color.FromArgb(18, 41, 26),
        Danger = Color.FromArgb(255, 69, 58),
        Blue = Color.FromArgb(100, 181, 255);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int key, ref int value, int size);

    static int ColorRef(Color c)
    {
        return c.R | (c.G << 8) | (c.B << 16);
    }

    public static void Dark(Form f)
    {
        f.ForeColor = Ink;
        f.HandleCreated += delegate {
            try {
                int on = 1;
                if (DwmSetWindowAttribute(f.Handle, 20, ref on, 4) != 0)
                    DwmSetWindowAttribute(f.Handle, 19, ref on, 4);
                // Windows 11 rounded corners + matching titlebar/border chrome.
                int corner = 2;
                DwmSetWindowAttribute(f.Handle, 33, ref corner, 4);
                int border = ColorRef(Gray);
                DwmSetWindowAttribute(f.Handle, 34, ref border, 4);
                int caption = ColorRef(Rail);
                DwmSetWindowAttribute(f.Handle, 35, ref caption, 4);
                int text = ColorRef(Ink);
                DwmSetWindowAttribute(f.Handle, 36, ref text, 4);
                // Native Windows 11 frosted Acrylic / Mica backdrop (safely ignored on older builds).
                int backdrop = 3; // DWMSBT_TRANSIENTWINDOW (Acrylic)
                if (DwmSetWindowAttribute(f.Handle, 38, ref backdrop, 4) != 0) {
                    backdrop = 2; // DWMSBT_MAINWINDOW (Mica fallback)
                    DwmSetWindowAttribute(f.Handle, 38, ref backdrop, 4);
                }
            } catch (Exception) { }
        };
    }

    public static void GlassCard(Graphics g, Rectangle rect, int d, bool elevated = false)
    {
        if (rect.Width <= 1 || rect.Height <= 1) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Art.Round(rect, d)) {
            Color top = elevated ? Color.FromArgb(228, 42, 42, 48) : Color.FromArgb(210, 32, 32, 37);
            Color bot = elevated ? Color.FromArgb(218, 28, 28, 33) : Color.FromArgb(204, 22, 22, 26);
            using (var fill = new LinearGradientBrush(rect, top, bot, 90f))
                g.FillPath(fill, path);
            // Soft outer hairline border
            using (var border = new Pen(Color.FromArgb(elevated ? 54 : 34, 255, 255, 255), 1f))
                g.DrawPath(border, path);
        }
        // Apple-style specular top-edge glass bevel line.
        int inset = Math.Max(4, d / 2);
        if (rect.Width > inset * 2 + 2) {
            var lineRect = new Rectangle(rect.X + inset, rect.Y + 1, rect.Width - inset * 2, 1);
            using (var sheen = new LinearGradientBrush(lineRect,
                Color.FromArgb(10, 255, 255, 255),
                Color.FromArgb(72, 255, 255, 255), 0f)) {
                var blend = new ColorBlend(3);
                blend.Colors = new[] { Color.FromArgb(8, 255, 255, 255), Color.FromArgb(68, 255, 255, 255), Color.FromArgb(8, 255, 255, 255) };
                blend.Positions = new[] { 0f, 0.5f, 1f };
                sheen.InterpolationColors = blend;
                using (var pen = new Pen(sheen, 1f))
                    g.DrawLine(pen, rect.X + inset, rect.Y + 1, rect.Right - inset, rect.Y + 1);
            }
        }
    }

    static readonly System.Collections.Generic.Dictionary<int, Font> FontCache = new System.Collections.Generic.Dictionary<int, Font>();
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

    public static Icon AppIcon {
        get {
            if (cachedAppIcon == null) {
                try { cachedAppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
                catch (Exception) { }
            }
            return cachedAppIcon;
        }
    }

    public static Font Font(float size, bool semibold)
    {
        int key = ((int)Math.Round(size * 10f) << 2) | (semibold ? 1 : 0);
        lock (FontGate) {
            Font f;
            if (!FontCache.TryGetValue(key, out f)) {
                f = new Font(semibold ? "Segoe UI Semibold" : "Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel);
                FontCache[key] = f;
            }
            return f;
        }
    }

    public static Font Mono(float size, bool bold)
    {
        int key = ((int)Math.Round(size * 10f) << 2) | (bold ? 3 : 2);
        lock (FontGate) {
            Font f;
            if (!FontCache.TryGetValue(key, out f)) {
                f = new Font("Consolas", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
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
            Label(g, "Unassigned", area, 12, Subtle, false, false);
            return;
        }
        bool isSystem = Profile.SystemAction(shortcut) || shortcut == "Duplicate URL";
        if (isSystem) {
            var f = Font(11.5f, true);
            int w = Math.Min(area.Width, (int)Math.Ceiling(g.MeasureString(shortcut, f).Width) + 16);
            int h = 22;
            int x = rightAlign ? area.Right - w : area.X;
            int y = area.Y + (area.Height - h) / 2;
            var pill = new Rectangle(x, y, w, h);
            FillAndStroke(g, pill, 6, AccentTint, AccentBorder, 1f);
            using (var b = new SolidBrush(Accent))
                g.DrawString(shortcut, f, b, pill, CenterFormat);
            return;
        }
        string[] parts = shortcut.Split('+');
        var mf = Mono(11f, true);
        int gap = 4;
        int total = 0;
        int[] widths = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++) {
            string token = parts[i].Trim();
            int tw = Math.Max(22, (int)Math.Ceiling(g.MeasureString(token, mf).Width) + 12);
            widths[i] = tw;
            total += tw;
        }
        total += gap * (parts.Length - 1);
        int px = rightAlign ? Math.Max(area.X, area.Right - total) : area.X;
        int ph = 22;
        int py = area.Y + (area.Height - ph) / 2;
        using (var brush = new SolidBrush(active ? Ink : Color.FromArgb(224, 224, 230))) {
            for (int i = 0; i < parts.Length; i++) {
                int w = Math.Min(widths[i], Math.Max(18, area.Right - px));
                if (w <= 0) break;
                var cap = new Rectangle(px, py, w, ph);
                Fill(g, new Rectangle(px, py + 1, w, ph), 5, Color.FromArgb(12, 12, 14));
                FillAndStroke(g, cap, 5, active ? Elevated : Surface, active ? AccentBorder : Edge, 1f);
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
        FillAndStroke(g, box, size / 2, Color.FromArgb(24, 24, 28), Edge, 1f);
        float cx = x + size / 2f;
        float cy = y + size / 2f;
        float r = size * 0.30f;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var ring = new Pen(Color.FromArgb(72, 72, 82), 1.5f))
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

    public Chip()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; pressed = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        var rect = new Rectangle(1, 1, Width - 3, Height - 3);

        if (Nav >= 0) {
            if (Chosen || hovered)
                Style.Fill(g, rect, 8, Chosen ? Style.Surface : Color.FromArgb(24, 24, 28));
            if (Chosen) {
                Style.Stroke(g, rect, 8, Style.Gray, 1f);
                // Crisp amber left indicator bar.
                Style.Fill(g, new Rectangle(2, Height / 2 - 9, 3, 18), 3, Style.Accent);
            }
            Color ink = Chosen ? Style.Ink : hovered ? Style.Ink : Style.Muted;
            Color iconInk = Chosen ? Style.Accent : hovered ? Style.Ink : Style.Subtle;
            var state = g.Save();
            g.TranslateTransform(22, Height / 2);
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
                }
            }
            g.Restore(state);
            Style.Label(g, Text, new Rectangle(39, 0, Width - 43, Height), 13.5f, ink, Chosen);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, new Rectangle(3, 3, Width - 6, Height - 6));
            return;
        }

        Color fill, border, textColor;
        if (Primary) {
            fill = !Enabled ? Style.Gray : pressed ? Color.FromArgb(0, 108, 222) : hovered ? Style.AccentHover : Style.Accent;
            border = !Enabled ? Style.Gray : fill;
            textColor = !Enabled ? Style.Subtle : Color.White;
        } else if (Danger) {
            fill = hovered ? Color.FromArgb(52, 22, 22) : Style.Surface;
            border = hovered ? Style.Danger : Style.Gray;
            textColor = hovered ? Style.Danger : Style.Muted;
        } else if (Segment) {
            fill = Chosen ? Style.Elevated : hovered ? Color.FromArgb(34, 34, 38) : Color.Transparent;
            border = Chosen ? Style.Edge : Color.Transparent;
            textColor = Chosen ? Style.Ink : hovered ? Style.Ink : Style.Muted;
        } else if (Chosen) {
            fill = hovered ? Style.Elevated : Style.Surface;
            border = hovered ? Style.AccentBorder : Style.Edge;
            textColor = Style.Ink;
        } else {
            fill = hovered ? Style.Surface : Color.Transparent;
            border = hovered ? Style.Edge : Style.Gray;
            textColor = hovered ? Style.Ink : Style.Muted;
        }

        int radius = Segment ? 6 : 7;
        if (fill.A > 0 && border.A > 0)
            Style.FillAndStroke(g, rect, radius, fill, border, 1f);
        else if (fill.A > 0)
            Style.Fill(g, rect, radius, fill);
        else if (border.A > 0)
            Style.Stroke(g, rect, radius, border, 1f);

        float fontSize = Compact ? 12f : Segment ? 12.5f : 13f;
        Style.Label(g, Text, rect, fontSize, textColor, Primary || Chosen || Segment, true);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, new Rectangle(4, 4, Width - 8, Height - 8));
    }
}

sealed class Switch : CheckBox
{
    public Switch()
    {
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Style.Label(g, Checked ? "Active" : "Paused", new Rectangle(0, 0, Width - 46, Height), 12.5f, Checked ? Style.Success : Style.Subtle, true);
        int tx = Width - 40;
        int ty = (Height - 22) / 2;
        var track = new Rectangle(tx, ty, 38, 22);
        Style.FillAndStroke(g, track, 22, Checked ? Style.Accent : Style.Surface, Checked ? Style.Accent : Style.Edge, 1f);
        int kx = Checked ? tx + 19 : tx + 3;
        using (var knob = new SolidBrush(Checked ? Color.White : Style.Muted))
            g.FillEllipse(knob, kx, ty + 3, 16, 16);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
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
    string description;
    bool hover;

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
        Invalidate();
    }

    public Row(int id, string caption)
    {
        Action = (Command)id;
        Caption = caption;
        DoubleBuffered = true;
        Input.BorderStyle = BorderStyle.None;
        Input.Font = Style.Mono(12.5f, true);
        Input.TextAlign = HorizontalAlignment.Center;
        Input.ForeColor = Style.Ink;
        Input.AccessibleName = caption + " shortcut";
        Input.BackColor = Style.Paper;
        Input.Bounds = new Rectangle(366, 9, 192, 18);
        Input.MaxLength = 38;
        Input.GotFocus += delegate { Input.SelectAll(); Invalidate(); };
        Input.LostFocus += delegate { Invalidate(); };

        edit.AccessibleName = "Edit " + caption + " shortcut";
        edit.BackColor = Style.Paper;
        edit.Bounds = new Rectangle(504, 12, 62, 28);
        edit.Click += delegate { OnClick(EventArgs.Empty); };

        editorHint.Font = Style.Font(10.5f, false);
        editorHint.ForeColor = Style.Muted;
        editorHint.BackColor = Style.Surface;
        editorHint.TextAlign = ContentAlignment.MiddleCenter;
        editorHint.Bounds = new Rectangle(356, 31, 212, 19);

        Controls.Add(Input);
        Controls.Add(editorHint);
        Controls.Add(edit);
        MouseEnter += delegate { hover = true; edit.BackColor = Style.Surface; Invalidate(); };
        MouseLeave += delegate { hover = false; edit.BackColor = Input.Visible || Focused ? Style.Surface : Style.Paper; Invalidate(); };
        SetEditing(false);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        bool active = hover || Input.Visible || Focused;
        if (active) {
            Style.FillAndStroke(g, new Rectangle(0, 1, Width - 1, Height - 3), 8, Style.Surface, Input.Visible ? Style.AccentBorder : Style.Gray, 1f);
        }

        // Direction badge keycap
        int badgeSize = 30;
        var badge = new Rectangle(10, (Height - badgeSize) / 2, badgeSize, badgeSize);
        bool assigned = Input.Text.Length > 0;
        Style.FillAndStroke(g, badge, 7, active ? Style.Elevated : Style.Surface, assigned && active ? Style.AccentBorder : Style.Gray, 1f);
        Style.DrawDirectionIcon(g, (int)Action, badge.X + badgeSize / 2, badge.Y + badgeSize / 2, 13f, assigned ? Style.Accent : Style.Subtle, 1.6f);

        Style.Label(g, Caption, new Rectangle(50, 0, 108, Height), 13f, Style.Muted, false);
        Style.Label(g, description == "Off" ? "Unassigned" : description, new Rectangle(162, 0, 168, Height), 13.5f, description == "Off" ? Style.Subtle : Style.Ink, true);

        if (Input.Visible) {
            var field = new Rectangle(358, 5, 208, 25);
            Style.FillAndStroke(g, field, 6, Style.Paper, Input.Focused ? Style.Accent : Style.Edge, Input.Focused ? 1.5f : 1f);
        } else {
            Style.KeyCaps(g, Input.Text, new Rectangle(332, 0, 162, Height), true, active);
        }

        if (!active) {
            using (var p = new Pen(Color.FromArgb(36, 36, 42)))
                g.DrawLine(p, 10, Height - 1, Width - 10, Height - 1);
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
        e.ArrowColor = e.Item.Selected ? Color.White : Style.Muted;
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Selected && e.Item.Enabled ? Color.White : e.Item.Enabled ? Style.Ink : Style.Subtle;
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
