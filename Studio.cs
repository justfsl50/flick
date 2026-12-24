using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

sealed class Studio : Form
{
    const int SidebarW = 208;
    const int ContentX = 236;
    const int ContentW = 576;

    readonly Settings options;
    readonly Switch enabled = new Switch();
    readonly ComboBox appPicker = new ComboBox();
    readonly Chip[] nav = new Chip[5], tabs = new Chip[3], modes = new Chip[3];
    readonly Chip[] dragChips = new Chip[3], delayChips = new Chip[3];
    readonly CheckBox updates = new CheckBox();
    readonly CheckBox trail = new CheckBox();
    readonly CheckBox previewBox = new CheckBox();
    readonly CheckBox undoBox = new CheckBox();
    readonly CheckBox closeBox = new CheckBox();
    readonly CheckBox wheelBox = new CheckBox();
    readonly CheckBox startupBox = new CheckBox();
    readonly Label storeStartupNote = new Label();
    readonly Chip exportBtn = new Chip { Compact = true };
    readonly Chip importBtn = new Chip { Compact = true };
    readonly Chip scanBtn = new Chip { Compact = true };
    readonly Panel scrollOrder = new Panel();
    readonly Label plainScroll = new Label(), tappedScroll = new Label();
    readonly TextBox[] boxes = new TextBox[11];
    readonly Row[] rows = new Row[11];
    readonly Pad pad = new Pad();
    readonly Chip reset = new Chip();
    List<InstalledApp> installedApps = new List<InstalledApp>();

    static readonly int[][] groups = { new[] { 1, 3, 4, 5 }, new[] { 2, 8, 9, 10 }, new[] { 6, 7 } };
    static readonly int[] dragValues = { 40, 56, 76 };
    static readonly int[] delayValues = { 120, 300, 500 };
    static readonly string[] names = { "", "Up", "Upper left", "Down", "Left", "Right", "Scroll up", "Scroll down", "Upper right", "Lower left", "Lower right" };
    static readonly string[] modeHints = {
        "Pause while holding right click to reveal the radial dial.",
        "Dock a subtle handle along any edge of the active window.",
        "Run gestures completely invisibly with all overlays off."
    };

    int page, section, previous = -1;
    bool syncingPicker;
    Profile inherited, current;
    Chord demo;
    Point start, pointer;
    Command highlight;
    string message = "Hold right click and drag to test";
    public bool Saved;
    public Action OpenPocket;

    internal void Page(int value, int group = 0, int active = 0)
    {
        page = value;
        section = group;
        demo = null;
        pad.Capture = false;
        highlight = Command.None;
        message = "Hold right click and drag to test";

        for (int i = 0; i < 3; i++) {
            nav[i].Chosen = i == page;
            nav[i].Invalidate();
            tabs[i].Visible = page == 0;
            tabs[i].Chosen = i == section;
            tabs[i].Invalidate();
            modes[i].Visible = page == 2;
            dragChips[i].Visible = page == 2;
            delayChips[i].Visible = page == 2;
        }
        for (int i = 1; i <= 10; i++) {
            int rank = Array.IndexOf(groups[section], i);
            var r = rows[i];
            r.Visible = page == 0 && rank >= 0;
            if (rank >= 0) r.Top = 194 + rank * 56;
            r.SetEditing(i == active);
            r.Invalidate();
        }
        scrollOrder.Visible = plainScroll.Visible = tappedScroll.Visible = trail.Visible = page == 2;
        previewBox.Visible = undoBox.Visible = closeBox.Visible = wheelBox.Visible = page == 2;
        startupBox.Visible = updates.Visible = page == 2 && !Settings.IsStoreBuild;
        storeStartupNote.Visible = page == 2 && Settings.IsStoreBuild;
        exportBtn.Visible = importBtn.Visible = page == 2;
        enabled.Visible = reset.Visible = appPicker.Visible = scanBtn.Visible = page == 0;
        pad.Visible = page == 1;
        pad.Invalidate();
        Invalidate();
    }

    void Edit(int id)
    {
        Page(0, id == 6 || id == 7 ? 2 : Array.IndexOf(groups[0], id) >= 0 ? 0 : 1, id);
        var box = boxes[id];
        box.Focus();
        box.SelectAll();
        if (box.ReadOnly) box.ContextMenuStrip.Show(box, 0, box.Height);
    }

    void RefreshWheel()
    {
        const string windows = "Switch windows";
        const string app = "Switch tabs, chats or other app items";
        plainScroll.Text = "Hold right and scroll: " + (options.WindowsFirst ? windows : app);
        tappedScroll.Text = "Hold right, tap left, then scroll: " + (options.WindowsFirst ? app : windows);
        pad.Invalidate();
        Invalidate();
    }

    int NearestIndex(int[] values, int target)
    {
        int best = 0;
        int dist = Math.Abs(values[0] - target);
        for (int i = 1; i < values.Length; i++) {
            int d = Math.Abs(values[i] - target);
            if (d < dist) { dist = d; best = i; }
        }
        return best;
    }

    void Place(Control c, int x, int y, int w, int h, string label)
    {
        c.Bounds = new Rectangle(x, y, w, h);
        c.Text = label;
        c.BackColor = Style.Paper;
        Controls.Add(c);
    }

    void StyleCheck(CheckBox box, int x, int y, int w, int h, string text, bool initial)
    {
        box.AutoSize = false;
        box.Checked = initial;
        box.ForeColor = Style.Ink;
        box.Font = Style.Font(12f, false);
        box.Cursor = Cursors.Hand;
        Place(box, x, y, w, h, text);
    }

    void Group(Chip[] chips, int left, int top, int width, int height, string[] labels, Color bg, Action<int> action)
    {
        for (int i = 0; i < 3; i++) {
            int index = i;
            var b = chips[i] = new Chip { Segment = true };
            Place(b, left + width * i, top, width, height, labels[i]);
            b.BackColor = bg;
            b.Click += delegate { action(index); };
        }
    }

    void SelectGroup(Chip[] chips, int index)
    {
        for (int i = 0; i < 3; i++) {
            chips[i].Chosen = i == index;
            chips[i].Invalidate();
        }
    }

    void PopulatePicker()
    {
        syncingPicker = true;
        appPicker.BeginUpdate();
        appPicker.Items.Clear();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var items = new List<PickerItem>();
        foreach (var p in options.Profiles) {
            if (p == null || String.IsNullOrEmpty(p.App) || !seen.Add(p.App)) continue;
            string badge = p.App.StartsWith("@") ? "System" : InstalledApps.Categorize(p.App, p.Title);
            if (badge == "Installed" || badge == "Preset") badge = "Built-in";
            items.Add(new PickerItem(p.App, p.Title, badge, null));
        }
        items.Sort(delegate(PickerItem a, PickerItem b) {
            int ra = a.App == "@shell" ? 0 : a.App == "@browsers" ? 1 : a.App == "@all" ? 2 : 3;
            int rb = b.App == "@shell" ? 0 : b.App == "@browsers" ? 1 : b.App == "@all" ? 2 : 3;
            if (ra != rb) return ra.CompareTo(rb);
            return String.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
        });
        foreach (var item in items) appPicker.Items.Add(item);

        // Append apps discovered on this PC that aren't already in the built-in profile list.
        var deviceItems = new List<PickerItem>();
        foreach (var app in installedApps) {
            if (app == null || !seen.Add(app.ProcessName)) continue;
            deviceItems.Add(new PickerItem(app.ProcessName, app.DisplayName, app.Category, InstalledApps.SuggestTemplate(app.ProcessName, app.DisplayName)));
        }
        foreach (var item in deviceItems) appPicker.Items.Add(item);

        SyncPickerSelection();
        appPicker.EndUpdate();
        syncingPicker = false;
    }

    void ScanInstalled()
    {
        installedApps = InstalledApps.Scan();
        PopulatePicker();
        int extra = 0;
        for (int i = 0; i < appPicker.Items.Count; i++) {
            var it = appPicker.Items[i] as PickerItem;
            if (it != null && it.Suggested != null) extra++;
        }
        if (current != null && !current.App.StartsWith("@") && current.IsDefaultMap()) {
            var synced = current.Snapshot();
            KeymapSync.InvalidateCache();
            if (KeymapSync.ApplyForApp(synced)) LoadProfile(synced);
        }
        scanBtn.Text = extra > 0 ? "Found " + extra : "Scan apps";
        scanBtn.Invalidate();
    }

    void SyncPickerSelection()
    {
        if (current == null) return;
        bool was = syncingPicker;
        syncingPicker = true;
        int found = -1;
        for (int i = 0; i < appPicker.Items.Count; i++) {
            var it = appPicker.Items[i] as PickerItem;
            if (it != null && String.Equals(it.App, current.App, StringComparison.OrdinalIgnoreCase)) {
                found = i;
                break;
            }
        }
        if (found < 0) {
            appPicker.Items.Insert(0, new PickerItem(current.App, current.Title, InstalledApps.Categorize(current.App, current.Title), null));
            found = 0;
        }
        if (appPicker.SelectedIndex != found) appPicker.SelectedIndex = found;
        syncingPicker = was;
    }

    int CountBound(Profile p)
    {
        if (p == null) return 0;
        int count = 0;
        for (int i = 1; i <= 10 && i < p.Map.Length; i++) {
            if (!String.IsNullOrWhiteSpace(p.Map[i])) count++;
        }
        return count;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        // Matte sidebar rail
        using (var brush = new SolidBrush(Style.Rail))
            g.FillRectangle(brush, 0, 0, SidebarW, Height);
        using (var pen = new Pen(Style.Gray)) {
            g.DrawLine(pen, SidebarW, 0, SidebarW, Height);
            g.DrawLine(pen, ContentX, 532, ContentX + ContentW, 532);
            g.DrawLine(pen, 20, 224, SidebarW - 20, 224);
        }

        // Brand mark in sidebar
        Style.DrawAppBadge(g, 20, 22, 28);
        Style.Label(g, "Flick", new Rectangle(56, 17, 80, 36), 19f, Style.Ink, true);
        var verBadge = new Rectangle(136, 26, 48, 20);
        Style.FillAndStroke(g, verBadge, 5, Style.Surface, Style.Gray, 1f);
        Style.Label(g, Settings.AppVersion, verBadge, 10.5f, Style.Muted, true, true);

        // Sidebar utility section caption
        Style.Label(g, "UTILITIES", new Rectangle(22, 236, 160, 18), 10f, Style.Subtle, true);

        // Sidebar active profile summary card
        if (current != null) {
            var card = new Rectangle(16, 514, SidebarW - 32, 62);
            Style.GlassCard(g, card, 8, false);
            using (var dot = new SolidBrush(enabled.Checked ? Style.Success : Style.Subtle))
                g.FillEllipse(dot, card.X + 12, card.Y + 15, 7, 7);
            Style.Label(g, current.Title, new Rectangle(card.X + 25, card.Y + 7, card.Width - 34, 22), 12f, Style.Ink, true);
            int totalBound = CountBound(current);
            string summary = enabled.Checked ? totalBound + " of 10 bindings active" : "Paused for this app";
            Style.Label(g, summary, new Rectangle(card.X + 12, card.Y + 32, card.Width - 20, 20), 11f, Style.Muted, false);
        }

        if (current == null) return;

        string title = page == 0 ? current.Title : page == 1 ? "Practice" : "Preferences";
        Style.Label(g, title, new Rectangle(ContentX, 20, page == 0 ? 310 : ContentW, 38), 25f, Style.Ink, true);

        string source = "Built-in profile";
        if (previous >= 0 && !Settings.IsBuiltIn(current.App)) source = "Custom app override";
        else if (inherited != null && previous < 0 && !current.UsesBrowser)
            source = Array.TrueForAll(current.Map, String.IsNullOrEmpty) ? "No app commands detected" : "Auto-detected shortcuts";
        else if (current.App == "@shell") source = "Desktop, taskbar & system";
        else if (current.App == "@browsers") source = "Shared fallback for browsers";
        else if (current.App == "@all") source = "Shared fallback for other apps";
        if (!enabled.Checked && page == 0) source = "Gestures paused for this app";

        string subtitle = page == 0 ? source
            : page == 1 ? "Rehearse gestures for " + current.Title + " — no shortcuts fire."
            : "Global timing, scroll order, overlay behavior and backup.";
        Style.Label(g, subtitle, new Rectangle(ContentX + 1, 60, page == 0 ? 330 : ContentW, 22), 12.5f, Style.Muted, false);

        if (page == 0) {
            // Segmented tab track
            Style.GlassCard(g, new Rectangle(ContentX, 134, ContentW, 40), 8, false);

            // Column headers
            Style.Label(g, "GESTURE", new Rectangle(ContentX + 50, 177, 108, 16), 9.5f, Style.Subtle, true);
            Style.Label(g, "ACTION", new Rectangle(ContentX + 162, 177, 160, 16), 9.5f, Style.Subtle, true);
            Style.Label(g, "BINDING", new Rectangle(ContentX + 390, 177, 104, 16), 9.5f, Style.Subtle, true, true);

            string help = section == 0 ? "Hold right click and drag in a cardinal direction. Release inside the center ring to cancel."
                : section == 1 ? "Hold right click and drag toward a corner. Click any row or Edit to rebind."
                : options.WindowsFirst ? "Hold right click, tap left once, then scroll to cycle app items." : "Hold right click and scroll to cycle app items.";
            if (section != 2 && Array.TrueForAll(groups[section], i => String.IsNullOrEmpty(current.Map[i])))
                help = options.WindowsFirst ? "No drag bindings here. Hold right click and scroll to switch windows." : "No drag bindings here. Hold right, tap left, then scroll to switch windows.";
            Style.Label(g, help, new Rectangle(ContentX + 2, 434, ContentW, 26), 11.5f, Style.Subtle, false);

            if (section == 2) {
                var info = new Rectangle(ContentX, 326, ContentW, 74);
                Style.GlassCard(g, info, 8, false);
                Style.Label(g, "Window switching", new Rectangle(info.X + 16, info.Y + 13, 300, 22), 13.5f, Style.Ink, true);
                Style.Label(g, options.WindowsFirst ? "Hold right click and scroll up or down to switch between open windows."
                    : "Hold right click, tap left once, then scroll to switch between open windows.",
                    new Rectangle(info.X + 16, info.Y + 38, info.Width - 32, 22), 12f, Style.Muted, false);
            }

            // Subtle app picker label
            Style.Label(g, "PROFILE", new Rectangle(ContentX + 1, 90, 56, 28), 9.5f, Style.Subtle, true);
        } else if (page == 2) {
            // Card 1: Display
            Style.GlassCard(g, new Rectangle(ContentX, 94, ContentW, 114), 8, false);
            Style.Label(g, "Overlay display", new Rectangle(ContentX + 14, 102, 240, 20), 12.5f, Style.Ink, true);
            Style.FillAndStroke(g, new Rectangle(ContentX + 14, 126, ContentW - 28, 36), 7, Style.Paper, Style.Gray, 1f);
            Style.Label(g, modeHints[(int)options.Display], new Rectangle(ContentX + 16, 165, ContentW - 32, 18), 11f, Style.Subtle, false);

            // Card 2: Scroll order
            Style.GlassCard(g, new Rectangle(ContentX, 218, ContentW, 118), 8, false);
            Style.Label(g, "Scroll order", new Rectangle(ContentX + 14, 226, 240, 20), 12.5f, Style.Ink, true);

            // Card 3: Sensitivity & timing
            Style.GlassCard(g, new Rectangle(ContentX, 346, ContentW, 86), 8, false);
            Style.Label(g, "Drag distance", new Rectangle(ContentX + 14, 355, 220, 18), 12f, Style.Ink, true);
            Style.Label(g, "Dial pause delay", new Rectangle(ContentX + 300, 355, 220, 18), 12f, Style.Ink, true);
            Style.FillAndStroke(g, new Rectangle(ContentX + 14, 378, 264, 36), 7, Style.Paper, Style.Gray, 1f);
            Style.FillAndStroke(g, new Rectangle(ContentX + 298, 378, 264, 36), 7, Style.Paper, Style.Gray, 1f);

            // Card 4: Utility options & backup
            Style.GlassCard(g, new Rectangle(ContentX, 442, ContentW, 80), 8, false);
        } else {
            // Practice page helper footer
            var strip = new Rectangle(ContentX, 470, ContentW, 46);
            Style.GlassCard(g, strip, 8, false);
            Style.Label(g, "Tip:  Hold right and tap left twice for Up  ·  three times for Down  ·  scroll to test wheel switching.",
                new Rectangle(strip.X + 14, strip.Y, strip.Width - 28, strip.Height), 11.5f, Style.Muted, false, true);
        }
    }

    public Studio(Settings settings)
    {
        Style.Dark(this);
        options = settings;
        Text = "Flick " + Settings.AppVersion + " — Settings";
        BackColor = Style.Paper;
        Font = Style.Font(13f, false);
        DoubleBuffered = true;
        Icon = Style.AppIcon;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(840, 594);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        // Sidebar navigation
        string[] links = { "Gestures", "Practice", "Preferences", "Pocket", "Quick start" };
        for (int j = 0; j < 5; j++) {
            int n = j;
            var button = nav[n] = new Chip { Nav = n };
            Place(button, 14, n < 3 ? 74 + n * 44 : 260 + (n - 3) * 44, SidebarW - 28, 38, links[n]);
            button.BackColor = Style.Rail;
            button.Click += delegate {
                if (n < 3) Page(n);
                else if (n == 3) { if (OpenPocket != null) OpenPocket(); }
                else ShowGuide();
            };
        }

        // App profile picker
        appPicker.DropDownStyle = ComboBoxStyle.DropDownList;
        appPicker.DrawMode = DrawMode.OwnerDrawFixed;
        appPicker.ItemHeight = 24;
        appPicker.FlatStyle = FlatStyle.Flat;
        appPicker.BackColor = Style.Surface;
        appPicker.ForeColor = Style.Ink;
        appPicker.Font = Style.Font(12.5f, true);
        appPicker.AccessibleName = "App profile";
        appPicker.Bounds = new Rectangle(ContentX + 58, 90, 260, 30);
        appPicker.DrawItem += delegate(object sender, DrawItemEventArgs e) {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var bg = new SolidBrush(selected ? Style.Accent : Style.Surface))
                e.Graphics.FillRectangle(bg, e.Bounds);
            var item = appPicker.Items[e.Index] as PickerItem;
            string label = item != null ? item.Label : appPicker.Items[e.Index].ToString();
            Style.Label(e.Graphics, label, new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 88, e.Bounds.Height),
                12f, selected ? Color.White : Style.Ink, selected);
            if (item != null && !String.IsNullOrEmpty(item.Category)) {
                Style.Label(e.Graphics, item.Category, new Rectangle(e.Bounds.Right - 80, e.Bounds.Y, 72, e.Bounds.Height),
                    10f, selected ? Color.FromArgb(220, 255, 255, 255) : Style.Subtle, false, true);
            }
        };
        appPicker.SelectedIndexChanged += delegate {
            if (syncingPicker) return;
            var item = appPicker.SelectedItem as PickerItem;
            if (item != null) Follow(item.App, item.Suggested);
        };
        Controls.Add(appPicker);

        // Scan installed apps button
        scanBtn.AccessibleName = "Scan installed apps on this device";
        Place(scanBtn, ContentX + 328, 89, 88, 30, "Scan apps");
        scanBtn.Click += delegate { ScanInstalled(); };

        // Enabled switch
        Place(enabled, ContentX + ContentW - 102, 28, 102, 28, "Enable gestures");

        // Gesture section tabs
        Group(tabs, ContentX + 4, 138, 189, 32, new[] { "Directions", "Diagonals", "Scroll" }, Style.Surface, delegate(int n) { Page(0, n); });

        // Gesture binding rows
        int[] ids = { 1, 3, 5, 4, 2, 8, 9, 10, 6, 7 };
        for (int k = 0; k < ids.Length; k++) {
            int i = ids[k];
            var row = rows[i] = new Row(i, names[i]);
            boxes[i] = row.Input;
            Place(row, ContentX, 194, ContentW, 54, "");
            row.Cursor = Cursors.Hand;
            row.Click += delegate { Edit(i); };

            var actions = new ContextMenuStrip { BackColor = Style.Surface, ForeColor = Style.Ink, ShowImageMargin = false, Renderer = new DarkMenu() };
            var commands = new ToolStripMenuItem("App shortcuts");
            commands.DropDown.Renderer = new DarkMenu();
            commands.DropDown.BackColor = Style.Surface;
            actions.Items.Add(commands);
            actions.Opening += delegate {
                while (commands.DropDownItems.Count > 0) commands.DropDownItems[0].Dispose();
                commands.Visible = current.App != "@shell";
                foreach (var pair in Shortcuts.For(current)) {
                    var preset = pair;
                    commands.DropDownItems.Add(pair[0] + "     " + pair[1], null, delegate { row.Input.Text = preset[1]; });
                }
            };
            foreach (string item in Profile.SystemActions) {
                if (Settings.WindowAction(item) && (i == 6 || i == 7)) continue;
                string value = item;
                actions.Items.Add(value, null, delegate { row.Input.Text = value; });
            }
            actions.Items.Add(new ToolStripSeparator());
            actions.Items.Add("Disable gesture", null, delegate { row.Input.Clear(); });
            row.Input.ContextMenuStrip = actions;
            row.Input.Disposed += delegate { actions.Dispose(); };
            row.Input.TextChanged += delegate {
                if (current != null) {
                    current.Map[i] = boxes[i].Text.Trim();
                    row.Describe(current.Label((Command)i));
                    pad.Invalidate();
                    Invalidate();
                }
            };
        }

        // Preferences: Display mode
        Group(modes, ContentX + 18, 130, 180, 28, Enum.GetNames(typeof(Mode)), Style.Paper, delegate(int i) {
            options.Display = (Mode)i;
            SelectGroup(modes, i);
            Invalidate();
        });
        SelectGroup(modes, (int)options.Display);

        StyleCheck(trail, ContentX + 16, 184, 520, 20, "Show gesture trail when Windows animations are enabled", options.Trails);
        trail.BackColor = Style.Surface;
        trail.AccessibleDescription = "Follow the pointer while dragging when Windows animations are enabled.";
        trail.CheckedChanged += delegate { options.Trails = trail.Checked; };

        // Preferences: Scroll order (preserving Smoke.cs AccessibleName & label prefixes)
        Place(scrollOrder, ContentX + 14, 248, ContentW - 28, 30, "");
        scrollOrder.BackColor = Style.Surface;
        scrollOrder.AccessibleName = "Scroll order";
        for (int i = 0; i < 2; i++) {
            bool windowsFirst = i == 0;
            var choice = new RadioButton {
                Bounds = new Rectangle(2 + i * 164, 2, 156, 26),
                ForeColor = Style.Ink,
                BackColor = Style.Surface,
                Font = Style.Font(12.5f, true),
                Cursor = Cursors.Hand,
                Text = windowsFirst ? "Windows first" : "App first",
                Checked = options.WindowsFirst == windowsFirst
            };
            scrollOrder.Controls.Add(choice);
            choice.CheckedChanged += delegate {
                if (!choice.Checked) return;
                options.WindowsFirst = windowsFirst;
                RefreshWheel();
            };
        }
        plainScroll.ForeColor = tappedScroll.ForeColor = Style.Muted;
        plainScroll.Font = tappedScroll.Font = Style.Font(11.5f, false);
        plainScroll.TextAlign = tappedScroll.TextAlign = ContentAlignment.MiddleLeft;
        Place(plainScroll, ContentX + 16, 282, ContentW - 32, 22, "");
        Place(tappedScroll, ContentX + 16, 306, ContentW - 32, 22, "");
        plainScroll.BackColor = tappedScroll.BackColor = Style.Surface;
        RefreshWheel();

        // Preferences: Sensitivity & timing
        Group(dragChips, ContentX + 18, 382, 85, 28, new[] { "Compact", "Standard", "Wide" }, Style.Paper, delegate(int i) {
            options.DragThreshold = dragValues[i];
            SelectGroup(dragChips, i);
            pad.Invalidate();
        });
        SelectGroup(dragChips, NearestIndex(dragValues, options.DragThreshold));

        Group(delayChips, ContentX + 302, 382, 85, 28, new[] { "120 ms", "300 ms", "500 ms" }, Style.Paper, delegate(int i) {
            options.CompassDelayMs = delayValues[i];
            SelectGroup(delayChips, i);
        });
        SelectGroup(delayChips, NearestIndex(delayValues, options.CompassDelayMs));

        // Preferences: Utility toggles & import/export
        StyleCheck(previewBox, ContentX + 16, 452, 160, 22, "Live tab preview", options.Preview);
        StyleCheck(undoBox, ContentX + 16, 476, 160, 22, "Undo toast", options.Undo);
        StyleCheck(closeBox, ContentX + 190, 452, 190, 22, "Allow down / triple-click", options.Close);
        StyleCheck(wheelBox, ContentX + 190, 476, 190, 22, "Wheel gestures", options.Wheel);
        StyleCheck(startupBox, ContentX + 16, 498, 170, 20, "Start with Windows", Settings.StartWithWindows());
        StyleCheck(updates, ContentX + 190, 498, 230, 20, "Check GitHub for updates on launch", options.CheckUpdates);
        previewBox.BackColor = undoBox.BackColor = closeBox.BackColor = wheelBox.BackColor = startupBox.BackColor = updates.BackColor = Style.Surface;
        storeStartupNote.ForeColor = Style.Subtle;
        storeStartupNote.Font = Style.Font(11f, false);
        storeStartupNote.TextAlign = ContentAlignment.MiddleLeft;
        Place(storeStartupNote, ContentX + 16, 498, 390, 20, "Startup & updates are managed in Windows Settings and Microsoft Store.");
        storeStartupNote.BackColor = Style.Surface;

        previewBox.CheckedChanged += delegate { options.Preview = previewBox.Checked; };
        undoBox.CheckedChanged += delegate { options.Undo = undoBox.Checked; };
        closeBox.CheckedChanged += delegate { options.Close = closeBox.Checked; };
        wheelBox.CheckedChanged += delegate { options.Wheel = wheelBox.Checked; };
        updates.CheckedChanged += delegate { options.CheckUpdates = updates.Checked; };
        startupBox.CheckedChanged += delegate {
            try { Settings.SetStartWithWindows(startupBox.Checked); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Start with Windows"); }
        };

        Place(exportBtn, ContentX + ContentW - 142, 466, 62, 30, "Export");
        Place(importBtn, ContentX + ContentW - 74, 466, 62, 30, "Import");
        exportBtn.BackColor = importBtn.BackColor = Style.Surface;
        exportBtn.Click += delegate { ExportSettings(); };
        importBtn.Click += delegate { ImportSettings(); };

        // Interactive practice pad
        Place(pad, ContentX, 94, ContentW, 362, "");
        pad.TabStop = true;
        pad.AccessibleName = "Gesture playground";
        pad.Paint += DrawPad;
        pad.MouseDown += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Right) {
                pad.Focus();
                start = pointer = e.Location;
                demo = new Chord(options.WindowsFirst);
                pad.Capture = true;
                highlight = Command.None;
                message = "Move past the ring, scroll or click left";
                pad.Invalidate();
            } else if (e.Button == MouseButtons.Left && demo != null) {
                demo.Tap(Environment.TickCount, SystemInformation.DoubleClickTime);
                Report(demo.Finish(0, 0, options.DragThreshold));
            }
        };
        pad.MouseMove += delegate(object sender, MouseEventArgs e) {
            if (demo == null || demo.Scrolled) return;
            pointer = e.Location;
            demo.Move(e.X - start.X, e.Y - start.Y, options.DragThreshold);
            Report(demo.Finish(e.X - start.X, e.Y - start.Y, options.DragThreshold));
        };
        pad.MouseWheel += delegate(object sender, MouseEventArgs e) {
            if (demo != null) {
                Command step = demo.Scroll(e.Delta);
                if (step != Command.None) {
                    Report(step);
                    if (demo.WindowMode) {
                        message = "Switch windows";
                        pad.Invalidate();
                    }
                } else {
                    message = demo.WindowMode ? "Scroll more to switch windows" : "Scroll more to switch app items";
                    pad.Invalidate();
                }
            }
        };
        pad.MouseUp += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left && demo != null) { pad.Capture = true; return; }
            if (e.Button != MouseButtons.Right || demo == null) return;
            if (!demo.Scrolled) Report(demo.Finish(e.X - start.X, e.Y - start.Y, options.DragThreshold));
            demo = null;
            pad.Capture = false;
            pad.Invalidate();
        };
        Deactivate += delegate { demo = null; pad.Capture = false; };

        // Footer actions
        Place(reset, ContentX, 546, 126, 34, "Reset gestures");
        reset.Click += delegate { ResetProfile(); };
        var cancel = new Chip();
        Place(cancel, ContentX + ContentW - 226, 546, 86, 34, "Cancel");
        cancel.Click += delegate { Close(); };
        var save = new Chip { Primary = true };
        Place(save, ContentX + ContentW - 130, 546, 130, 34, "Save & close");
        save.UseMnemonic = false;

        CancelButton = cancel;
        PopulatePicker();
        Follow("@shell");
        Page(0);
#if !FLICK_SMOKE
        Shown += delegate { BeginInvoke((Action)ScanInstalled); };
#endif

        save.Click += delegate {
            Store();
            for (int index = 0; index < options.Profiles.Length; index++) {
                for (int i = 1; i <= 10; i++) {
                    var p = options.Profiles[index];
                    try {
                        if (p.App == "@shell" && p.Map[i] != "" && !Profile.SystemAction(p.Map[i])) throw new FormatException();
                        if ((i == 6 || i == 7) && Settings.WindowAction(p.Map[i])) throw new FormatException();
                        if (p.Map[i] == "Duplicate URL" && !p.UsesBrowser) throw new FormatException();
                        Profile.KeysFor(p.Map[i]);
                    } catch (FormatException) {
                        Follow(p.App);
                        Edit(i);
                        MessageBox.Show(this, "Use a shortcut like Ctrl+W or F11, or clear the field.", names[i]);
                        return;
                    }
                }
            }
            Saved = true;
            Close();
        };
    }

    void DrawPad(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Style.FillAndStroke(g, new Rectangle(0, 0, pad.Width - 1, pad.Height - 1), 10, Style.Surface, Style.Gray, 1f);

        // Faint engineering grid lines
        using (var grid = new Pen(Color.FromArgb(14, 255, 255, 255), 1f)) {
            for (int x = 32; x < pad.Width; x += 32) g.DrawLine(grid, x, 12, x, pad.Height - 12);
            for (int y = 32; y < pad.Height; y += 32) g.DrawLine(grid, 12, y, pad.Width - 12, y);
        }

        Point dialCenter = new Point(pad.Width / 2, 160);
        if (current != null) {
            bool cancelling = demo != null && demo.ReturnedToOrigin(pointer.X - start.X, pointer.Y - start.Y, options.DragThreshold);
            Glass.Draw(g, dialCenter, 1.48f, current, highlight, cancelling);
        }

        // Live drag vector + threshold ring
        if (demo != null) {
            int r = options.DragThreshold;
            using (var ring = new Pen(Color.FromArgb(95, 64, 156, 255), 1f) { DashStyle = DashStyle.Dash })
                g.DrawEllipse(ring, start.X - r, start.Y - r, r * 2, r * 2);
            using (var trailPen = new Pen(Style.Accent, 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(trailPen, start, pointer);
            using (var dot = new SolidBrush(Style.Ink))
                g.FillEllipse(dot, pointer.X - 4, pointer.Y - 4, 8, 8);
        }

        // Bottom live status readout pill
        var pill = new Rectangle(pad.Width / 2 - 190, pad.Height - 48, 380, 32);
        Style.FillAndStroke(g, pill, 16, Style.Paper, Style.Gray, 1f);
        Style.Label(g, message, pill, 12f, highlight == Command.None ? Style.Muted : Style.AccentHover, true, true);
    }

    void ExportSettings()
    {
        Store();
        using (var dialog = new SaveFileDialog {
            Title = "Export Flick settings",
            Filter = "XML settings (*.xml)|*.xml",
            FileName = "flick-settings.xml"
        }) {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { options.SaveTo(dialog.FileName); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Export failed"); }
        }
    }

    void ImportSettings()
    {
        using (var dialog = new OpenFileDialog {
            Title = "Import Flick settings",
            Filter = "XML settings (*.xml)|*.xml"
        }) {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try {
                var loaded = Settings.LoadFrom(dialog.FileName);
                options.Profiles = loaded.Profiles;
                options.Display = loaded.Display;
                options.WindowsFirst = loaded.WindowsFirst;
                options.Trails = loaded.Trails;
                options.Preview = loaded.Preview;
                options.Undo = loaded.Undo;
                options.Close = loaded.Close;
                options.Wheel = loaded.Wheel;
                options.DragThreshold = loaded.DragThreshold;
                options.CompassDelayMs = loaded.CompassDelayMs;
                options.CheckUpdates = loaded.CheckUpdates;

                trail.Checked = options.Trails;
                previewBox.Checked = options.Preview;
                undoBox.Checked = options.Undo;
                closeBox.Checked = options.Close;
                wheelBox.Checked = options.Wheel;
                updates.Checked = options.CheckUpdates;
                SelectGroup(modes, (int)options.Display);
                SelectGroup(dragChips, NearestIndex(dragValues, options.DragThreshold));
                SelectGroup(delayChips, NearestIndex(delayValues, options.CompassDelayMs));
                foreach (Control c in scrollOrder.Controls) {
                    var rb = c as RadioButton;
                    if (rb != null) rb.Checked = (rb.Text == "Windows first") == options.WindowsFirst;
                }
                RefreshWheel();
                PopulatePicker();
                string app = current != null ? current.App : "@shell";
                current = null;
                Follow(app);
            } catch (Exception ex) {
                MessageBox.Show(this, "Could not import settings: " + ex.Message, "Import failed");
            }
        }
    }

    public void ShowGuide()
    {
        using (var guide = new Guide(options.WindowsFirst, options.DragThreshold))
            guide.ShowDialog(this);
    }

    void Report(Command c)
    {
        highlight = c;
        message = c == Command.None ? "Return to center to cancel" : names[(int)c] + "  —  " + current.Label(c);
        if (c != Command.None && current.Map[(int)c] == "") message = names[(int)c] + " is unassigned in this app";
        if (c != Command.None && !enabled.Checked) message = "Gestures are paused for " + current.Title;
        pad.Invalidate();
    }

    // Keep inferred bindings temporary until the user actually edits one.
    internal void ResetProfile()
    {
        string app = current.App;
        if (previous >= 0 && !Settings.IsBuiltIn(app)) {
            var list = new List<Profile>(options.Profiles);
            list.RemoveAt(previous);
            options.Profiles = list.ToArray();
            previous = -1;
            inherited = options.Find(Profile.IsBrowser(app) ? "@browsers" : "@all");
        }
        var p = inherited == null ? current.Template() : inherited.Snapshot();
        p.App = app;
        p.Browser = current.Browser;
        p.Enabled = enabled.Checked;
        LoadProfile(p);
        Page(0, section);
    }

    void Store()
    {
        if (current == null) return;
        current.Enabled = enabled.Checked;
        if (previous >= 0) { options.Profiles[previous] = current; return; }
        if (inherited != null && current.Enabled == inherited.Enabled && Profile.SameMap(current.Map, inherited.Map)) return;
        previous = options.Profiles.Length;
        Array.Resize(ref options.Profiles, previous + 1);
        options.Profiles[previous] = current;
    }

    internal void Follow(string app, Profile suggested = null)
    {
        if (String.IsNullOrEmpty(app) || Settings.Blocked(app) ||
            (current != null && String.Equals(current.App, app, StringComparison.OrdinalIgnoreCase) && (suggested == null || suggested == inherited || previous >= 0)))
            return;
        Store();
        inherited = suggested;
        var p = options.Find(app);
        previous = Array.IndexOf(options.Profiles, p);
        if (p == null) {
            inherited = suggested ?? options.Find(Profile.IsBrowser(app) ? "@browsers" : "@all");
            p = inherited.Snapshot();
            p.App = app;
            p.Browser = inherited.UsesBrowser;
        }
        LoadProfile(p);
        Page(page, section);
    }

    void LoadProfile(Profile p)
    {
        current = p;
        enabled.Checked = p.Enabled;
        for (int i = 1; i <= 10; i++) {
            boxes[i].ReadOnly = p.App == "@shell";
            boxes[i].Text = p.Map[i];
            rows[i].Describe(p.Label((Command)i));
        }
        SyncPickerSelection();
        highlight = Command.None;
        message = "Hold right click and drag to test";
        pad.Invalidate();
        Invalidate();
    }

    sealed class PickerItem
    {
        public readonly string App;
        public readonly string Label;
        public readonly string Category;
        public readonly Profile Suggested;
        public PickerItem(string app, string label, string category, Profile suggested)
        {
            App = app;
            Label = label;
            Category = category;
            Suggested = suggested;
        }
        public override string ToString() { return Label; }
    }
}
