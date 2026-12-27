using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class Studio : Form, IThemeAware
{
    readonly Settings options;
    readonly Switch enabled = new Switch();
    readonly PickerButton appButton = new PickerButton();
    readonly Chip[] nav = new Chip[6], tabs = new Chip[3], modes = new Chip[3];
    readonly Chip[] themeChips = new Chip[3];
    readonly Chip[] dragChips = new Chip[3], delayChips = new Chip[3];
    readonly CheckBox updates = new DarkCheck();
    readonly CheckBox trail = new DarkCheck();
    readonly CheckBox previewBox = new DarkCheck();
    readonly CheckBox undoBox = new DarkCheck();
    readonly CheckBox closeBox = new DarkCheck();
    readonly CheckBox wheelBox = new DarkCheck();
    readonly CheckBox startupBox = new DarkCheck();
    readonly CheckBox showSetupBox = new DarkCheck();
    readonly Label storeStartupNote = new Label();
    readonly Chip exportBtn = new Chip { Compact = true };
    readonly Chip importBtn = new Chip { Compact = true };
    readonly Chip scanBtn = new Chip { Compact = true };
    readonly Chip aboutUpdateBtn = new Chip { Compact = true, Primary = true };
    readonly Chip startupAppsBtn = new Chip { Compact = true };
    readonly Chip storeUpdatesBtn = new Chip { Compact = true, Primary = true };
    readonly Chip excludedBtn = new Chip { Compact = true };
    readonly Chip hkChangeBtn = new Chip { Compact = true };
    readonly Chip hkDisableBtn = new Chip { Compact = true };
    readonly Chip hkDefaultBtn = new Chip { Compact = true };
    readonly Chip openFolderBtn = new Chip { Compact = true };
    readonly Chip resetAllBtn = new Chip { Compact = true, Danger = true };
    readonly Chip guideLinkBtn = new Chip { Compact = true };
    readonly Chip privacyLinkBtn = new Chip { Compact = true };
    readonly Chip issueLinkBtn = new Chip { Compact = true };
    readonly Panel scrollOrder = new Panel();
    readonly Label plainScroll = new Label(), tappedScroll = new Label();
    readonly TextBox[] boxes = new TextBox[11];
    readonly Row[] rows = new Row[11];
    readonly Pad pad = new Pad();
    readonly Pad dialPanel = new Pad();
    readonly Chip reset = new Chip();
    readonly Chip cancelBtn = new Chip();
    readonly Chip saveBtn = new Chip { Primary = true };
    readonly List<PickerItem> pickerItems = new List<PickerItem>();
    List<InstalledApp> installedApps = new List<InstalledApp>();
    AppPickerPopup pickerPopup;

    static readonly int[][] groups = { new[] { 1, 3, 4, 5 }, new[] { 2, 8, 9, 10 }, new[] { 6, 7 } };
    static readonly int[] dragValues = { 40, 56, 76 };
    static readonly int[] delayValues = { 120, 300, 500 };
    static readonly string[] names = { "", "Up", "Upper left", "Down", "Left", "Right", "Scroll up", "Scroll down", "Upper right", "Lower left", "Lower right" };
    static readonly string[] modeHints = {
        "Pause while holding right click to reveal the radial dial.",
        "Dock a subtle handle along any edge of the active window.",
        "Run gestures invisibly with all overlays hidden."
    };
    static readonly string[] themeHints = {
        "Follows your Windows theme automatically.",
        "Neutral charcoal surfaces with violet accents.",
        "Calm ceramic light surfaces with crisp contrast."
    };

    float ui = 1f, rawUi = 1f;
    int sidebarW, contentX, contentW, dialW, listX, listW;
    int page, section, previous = -1;
    Profile inherited, current;
    Chord demo;
    Point start, pointer;
    Command highlight, dialHover;
    int dialScrollHover;
    Point dialCenter;
    float dialScale = 1.35f;
    Rectangle scrollUpRect, scrollDnRect;
    string message = "Hold right click and drag to test";
    public bool Saved;
    public Action OpenPocket;
    public Action CheckForUpdates;
    public Action OnThemeChanged;
    public string ActiveAppName;
    public string QuickAssignHotkeyError;

    int S(float px) { return (int)Math.Round(px * ui); }

    void ComputeMetrics()
    {
        if (ClientSize.Width > 200 && ClientSize.Height > 200) {
            float fit = (float)Math.Round(Math.Min(ClientSize.Width / 960f, ClientSize.Height / 680f) * 20f) / 20f;
            ui = Math.Max(0.85f, Math.Min(rawUi, fit));
        } else {
            ui = rawUi;
        }
        sidebarW = S(212);
        int padX = S(24);
        int maxAvail = Math.Max(S(240), ClientSize.Width - sidebarW - padX * 2);
        contentW = Math.Min(maxAvail, S(1160));
        contentX = sidebarW + padX + Math.Max(0, (maxAvail - contentW) / 2);
        dialW = Math.Max(S(180), Math.Min(S(292), (int)(contentW * 0.305f)));
        listX = contentX + dialW + S(16);
        listW = Math.Max(S(180), contentW - dialW - S(16));
    }

    void LayoutContent()
    {
        ComputeMetrics();
        int cw = contentW;
        int cx = contentX;

        // Sidebar navigation (0..3 are pages; 4..5 are utility launchers)
        for (int j = 0; j < 6; j++) {
            int y = j < 4 ? S(82 + j * 46) : S(324 + (j - 4) * 46);
            nav[j].Bounds = new Rectangle(S(14), y, sidebarW - S(28), S(40));
            nav[j].Invalidate();
        }

        // Page 0: header controls
        int switchW = S(116), switchH = S(32);
        enabled.UiScale = ui;
        enabled.Bounds = new Rectangle(cx + cw - switchW, S(34), switchW, switchH);

        int pickerLabelW = S(68);
        int scanW = S(106);
        int pickerW = Math.Max(S(260), Math.Min(S(380), cw - pickerLabelW - scanW - S(16)));
        appButton.UiScale = ui;
        appButton.Bounds = new Rectangle(cx + pickerLabelW, S(102), pickerW, S(36));
        scanBtn.Bounds = new Rectangle(appButton.Right + S(12), S(102), scanW, S(36));

        // Page 0: left interactive spatial Compass card
        int footerTop = ClientSize.Height - S(72);
        int dialTop = S(156);
        int dialH = Math.Max(S(340), footerTop - dialTop - S(20));
        dialPanel.Bounds = new Rectangle(cx, dialTop, dialW, dialH);
        int pillAreaH = S(94);
        int availDial = Math.Min(dialW - S(22), dialH - S(58) - pillAreaH);
        dialScale = Math.Max(1.02f * ui, Math.Min(1.68f * ui, availDial / 168f));
        dialCenter = new Point(dialW / 2, S(48) + (dialH - S(58) - pillAreaH) / 2);
        int spW = dialW - S(24);
        int spH = S(34);
        scrollUpRect = new Rectangle(S(12), dialH - pillAreaH + S(8), spW, spH);
        scrollDnRect = new Rectangle(S(12), dialH - pillAreaH + S(48), spW, spH);
        dialPanel.Invalidate();

        // Segmented tabs (right column beside the Compass)
        int tabTrackH = S(44);
        int tabPad = S(4);
        int tabW = (listW - tabPad * 2) / 3;
        for (int i = 0; i < 3; i++) {
            tabs[i].Bounds = new Rectangle(listX + tabPad + i * tabW, S(156) + tabPad, i == 2 ? listW - tabPad * 2 - tabW * 2 : tabW, tabTrackH - tabPad * 2);
        }

        // Binding rows (right column beside the Compass)
        int rowH = Math.Max(S(60), Math.Min(S(74), (ClientSize.Height - S(356)) / 4));
        int rowTop = S(234);
        for (int i = 1; i <= 10; i++) {
            int rank = Array.IndexOf(groups[section], i);
            var r = rows[i];
            r.UiScale = ui;
            r.Width = listW;
            r.Height = rowH;
            r.Left = listX;
            if (rank >= 0) r.Top = rowTop + rank * (rowH + S(4));
            r.LayoutRow();
            r.Invalidate();
        }

        // Page 1: Practice pad
        int padTop = S(106);
        int tipH = S(50);
        int padH = Math.Max(S(300), footerTop - padTop - tipH - S(28));
        pad.Bounds = new Rectangle(cx, padTop, cw, padH);

        // Page 2: Preferences cards
        int cardPad = S(18);
        int innerW = cw - cardPad * 2;
        int halfW = (innerW - S(20)) / 2;
        int rightX = cx + cardPad + halfW + S(20);
        int dSegW = (halfW - S(8)) / 3;
        int c1Top = S(104), c1H = S(128);
        for (int i = 0; i < 3; i++) {
            int segItemW = i == 2 ? halfW - S(8) - dSegW * 2 : dSegW;
            modes[i].Bounds = new Rectangle(cx + cardPad + S(4) + i * dSegW, c1Top + S(39), segItemW, S(34));
            themeChips[i].Bounds = new Rectangle(rightX + S(4) + i * dSegW, c1Top + S(39), segItemW, S(34));
        }
        trail.Font = Style.Font(13f * ui, false);
        trail.Bounds = new Rectangle(cx + cardPad, c1Top + S(99), innerW, S(24));

        int c2Top = c1Top + c1H + S(12), c2H = S(126);
        scrollOrder.Bounds = new Rectangle(cx + cardPad, c2Top + S(36), innerW, S(34));
        for (int i = 0; i < scrollOrder.Controls.Count; i++) {
            var rb = scrollOrder.Controls[i] as RadioButton;
            if (rb != null) {
                rb.Font = Style.Font(13.5f * ui, true);
                rb.Bounds = new Rectangle(i * S(190), S(2), S(180), S(30));
            }
        }
        plainScroll.Font = tappedScroll.Font = Style.Font(12.5f * ui, false);
        plainScroll.Bounds = new Rectangle(cx + cardPad, c2Top + S(74), innerW, S(22));
        tappedScroll.Bounds = new Rectangle(cx + cardPad, c2Top + S(98), innerW, S(22));

        int c3Top = c2Top + c2H + S(12), c3H = S(96);
        for (int i = 0; i < 3; i++) {
            int segItemW = i == 2 ? halfW - S(8) - dSegW * 2 : dSegW;
            dragChips[i].Bounds = new Rectangle(cx + cardPad + S(4) + i * dSegW, c3Top + S(42), segItemW, S(34));
            delayChips[i].Bounds = new Rectangle(rightX + S(4) + i * dSegW, c3Top + S(42), segItemW, S(34));
        }

        int c4Top = c3Top + c3H + S(12);
        int col2 = cx + cardPad + Math.Max(S(230), cw / 3);
        int col1W = col2 - (cx + cardPad) - S(12);
        int chkH = S(26);
        int chkFont = (int)Math.Round(12.5f * ui);
        var checkFont = Style.Font(chkFont, false);
        previewBox.Font = undoBox.Font = closeBox.Font = wheelBox.Font = startupBox.Font = updates.Font = checkFont;
        exportBtn.Bounds = new Rectangle(cx + cw - cardPad - S(162), c4Top + S(34), S(76), S(34));
        importBtn.Bounds = new Rectangle(cx + cw - cardPad - S(76), c4Top + S(34), S(76), S(34));

        previewBox.Bounds = new Rectangle(cx + cardPad, c4Top + S(14), col1W, chkH);
        undoBox.Bounds = new Rectangle(cx + cardPad, c4Top + S(42), col1W, chkH);
        startupBox.Bounds = new Rectangle(cx + cardPad, c4Top + S(70), col1W, chkH);
        closeBox.Bounds = new Rectangle(col2, c4Top + S(14), Math.Min(S(230), exportBtn.Left - col2 - S(8)), chkH);
        wheelBox.Bounds = new Rectangle(col2, c4Top + S(42), Math.Min(S(230), exportBtn.Left - col2 - S(8)), chkH);
        updates.Bounds = new Rectangle(col2, c4Top + S(70), Math.Max(S(200), cw - (col2 - cx) - cardPad - S(174)), chkH);
        storeStartupNote.Font = Style.Font(12f * ui, false);
        storeStartupNote.Bounds = new Rectangle(cx + cardPad, c4Top + S(70), Math.Max(S(280), innerW - S(174)), chkH);

        // Page 3: About & Utilities cards (fits comfortably at 1024x768)
        int a1Top = S(106), a1H = S(104);
        aboutUpdateBtn.Bounds = new Rectangle(cx + cw - cardPad - S(148), a1Top + S(35), S(148), S(34));
        storeUpdatesBtn.Bounds = new Rectangle(cx + cw - cardPad - S(142), a1Top + S(35), S(142), S(34));
        startupAppsBtn.Bounds = new Rectangle(storeUpdatesBtn.Left - S(128), a1Top + S(35), S(118), S(34));

        int a2Top = a1Top + a1H + S(14), a2H = S(132);
        excludedBtn.Bounds = new Rectangle(cx + cw - cardPad - S(112), a2Top + S(20), S(112), S(32));
        hkDefaultBtn.Bounds = new Rectangle(cx + cw - cardPad - S(74), a2Top + S(78), S(74), S(32));
        hkDisableBtn.Bounds = new Rectangle(hkDefaultBtn.Left - S(82), a2Top + S(78), S(74), S(32));
        hkChangeBtn.Bounds = new Rectangle(hkDisableBtn.Left - S(82), a2Top + S(78), S(74), S(32));

        int a3Top = a2Top + a2H + S(14), a3H = S(104);
        showSetupBox.Font = checkFont;
        showSetupBox.Bounds = new Rectangle(cx + cardPad, a3Top + S(16), Math.Max(S(260), innerW - S(300)), S(26));
        openFolderBtn.Bounds = new Rectangle(cx + cardPad, a3Top + S(56), S(168), S(32));
        resetAllBtn.Bounds = new Rectangle(cx + cw - cardPad - S(156), a3Top + S(56), S(156), S(32));

        int a4Top = a3Top + a3H + S(14);
        guideLinkBtn.Bounds = new Rectangle(cx + cardPad, a4Top + S(16), S(112), S(32));
        privacyLinkBtn.Bounds = new Rectangle(guideLinkBtn.Right + S(10), a4Top + S(16), S(126), S(32));
        issueLinkBtn.Bounds = new Rectangle(privacyLinkBtn.Right + S(10), a4Top + S(16), S(132), S(32));

        // Footer buttons
        int btnY = ClientSize.Height - S(52);
        reset.Bounds = new Rectangle(cx, btnY, S(142), S(38));
        saveBtn.Bounds = new Rectangle(cx + cw - S(146), btnY, S(146), S(38));
        cancelBtn.Bounds = new Rectangle(saveBtn.Left - S(106), btnY, S(94), S(38));

        Invalidate();
    }

    internal void Page(int value, int group = 0, int active = 0)
    {
        page = value;
        section = group;
        demo = null;
        pad.Capture = false;
        highlight = Command.None;
        dialHover = Command.None;
        dialScrollHover = 0;
        message = "Hold right click and drag to test";
        ClosePicker();

        bool navFocused = false;
        for (int i = 0; i < 4; i++) {
            if (nav[i].Focused) navFocused = true;
            nav[i].Chosen = i == page;
            nav[i].Invalidate();
        }
        if (navFocused && page >= 0 && page < nav.Length) nav[page].Focus();
        for (int i = 0; i < 3; i++) {
            tabs[i].Visible = page == 0;
            tabs[i].Chosen = i == section;
            tabs[i].Invalidate();
            modes[i].Visible = page == 2;
            themeChips[i].Visible = page == 2;
            dragChips[i].Visible = page == 2;
            delayChips[i].Visible = page == 2;
        }
        for (int i = 1; i <= 10; i++) {
            int rank = Array.IndexOf(groups[section], i);
            var r = rows[i];
            r.ExternalHighlight = false;
            r.Visible = page == 0 && rank >= 0;
            r.SetEditing(i == active);
            r.Invalidate();
        }
        scrollOrder.Visible = plainScroll.Visible = tappedScroll.Visible = trail.Visible = page == 2;
        previewBox.Visible = undoBox.Visible = closeBox.Visible = wheelBox.Visible = page == 2;
        startupBox.Visible = updates.Visible = page == 2 && !Settings.IsStoreBuild;
        storeStartupNote.Visible = page == 2 && Settings.IsStoreBuild;
        exportBtn.Visible = importBtn.Visible = page == 2;

        aboutUpdateBtn.Visible = page == 3 && !Settings.IsStoreBuild;
        startupAppsBtn.Visible = storeUpdatesBtn.Visible = page == 3 && Settings.IsStoreBuild;
        excludedBtn.Visible = hkChangeBtn.Visible = hkDisableBtn.Visible = hkDefaultBtn.Visible = page == 3;
        showSetupBox.Visible = openFolderBtn.Visible = resetAllBtn.Visible = page == 3;
        guideLinkBtn.Visible = privacyLinkBtn.Visible = issueLinkBtn.Visible = page == 3;
        hkDisableBtn.Enabled = !String.IsNullOrWhiteSpace(options.QuickAssignHotkey);
        hkDefaultBtn.Enabled = !String.Equals(options.QuickAssignHotkey, Settings.DefaultQuickAssignHotkey, StringComparison.OrdinalIgnoreCase);

        enabled.Visible = reset.Visible = appButton.Visible = scanBtn.Visible = dialPanel.Visible = page == 0;
        pad.Visible = page == 1;
        LayoutContent();
        pad.Invalidate();
        dialPanel.Invalidate();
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

    void Place(Control c, string label)
    {
        c.Text = label;
        c.BackColor = Style.Paper;
        Controls.Add(c);
    }

    void StyleCheck(CheckBox box, string text, bool initial)
    {
        box.AutoSize = false;
        box.Checked = initial;
        box.ForeColor = Style.Ink;
        box.Font = Style.Font(12.5f * ui, false);
        box.Cursor = Cursors.Default;
        Place(box, text);
        box.BackColor = Style.Surface;
    }

    void Group(Chip[] chips, string[] labels, Color bg, Action<int> action)
    {
        for (int i = 0; i < 3; i++) {
            int index = i;
            var b = chips[i] = new Chip { Segment = true };
            Place(b, labels[i]);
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
        pickerItems.Clear();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var builtIn = new List<PickerItem>();
        foreach (var p in options.Profiles) {
            if (p == null || String.IsNullOrEmpty(p.App) || !seen.Add(p.App)) continue;
            string badge = p.App.StartsWith("@") ? "System" : InstalledApps.Categorize(p.App, p.Title);
            if (badge == "Installed" || badge == "Preset") badge = "Built-in";
            builtIn.Add(new PickerItem(p.App, p.Title, badge, null));
        }
        builtIn.Sort(delegate(PickerItem a, PickerItem b) {
            int ra = a.App == "@shell" ? 0 : a.App == "@browsers" ? 1 : a.App == "@all" ? 2 : 3;
            int rb = b.App == "@shell" ? 0 : b.App == "@browsers" ? 1 : b.App == "@all" ? 2 : 3;
            if (ra != rb) return ra.CompareTo(rb);
            return String.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
        });
        pickerItems.AddRange(builtIn);

        foreach (var app in installedApps) {
            if (app == null || !seen.Add(app.ProcessName)) continue;
            pickerItems.Add(new PickerItem(app.ProcessName, app.DisplayName, app.Category, InstalledApps.SuggestTemplate(app.ProcessName, app.DisplayName)));
        }
        SyncPickerSelection();
    }

    void OpenPicker()
    {
        ClosePicker();
        Point screenPt = appButton.PointToScreen(new Point(0, appButton.Height + S(6)));
        int popupW = Math.Max(appButton.Width, S(390));
        int popupH = S(390);
        var work = Screen.FromControl(this).WorkingArea;
        int px = Math.Max(work.Left + 8, Math.Min(work.Right - popupW - 8, screenPt.X));
        int py = screenPt.Y + popupH > work.Bottom - 8 ? Math.Max(work.Top + 8, appButton.PointToScreen(Point.Empty).Y - popupH - S(6)) : screenPt.Y;

        pickerPopup = new AppPickerPopup(pickerItems, current != null ? current.App : null, ui, delegate(PickerItem picked) {
            ClosePicker();
            if (picked != null) Follow(picked.App, picked.Suggested);
        });
        pickerPopup.Bounds = new Rectangle(px, py, popupW, popupH);
        pickerPopup.FormClosed += delegate { pickerPopup = null; };
        pickerPopup.Show(this);
    }

    void ClosePicker()
    {
        if (pickerPopup != null && !pickerPopup.IsDisposed) {
            var p = pickerPopup;
            pickerPopup = null;
            p.Close();
        }
    }

    void ScanInstalled()
    {
        installedApps = InstalledApps.Scan();
        PopulatePicker();
        int extra = 0;
        for (int i = 0; i < pickerItems.Count; i++) {
            if (pickerItems[i].Suggested != null) extra++;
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
        string cat = current.App.StartsWith("@") ? "System" : InstalledApps.Categorize(current.App, current.Title);
        if (cat == "Installed" || cat == "Preset") cat = "Built-in";
        appButton.SetItem(current.Title, cat);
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

        // Elevated sidebar rail
        using (var brush = new SolidBrush(Style.Rail))
            g.FillRectangle(brush, 0, 0, sidebarW, Height);
        using (var pen = new Pen(Style.Gray)) {
            g.DrawLine(pen, sidebarW, 0, sidebarW, ClientSize.Height);
            g.DrawLine(pen, contentX, ClientSize.Height - S(68), contentX + contentW, ClientSize.Height - S(68));
            g.DrawLine(pen, S(20), S(284), sidebarW - S(20), S(284));
        }

        // Brand mark in sidebar
        Style.DrawAppBadge(g, S(18), S(24), S(30));
        Style.Label(g, "Flick", new Rectangle(S(56), S(19), S(80), S(40)), 20f * ui, Style.Ink, true);
        var verBadge = new Rectangle(sidebarW - S(66), S(30), S(52), S(22));
        Style.FillAndStroke(g, verBadge, S(6), Style.Surface, Style.Edge, 1f);
        Style.Label(g, Settings.AppVersion, verBadge, 11f * ui, Style.Muted, true, true);

        // Sidebar utility section caption
        Style.Label(g, "UTILITIES", new Rectangle(S(22), S(298), S(160), S(20)), 11f * ui, Style.Subtle, true);

        // Sidebar active profile summary card
        if (current != null) {
            int cardH = S(72);
            var card = new Rectangle(S(16), ClientSize.Height - cardH - S(18), sidebarW - S(32), cardH);
            Style.GlassCard(g, card, S(10), false);
            int dotSize = Math.Max(7, S(8));
            using (var dot = new SolidBrush(enabled.Checked ? Style.Success : Style.Subtle))
                g.FillEllipse(dot, card.X + S(14), card.Y + S(18), dotSize, dotSize);
            Style.Label(g, current.Title, new Rectangle(card.X + S(30), card.Y + S(10), card.Width - S(40), S(24)), 13.5f * ui, Style.Ink, true);
            int totalBound = CountBound(current);
            string summary = enabled.Checked ? totalBound + " of 10 bindings active" : "Paused for this app";
            Style.Label(g, summary, new Rectangle(card.X + S(14), card.Y + S(38), card.Width - S(24), S(22)), 12f * ui, Style.Muted, false);
        }

        if (current == null) return;

        string title = page == 0 ? current.Title : page == 1 ? "Practice" : page == 2 ? "Preferences" : "About & Utilities";
        Style.Label(g, title, new Rectangle(contentX, S(22), page == 0 ? contentW - S(130) : contentW, S(44)), 28f * ui, Style.Ink, true);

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
            : page == 2 ? "Global timing, scroll order, overlay behavior and backup."
            : "Version, exclusions, global shortcut, recovery and documentation.";
        Style.Label(g, subtitle, new Rectangle(contentX + 2, S(68), page == 0 ? contentW - S(130) : contentW, S(24)), 13.5f * ui, Style.Muted, false);

        if (page == 0) {
            Style.Label(g, "PROFILE", new Rectangle(contentX + 2, S(102), S(64), S(36)), 11f * ui, Style.Subtle, true);

            // Segmented tab track (right column beside the spatial Compass)
            Style.GlassCard(g, new Rectangle(listX, S(156), listW, S(44)), S(10), false);

            // Pixel-aligned column headers matching Row internals directly.
            int hdrY = S(210);
            int hdrH = S(20);
            var refRow = rows[1];
            Style.Label(g, "GESTURE", new Rectangle(listX + refRow.GestureX, hdrY, S(110), hdrH), 10.5f * ui, Style.Subtle, true);
            Style.Label(g, "ACTION", new Rectangle(listX + refRow.ActionX, hdrY, S(120), hdrH), 10.5f * ui, Style.Subtle, true);
            Style.Label(g, "BINDING", new Rectangle(listX + refRow.BindingRight - S(112), hdrY, S(104), hdrH), 10.5f * ui, Style.Subtle, true, true);

            int rowH = refRow.Height;
            int rowTop = S(234);
            string help = section == 0 ? "Ctrl+K to search apps  \u00B7  Click any slice or row to rebind."
                : section == 1 ? "Click any diagonal slice on the dial or row to rebind."
                : options.WindowsFirst ? "Hold right click, tap left once, then scroll to cycle app items." : "Hold right click and scroll to cycle app items.";
            if (section != 2 && Array.TrueForAll(groups[section], i => String.IsNullOrEmpty(current.Map[i])))
                help = "No drag bindings here. Click a slice on the dial to assign one.";

            if (section == 2) {
                var info = new Rectangle(listX, rowTop + 2 * (rowH + S(4)) + S(16), listW, S(86));
                Style.GlassCard(g, info, S(10), false);
                Style.Label(g, "Window switching", new Rectangle(info.X + S(18), info.Y + S(14), info.Width - S(36), S(26)), 14.5f * ui, Style.Ink, true);
                Style.Label(g, options.WindowsFirst ? "Hold right click and scroll up or down to switch between open windows."
                    : "Hold right click, tap left once, then scroll to switch between open windows.",
                    new Rectangle(info.X + S(18), info.Y + S(44), info.Width - S(36), S(26)), 12.5f * ui, Style.Muted, false);
                Style.Label(g, help, new Rectangle(listX + 2, info.Bottom + S(16), listW, S(26)), 12f * ui, Style.Subtle, false);
            } else {
                Style.Label(g, help, new Rectangle(listX + 2, rowTop + 4 * (rowH + S(4)) + S(14), listW, S(26)), 12f * ui, Style.Subtle, false);
            }
        } else if (page == 2) {
            int cardPad = S(18);
            int innerW = contentW - cardPad * 2;
            int halfW = (innerW - S(20)) / 2;
            int rightX = contentX + cardPad + halfW + S(20);
            int c1Top = S(104), c1H = S(128);
            Style.GlassCard(g, new Rectangle(contentX, c1Top, contentW, c1H), S(10), false);
            Style.Label(g, "Overlay display", new Rectangle(contentX + cardPad, c1Top + S(11), halfW, S(24)), 14f * ui, Style.Ink, true);
            Style.FillAndStroke(g, new Rectangle(contentX + cardPad, c1Top + S(36), halfW, S(40)), S(8), Style.InputBg, Style.Gray, 1f);
            Style.Label(g, modeHints[(int)options.Display], new Rectangle(contentX + cardPad + S(2), c1Top + S(78), halfW, S(18)), 11.5f * ui, Style.Subtle, false);

            Style.Label(g, "Appearance", new Rectangle(rightX, c1Top + S(11), halfW, S(24)), 14f * ui, Style.Ink, true);
            Style.FillAndStroke(g, new Rectangle(rightX, c1Top + S(36), halfW, S(40)), S(8), Style.InputBg, Style.Gray, 1f);
            Style.Label(g, themeHints[(int)options.Theme], new Rectangle(rightX + S(2), c1Top + S(78), halfW, S(18)), 11.5f * ui, Style.Subtle, false);

            int c2Top = c1Top + c1H + S(12), c2H = S(126);
            Style.GlassCard(g, new Rectangle(contentX, c2Top, contentW, c2H), S(10), false);
            Style.Label(g, "Scroll order", new Rectangle(contentX + cardPad, c2Top + S(10), S(260), S(24)), 14f * ui, Style.Ink, true);

            int c3Top = c2Top + c2H + S(12), c3H = S(96);
            Style.GlassCard(g, new Rectangle(contentX, c3Top, contentW, c3H), S(10), false);
            Style.Label(g, "Drag distance", new Rectangle(contentX + cardPad, c3Top + S(11), S(220), S(24)), 14f * ui, Style.Ink, true);
            Style.Label(g, "Dial pause delay", new Rectangle(rightX, c3Top + S(11), S(240), S(24)), 14f * ui, Style.Ink, true);
            Style.FillAndStroke(g, new Rectangle(contentX + cardPad, c3Top + S(39), halfW, S(40)), S(8), Style.InputBg, Style.Gray, 1f);
            Style.FillAndStroke(g, new Rectangle(rightX, c3Top + S(39), halfW, S(40)), S(8), Style.InputBg, Style.Gray, 1f);

            int c4Top = c3Top + c3H + S(12), c4H = S(108);
            Style.GlassCard(g, new Rectangle(contentX, c4Top, contentW, c4H), S(10), false);
        } else if (page == 3) {
            int cardPad = S(18);
            int a1Top = S(106), a1H = S(104);
            Style.GlassCard(g, new Rectangle(contentX, a1Top, contentW, a1H), S(10), false);
            Style.DrawAppBadge(g, contentX + cardPad, a1Top + S(30), S(42));
            Style.Label(g, "Flick Gesture Control", new Rectangle(contentX + cardPad + S(56), a1Top + S(24), S(260), S(28)), 18f * ui, Style.Ink, true);
            string channel = Settings.IsStoreBuild ? "Microsoft Store" : "Standalone GitHub";
            Style.Label(g, "Version " + Settings.AppVersion + "  \u00B7  " + channel, new Rectangle(contentX + cardPad + S(56), a1Top + S(56), S(320), S(22)), 12f * ui, Style.Muted, false);

            int a2Top = a1Top + a1H + S(14), a2H = S(132);
            Style.GlassCard(g, new Rectangle(contentX, a2Top, contentW, a2H), S(10), false);
            int exCount = options.ExcludedApps == null ? 0 : options.ExcludedApps.Length;
            string exSummary = exCount == 0
                ? "No custom exclusions. Password managers & security UIs are always blocked."
                : exCount + (exCount == 1 ? " app excluded." : " apps excluded.") + " Safety exclusions remain active.";
            Style.Label(g, "Excluded applications", new Rectangle(contentX + cardPad, a2Top + S(14), S(280), S(22)), 14f * ui, Style.Ink, true);
            Style.Label(g, exSummary, new Rectangle(contentX + cardPad, a2Top + S(38), contentW - S(160), S(20)), 11.5f * ui, Style.Muted, false);

            using (var div = new Pen(Style.Hairline, 1f))
                g.DrawLine(div, contentX + cardPad, a2Top + S(66), contentX + contentW - cardPad, a2Top + S(66));

            Style.Label(g, "QuickAssign global shortcut", new Rectangle(contentX + cardPad, a2Top + S(74), S(260), S(20)), 14f * ui, Style.Ink, true);
            string hkText = String.IsNullOrWhiteSpace(options.QuickAssignHotkey) ? "Disabled (Hold right-click + E and tray menu still work)" : options.QuickAssignHotkey;
            Color hkColor = !String.IsNullOrEmpty(QuickAssignHotkeyError) ? Style.Danger : String.IsNullOrWhiteSpace(options.QuickAssignHotkey) ? Style.Subtle : Style.Blue;
            if (!String.IsNullOrEmpty(QuickAssignHotkeyError)) hkText = QuickAssignHotkeyError;
            Style.Label(g, hkText, new Rectangle(contentX + cardPad, a2Top + S(98), Math.Max(S(180), hkChangeBtn.Left - (contentX + cardPad) - S(12)), S(20)), 11.5f * ui, hkColor, !String.IsNullOrWhiteSpace(options.QuickAssignHotkey));

            int a3Top = a2Top + a2H + S(14), a3H = S(104);
            Style.GlassCard(g, new Rectangle(contentX, a3Top, contentW, a3H), S(10), false);
            Style.Label(g, "Backups are saved automatically before import or reset.", new Rectangle(contentX + cardPad + S(180), a3Top + S(56), Math.Max(S(120), resetAllBtn.Left - (contentX + cardPad + S(190))), S(32)), 11.5f * ui, Style.Subtle, false);

            int a4Top = a3Top + a3H + S(14), a4H = S(64);
            Style.GlassCard(g, new Rectangle(contentX, a4Top, contentW, a4H), S(10), false);
        } else {
            var strip = new Rectangle(contentX, pad.Bottom + S(14), contentW, S(50));
            Style.GlassCard(g, strip, S(10), false);
            Style.Label(g, "Tip:  Hold right and tap left twice for Up  ·  three times for Down  ·  scroll to test wheel switching.",
                new Rectangle(strip.X + S(16), strip.Y, strip.Width - S(32), strip.Height), 12.5f * ui, Style.Muted, false, true);
        }
    }

    public Studio(Settings settings)
    {
        options = settings;
        Style.SetTheme(options.Theme);
        Style.ApplyChrome(this);
        rawUi = ui = Style.DpiScale(this);
        Text = "Flick — Settings";
        BackColor = Style.Paper;
        Font = Style.Font(13.5f * ui, false);
        DoubleBuffered = true;
        Icon = Style.AppIcon;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = true;
        MinimumSize = new Size(S(920), S(640));
        ClientSize = new Size(S(1120), S(700));
        StartPosition = FormStartPosition.CenterScreen;

        // Interactive spatial Compass card on Page 0
        dialPanel.BackColor = Style.Paper;
        dialPanel.Cursor = Cursors.Default;
        dialPanel.AccessibleName = "Interactive gesture compass";
        dialPanel.AccessibleDescription = "Click any direction slice on the compass or scroll pill below to edit its shortcut.";
        dialPanel.Paint += DrawSpatialDial;
        dialPanel.MouseMove += delegate(object sender, MouseEventArgs e) { UpdateDialHover(e.Location); };
        dialPanel.MouseLeave += delegate { SetDialHover(Command.None, 0); };
        dialPanel.MouseDown += delegate(object sender, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) return;
            UpdateDialHover(e.Location);
            if (dialScrollHover == 6 || dialScrollHover == 7) { Edit(dialScrollHover); return; }
            if (dialHover != Command.None) Edit((int)dialHover);
        };
        Controls.Add(dialPanel);

        // Sidebar navigation
        string[] links = { "Gestures", "Practice", "Preferences", "About", "Pocket", "Quick start" };
        int[] navIcons = { 0, 1, 2, 5, 3, 4 };
        for (int j = 0; j < 6; j++) {
            int n = j;
            var button = nav[n] = new Chip { Nav = navIcons[n] };
            Place(button, links[n]);
            button.BackColor = Style.Rail;
            button.Click += delegate {
                if (n < 4) Page(n);
                else if (n == 4) { if (OpenPocket != null) OpenPocket(); }
                else ShowGuide();
            };
        }

        // Sleek Apple-style rounded app picker button (opens searchable Spotlight popover)
        appButton.AccessibleName = "App profile";
        appButton.BackColor = Style.Paper;
        appButton.Click += delegate { OpenPicker(); };
        Controls.Add(appButton);

        // Scan installed apps button
        scanBtn.AccessibleName = "Scan installed apps on this device";
        Place(scanBtn, "Scan apps");
        scanBtn.Click += delegate { ScanInstalled(); };

        // Enabled switch
        Place(enabled, "Enable gestures");
        enabled.CheckedChanged += delegate { dialPanel.Invalidate(); Invalidate(); };

        // Gesture section tabs
        Group(tabs, new[] { "Directions", "Diagonals", "Scroll" }, Style.Surface, delegate(int n) { Page(0, n); });

        // Gesture binding rows
        int[] ids = { 1, 3, 5, 4, 2, 8, 9, 10, 6, 7 };
        for (int k = 0; k < ids.Length; k++) {
            int i = ids[k];
            var row = rows[i] = new Row(i, names[i]);
            boxes[i] = row.Input;
            Place(row, "");
            row.Cursor = Cursors.Default;
            row.Click += delegate { Edit(i); };
            row.MouseEnter += delegate {
                if (i == 6 || i == 7) SetDialHover(Command.None, i);
                else SetDialHover((Command)i, 0);
            };
            row.MouseLeave += delegate {
                if (dialHover == (Command)i || dialScrollHover == i) SetDialHover(Command.None, 0);
            };

            var actions = new ContextMenuStrip { BackColor = Style.Surface, ForeColor = Style.Ink, ShowImageMargin = false, Renderer = new DarkMenu() };
            var commands = new ToolStripMenuItem("App shortcuts");
            commands.DropDown.Renderer = new DarkMenu();
            commands.DropDown.BackColor = Style.Surface;
            actions.Items.Add(commands);
            actions.Opening += delegate {
                while (commands.DropDownItems.Count > 0) commands.DropDownItems[0].Dispose();
                if (current == null) { commands.Visible = false; return; }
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
                    dialPanel.Invalidate();
                    Invalidate();
                }
            };
        }

        // Preferences: Display mode & Appearance theme
        Group(modes, Enum.GetNames(typeof(Mode)), Style.InputBg, delegate(int i) {
            options.Display = (Mode)i;
            SelectGroup(modes, i);
            Invalidate();
        });
        SelectGroup(modes, (int)options.Display);

        Group(themeChips, new[] { "System", "Dark", "Light" }, Style.InputBg, delegate(int i) {
            options.Theme = (ThemeMode)i;
            Style.SetTheme(options.Theme);
            SelectGroup(themeChips, i);
            if (OnThemeChanged != null) OnThemeChanged();
            else if (Visible) Style.RefreshOpenForms();
            else ApplyTheme();
        });
        SelectGroup(themeChips, (int)options.Theme);

        StyleCheck(trail, "Show gesture trail when Windows animations are enabled", options.Trails);
        trail.AccessibleDescription = "Follow the pointer while dragging when Windows animations are enabled.";
        trail.CheckedChanged += delegate { options.Trails = trail.Checked; };

        // Preferences: Scroll order (preserving Smoke.cs AccessibleName & label prefixes)
        Place(scrollOrder, "");
        scrollOrder.BackColor = Style.Surface;
        scrollOrder.AccessibleName = "Scroll order";
        for (int i = 0; i < 2; i++) {
            bool windowsFirst = i == 0;
            var choice = new DarkRadio {
                ForeColor = Style.Ink,
                BackColor = Style.Surface,
                Cursor = Cursors.Default,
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
        plainScroll.TextAlign = tappedScroll.TextAlign = ContentAlignment.MiddleLeft;
        Place(plainScroll, "");
        Place(tappedScroll, "");
        plainScroll.BackColor = tappedScroll.BackColor = Style.Surface;
        RefreshWheel();

        // Preferences: Sensitivity & timing
        Group(dragChips, new[] { "Compact", "Standard", "Wide" }, Style.InputBg, delegate(int i) {
            options.DragThreshold = dragValues[i];
            SelectGroup(dragChips, i);
            pad.Invalidate();
        });
        SelectGroup(dragChips, NearestIndex(dragValues, options.DragThreshold));

        Group(delayChips, new[] { "120 ms", "300 ms", "500 ms" }, Style.InputBg, delegate(int i) {
            options.CompassDelayMs = delayValues[i];
            SelectGroup(delayChips, i);
        });
        SelectGroup(delayChips, NearestIndex(delayValues, options.CompassDelayMs));

        // Preferences: Utility toggles & import/export
        StyleCheck(previewBox, "Live tab preview", options.Preview);
        StyleCheck(undoBox, "Undo toast", options.Undo);
        StyleCheck(closeBox, "Allow down / triple-click", options.Close);
        StyleCheck(wheelBox, "Wheel gestures", options.Wheel);
        StyleCheck(startupBox, "Start with Windows", Settings.StartWithWindows());
        StyleCheck(updates, "Check GitHub for updates on launch", options.CheckUpdates);
        storeStartupNote.ForeColor = Style.Subtle;
        storeStartupNote.TextAlign = ContentAlignment.MiddleLeft;
        storeStartupNote.UseMnemonic = false;
        Place(storeStartupNote, "Startup & updates are managed in Windows Settings and Microsoft Store.");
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

        Place(exportBtn, "Export");
        Place(importBtn, "Import");
        exportBtn.BackColor = importBtn.BackColor = Style.Surface;
        exportBtn.Click += delegate { ExportSettings(); };
        importBtn.Click += delegate { ImportSettings(); };

        // About & Utilities controls (Page 3)
        Place(aboutUpdateBtn, "Check for updates");
        Place(startupAppsBtn, "Startup Apps");
        Place(storeUpdatesBtn, "Microsoft Store");
        Place(excludedBtn, "Manage\u2026");
        Place(hkChangeBtn, "Change");
        Place(hkDisableBtn, "Disable");
        Place(hkDefaultBtn, "Default");
        Place(openFolderBtn, "Open settings folder");
        Place(resetAllBtn, "Reset all settings");
        Place(guideLinkBtn, "User guide");
        Place(privacyLinkBtn, "Privacy policy");
        Place(issueLinkBtn, "Report an issue");
        aboutUpdateBtn.BackColor = startupAppsBtn.BackColor = storeUpdatesBtn.BackColor =
            excludedBtn.BackColor = hkChangeBtn.BackColor = hkDisableBtn.BackColor = hkDefaultBtn.BackColor =
            openFolderBtn.BackColor = resetAllBtn.BackColor =
            guideLinkBtn.BackColor = privacyLinkBtn.BackColor = issueLinkBtn.BackColor = Style.Surface;

        StyleCheck(showSetupBox, "Show Quick setup at launch", options.ShowSetupAtLaunch);
        showSetupBox.CheckedChanged += delegate { options.ShowSetupAtLaunch = showSetupBox.Checked; };

        aboutUpdateBtn.Click += delegate { if (CheckForUpdates != null) CheckForUpdates(); };
        startupAppsBtn.Click += delegate { OpenExternal("ms-settings:startupapps"); };
        storeUpdatesBtn.Click += delegate { OpenExternal("ms-windows-store://downloadsandupdates"); };
        excludedBtn.Click += delegate {
            using (var dlg = new ExcludedAppsDialog(options, ActiveAppName)) {
                dlg.ShowDialog(this);
                Invalidate();
            }
        };
        hkChangeBtn.Click += delegate {
            using (var dlg = new HotkeyDialog(options.QuickAssignHotkey)) {
                if (dlg.ShowDialog(this) == DialogResult.OK) {
                    options.QuickAssignHotkey = dlg.SelectedHotkey;
                    QuickAssignHotkeyError = null;
                    hkDisableBtn.Enabled = !String.IsNullOrWhiteSpace(options.QuickAssignHotkey);
                    hkDefaultBtn.Enabled = !String.Equals(options.QuickAssignHotkey, Settings.DefaultQuickAssignHotkey, StringComparison.OrdinalIgnoreCase);
                    Invalidate();
                }
            }
        };
        hkDisableBtn.Click += delegate {
            options.QuickAssignHotkey = "";
            QuickAssignHotkeyError = null;
            hkDisableBtn.Enabled = false;
            hkDefaultBtn.Enabled = true;
            Invalidate();
        };
        hkDefaultBtn.Click += delegate {
            options.QuickAssignHotkey = Settings.DefaultQuickAssignHotkey;
            QuickAssignHotkeyError = null;
            hkDisableBtn.Enabled = true;
            hkDefaultBtn.Enabled = false;
            Invalidate();
        };
        openFolderBtn.Click += delegate {
            try {
                System.IO.Directory.CreateDirectory(Settings.DataFolder);
                System.Diagnostics.Process.Start("explorer.exe", "\"" + Settings.ResolvedDataFolder() + "\"");
            } catch (Exception ex) {
                MessageBox.Show(this, ex.Message, "Could not open settings folder");
            }
        };
        resetAllBtn.Click += delegate { ResetAllSettings(); };
        guideLinkBtn.Click += delegate { OpenExternal("https://github.com/justfsl50/flick/blob/main/docs/guide.md"); };
        privacyLinkBtn.Click += delegate { OpenExternal("https://github.com/justfsl50/flick/blob/main/docs/privacy.md"); };
        issueLinkBtn.Click += delegate { OpenExternal("https://github.com/justfsl50/flick/issues"); };

        // Interactive practice pad
        Place(pad, "");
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
        Resize += delegate { ClosePicker(); LayoutContent(); };
        LocationChanged += delegate { ClosePicker(); };

        // Footer actions
        Place(reset, "Reset gestures");
        reset.Click += delegate { ResetProfile(); };
        Place(cancelBtn, "Cancel");
        cancelBtn.Click += delegate { Close(); };
        Place(saveBtn, "Save & close");
        saveBtn.UseMnemonic = false;

        CancelButton = cancelBtn;
        PopulatePicker();
        Follow("@shell");
        Page(0);
        ApplyTheme();
#if !FLICK_SMOKE
        Shown += delegate {
            float real = Style.DpiScale(this);
            if (Math.Abs(real - ui) > 0.05f) {
                ApplyUiScale(real, Screen.FromControl(this).WorkingArea);
            }
            BeginInvoke((Action)ScanInstalled);
        };
#endif

        saveBtn.Click += delegate {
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

    protected override void Dispose(bool disposing)
    {
        if (disposing) ClosePicker();
        base.Dispose(disposing);
    }

    public void ApplyTheme()
    {
        BackColor = Style.Paper;
        ForeColor = Style.Ink;
        Style.ApplyChromeNow(this);

        for (int j = 0; j < nav.Length; j++) {
            if (nav[j] != null) nav[j].BackColor = Style.Rail;
        }
        appButton.BackColor = scanBtn.BackColor = reset.BackColor = cancelBtn.BackColor =
            saveBtn.BackColor = enabled.BackColor = pad.BackColor = dialPanel.BackColor = Style.Paper;

        for (int i = 0; i < 3; i++) {
            if (tabs[i] != null) tabs[i].BackColor = Style.Surface;
            if (modes[i] != null) modes[i].BackColor = Style.InputBg;
            if (themeChips[i] != null) themeChips[i].BackColor = Style.InputBg;
            if (dragChips[i] != null) dragChips[i].BackColor = Style.InputBg;
            if (delayChips[i] != null) delayChips[i].BackColor = Style.InputBg;
        }

        trail.BackColor = previewBox.BackColor = undoBox.BackColor = closeBox.BackColor =
            wheelBox.BackColor = startupBox.BackColor = updates.BackColor = showSetupBox.BackColor = Style.Surface;
        trail.ForeColor = previewBox.ForeColor = undoBox.ForeColor = closeBox.ForeColor =
            wheelBox.ForeColor = startupBox.ForeColor = updates.ForeColor = showSetupBox.ForeColor = Style.Ink;

        scrollOrder.BackColor = Style.Surface;
        foreach (Control c in scrollOrder.Controls) {
            c.BackColor = Style.Surface;
            c.ForeColor = Style.Ink;
        }
        plainScroll.BackColor = tappedScroll.BackColor = Style.Surface;
        plainScroll.ForeColor = tappedScroll.ForeColor = Style.Muted;
        storeStartupNote.BackColor = Style.Surface;
        storeStartupNote.ForeColor = Style.Subtle;

        exportBtn.BackColor = importBtn.BackColor =
            aboutUpdateBtn.BackColor = startupAppsBtn.BackColor = storeUpdatesBtn.BackColor =
            excludedBtn.BackColor = hkChangeBtn.BackColor = hkDisableBtn.BackColor = hkDefaultBtn.BackColor =
            openFolderBtn.BackColor = resetAllBtn.BackColor =
            guideLinkBtn.BackColor = privacyLinkBtn.BackColor = issueLinkBtn.BackColor = Style.Surface;

        for (int i = 1; i <= 10; i++) {
            var r = rows[i];
            if (r == null) continue;
            r.ApplyTheme();
            var menu = r.Input.ContextMenuStrip;
            if (menu != null) {
                menu.BackColor = Style.Surface;
                menu.ForeColor = Style.Ink;
                if (menu.Items.Count > 0) {
                    var cmdItem = menu.Items[0] as ToolStripMenuItem;
                    if (cmdItem != null && cmdItem.DropDown != null) {
                        cmdItem.DropDown.BackColor = Style.Surface;
                        cmdItem.DropDown.ForeColor = Style.Ink;
                    }
                }
            }
        }
        Invalidate(true);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.K) || (keyData == Keys.OemQuestion && !(ActiveControl is TextBox))) {
            if (page != 0) Page(0);
            OpenPicker();
            return true;
        }
        if (keyData == (Keys.Control | Keys.D1)) { Page(0); return true; }
        if (keyData == (Keys.Control | Keys.D2)) { Page(1); return true; }
        if (keyData == (Keys.Control | Keys.D3)) { Page(2); return true; }
        if (keyData == (Keys.Control | Keys.D4)) { Page(3); return true; }
        if (keyData == (Keys.Control | Keys.S)) { saveBtn.PerformClick(); return true; }

        if (page == 0) {
            if (keyData == Keys.Escape) {
                for (int i = 1; i <= 10; i++) {
                    if (rows[i] != null && rows[i].Input.Visible) {
                        Page(0, section);
                        rows[i].Focus();
                        return true;
                    }
                }
            }
            var activeRow = ActiveControl as Row;
            if (activeRow != null && !activeRow.Input.Visible) {
                if (keyData == Keys.Down || keyData == Keys.Up) {
                    int[] grp = groups[section];
                    int idx = Array.IndexOf(grp, (int)activeRow.Action);
                    if (idx >= 0) {
                        int next = keyData == Keys.Down ? Math.Min(grp.Length - 1, idx + 1) : Math.Max(0, idx - 1);
                        rows[grp[next]].Focus();
                        return true;
                    }
                }
                if (keyData == Keys.Enter || keyData == Keys.Space) {
                    Edit((int)activeRow.Action);
                    return true;
                }
                if (keyData == Keys.Delete || keyData == Keys.Back) {
                    if (!activeRow.Input.ReadOnly) activeRow.Input.Text = "";
                    return true;
                }
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    void DrawPad(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Style.FillAndStroke(g, new Rectangle(0, 0, pad.Width - 1, pad.Height - 1), S(12), Style.Surface, Style.Edge, 1f);

        // Faint engineering grid lines
        int gridStep = S(36);
        using (var grid = new Pen(Style.GridLine, 1f)) {
            for (int x = gridStep; x < pad.Width; x += gridStep) g.DrawLine(grid, x, 12, x, pad.Height - 12);
            for (int y = gridStep; y < pad.Height; y += gridStep) g.DrawLine(grid, 12, y, pad.Width - 12, y);
        }

        int pillH = S(36);
        int pillBottom = pad.Height - pillH - S(16);
        float dialScale = Math.Max(1.35f * ui, Math.Min(2.3f * ui, Math.Min(pad.Width, pillBottom) / 195f));
        Point dialCenter = new Point(pad.Width / 2, pillBottom / 2);
        if (current != null) {
            bool cancelling = demo != null && demo.ReturnedToOrigin(pointer.X - start.X, pointer.Y - start.Y, options.DragThreshold);
            Glass.Draw(g, dialCenter, dialScale, current, highlight, cancelling);
        }

        // Live drag vector + threshold ring
        if (demo != null) {
            int r = (int)(options.DragThreshold * ui);
            using (var ring = new Pen(Color.FromArgb(140, Style.Accent), 1.2f) { DashStyle = DashStyle.Dash })
                g.DrawEllipse(ring, start.X - r, start.Y - r, r * 2, r * 2);
            using (var trailPen = new Pen(Style.Accent, 2.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(trailPen, start, pointer);
            using (var dot = new SolidBrush(Style.Ink))
                g.FillEllipse(dot, pointer.X - 5, pointer.Y - 5, 10, 10);
        }

        // Bottom live status readout pill
        int pillW = Math.Min(pad.Width - S(40), S(420));
        var pill = new Rectangle((pad.Width - pillW) / 2, pillBottom, pillW, pillH);
        Style.FillAndStroke(g, pill, pillH, Style.Paper, Style.Edge, 1f);
        Style.Label(g, message, pill, 13f * ui, highlight == Command.None ? Style.Muted : Style.Blue, true, true);
    }

    void DrawSpatialDial(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        Style.GlassCard(g, new Rectangle(0, 0, dialPanel.Width - 1, dialPanel.Height - 1), S(12), false);

        // Subtle optical ambient backlight behind the translucent Liquid Glass compass.
        int glowR = (int)(86f * dialScale);
        var glowRect = new Rectangle(dialCenter.X - glowR, dialCenter.Y - glowR, glowR * 2, glowR * 2);
        if (glowRect.Width > 0 && glowRect.Height > 0) {
            using (var gp = new GraphicsPath()) {
                gp.AddEllipse(glowRect);
                using (var pgb = new PathGradientBrush(gp)) {
                    pgb.CenterColor = enabled.Checked ? Color.FromArgb(Style.IsLight ? 18 : 26, Style.Accent) : Color.FromArgb(12, Style.Muted);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, Style.Surface) };
                    g.FillEllipse(pgb, glowRect);
                }
            }
        }

        // Faint precision reticle ticks outside the glass ring.
        using (var tick = new Pen(Style.Hairline, 1f)) {
            float rIn = 83f * dialScale, rOut = 91f * dialScale;
            for (int i = 0; i < 4; i++) {
                double a = i * Math.PI / 2.0;
                float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
                g.DrawLine(tick, dialCenter.X + cos * rIn, dialCenter.Y + sin * rIn, dialCenter.X + cos * rOut, dialCenter.Y + sin * rOut);
            }
        }

        // Card header caption
        Style.Label(g, "COMPASS MAP", new Rectangle(S(16), S(12), dialW - S(32), S(18)), 10.5f * ui, Style.Subtle, true);
        string sub = !enabled.Checked ? "Paused for this app" : "Hover to inspect \u00B7 click to edit";
        Style.Label(g, sub, new Rectangle(S(16), S(30), dialW - S(32), S(18)), 11.5f * ui, enabled.Checked ? Style.Muted : Style.Subtle, false);

        // Highlight hovered slice, or gently keep the currently edited slice lit.
        Command shown = dialHover;
        if (shown == Command.None && current != null) {
            for (int i = 1; i <= 10; i++) {
                if (i != 6 && i != 7 && rows[i] != null && rows[i].Input.Visible) {
                    shown = (Command)i;
                    break;
                }
            }
        }

        if (current != null)
            Glass.Draw(g, dialCenter, dialScale, current, shown, false);

        // Hairline separator above scroll wheel pills
        using (var sep = new Pen(Style.Hairline, 1f))
            g.DrawLine(sep, S(16), scrollUpRect.Y - S(10), dialW - S(16), scrollUpRect.Y - S(10));

        DrawScrollPill(g, scrollUpRect, 6, "Scroll up");
        DrawScrollPill(g, scrollDnRect, 7, "Scroll down");
    }

    void DrawScrollPill(Graphics g, Rectangle rect, int id, string label)
    {
        bool assigned = current != null && !String.IsNullOrWhiteSpace(current.Map[id]);
        bool editing = rows[id] != null && rows[id].Input.Visible;
        bool on = dialScrollHover == id || editing;
        Color fill = on ? Style.AccentTint : Style.InputBg;
        Color border = on ? Style.AccentBorder : Style.Edge;
        Style.FillAndStroke(g, rect, S(8), fill, border, 1f);

        Style.DrawDirectionIcon(g, id, rect.X + S(16), rect.Y + rect.Height / 2, 13f * ui,
            assigned ? (on ? Style.AccentHover : Style.Muted) : Style.Subtle, 1.6f);

        int labelW = S(76);
        Style.Label(g, label, new Rectangle(rect.X + S(28), rect.Y, labelW, rect.Height), 11.5f * ui,
            on ? Style.Ink : Style.Muted, on);

        string action = current == null || !assigned ? "Unassigned" : current.Label((Command)id);
        int rightX = rect.X + S(28) + labelW;
        int rightW = Math.Max(20, rect.Right - S(10) - rightX);
        using (var rightFmt = new StringFormat {
            Alignment = StringAlignment.Far,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        })
        using (var br = new SolidBrush(assigned ? (on ? Style.Blue : Style.Ink) : Style.Subtle))
            g.DrawString(action, Style.Font(11.5f * ui, assigned), br, new RectangleF(rightX, rect.Y, rightW, rect.Height), rightFmt);
    }

    void UpdateDialHover(Point p)
    {
        if (scrollUpRect.Contains(p)) { SetDialHover(Command.None, 6); return; }
        if (scrollDnRect.Contains(p)) { SetDialHover(Command.None, 7); return; }
        double dx = p.X - dialCenter.X;
        double dy = p.Y - dialCenter.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        if (dist >= 28.0 * dialScale && dist <= 84.0 * dialScale) {
            double deg = Math.Atan2(dy, dx) * 180.0 / Math.PI;
            if (deg < 0) deg += 360.0;
            int sector = ((int)Math.Round(deg / 45.0)) % 8;
            SetDialHover(Gestures.Compass[sector], 0);
            return;
        }
        SetDialHover(Command.None, 0);
    }

    void SetDialHover(Command cmd, int scrollId)
    {
        if (cmd == dialHover && scrollId == dialScrollHover) return;
        dialHover = cmd;
        dialScrollHover = scrollId;
        for (int i = 1; i <= 10; i++) {
            var r = rows[i];
            if (r == null) continue;
            bool hl = (cmd != Command.None && i == (int)cmd) || (scrollId != 0 && i == scrollId);
            if (r.ExternalHighlight != hl) {
                r.ExternalHighlight = hl;
                r.Invalidate();
            }
        }
        dialPanel.Cursor = Cursors.Default;
        dialPanel.Invalidate();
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

    void ApplySettingsSnapshot(Settings loaded)
    {
        options.Profiles = loaded.Profiles;
        options.Display = loaded.Display;
        options.Theme = loaded.Theme;
        options.WindowsFirst = loaded.WindowsFirst;
        options.Trails = loaded.Trails;
        options.Preview = loaded.Preview;
        options.Undo = loaded.Undo;
        options.Close = loaded.Close;
        options.Wheel = loaded.Wheel;
        options.DragThreshold = loaded.DragThreshold;
        options.CompassDelayMs = loaded.CompassDelayMs;
        options.CheckUpdates = loaded.CheckUpdates;
        options.ShowSetupAtLaunch = loaded.ShowSetupAtLaunch;
        options.QuickAssignHotkey = loaded.QuickAssignHotkey;
        options.ExcludedApps = loaded.ExcludedApps == null ? new string[0] : (string[])loaded.ExcludedApps.Clone();
        QuickAssignHotkeyError = null;

        Style.SetTheme(options.Theme);
        trail.Checked = options.Trails;
        previewBox.Checked = options.Preview;
        undoBox.Checked = options.Undo;
        closeBox.Checked = options.Close;
        wheelBox.Checked = options.Wheel;
        updates.Checked = options.CheckUpdates;
        showSetupBox.Checked = options.ShowSetupAtLaunch;
        hkDisableBtn.Enabled = !String.IsNullOrWhiteSpace(options.QuickAssignHotkey);
        hkDefaultBtn.Enabled = !String.Equals(options.QuickAssignHotkey, Settings.DefaultQuickAssignHotkey, StringComparison.OrdinalIgnoreCase);
        SelectGroup(modes, (int)options.Display);
        SelectGroup(themeChips, (int)options.Theme);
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
        ApplyTheme();
    }

    internal void ApplyUiScale(float scale, Rectangle workArea)
    {
        rawUi = ui = Math.Max(1f, Math.Min(2.0f, scale));
        int maxW = workArea.Width > 400 ? workArea.Width - 20 : S(1120);
        int maxH = workArea.Height > 300 ? workArea.Height - 20 : S(700);
        MinimumSize = new Size(Math.Min(S(920), maxW), Math.Min(S(640), maxH));
        int targetW = Math.Min(S(1120), maxW);
        int targetH = Math.Min(S(700), maxH);
        ClientSize = new Size(Math.Max(MinimumSize.Width, targetW), Math.Max(MinimumSize.Height, targetH));
        Font = Style.Font(13.5f * ui, false);
        LayoutContent();
    }

    internal void AssertContentClearOfSidebar(int pct)
    {
        if (contentX < sidebarW)
            throw new Exception("DPI " + pct + "% contentX (" + contentX + ") overlapped sidebarW (" + sidebarW + ")");
    }

    internal bool ApplyImportFrom(string sourcePath, string targetSettingsPath, out string backupPath, out string error)
    {
        backupPath = null;
        error = null;
        Settings loaded;
        try {
            // Validate completely BEFORE touching active settings or creating a backup.
            loaded = Settings.LoadFrom(sourcePath);
        } catch (Exception ex) {
            error = "Could not import settings: " + ex.Message;
            return false;
        }
        try {
            backupPath = Settings.CreateBackup(targetSettingsPath);
        } catch (Exception ex) {
            error = "Could not back up your current settings. Existing settings were preserved.\n\n" + ex.Message;
            return false;
        }
        ApplySettingsSnapshot(loaded);
        return true;
    }

    internal bool ApplyReset(string targetSettingsPath, out string backupPath, out string error)
    {
        backupPath = null;
        error = null;
        try {
            backupPath = Settings.CreateBackup(targetSettingsPath);
        } catch (Exception ex) {
            error = "Could not back up your current settings. Existing settings were preserved.\n\n" + ex.Message;
            return false;
        }
        ApplySettingsSnapshot(Settings.CreateDefaults(true));
        Invalidate();
        return true;
    }

    static string DisplayBackupPath(string path)
    {
        if (String.IsNullOrEmpty(path) || !Settings.IsStoreBuild) return path;
        string logical = Settings.DataFolder;
        string resolved = Settings.ResolvedDataFolder();
        if (!String.Equals(logical, resolved, StringComparison.OrdinalIgnoreCase) &&
            path.StartsWith(logical, StringComparison.OrdinalIgnoreCase) &&
            (path.Length == logical.Length || path[logical.Length] == '\\' || path[logical.Length] == '/'))
            return resolved + path.Substring(logical.Length);
        return path;
    }

    void ImportSettings()
    {
        using (var dialog = new OpenFileDialog {
            Title = "Import Flick settings",
            Filter = "XML settings (*.xml)|*.xml"
        }) {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            string backup, err;
            if (!ApplyImportFrom(dialog.FileName, Settings.FilePath, out backup, out err)) {
                MessageBox.Show(this, err, "Import failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!String.IsNullOrEmpty(backup))
                MessageBox.Show(this, "Settings imported. Previous settings were backed up to:\n" + DisplayBackupPath(backup) + "\n\nClick Save & close to apply.", "Import ready", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    void ResetAllSettings()
    {
        if (MessageBox.Show(this,
            "Reset all Flick profiles, preferences, exclusions, and shortcut settings back to defaults?\n\nA backup of your current settings will be saved first.",
            "Reset all settings",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        string backup, err;
        if (!ApplyReset(Settings.FilePath, out backup, out err)) {
            MessageBox.Show(this, err, "Reset cancelled", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!String.IsNullOrEmpty(backup))
            MessageBox.Show(this, "Defaults restored. Previous settings were backed up to:\n" + DisplayBackupPath(backup) + "\n\nClick Save & close to apply.", "Reset ready", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    void OpenExternal(string url)
    {
        try { System.Diagnostics.Process.Start(url); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not open link"); }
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
        dialPanel.Invalidate();
        Invalidate();
    }

    sealed class PickerButton : Button
    {
        public float UiScale = 1f;
        string title = "";
        string category = "";
        bool hovered;

        public PickerButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Default;
            DoubleBuffered = true;
        }

        public void SetItem(string label, string cat)
        {
            title = label ?? "";
            category = cat ?? "";
            Text = title;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float s = Math.Max(1f, UiScale);
            var rect = new Rectangle(1, 1, Width - 3, Height - 3);
            Style.FillAndStroke(g, rect, (int)(9 * s), hovered ? Style.Elevated : Style.Surface, hovered ? Style.AccentBorder : Style.Edge, 1f);

            int chevArea = (int)(30 * s);
            int badgeW = String.IsNullOrEmpty(category) ? 0 : (int)(78 * s);
            int titleW = Math.Max(40, Width - chevArea - badgeW - (int)(20 * s));
            Style.Label(g, title, new Rectangle((int)(14 * s), 0, titleW, Height), 13.5f * s, Style.Ink, true);

            if (badgeW > 0) {
                var pill = new Rectangle(Width - chevArea - badgeW, (Height - (int)(22 * s)) / 2, badgeW - (int)(4 * s), (int)(22 * s));
                Style.FillAndStroke(g, pill, (int)(6 * s), Style.Elevated, Style.Gray, 1f);
                Style.Label(g, category, pill, 10.5f * s, Style.Muted, true, true);
            }

            // Crisp vector downward chevron (zero white Windows arrow!).
            int cx = Width - chevArea / 2 - 2;
            int cy = Height / 2;
            using (var pen = new Pen(hovered ? Style.Ink : Style.Muted, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) {
                g.DrawLine(pen, cx - 4 * s, cy - 2 * s, cx, cy + 2.5f * s);
                g.DrawLine(pen, cx, cy + 2.5f * s, cx + 4 * s, cy - 2 * s);
            }
        }
    }

    sealed class AppPickerPopup : Form, IThemeAware
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        const int EM_SETCUEBANNER = 0x1501;

        readonly List<PickerItem> all;
        readonly List<PickerItem> filtered = new List<PickerItem>();
        readonly Action<PickerItem> onPick;
        readonly TextBox search = new TextBox();
        readonly ListBox list = new ListBox();
        readonly float ui;
        readonly string activeApp;

        public AppPickerPopup(List<PickerItem> items, string currentApp, float scale, Action<PickerItem> callback)
        {
            all = items;
            activeApp = currentApp;
            ui = Math.Max(1f, scale);
            onPick = callback;
            Style.ApplyChrome(this);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Style.Surface;
            DoubleBuffered = true;
            Padding = new Padding(1);

            int pad = (int)(12 * ui);
            search.BorderStyle = BorderStyle.None;
            search.BackColor = Style.InputBg;
            search.ForeColor = Style.Ink;
            search.Font = Style.Font(13.5f * ui, false);
            search.Bounds = new Rectangle(pad + (int)(26 * ui), pad + (int)(8 * ui), 300, (int)(22 * ui));
            search.TextChanged += delegate { ApplyFilter(); };
            search.KeyDown += HandleKey;
            EventHandler applyCue = delegate {
                if (search.IsHandleCreated)
                    SendMessage(search.Handle, EM_SETCUEBANNER, (IntPtr)1, "Search " + all.Count + " apps\u2026");
            };
            search.HandleCreated += applyCue;
            if (search.IsHandleCreated) applyCue(search, EventArgs.Empty);

            list.BorderStyle = BorderStyle.None;
            list.BackColor = Style.Surface;
            list.ForeColor = Style.Ink;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = (int)(36 * ui);
            list.IntegralHeight = false;
            list.DrawItem += DrawRow;
            list.Click += delegate { Commit(); };
            list.KeyDown += HandleKey;

            Controls.Add(search);
            Controls.Add(list);
            ApplyFilter();

            Shown += delegate { search.Focus(); };
            Deactivate += delegate { Close(); };
        }

        public void ApplyTheme()
        {
            BackColor = Style.Surface;
            ForeColor = Style.Ink;
            Style.ApplyChromeNow(this);
            search.BackColor = Style.InputBg;
            search.ForeColor = Style.Ink;
            list.BackColor = Style.Surface;
            list.ForeColor = Style.Ink;
            Invalidate(true);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            int pad = (int)(12 * ui);
            search.Bounds = new Rectangle(pad + (int)(28 * ui), pad + (int)(9 * ui), Math.Max(60, Width - pad * 2 - (int)(38 * ui)), (int)(22 * ui));
            int listTop = pad + (int)(44 * ui);
            list.Bounds = new Rectangle(pad / 2, listTop, Math.Max(80, Width - pad), Math.Max(60, Height - listTop - pad / 2));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Style.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var border = new Pen(Style.Edge, 1.2f))
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            int pad = (int)(12 * ui);
            var searchBox = new Rectangle(pad, pad, Width - pad * 2, (int)(36 * ui));
            Style.FillAndStroke(g, searchBox, (int)(8 * ui), Style.InputBg, Style.AccentBorder, 1f);

            // Search loupe icon
            int lx = searchBox.X + (int)(14 * ui);
            int ly = searchBox.Y + searchBox.Height / 2 - 1;
            using (var pen = new Pen(Style.Muted, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) {
                g.DrawEllipse(pen, lx - 5 * ui, ly - 5 * ui, 9 * ui, 9 * ui);
                g.DrawLine(pen, lx + 2.5f * ui, ly + 2.5f * ui, lx + 6.5f * ui, ly + 6.5f * ui);
            }
        }

        void ApplyFilter()
        {
            string q = (search.Text ?? "").Trim();
            filtered.Clear();
            list.BeginUpdate();
            list.Items.Clear();
            for (int i = 0; i < all.Count; i++) {
                var item = all[i];
                if (q.Length == 0 ||
                    item.Label.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    item.App.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    item.Category.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) {
                    filtered.Add(item);
                    list.Items.Add(item);
                }
            }
            if (list.Items.Count > 0) {
                int sel = 0;
                if (q.Length == 0 && !String.IsNullOrEmpty(activeApp)) {
                    for (int i = 0; i < filtered.Count; i++) {
                        if (String.Equals(filtered[i].App, activeApp, StringComparison.OrdinalIgnoreCase)) { sel = i; break; }
                    }
                }
                list.SelectedIndex = sel;
            }
            list.EndUpdate();
            Invalidate();
        }

        void HandleKey(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { e.Handled = true; Close(); }
            else if (e.KeyCode == Keys.Enter) { e.Handled = true; Commit(); }
            else if (sender == search && e.KeyCode == Keys.Down && list.Items.Count > 0) {
                e.Handled = true;
                list.SelectedIndex = Math.Min(list.Items.Count - 1, list.SelectedIndex + 1);
            } else if (sender == search && e.KeyCode == Keys.Up && list.Items.Count > 0) {
                e.Handled = true;
                list.SelectedIndex = Math.Max(0, list.SelectedIndex - 1);
            }
        }

        void Commit()
        {
            var picked = list.SelectedItem as PickerItem;
            if (picked != null && onPick != null) onPick(picked);
        }

        void DrawRow(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= filtered.Count) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var bg = new SolidBrush(Style.Surface))
                g.FillRectangle(bg, e.Bounds);
            if (selected) {
                var r = new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 2, e.Bounds.Width - 8, e.Bounds.Height - 4);
                Style.Fill(g, r, (int)(7 * ui), Style.Accent);
            }
            var item = filtered[e.Index];
            int badgeW = (int)(84 * ui);
            Style.Label(g, item.Label, new Rectangle(e.Bounds.X + (int)(12 * ui), e.Bounds.Y, Math.Max(40, e.Bounds.Width - badgeW - (int)(22 * ui)), e.Bounds.Height),
                13f * ui, selected ? Style.OnAccent : Style.Ink, selected);
            var pill = new Rectangle(e.Bounds.Right - badgeW - (int)(10 * ui), e.Bounds.Y + (e.Bounds.Height - (int)(22 * ui)) / 2, badgeW, (int)(22 * ui));
            Style.Fill(g, pill, (int)(6 * ui), selected ? Color.FromArgb(56, Style.OnAccent) : Style.Elevated);
            Style.Label(g, item.Category, pill, 10.5f * ui, selected ? Style.OnAccent : Style.Muted, true, true);
        }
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

    sealed class ExcludedAppsDialog : Form, IThemeAware
    {
        readonly Settings options;
        readonly ListBox list = new ListBox();
        readonly TextBox input = new TextBox();
        readonly Label note = new Label();

        public ExcludedAppsDialog(Settings settings, string activeApp)
        {
            options = settings;
            Style.ApplyChrome(this);
            Text = "Excluded applications";
            ClientSize = new Size(420, 340);
            BackColor = Style.Paper;
            ForeColor = Style.Ink;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Icon = Style.AppIcon;

            input.Bounds = new Rectangle(18, 18, 286, 26);
            input.BackColor = Style.InputBg;
            input.ForeColor = Style.Ink;
            input.BorderStyle = BorderStyle.FixedSingle;
            input.Font = Style.Mono(12.5f, false);
            input.AccessibleName = "Process name to exclude";
            Controls.Add(input);

            var addBtn = new Chip { Text = "Add", Primary = true, Compact = true, Bounds = new Rectangle(314, 16, 88, 30), BackColor = Style.Paper };
            addBtn.Click += delegate { AddName(input.Text); };
            Controls.Add(addBtn);

            list.Bounds = new Rectangle(18, 56, 384, 188);
            list.BackColor = Style.Surface;
            list.ForeColor = Style.Ink;
            list.BorderStyle = BorderStyle.FixedSingle;
            list.Font = Style.Font(12.5f, false);
            list.IntegralHeight = false;
            list.AccessibleName = "User excluded applications";
            Controls.Add(list);

            note.Bounds = new Rectangle(18, 252, 384, 30);
            note.ForeColor = Style.Subtle;
            note.Font = Style.Font(11f, false);
            note.UseMnemonic = false;
            note.Text = "Password managers, security prompts, and anti-cheat games are always excluded automatically.";
            Controls.Add(note);

            string normActive = Settings.NormalizeAppName(activeApp);
            bool canAddActive = normActive.Length > 0 && !normActive.StartsWith("@") && !Settings.Blocked(normActive);
            var addActive = new Chip { Text = "Exclude " + normActive, Compact = true, Bounds = new Rectangle(18, 294, 152, 32), BackColor = Style.Paper, Visible = canAddActive };
            addActive.Click += delegate { AddName(normActive); };
            Controls.Add(addActive);

            var removeBtn = new Chip { Text = "Remove", Danger = true, Compact = true, Bounds = new Rectangle(228, 294, 82, 32), BackColor = Style.Paper };
            removeBtn.Click += delegate {
                string sel = list.SelectedItem as string;
                if (sel != null && options.RemoveExcluded(sel)) RefreshList();
            };
            Controls.Add(removeBtn);

            var doneBtn = new Chip { Text = "Done", Primary = true, Compact = true, Bounds = new Rectangle(320, 294, 82, 32), BackColor = Style.Paper };
            doneBtn.Click += delegate { Close(); };
            Controls.Add(doneBtn);
            AcceptButton = addBtn;
            CancelButton = doneBtn;
            RefreshList();
        }

        void AddName(string raw)
        {
            string norm = Settings.NormalizeAppName(raw);
            if (norm.Length == 0) return;
            if (Settings.Blocked(norm)) {
                note.Text = norm + " is already protected by built-in safety exclusions.";
                return;
            }
            if (!options.AddExcluded(norm)) {
                note.Text = norm + " is already in your excluded list.";
                return;
            }
            input.Clear();
            note.Text = "Excluded " + norm + ". Click Save & close in Settings to apply.";
            RefreshList();
        }

        void RefreshList()
        {
            list.Items.Clear();
            if (options.ExcludedApps != null) {
                for (int i = 0; i < options.ExcludedApps.Length; i++)
                    list.Items.Add(options.ExcludedApps[i]);
            }
        }

        public void ApplyTheme()
        {
            BackColor = Style.Paper;
            ForeColor = Style.Ink;
            Style.ApplyChromeNow(this);
            input.BackColor = Style.InputBg;
            input.ForeColor = Style.Ink;
            list.BackColor = Style.Surface;
            list.ForeColor = Style.Ink;
            note.BackColor = Style.Paper;
            note.ForeColor = Style.Subtle;
            foreach (Control c in Controls) {
                if (c is Chip) c.BackColor = Style.Paper;
            }
            Invalidate(true);
        }
    }

    sealed class HotkeyDialog : Form, IThemeAware
    {
        public string SelectedHotkey;
        readonly Label title;
        readonly Label readout = new Label();
        readonly Label status = new Label();
        readonly Chip saveBtn = new Chip { Text = "Save", Primary = true, Compact = true };
        int statusKind;

        public HotkeyDialog(string current)
        {
            SelectedHotkey = current ?? "";
            Style.ApplyChrome(this);
            Text = "QuickAssign global shortcut";
            ClientSize = new Size(380, 210);
            BackColor = Style.Paper;
            ForeColor = Style.Ink;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;
            Icon = Style.AppIcon;

            title = new Label {
                Text = "Press a modifier + key combination (e.g. Ctrl+Alt+F):",
                Bounds = new Rectangle(20, 18, 340, 22),
                ForeColor = Style.Muted,
                Font = Style.Font(11.5f, false)
            };
            Controls.Add(title);

            readout.Bounds = new Rectangle(20, 50, 340, 52);
            readout.BackColor = Style.InputBg;
            readout.ForeColor = Style.Ink;
            readout.Font = Style.Mono(17f, true);
            readout.TextAlign = ContentAlignment.MiddleCenter;
            readout.Text = String.IsNullOrWhiteSpace(SelectedHotkey) ? "Press shortcut..." : SelectedHotkey;
            readout.Paint += delegate(object sender, PaintEventArgs e) {
                Style.Stroke(e.Graphics, new Rectangle(0, 0, readout.Width - 1, readout.Height - 1), 8, Style.AccentBorder, 1.2f);
            };
            Controls.Add(readout);

            status.Bounds = new Rectangle(20, 112, 340, 26);
            status.ForeColor = Style.Subtle;
            status.Font = Style.Font(11f, false);
            status.UseMnemonic = false;
            status.Text = "Hold Ctrl, Alt, or Shift with A–Z, 0–9, or F1–F16.";
            Controls.Add(status);

            var defBtn = new Chip { Text = "Default", Compact = true, Bounds = new Rectangle(20, 156, 80, 34), BackColor = Style.Paper };
            defBtn.Click += delegate {
                SelectedHotkey = Settings.DefaultQuickAssignHotkey;
                readout.Text = SelectedHotkey;
                statusKind = 1;
                status.ForeColor = Style.Success;
                status.Text = "Restored default: " + SelectedHotkey;
                saveBtn.Enabled = true;
            };
            Controls.Add(defBtn);

            var cancelBtn = new Chip { Text = "Cancel", Compact = true, Bounds = new Rectangle(190, 156, 80, 34), BackColor = Style.Paper };
            cancelBtn.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancelBtn);

            saveBtn.Bounds = new Rectangle(280, 156, 80, 34);
            saveBtn.BackColor = Style.Paper;
            saveBtn.Click += delegate {
                uint m, v;
                if (!Settings.ParseHotKey(SelectedHotkey, out m, out v)) {
                    statusKind = 2;
                    status.ForeColor = Style.Danger;
                    status.Text = "Press a modifier (Ctrl/Alt/Shift) + key first.";
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(saveBtn);
            CancelButton = cancelBtn;
        }

        public void ApplyTheme()
        {
            BackColor = Style.Paper;
            ForeColor = Style.Ink;
            Style.ApplyChromeNow(this);
            if (title != null) { title.BackColor = Style.Paper; title.ForeColor = Style.Muted; }
            readout.BackColor = Style.InputBg;
            readout.ForeColor = Style.Ink;
            status.BackColor = Style.Paper;
            status.ForeColor = statusKind == 1 ? Style.Success : (statusKind == 2 ? Style.Danger : Style.Subtle);
            foreach (Control c in Controls) {
                if (c is Chip) c.BackColor = Style.Paper;
            }
            Invalidate(true);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); e.Handled = true; return; }
            string formatted = QuickAssign.FormatKeyEvent(e);
            if (!String.IsNullOrEmpty(formatted)) {
                e.SuppressKeyPress = true;
                e.Handled = true;
                uint m, v;
                if (Settings.ParseHotKey(formatted, out m, out v)) {
                    SelectedHotkey = formatted;
                    readout.Text = formatted;
                    statusKind = 1;
                    status.ForeColor = Style.Success;
                    status.Text = "Ready — click Save & close in Settings to register.";
                } else {
                    statusKind = 2;
                    status.ForeColor = Style.Danger;
                    status.Text = "Include Ctrl, Alt, or Shift with A–Z, 0–9, or F1–F16.";
                }
                return;
            }
            base.OnKeyDown(e);
        }
    }
}
