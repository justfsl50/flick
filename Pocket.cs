using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

sealed class Pocket : Form, IThemeAware
{
    readonly Label status = new Label();
    readonly object[] slots = new object[4];
    readonly Button[] buttons = new Button[4];
    readonly Chip[] clear = new Chip[4];
    readonly Chip[] paste = new Chip[4];
    readonly Chip clean = new Chip { Compact = true, Danger = true };
    readonly Chip add = new Chip { Text = "Save clipboard", Primary = true, Compact = true, Bounds = new Rectangle(16, 14, 124, 32) };
    readonly Chip history = new Chip { Text = "Win + V", Chosen = true, Compact = true, Bounds = new Rectangle(148, 14, 84, 32) };
    readonly Label[] indexBadges = new Label[4];
    bool dragging;

    public Pocket()
    {
        Style.ApplyChrome(this);
        Text = "Flick — Pocket";
        ClientSize = new Size(424, 344);
        BackColor = Style.Paper;
        ForeColor = Style.Ink;
        TopMost = true;
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.CenterScreen;
        Font = Style.Font(12.5f, false);
        DoubleBuffered = true;

        add.BackColor = Style.Paper;
        history.BackColor = Style.Paper;
        clean.Text = "Clear all";
        clean.Bounds = new Rectangle(324, 14, 84, 32);
        clean.BackColor = Style.Paper;

        add.Click += delegate { CaptureOne(); };
        history.AccessibleName = "Open Windows clipboard history";
        history.Click += delegate { Flick.ShowHistory(); };
        clean.Click += delegate {
            for (int j = 0; j < 4; j++) ClearSlot(j);
            status.Text = "Pocket cleared. Your Windows clipboard is unchanged.";
        };
        Controls.AddRange(new Control[] { add, history, clean });

        status.Bounds = new Rectangle(16, 294, 392, 38);
        status.ForeColor = Style.Subtle;
        status.Font = Style.Font(11f, false);
        status.Text = "Drop items or press Ctrl+V. Press 1–4 to copy. Closing clears clips.";
        Controls.Add(status);

        for (int j = 0; j < 4; j++) {
            int i = j;
            int top = 60 + j * 56;
            var indexBadge = indexBadges[i] = new Label {
                Text = (i + 1).ToString(),
                Bounds = new Rectangle(16, top, 24, 48),
                BackColor = Style.Paper,
                ForeColor = Style.Subtle,
                Font = Style.Mono(12f, true),
                TextAlign = ContentAlignment.MiddleCenter
            };
            Controls.Add(indexBadge);

            var b = buttons[i] = new SlotButton {
                Bounds = new Rectangle(42, top, 244, 48),
                BackColor = Style.Paper,
                ForeColor = Style.Muted,
                FlatStyle = FlatStyle.Flat,
                AllowDrop = true,
                BackgroundImageLayout = ImageLayout.Zoom,
                AutoEllipsis = true,
                UseMnemonic = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.DragEnter += delegate(object sender, DragEventArgs e) {
                e.Effect = DragDropEffects.None;
                if (dragging) return;
                try {
                    if (e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.Bitmap) || e.Data.GetDataPresent(DataFormats.UnicodeText))
                        e.Effect = e.AllowedEffect & DragDropEffects.Copy;
                } catch (Exception) { status.Text = "Cannot read this item. Try copying it first."; }
            };
            b.DragDrop += delegate(object sender, DragEventArgs e) {
                e.Effect = DragDropEffects.None;
                if (dragging || (e.AllowedEffect & DragDropEffects.Copy) == 0) return;
                // An occupied row is never overwritten by an accidental drop.
                if (slots[i] != null && Array.IndexOf(slots, null) < 0) { Full(); return; }
                int dest = slots[i] == null ? i : Array.IndexOf(slots, null);
                if (TryStore(dest, e.Data)) e.Effect = DragDropEffects.Copy;
            };
            Point start = Point.Empty;
            bool pressed = false;
            b.MouseDown += delegate(object sender, MouseEventArgs e) { start = e.Location; pressed = e.Button == MouseButtons.Left; };
            b.MouseUp += delegate { pressed = false; };
            b.MouseMove += delegate(object sender, MouseEventArgs e) {
                if (!pressed || e.Button != MouseButtons.Left || slots[i] == null || dragging) return;
                if (Math.Abs(e.X - start.X) + Math.Abs(e.Y - start.Y) <= 8) return;
                pressed = false;
                dragging = true;
                try {
                    b.Capture = false;
                    b.DoDragDrop(Payload(i), DragDropEffects.Copy);
                } catch (Exception) { status.Text = "Could not drag this clip. Click to copy instead."; }
                finally { dragging = false; }
            };
            b.Click += delegate { if (!dragging) { if (slots[i] == null) Paste(i); else Copy(i); } };
            Controls.Add(b);

            paste[i] = new Chip {
                Bounds = new Rectangle(292, top + 9, 62, 30),
                Text = "Replace",
                Compact = true,
                AccessibleName = "Replace clip " + (i + 1) + " from clipboard",
                BackColor = Style.Paper
            };
            paste[i].Click += delegate { Paste(i); };
            clear[i] = new Chip {
                Bounds = new Rectangle(358, top + 9, 50, 30),
                Text = "Clear",
                Compact = true,
                Danger = true,
                AccessibleName = "Clear clip " + (i + 1),
                BackColor = Style.Paper
            };
            clear[i].Click += delegate { ClearSlot(i); status.Text = "Clip " + (i + 1) + " cleared."; };
            Controls.Add(paste[i]);
            Controls.Add(clear[i]);
            ClearSlot(i);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var pen = new Pen(Style.Gray))
            e.Graphics.DrawLine(pen, 16, 286, ClientSize.Width - 16, 286);
    }

    void Copy(int i)
    {
        if (slots[i] == null) { status.Text = "Clip " + (i + 1) + " is empty."; return; }
        try {
            Clipboard.SetDataObject(Payload(i), true, 3, 30);
            status.Text = "Copied clip " + (i + 1) + ". Paste with Ctrl+V.";
        } catch (Exception) { status.Text = "Could not copy. Your clip is still in Pocket."; }
    }

    void Paste(int i)
    {
        try { TryStore(i, Clipboard.GetDataObject(), true); }
        catch (Exception) { status.Text = "Clipboard unavailable. Try again."; }
    }

    void Full() { status.Text = "Pocket is full. Clear a clip or use Replace to paste over it."; }

    void CaptureOne()
    {
        int i = Array.IndexOf(slots, null);
        if (i < 0) { Full(); return; }
        Paste(i);
    }

    internal void Append(IDataObject data)
    {
        int index = Array.IndexOf(slots, null);
        if (index < 0) { Full(); return; }
        Store(index, data);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        if (key == (Keys.Control | Keys.V)) { CaptureOne(); return true; }
        if (key == Keys.Escape) { Close(); return true; }
        int i = (int)key - (int)Keys.D1;
        if (i >= 0 && i < 4) { Copy(i); return true; }
        return base.ProcessCmdKey(ref msg, key);
    }

    DataObject Payload(int i)
    {
        var d = new DataObject();
        var item = slots[i];
        if (item is string[]) d.SetData(DataFormats.FileDrop, ((string[])item).Clone());
        else if (item is Image) d.SetImage((Image)item);
        else d.SetText((string)item);
        return d;
    }

    void ClearSlot(int i)
    {
        var b = buttons[i] as SlotButton;
        b.BackgroundImage = null;
        b.TagLabel = null;
        b.Occupied = false;
        b.Text = "Drop here or click to paste";
        b.ForeColor = Style.Subtle;
        b.AccessibleName = "Empty clip " + (i + 1) + ". Paste from clipboard";
        if (slots[i] is Image) ((Image)slots[i]).Dispose();
        slots[i] = null;
        clear[i].Visible = paste[i].Visible = false;
        clean.Visible = Array.Exists(slots, x => x != null);
        b.Invalidate();
    }

    internal void Store(int i, IDataObject d) { TryStore(i, d, false); }

    bool TryStore(int i, IDataObject d, bool ownsData = false)
    {
        if (i < 0 || i >= slots.Length || d == null || IsDisposed) return Fail("Nothing to paste.");
        object value = null;
        string label = "";
        string tag = "";
        try {
            if (d.GetDataPresent(DataFormats.FileDrop)) {
                var paths = d.GetData(DataFormats.FileDrop) as string[];
                if (paths == null || paths.Length == 0 || Array.Exists(paths, String.IsNullOrWhiteSpace))
                    return Fail("No file paths found.");
                label = paths.Length == 1 ? Path.GetFileName(paths[0]) : paths.Length + " items";
                if (String.IsNullOrEmpty(label)) label = paths[0];
                value = paths.Clone();
                tag = "FILE";
            } else if (d.GetDataPresent(DataFormats.Bitmap)) {
                var image = d.GetData(DataFormats.Bitmap) as Image;
                if (image == null || (long)image.Width * image.Height > 16000000) {
                    if (ownsData && image != null) image.Dispose();
                    return Fail("Choose an image up to 16 megapixels.");
                }
                try { value = new Bitmap(image); }
                finally { if (ownsData) image.Dispose(); }
                tag = "IMG";
            } else if (d.GetDataPresent(DataFormats.UnicodeText)) {
                string text = d.GetData(DataFormats.UnicodeText) as string;
                if (String.IsNullOrEmpty(text)) return Fail("Nothing to paste.");
                if (text.Length > 2000000) return Fail("Select fewer than two million characters.");
                value = text;
                label = (text.Length > 50 ? text.Substring(0, 47) + "..." : text).Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
                if (String.IsNullOrWhiteSpace(label)) label = text.Length + " characters";
                tag = "TEXT";
            } else return Fail("Choose text, files or an image.");
        } catch (Exception) { return Fail("Cannot read this item. Your clips are unchanged."); }

        // Commit only once the source has been validated and copied.
        ClearSlot(i);
        slots[i] = value;
        var b = buttons[i] as SlotButton;
        b.Text = label;
        b.BackgroundImage = value as Image;
        b.TagLabel = tag;
        b.Occupied = true;
        b.ForeColor = Style.Ink;
        b.AccessibleName = "Copy clip " + (i + 1) + (value is Image ? " image" : value is string[] ? " file selection" : " text");
        clear[i].Visible = paste[i].Visible = clean.Visible = true;
        b.Invalidate();
        status.Text = value is string[] ? "Saved file paths only. Keep the originals in place." :
            "Saved clip " + (i + 1) + ". Click to copy or drag to another app.";
        return true;
    }

    bool Fail(string message) { status.Text = message; return false; }

    protected override void Dispose(bool disposing)
    {
        if (disposing) {
            for (int i = 0; i < 4; i++) {
                if (buttons[i] != null && !buttons[i].IsDisposed) { buttons[i].BackgroundImage = null; buttons[i].Text = ""; }
                if (slots[i] is Image) ((Image)slots[i]).Dispose();
                slots[i] = null;
            }
        }
        base.Dispose(disposing);
    }

    public void ApplyTheme()
    {
        BackColor = Style.Paper;
        ForeColor = Style.Ink;
        Style.ApplyChromeNow(this);
        add.BackColor = Style.Paper;
        history.BackColor = Style.Paper;
        clean.BackColor = Style.Paper;
        status.BackColor = Style.Paper;
        status.ForeColor = Style.Subtle;
        for (int i = 0; i < 4; i++) {
            if (paste[i] != null) paste[i].BackColor = Style.Paper;
            if (clear[i] != null) clear[i].BackColor = Style.Paper;
            if (buttons[i] != null) buttons[i].BackColor = Style.Paper;
            if (indexBadges[i] != null) {
                indexBadges[i].BackColor = Style.Paper;
                indexBadges[i].ForeColor = Style.Subtle;
            }
        }
        Invalidate(true);
    }

    sealed class SlotButton : Button
    {
        public bool Occupied;
        public string TagLabel;
        bool hovered;

        public SlotButton() { DoubleBuffered = true; Cursor = Cursors.Default; }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Style.Paper);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            var rect = new Rectangle(0, 1, Width - 1, Height - 3);
            Color fill = Occupied ? (hovered ? Style.Elevated : Style.Surface) : (hovered ? Style.SurfaceHover : Style.Paper);
            Color border = hovered ? (Occupied ? Style.AccentBorder : Style.Edge) : (Occupied ? Style.Edge : Style.Gray);
            if (!Occupied) {
                Style.Fill(g, rect, 8, fill);
                using (var pen = new Pen(border, 1f) { DashStyle = DashStyle.Dash })
                using (var path = Art.Round(rect, 8))
                    g.DrawPath(pen, path);
            } else {
                Style.FillAndStroke(g, rect, 8, fill, border, 1f);
            }

            if (BackgroundImage != null) {
                var frame = new Rectangle(8, 6, Width - 64, Height - 12);
                using (var path = Art.Round(frame, 6)) {
                    var state = g.Save();
                    g.SetClip(path);
                    using (var bg = new SolidBrush(Style.InputBg))
                        g.FillRectangle(bg, frame);
                    float aspect = (float)BackgroundImage.Width / Math.Max(1, BackgroundImage.Height);
                    int w = frame.Width, h = (int)(w / aspect);
                    if (h > frame.Height) { h = frame.Height; w = (int)(h * aspect); }
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(BackgroundImage, frame.X + (frame.Width - w) / 2, frame.Y + (frame.Height - h) / 2, w, h);
                    g.Restore(state);
                    using (var rim = new Pen(Style.Hairline, 1f))
                        g.DrawPath(rim, path);
                }
            } else {
                int rightPad = Occupied ? 56 : 12;
                Style.Label(g, Text, new Rectangle(12, 0, Width - 12 - rightPad, Height), Occupied ? 12.5f : 11.5f, Occupied ? Style.Ink : Style.Subtle, Occupied);
            }

            if (Occupied && !String.IsNullOrEmpty(TagLabel)) {
                var pill = new Rectangle(Width - 48, (Height - 19) / 2, 38, 19);
                Style.FillAndStroke(g, pill, 5, Style.AccentTint, Style.AccentBorder, 1f);
                Style.Label(g, TagLabel, pill, 9f, Style.Accent, true, true);
            }
        }
    }
}
