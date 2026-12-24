using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

static class Glass
{
    const float OuterRadius = 79f;
    const float InnerRadius = 29f;
    const float LabelRadius = 54.5f;

    static void DialShell(Graphics g)
    {
        // Soft dual-layer ambient shadow for optical lift over any wallpaper or app.
        using (var outer = new SolidBrush(Color.FromArgb(20, 0, 0, 0)))
            g.FillEllipse(outer, -84f, -80f, 168f, 168f);
        using (var soft = new SolidBrush(Color.FromArgb(36, 0, 0, 0)))
            g.FillEllipse(soft, -81f, -78f, 162f, 162f);

        var bounds = new RectangleF(-OuterRadius, -OuterRadius, OuterRadius * 2f, OuterRadius * 2f);
        // Translucent frosted dark glass body (true per-pixel alpha).
        using (var fill = new LinearGradientBrush(bounds,
            Color.FromArgb(198, 36, 36, 44),
            Color.FromArgb(218, 14, 14, 18), 90f))
            g.FillEllipse(fill, bounds);

        // Subtle upper-dome liquid glass caustic sheen.
        var saved = g.Save();
        using (var clip = new GraphicsPath()) {
            clip.AddEllipse(bounds);
            g.SetClip(clip);
            var sheenBox = new RectangleF(-OuterRadius * 0.92f, -OuterRadius * 1.04f, OuterRadius * 1.84f, OuterRadius * 1.15f);
            using (var sheen = new LinearGradientBrush(sheenBox,
                Color.FromArgb(44, 255, 255, 255),
                Color.FromArgb(0, 255, 255, 255), 90f))
                g.FillEllipse(sheen, sheenBox);
        }
        g.Restore(saved);

        // Outer optical refraction rim (angled top-left light source).
        using (var rimBrush = new LinearGradientBrush(bounds,
            Color.FromArgb(158, 255, 255, 255),
            Color.FromArgb(34, 255, 255, 255), 115f))
        using (var rim = new Pen(rimBrush, 1.25f))
            g.DrawEllipse(rim, bounds);

        // Subtle recessed inner glass edge.
        float innerBevel = OuterRadius - 1.8f;
        using (var innerRim = new Pen(Color.FromArgb(26, 255, 255, 255), 0.8f))
            g.DrawEllipse(innerRim, -innerBevel, -innerBevel, innerBevel * 2f, innerBevel * 2f);
    }

    static GraphicsPath Sector(float innerR, float outerR, float startDeg, float sweepDeg)
    {
        var path = new GraphicsPath();
        var outerBox = new RectangleF(-outerR, -outerR, outerR * 2f, outerR * 2f);
        var innerBox = new RectangleF(-innerR, -innerR, innerR * 2f, innerR * 2f);
        path.AddArc(outerBox, startDeg, sweepDeg);
        path.AddArc(innerBox, startDeg + sweepDeg, -sweepDeg);
        path.CloseFigure();
        return path;
    }

    static void DrawText(Graphics g, string text, RectangleF bounds, Color color, float size, bool semibold)
    {
        using (var font = new Font(semibold ? "Segoe UI Semibold" : "Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(color))
        using (var format = new StringFormat {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        })
            g.DrawString(text, font, brush, bounds, format);
    }

    static void DrawMono(Graphics g, string text, RectangleF bounds, Color color, float size)
    {
        using (var font = new Font("Consolas", size, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(color))
        using (var format = new StringFormat {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        })
            g.DrawString(text, font, brush, bounds, format);
    }

    static string ShortLabel(string label)
    {
        switch (label) {
            case "Close tab or window": case "Close editor": case "Close editor tab":
            case "Close document": case "Close file": case "Close image": case "Close tab": return "Close";
            case "Reopen closed tab": case "Reopen closed file": case "Reopen editor": case "Reopen tab": return "Reopen";
            case "Previous channel": case "Previous chat": case "Previous tab":
            case "Previous track": case "Previous editor": case "Previous pane":
            case "Previous item": case "Previous page": case "Previous section":
            case "Previous folder": case "Previous server": case "Previous document":
            case "Previous product tab": case "Previous window": return "Prev";
            case "Next channel": case "Next chat": case "Next tab": case "Next track":
            case "Next editor": case "Next pane": case "Next item": case "Next page":
            case "Next section": case "Next folder": case "Next server":
            case "Next document": case "Next product tab": case "Next window": return "Next";
            case "Clipboard history": return "Clips";
            case "Find in chat": case "Find in note": case "Find in PDF":
            case "Find on page": case "Find text": return "Find";
            case "Find action": case "Quick actions": case "Actions": return "Actions";
            case "Search chats": case "Quick search": return "Search";
            case "Search files": case "Go to file": case "Project panel": return "Files";
            case "New conversation": case "New message": case "New page":
            case "New note": case "New file": case "New chat": case "New tab":
            case "New request": case "New script": case "New issue":
            case "New item": case "New document": case "New image": case "New email": return "New";
            case "New window": return "Window";
            case "New repository": return "Repo";
            case "New folder": return "Folder";
            case "New thread": case "New session": return "New";
            case "Previous thread": return "Prev";
            case "Next thread": return "Next";
            case "Address bar": case "Copy path": return "Path";
            case "Preview pane": return "Preview";
            case "Dual display": return "Dual";
            case "View file": return "View";
            case "Focus input": return "Input";
            case "Actions menu": return "Actions";
            case "Model selector": return "Model";
            case "Chat settings": return "Prefs";
            case "LLM prefs": return "LLM";
            case "Usage": return "Usage";
            case "Volume up": return "Vol+";
            case "Volume down": return "Vol\u2212";
            case "Left desktop": return "Desk\u2190";
            case "Right desktop": return "Desk\u2192";
            case "Focus left pane": case "Split left": return "Left";
            case "Focus right pane": case "Split right": return "Right";
            case "Screenshot": return "Snip";
            case "Play/pause": return "Play";
            case "Command palette": case "Command menu": case "Commands": return "Cmds";
            case "Duplicate URL": case "Duplicate": return "Dup";
            case "Full screen": case "Fullscreen": case "Full-page view": return "Full";
            case "Quick open": case "Open file": case "Open repository": return "Open";
            case "Agent panel": return "Agent";
            case "Open chat": return "Chat";
            case "Focus prompt": return "Prompt";
            case "Toggle sidebar": case "Toggle left panel": return "Side";
            case "Toggle dock": return "Dock";
            case "Toggle panel": return "Panel";
            case "Toggle UI": return "UI";
            case "Toggle AI": return "AI";
            case "Split pane": return "Split";
            case "Select all": return "All";
            case "Scrollback": return "Scroll";
            case "Forward": return "Fwd";
        }
        if (label.Length > 7 && label.IndexOf(' ') > 0) return label.Split(' ')[0];
        return label;
    }

    static string CompactShortcut(string shortcut)
    {
        if (String.IsNullOrEmpty(shortcut)) return "";
        if (Profile.SystemAction(shortcut) || shortcut == "Duplicate URL") return "SYS";
        return shortcut.Replace("Ctrl+", "^").Replace("Shift+", "\u21E7").Replace("Alt+", "A+").Replace("PageUp", "PU").Replace("PageDown", "PD");
    }

    public static void Draw(Graphics g, Point center, float scale, Profile profile, Command selected, bool cancelOnRelease = false)
    {
        var state = g.Save();
        g.TranslateTransform(center.X, center.Y);
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        DialShell(g);

        bool haveActions = false;
        bool hasSelection = selected != Command.None && !cancelOnRelease;
        string activeTitle = null;
        string activeKey = null;
        float selectedAngle = 0f;

        for (int i = 0; i < Gestures.Compass.Length; i++) {
            var command = Gestures.Compass[i];
            string rawKey = profile.Map[(int)command];
            bool assigned = !String.IsNullOrWhiteSpace(rawKey);
            bool on = !cancelOnRelease && selected == command;
            haveActions |= assigned;

            float deg = i * 45f;
            if (on) {
                selectedAngle = deg;
                using (var wedge = Sector(InnerRadius + 1.5f, OuterRadius - 2.2f, deg - 22.5f, 45f)) {
                    if (assigned) {
                        using (var fill = new SolidBrush(Color.FromArgb(62, 10, 132, 255)))
                            g.FillPath(fill, wedge);
                        // Crisp optical blue sweep arc along the glass outer edge.
                        using (var rimArc = new Pen(Style.AccentHover, 2.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            g.DrawArc(rimArc, -(OuterRadius - 2.5f), -(OuterRadius - 2.5f), (OuterRadius - 2.5f) * 2f, (OuterRadius - 2.5f) * 2f, deg - 18f, 36f);
                    } else {
                        using (var mutedFill = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
                            g.FillPath(mutedFill, wedge);
                        using (var rimArc = new Pen(Color.FromArgb(90, 180, 180, 194), 1.4f))
                            g.DrawArc(rimArc, -(OuterRadius - 2.5f), -(OuterRadius - 2.5f), (OuterRadius - 2.5f) * 2f, (OuterRadius - 2.5f) * 2f, deg - 18f, 36f);
                    }
                }
            }

            double rad = deg * Math.PI / 180.0;
            float lx = (float)(LabelRadius * Math.Cos(rad));
            float ly = (float)(LabelRadius * Math.Sin(rad));

            if (assigned) {
                string full = profile.Label(command);
                if (on) {
                    activeTitle = full;
                    activeKey = CompactShortcut(rawKey);
                }
                string caption = ShortLabel(full);
                // First-principles magnetic focus: dim inactive labels gently so the target snaps immediately.
                Color labelColor = on ? Color.White
                    : hasSelection || cancelOnRelease ? Color.FromArgb(118, 235, 235, 242)
                    : Color.FromArgb(222, 245, 245, 247);
                var box = new RectangleF(lx - 22f, ly - 10f, 44f, 20f);
                DrawText(g, caption, box, labelColor, caption.Length > 6 ? 9f : 10f, on);
            } else {
                // Unassigned slots stay whisper-quiet until hovered.
                using (var dot = new SolidBrush(Color.FromArgb(on ? 155 : hasSelection ? 26 : 48, 210, 210, 222)))
                    g.FillEllipse(dot, lx - 1.6f, ly - 1.6f, 3.2f, 3.2f);
                if (on) {
                    activeTitle = "Off";
                    activeKey = "";
                }
            }
        }

        // Translucent frosted inner glass hub circle.
        var hub = new RectangleF(-InnerRadius, -InnerRadius, InnerRadius * 2f, InnerRadius * 2f);
        using (var hubFill = new LinearGradientBrush(hub,
            Color.FromArgb(212, 26, 26, 32),
            Color.FromArgb(228, 12, 12, 16), 90f))
            g.FillEllipse(hubFill, hub);
        using (var hubRim = new Pen(cancelOnRelease ? Style.Danger : hasSelection && !String.IsNullOrEmpty(activeKey) ? Color.FromArgb(165, 64, 156, 255) : Color.FromArgb(62, 255, 255, 255), 1.1f))
            g.DrawEllipse(hubRim, hub);

        // Directional arc indicator along the hub perimeter facing the active sector.
        if (hasSelection && !String.IsNullOrEmpty(activeKey)) {
            using (var ptr = new Pen(Style.AccentHover, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(ptr, -InnerRadius, -InnerRadius, InnerRadius * 2f, InnerRadius * 2f, selectedAngle - 16f, 32f);
        }

        if (cancelOnRelease) {
            DrawText(g, "Cancel", new RectangleF(-26f, -14f, 52f, 15f), Style.Danger, 10.5f, true);
            DrawText(g, "release", new RectangleF(-26f, 1f, 52f, 13f), Style.Muted, 8.5f, false);
        } else if (!haveActions) {
            DrawText(g, "No drag", new RectangleF(-26f, -13f, 52f, 15f), Style.Muted, 9.5f, true);
            DrawText(g, "actions", new RectangleF(-26f, 1f, 52f, 13f), Style.Subtle, 9f, false);
        } else if (activeTitle != null) {
            if (!String.IsNullOrEmpty(activeKey)) {
                DrawText(g, activeTitle, new RectangleF(-26f, -15f, 52f, 17f), Color.White, activeTitle.Length > 9 ? 8.5f : 10f, true);
                DrawMono(g, activeKey, new RectangleF(-24f, 3f, 48f, 13f), Style.Blue, 8.5f);
            } else {
                DrawText(g, activeTitle, new RectangleF(-26f, -14f, 52f, 28f), Style.Muted, 10f, true);
            }
        } else {
            // Minimal optical pivot matching flick.ico.
            using (var pivot = new Pen(Color.FromArgb(210, 245, 245, 247), 1.6f))
                g.DrawEllipse(pivot, -5.2f, -5.2f, 10.4f, 10.4f);
            using (var core = new SolidBrush(Style.Accent))
                g.FillEllipse(core, -2.1f, -2.1f, 4.2f, 4.2f);
        }

        g.Restore(state);
    }
}

// Per-pixel alpha for the click-through overlay. No screen capture or color key.
abstract class Layer : Overlay
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Blend { public byte op, flags, alpha, format; }
    [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr screen, ref Point dst, ref Size size, IntPtr dc, ref Point src, int key, ref Blend blend, int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr h);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr bitmap);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    protected Layer() : base(true) { }
    protected abstract void PaintLayer(Graphics g);
    public bool Painted { get; private set; }
    public void Present()
    {
        using (var surface = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb)) {
            using (var g = Graphics.FromImage(surface)) { g.Clear(Color.Transparent); PaintLayer(g); }
            IntPtr dc = CreateCompatibleDC(IntPtr.Zero), bits = IntPtr.Zero, old = IntPtr.Zero;
            try {
                bits = surface.GetHbitmap(Color.FromArgb(0)); old = SelectObject(dc, bits);
                var size = Size; var dst = Location; var src = Point.Empty;
                var blend = new Blend { alpha = 255, format = 1 };
                Painted = UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, dc, ref src, 0, ref blend, 2);
                if (!Painted) Hide();
            } finally {
                if (old != IntPtr.Zero) SelectObject(dc, old);
                if (bits != IntPtr.Zero) DeleteObject(bits);
                DeleteDC(dc);
            }
        }
    }
}
