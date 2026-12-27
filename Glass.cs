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
        bool light = Style.IsLight;

        // Whisper-soft dual-layer ambient lift shadow.
        using (var outer = new SolidBrush(Color.FromArgb(light ? 18 : 16, 0, 0, 0)))
            g.FillEllipse(outer, -84f, -80f, 168f, 168f);
        using (var soft = new SolidBrush(Color.FromArgb(28, 0, 0, 0)))
            g.FillEllipse(soft, -81f, -78f, 162f, 162f);

        var bounds = new RectangleF(-OuterRadius, -OuterRadius, OuterRadius * 2f, OuterRadius * 2f);
        // Adaptive translucent glass body: frosted ceramic (Light) or smoked charcoal (Dark).
        using (var fill = new LinearGradientBrush(bounds,
            light ? Color.FromArgb(228, 255, 255, 255) : Color.FromArgb(174, 24, 24, 30),
            light ? Color.FromArgb(238, 242, 242, 248) : Color.FromArgb(196, 16, 16, 21), 90f))
            g.FillEllipse(fill, bounds);

        // Subtle curved upper-dome sheen and etched optical sector dividers.
        var saved = g.Save();
        using (var clip = new GraphicsPath()) {
            clip.AddEllipse(bounds);
            g.SetClip(clip);
            var sheenBox = new RectangleF(-OuterRadius * 0.90f, -OuterRadius * 1.05f, OuterRadius * 1.80f, OuterRadius * 1.12f);
            using (var sheen = new LinearGradientBrush(sheenBox,
                Color.FromArgb(light ? 80 : 24, 255, 255, 255),
                Color.FromArgb(0, 255, 255, 255), 90f))
                g.FillEllipse(sheen, sheenBox);

            // Delicate etched glass hairlines between the 8 radial sectors.
            using (var divider = new Pen(light ? Color.FromArgb(22, 20, 20, 32) : Color.FromArgb(20, 255, 255, 255), 0.75f)) {
                for (int i = 0; i < 8; i++) {
                    double a = (i * 45.0 - 22.5) * Math.PI / 180.0;
                    float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
                    g.DrawLine(divider, cos * (InnerRadius + 1.5f), sin * (InnerRadius + 1.5f), cos * (OuterRadius - 1.5f), sin * (OuterRadius - 1.5f));
                }
            }
        }
        g.Restore(saved);

        // Outer rim: crisp hairline (Light) or multi-stop optical refraction rim (Dark).
        if (light) {
            using (var rim = new Pen(Color.FromArgb(52, 20, 20, 32), 1.25f))
                g.DrawEllipse(rim, bounds);
        } else {
            using (var rimBrush = new LinearGradientBrush(bounds, Color.White, Color.White, 128f)) {
                var blend = new ColorBlend(3);
                blend.Colors = new[] {
                    Color.FromArgb(120, 255, 255, 255),
                    Color.FromArgb(32, 255, 255, 255),
                    Color.FromArgb(46, 255, 255, 255)
                };
                blend.Positions = new[] { 0f, 0.52f, 1f };
                rimBrush.InterpolationColors = blend;
                using (var rim = new Pen(rimBrush, 1.25f))
                    g.DrawEllipse(rim, bounds);
            }
        }

        // Recessed inner specular glass bevel.
        float innerBevel = OuterRadius - 1.8f;
        using (var innerRim = new Pen(Color.FromArgb(light ? 18 : 28, 255, 255, 255), 0.8f))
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
        var font = Style.Font(size, semibold);
        bool light = Style.IsLight;
        if (!light) {
            // Subtle optical shadow keeps dark-mode translucent labels legible over varied apps.
            var shadowBox = new RectangleF(bounds.X, bounds.Y + 0.8f, bounds.Width, bounds.Height);
            using (var shadow = new SolidBrush(Color.FromArgb(Math.Min(140, (int)color.A), 0, 0, 0)))
                g.DrawString(text, font, shadow, shadowBox, Style.CenterFormat);
        }
        using (var brush = new SolidBrush(color))
            g.DrawString(text, font, brush, bounds, Style.CenterFormat);
    }

    static void DrawMono(Graphics g, string text, RectangleF bounds, Color color, float size)
    {
        var font = Style.Mono(size, true);
        bool light = Style.IsLight;
        if (!light) {
            var shadowBox = new RectangleF(bounds.X, bounds.Y + 0.8f, bounds.Width, bounds.Height);
            using (var shadow = new SolidBrush(Color.FromArgb(Math.Min(140, (int)color.A), 0, 0, 0)))
                g.DrawString(text, font, shadow, shadowBox, Style.CenterFormat);
        }
        using (var brush = new SolidBrush(color))
            g.DrawString(text, font, brush, bounds, Style.CenterFormat);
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

    public static void DrawHintPill(Graphics g, float cx, float topY, float scale, string text)
    {
        bool light = Style.IsLight;
        var state = g.Save();
        g.TranslateTransform(cx, topY);
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        float w = Math.Max(78f, Math.Min(164f, 26f + text.Length * 5.6f));
        float h = 21f;
        var rect = new RectangleF(-w / 2f, 0f, w, h);
        using (var path = Art.Round(new Rectangle((int)rect.X, (int)rect.Y, (int)rect.Width, (int)rect.Height), (int)h)) {
            using (var fill = new SolidBrush(light ? Color.FromArgb(238, 255, 255, 255) : Color.FromArgb(206, 20, 20, 26)))
                g.FillPath(fill, path);
            using (var rim = new Pen(light ? Color.FromArgb(46, 20, 20, 32) : Color.FromArgb(64, 255, 255, 255), 0.9f))
                g.DrawPath(rim, path);
        }
        DrawText(g, text, rect, light ? Style.Ink : Color.FromArgb(243, 243, 246), 8.6f, true);
        g.Restore(state);
    }

    public static void Draw(Graphics g, Point center, float scale, Profile profile, Command selected, bool cancelOnRelease = false)
    {
        bool light = Style.IsLight;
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
        bool activeEmpty = false;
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
                        using (var fill = new SolidBrush(light ? Color.FromArgb(34, 103, 73, 230) : Color.FromArgb(92, 139, 116, 255)))
                            g.FillPath(fill, wedge);
                        // Crisp violet sweep arc along the glass outer edge.
                        using (var rimArc = new Pen(light ? Color.FromArgb(235, 103, 73, 230) : Color.FromArgb(240, 158, 138, 255), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            g.DrawArc(rimArc, -(OuterRadius - 2.5f), -(OuterRadius - 2.5f), (OuterRadius - 2.5f) * 2f, (OuterRadius - 2.5f) * 2f, deg - 18f, 36f);
                    } else {
                        using (var mutedFill = new SolidBrush(light ? Color.FromArgb(20, 103, 73, 230) : Color.FromArgb(44, 139, 116, 255)))
                            g.FillPath(mutedFill, wedge);
                        using (var rimArc = new Pen(light ? Color.FromArgb(185, 139, 116, 255) : Color.FromArgb(165, 182, 168, 255), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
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
                Color labelColor = light
                    ? (on ? Style.Accent : hasSelection || cancelOnRelease ? Color.FromArgb(135, 20, 20, 28) : Color.FromArgb(235, 20, 20, 28))
                    : (on ? Color.White : hasSelection || cancelOnRelease ? Color.FromArgb(150, 238, 238, 244) : Color.FromArgb(242, 243, 243, 246));
                var box = new RectangleF(lx - 22f, ly - 10f, 44f, 20f);
                DrawText(g, caption, box, labelColor, caption.Length > 6 ? 9f : 10f, on);
            } else {
                // Unassigned slots stay whisper-quiet until hovered.
                Color dotColor = light
                    ? Color.FromArgb(on ? 220 : hasSelection ? 42 : 76, on ? 103 : 90, on ? 73 : 90, on ? 230 : 108)
                    : Color.FromArgb(on ? 210 : hasSelection ? 48 : 88, on ? 182 : 225, on ? 168 : 225, on ? 255 : 235);
                using (var dot = new SolidBrush(dotColor))
                    g.FillEllipse(dot, lx - (on ? 2.4f : 1.7f), ly - (on ? 2.4f : 1.7f), on ? 4.8f : 3.4f, on ? 4.8f : 3.4f);
                if (on) {
                    activeTitle = "+ Assign";
                    activeKey = "press E";
                    activeEmpty = true;
                }
            }
        }

        // Translucent frosted inner glass hub circle.
        var hub = new RectangleF(-InnerRadius, -InnerRadius, InnerRadius * 2f, InnerRadius * 2f);
        using (var hubFill = new LinearGradientBrush(hub,
            light ? Color.FromArgb(242, 255, 255, 255) : Color.FromArgb(196, 22, 22, 28),
            light ? Color.FromArgb(246, 244, 244, 250) : Color.FromArgb(218, 14, 14, 19), 90f))
            g.FillEllipse(hubFill, hub);
        using (var hubRim = new Pen(cancelOnRelease ? Style.Danger : hasSelection && !String.IsNullOrEmpty(activeKey) ? Style.Accent : (light ? Color.FromArgb(42, 20, 20, 32) : Color.FromArgb(72, 255, 255, 255)), 1.2f))
            g.DrawEllipse(hubRim, hub);

        // Directional arc indicator along the hub perimeter facing the active sector.
        if (hasSelection && !String.IsNullOrEmpty(activeKey)) {
            using (var ptr = new Pen(activeEmpty ? Style.AccentBorder : Style.AccentHover, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(ptr, -InnerRadius, -InnerRadius, InnerRadius * 2f, InnerRadius * 2f, selectedAngle - 16f, 32f);
        }

        if (cancelOnRelease) {
            DrawText(g, "Cancel", new RectangleF(-26f, -14f, 52f, 15f), Style.Danger, 10.5f, true);
            DrawText(g, "release", new RectangleF(-26f, 1f, 52f, 13f), Style.Ink, 8.5f, false);
        } else if (!haveActions) {
            DrawText(g, "+ Assign", new RectangleF(-26f, -13f, 52f, 15f), Style.Blue, 9.5f, true);
            DrawText(g, "press E", new RectangleF(-26f, 1f, 52f, 13f), Style.Muted, 8.5f, false);
        } else if (activeTitle != null) {
            if (!String.IsNullOrEmpty(activeKey)) {
                DrawText(g, activeTitle, new RectangleF(-26f, -15f, 52f, 17f), activeEmpty ? Style.Blue : (light ? Style.Ink : Color.White), activeTitle.Length > 9 ? 8.5f : 10f, true);
                DrawMono(g, activeKey, new RectangleF(-24f, 3f, 48f, 13f), activeEmpty ? Style.Muted : Style.Blue, activeEmpty ? 7.8f : 8.5f);
            } else {
                DrawText(g, activeTitle, new RectangleF(-26f, -14f, 52f, 28f), Style.Muted, 10f, true);
            }
        } else {
            // Minimal optical pivot matching flick.ico.
            using (var pivot = new Pen(Style.Ink, 1.6f))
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
    Bitmap surface;
    Size surfaceSize;
    protected abstract void PaintLayer(Graphics g);
    public bool Painted { get; private set; }
    public void Present()
    {
        int w = Math.Max(1, Width), h = Math.Max(1, Height);
        if (surface == null || surfaceSize.Width != w || surfaceSize.Height != h) {
            if (surface != null) surface.Dispose();
            surface = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            surfaceSize = new Size(w, h);
        }
        using (var g = Graphics.FromImage(surface)) { g.Clear(Color.Transparent); PaintLayer(g); }
        IntPtr dc = CreateCompatibleDC(IntPtr.Zero), bits = IntPtr.Zero, old = IntPtr.Zero;
        if (dc == IntPtr.Zero) { Painted = false; Hide(); return; }
        try {
            bits = surface.GetHbitmap(Color.FromArgb(0)); old = SelectObject(dc, bits);
            var size = surfaceSize; var dst = Location; var src = Point.Empty;
            var blend = new Blend { alpha = 255, format = 1 };
            Painted = UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, dc, ref src, 0, ref blend, 2);
            if (!Painted) Hide();
        } finally {
            if (old != IntPtr.Zero) SelectObject(dc, old);
            if (bits != IntPtr.Zero) DeleteObject(bits);
            DeleteDC(dc);
        }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing && surface != null) { surface.Dispose(); surface = null; }
        base.Dispose(disposing);
    }
}
