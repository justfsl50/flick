using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

// Compact frosted popover to bind a shortcut for the foreground app without opening Start menu.
sealed class QuickAssign : Form, IThemeAware
{
    readonly Settings options;
    readonly string appId;
    readonly string appTitle;
    readonly bool isBrowser;
    readonly Profile working;
    readonly TextBox keyBox = new TextBox();
    readonly Label statusLabel = new Label();
    readonly Chip[] dirChips = new Chip[10];
    readonly Chip[] presetChips;
    readonly Chip moreBtn = new Chip { Compact = true };
    readonly Chip cancelBtn = new Chip { Compact = true };
    readonly Chip saveBtn = new Chip { Compact = true, Primary = true };
    readonly Label closeBtn = new Label();
    readonly float ui;

    static readonly Command[] Order = {
        Command.Open, Command.Duplicate, Command.Forward, Command.Fullscreen,
        Command.Close, Command.History, Command.Back, Command.Restore,
        Command.Previous, Command.Next
    };
    static readonly string[] ShortDir = {
        "Up", "Up-R", "Right", "Dn-R", "Down", "Dn-L", "Left", "Up-L", "Scroll\u2191", "Scroll\u2193"
    };
    static readonly string[] Presets = {
        "Alt+Left", "Alt+Right", "Ctrl+W", "Ctrl+T", "Ctrl+F", "Screenshot", "Play/pause", "Pocket", ""
    };
    static readonly string[] PresetNames = {
        "Back", "Fwd", "Close", "New", "Find", "Snip", "Play", "Pocket", "Clear"
    };

    int selectedIdx;
    bool dragging;
    Point dragOffset;
    public bool Saved;
    public bool OpenAllSettings;
    public string TargetApp { get { return appId; } }

    int S(float px) { return (int)Math.Round(px * ui); }

    public static string FormatKeyEvent(KeyEventArgs e)
    {
        Keys k = e.KeyCode;
        if (k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu ||
            k == Keys.LWin || k == Keys.RWin || k == Keys.None)
            return null;

        string name;
        switch (k) {
            case Keys.OemOpenBrackets: name = "["; break;
            case Keys.OemCloseBrackets: name = "]"; break;
            case Keys.OemPipe: name = "\\"; break;
            case Keys.OemQuestion: name = "/"; break;
            case Keys.Oemcomma: name = ","; break;
            case Keys.OemPeriod: name = "."; break;
            case Keys.PageUp: name = "PageUp"; break;
            case Keys.PageDown: name = "PageDown"; break;
            case Keys.Back: name = "Backspace"; break;
            case Keys.Return: name = "Enter"; break;
            case Keys.Escape: name = "Esc"; break;
            case Keys.Delete: name = "Delete"; break;
            case Keys.Insert: name = "Insert"; break;
            case Keys.Home: name = "Home"; break;
            case Keys.End: name = "End"; break;
            case Keys.Tab: name = "Tab"; break;
            case Keys.Left: name = "Left"; break;
            case Keys.Right: name = "Right"; break;
            case Keys.Up: name = "Up"; break;
            case Keys.Down: name = "Down"; break;
            default:
                if (k >= Keys.A && k <= Keys.Z) name = k.ToString();
                else if (k >= Keys.D0 && k <= Keys.D9) name = ((char)('0' + (k - Keys.D0))).ToString();
                else if (k >= Keys.F1 && k <= Keys.F16) name = k.ToString();
                else return null;
                break;
        }

        string mods = "";
        if (e.Control) mods += "Ctrl+";
        if (e.Alt) mods += "Alt+";
        if (e.Shift) mods += "Shift+";

        bool isFunction = k >= Keys.F1 && k <= Keys.F16;
        if (mods.Length == 0 && !isFunction) return null;
        return mods + name;
    }

    public QuickAssign(Settings settings, string app, Profile activeProfile, Command initial, Point anchor, Rectangle screenArea)
    {
        options = settings;
        appId = String.IsNullOrWhiteSpace(app) ? "@all" : app;
        isBrowser = Profile.IsBrowser(appId) || (activeProfile != null && activeProfile.UsesBrowser);
        var existing = options.Find(appId);
        if (existing != null) {
            working = existing.Snapshot();
        } else if (activeProfile != null && String.Equals(activeProfile.App, appId, StringComparison.OrdinalIgnoreCase)) {
            working = activeProfile.Snapshot();
        } else {
            var baseProfile = options.Find(isBrowser ? "@browsers" : "@all") ?? Profile.Defaults(appId);
            working = new Profile(appId, true, String.Join("|", baseProfile.Map)) { Browser = isBrowser };
        }
        appTitle = working.Title;

        ui = Style.DpiScale(this);
        Style.ApplyChrome(this);
        Text = "Assign key — " + appTitle;
        Icon = Style.AppIcon;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        KeyPreview = true;
        BackColor = Style.Paper;
        ForeColor = Style.Ink;
        Opacity = 0.96;

        int w = S(396), h = S(356);
        int x = Math.Max(screenArea.Left + 8, Math.Min(screenArea.Right - w - 8, anchor.X - w / 2));
        int y = Math.Max(screenArea.Top + 8, Math.Min(screenArea.Bottom - h - 8, anchor.Y - S(28)));
        StartPosition = FormStartPosition.Manual;
        Bounds = new Rectangle(x, y, w, h);

        // Subtle close glyph
        closeBtn.Text = "\u00D7";
        closeBtn.Font = Style.Font(18f * ui, false);
        closeBtn.ForeColor = Style.Muted;
        closeBtn.TextAlign = ContentAlignment.MiddleCenter;
        closeBtn.Cursor = Cursors.Default;
        closeBtn.BackColor = Color.Transparent;
        closeBtn.Bounds = new Rectangle(w - S(40), S(10), S(28), S(28));
        closeBtn.MouseEnter += delegate { closeBtn.ForeColor = Style.Ink; };
        closeBtn.MouseLeave += delegate { closeBtn.ForeColor = Style.Muted; };
        closeBtn.Click += delegate { Close(); };
        Controls.Add(closeBtn);

        // Direction pills (2 rows of 5)
        int pad = S(18);
        int gap = S(5);
        int chipW = (w - pad * 2 - gap * 4) / 5;
        int chipH = S(29);
        for (int i = 0; i < 10; i++) {
            int idx = i;
            var chip = new Chip {
                Text = ShortDir[i],
                Compact = true,
                BackColor = Style.Surface,
                Bounds = new Rectangle(pad + (i % 5) * (chipW + gap), S(78) + (i / 5) * (chipH + gap), chipW, chipH)
            };
            chip.Click += delegate { SelectDirection(idx); };
            dirChips[i] = chip;
            Controls.Add(chip);
        }

        // Key recorder input box
        keyBox.BorderStyle = BorderStyle.None;
        keyBox.BackColor = Style.InputBg;
        keyBox.ForeColor = Style.Ink;
        keyBox.Font = Style.Mono(13f * ui, true);
        keyBox.TextAlign = HorizontalAlignment.Center;
        keyBox.Bounds = new Rectangle(pad + S(12), S(164), w - pad * 2 - S(24), S(22));
        keyBox.KeyDown += OnKeyCapture;
        keyBox.TextChanged += delegate { UpdateStatus(); };
        Controls.Add(keyBox);

        statusLabel.Font = Style.Font(10.5f * ui, false);
        statusLabel.ForeColor = Style.Muted;
        statusLabel.BackColor = Color.Transparent;
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        statusLabel.Bounds = new Rectangle(pad, S(199), w - pad * 2, S(20));
        Controls.Add(statusLabel);

        // One-click presets (single compact wrapped row)
        presetChips = new Chip[Presets.Length];
        int px = pad;
        int py = S(227);
        int ph = S(26);
        for (int i = 0; i < Presets.Length; i++) {
            string val = Presets[i];
            int pw = S(PresetNames[i].Length > 4 ? 58 : 48);
            if (px + pw > w - pad) { px = pad; py += ph + S(6); }
            var pc = new Chip {
                Text = PresetNames[i],
                Compact = true,
                BackColor = Style.Surface,
                Bounds = new Rectangle(px, py, pw, ph)
            };
            pc.Click += delegate {
                keyBox.Text = val;
                working.Map[(int)Order[selectedIdx]] = val;
                UpdateStatus();
                keyBox.Focus();
            };
            presetChips[i] = pc;
            Controls.Add(pc);
            px += pw + S(5);
        }

        // Footer actions
        int btnY = h - S(46);
        moreBtn.Text = "All settings\u2026";
        moreBtn.BackColor = Style.Surface;
        moreBtn.Bounds = new Rectangle(pad, btnY, S(112), S(32));
        moreBtn.Click += delegate { OpenAllSettings = true; Close(); };
        Controls.Add(moreBtn);

        saveBtn.Text = "Save";
        saveBtn.BackColor = Style.Surface;
        saveBtn.Bounds = new Rectangle(w - pad - S(76), btnY, S(76), S(32));
        saveBtn.Click += delegate { TrySave(); };
        Controls.Add(saveBtn);

        cancelBtn.Text = "Cancel";
        cancelBtn.BackColor = Style.Surface;
        cancelBtn.Bounds = new Rectangle(saveBtn.Left - S(80), btnY, S(72), S(32));
        cancelBtn.Click += delegate { Close(); };
        Controls.Add(cancelBtn);

        int initIdx = Array.IndexOf(Order, initial);
        SelectDirection(initIdx >= 0 ? initIdx : 0);

        MouseDown += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left && e.Y < S(56)) {
                dragging = true;
                dragOffset = e.Location;
            }
        };
        MouseMove += delegate(object sender, MouseEventArgs e) {
            if (dragging) Location = new Point(Left + e.X - dragOffset.X, Top + e.Y - dragOffset.Y);
        };
        MouseUp += delegate { dragging = false; };
        KeyDown += delegate(object sender, KeyEventArgs e) {
            if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; Close(); }
        };
        Shown += delegate { keyBox.Focus(); keyBox.SelectAll(); };
    }

    void SelectDirection(int idx)
    {
        if (idx < 0 || idx >= Order.Length) return;
        // Preserve edits from previous slot if valid
        if (selectedIdx >= 0 && selectedIdx < Order.Length) {
            string prev = keyBox.Text.Trim();
            if (IsValid(prev)) working.Map[(int)Order[selectedIdx]] = prev;
        }
        selectedIdx = idx;
        for (int i = 0; i < dirChips.Length; i++) {
            dirChips[i].Chosen = i == idx;
            dirChips[i].Invalidate();
        }
        keyBox.Text = working.Map[(int)Order[idx]] ?? "";
        UpdateStatus();
        if (Visible) { keyBox.Focus(); keyBox.SelectAll(); }
    }

    void OnKeyCapture(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; Close(); return; }
        if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TrySave(); return; }
        if ((e.KeyCode == Keys.Back || e.KeyCode == Keys.Delete) && e.Modifiers == Keys.None) {
            e.SuppressKeyPress = true;
            keyBox.Text = "";
            working.Map[(int)Order[selectedIdx]] = "";
            UpdateStatus();
            return;
        }
        string formatted = FormatKeyEvent(e);
        if (formatted != null) {
            e.SuppressKeyPress = true;
            keyBox.Text = formatted;
            working.Map[(int)Order[selectedIdx]] = formatted;
            UpdateStatus();
        }
    }

    bool IsValid(string value)
    {
        if (String.IsNullOrWhiteSpace(value)) return true;
        if (appId == "@shell" && !Profile.SystemAction(value)) return false;
        if (!isBrowser && value == "Duplicate URL") return false;
        if ((Order[selectedIdx] == Command.Previous || Order[selectedIdx] == Command.Next) && Settings.WindowAction(value)) return false;
        try { Profile.KeysFor(value); return true; }
        catch (FormatException) { return false; }
    }

    void UpdateStatus()
    {
        string val = keyBox.Text.Trim();
        if (String.IsNullOrEmpty(val)) {
            statusLabel.ForeColor = Style.Subtle;
            statusLabel.Text = "Press a key combo (e.g. Ctrl+Shift+K) or pick a preset below.";
        } else if (IsValid(val)) {
            statusLabel.ForeColor = Style.Success;
            statusLabel.Text = "\u2713  Ready — " + ShortDir[selectedIdx] + " will send " + val;
        } else {
            statusLabel.ForeColor = Style.Danger;
            statusLabel.Text = "Invalid shortcut for this direction or app.";
        }
    }

    public void ApplyTheme()
    {
        BackColor = Style.Paper;
        ForeColor = Style.Ink;
        Style.ApplyChromeNow(this);
        closeBtn.ForeColor = Style.Muted;
        for (int i = 0; i < dirChips.Length; i++) {
            if (dirChips[i] != null) dirChips[i].BackColor = Style.Surface;
        }
        if (presetChips != null) {
            for (int i = 0; i < presetChips.Length; i++) {
                if (presetChips[i] != null) presetChips[i].BackColor = Style.Surface;
            }
        }
        moreBtn.BackColor = Style.Surface;
        saveBtn.BackColor = Style.Surface;
        cancelBtn.BackColor = Style.Surface;
        keyBox.BackColor = Style.InputBg;
        keyBox.ForeColor = Style.Ink;
        UpdateStatus();
        Invalidate(true);
    }

    void TrySave()
    {
        string val = keyBox.Text.Trim();
        if (!IsValid(val)) { UpdateStatus(); keyBox.Focus(); return; }
        working.Map[(int)Order[selectedIdx]] = val;
        working.Enabled = true;

        var existing = options.Find(appId);
        if (existing != null) {
            existing.Map = (string[])working.Map.Clone();
            existing.Enabled = true;
        } else {
            Array.Resize(ref options.Profiles, options.Profiles.Length + 1);
            options.Profiles[options.Profiles.Length - 1] = working.Snapshot();
        }
        Saved = true;
        Close();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Width > 1 && Height > 1) {
            using (var path = Art.Round(ClientRectangle, S(18))) {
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

        // Crisp translucent outer glass shell
        Style.GlassCard(g, new Rectangle(0, 0, Width - 1, Height - 1), S(18), false);

        int pad = S(18);
        int dot = S(8);
        using (var b = new SolidBrush(Style.Accent))
            g.FillEllipse(b, pad, S(22), dot, dot);

        Style.Label(g, appTitle, new Rectangle(pad + dot + S(8), S(12), Width - pad * 2 - S(52), S(26)), 15f * ui, Style.Ink, true);
        Style.Label(g, "Quick assign  \u00B7  Pick a direction and press your shortcut",
            new Rectangle(pad, S(40), Width - pad * 2 - S(30), S(18)), 10.5f * ui, Style.Muted, false);

        using (var line = new Pen(Style.Hairline, 1f)) {
            g.DrawLine(line, pad, S(66), Width - pad, S(66));
            g.DrawLine(line, pad, Height - S(58), Width - pad, Height - S(58));
        }

        // Keycap input frame
        var boxRect = new Rectangle(pad, S(155), Width - pad * 2, S(40));
        Style.FillAndStroke(g, boxRect, S(10), Style.InputBg, Style.AccentBorder, 1.2f);
    }
}
