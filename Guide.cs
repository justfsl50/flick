using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

// Practice uses the same recognizer as the hook without dispatching input.
sealed class Guide : Form, IThemeAware
{
    readonly int threshold;
    readonly Pad practice = new Pad();
    readonly Chip finish = new Chip { Text = "Done", Primary = true, Visible = false };
    readonly Chip skip = new Chip { Text = "Hide to tray" };
    readonly Chip openSettings = new Chip { Text = "Open settings", Primary = true };
    readonly CheckBox showOnLaunch = new DarkCheck();
    readonly Label titleLabel, subtitleLabel;
    readonly Label feedback;
    bool feedbackActive;
    Chord chord;
    Point start, pointer;
    bool completed;
    public bool ShowAtLaunch;
    public bool WantsSettings;

    public Guide(bool windows) : this(windows, 56, false, false) { }

    public Guide(bool windows, int dragThreshold) : this(windows, dragThreshold, false, false) { }

    public Guide(bool windows, int dragThreshold, bool showAtLaunch, bool showSetupControls)
    {
        threshold = Math.Max(32, Math.Min(110, dragThreshold));
        ShowAtLaunch = showAtLaunch;
        Style.ApplyChrome(this);
        Text = "Flick \u2014 Quick setup";
        Icon = Style.AppIcon;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(660, showSetupControls ? 454 : 420);
        BackColor = Style.Paper;
        ForeColor = Style.Ink;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = showSetupControls ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        DoubleBuffered = true;

        titleLabel = AddLabel(showSetupControls ? "Quick setup" : "Try an upward flick", new Rectangle(28, 22, 604, 38), 24, Style.Ink, true);
        subtitleLabel = AddLabel(
            showSetupControls
                ? "Safe practice pad \u2014 hold right click and drag up to rehearse without affecting your apps."
                : "Hold right click inside the pad, drag straight up, then release.",
            new Rectangle(28, 60, 604, 24), 12.5f, Style.Muted);

        practice.Bounds = new Rectangle(28, 98, 604, 244);
        practice.AccessibleName = "Gesture practice area";
        practice.AccessibleDescription = "Hold the right mouse button here, drag up, then release.";
        Controls.Add(practice);

        feedback = AddLabel(
            showSetupControls
                ? "Right-click the Flick tray icon anytime to pause, open settings, assign keys (Ctrl+Alt+F), or quit."
                : "Safe practice area \u2014 opens a new tab in browsers or a new file in editors.",
            showSetupControls ? new Rectangle(28, 356, 604, 24) : new Rectangle(28, 358, 484, 34), 11.5f, Style.Muted);

        if (showSetupControls) {
            showOnLaunch.Text = "Show Quick setup at launch";
            showOnLaunch.Checked = showAtLaunch;
            showOnLaunch.ForeColor = Style.Muted;
            showOnLaunch.BackColor = Style.Paper;
            showOnLaunch.Font = Style.Font(11.5f, false);
            showOnLaunch.Bounds = new Rectangle(30, 398, 240, 28);
            showOnLaunch.CheckedChanged += delegate { ShowAtLaunch = showOnLaunch.Checked; };
            Controls.Add(showOnLaunch);

            AddButton(openSettings, new Rectangle(380, 395, 130, 34));
            openSettings.Click += delegate { WantsSettings = true; Close(); };

            AddButton(skip, new Rectangle(522, 395, 110, 34));
            AddButton(finish, new Rectangle(522, 395, 110, 34));
        } else {
            skip.Text = "Skip";
            AddButton(skip, new Rectangle(522, 358, 110, 34));
            AddButton(finish, new Rectangle(522, 358, 110, 34));
        }

        skip.Click += delegate { Close(); };
        finish.Click += delegate { Close(); };
        CancelButton = skip;

        practice.Paint += DrawPractice;
        practice.MouseDown += delegate(object sender, MouseEventArgs e) {
            if (completed) return;
            if (e.Button == MouseButtons.Right) {
                start = pointer = e.Location;
                chord = new Chord(windows);
                practice.Focus();
                practice.Capture = true;
                UpdateFeedback("Drag up past the target ring while holding right click.");
            } else if (e.Button == MouseButtons.Left && chord != null) {
                chord.Tap(Environment.TickCount, SystemInformation.DoubleClickTime);
            }
        };
        practice.MouseMove += delegate(object sender, MouseEventArgs e) {
            if (chord == null) return;
            pointer = e.Location;
            int dx = pointer.X - start.X, dy = pointer.Y - start.Y;
            chord.Move(dx, dy, threshold);
            UpdateFeedback(chord.Finish(dx, dy, threshold) == Command.Open
                ? "Release right click to complete."
                : "Drag straight up while holding right click.");
        };
        practice.MouseWheel += delegate(object sender, MouseEventArgs e) {
            if (chord == null) return;
            chord.Scroll(e.Delta);
            UpdateFeedback("Release right click, then try the upward drag again.");
        };
        practice.MouseUp += delegate(object sender, MouseEventArgs e) {
            if (chord == null) return;
            if (e.Button == MouseButtons.Left) { practice.Capture = true; return; }
            if (e.Button != MouseButtons.Right) return;

            completed = chord.Finish(e.X - start.X, e.Y - start.Y, threshold) == Command.Open;
            chord = null;
            practice.Capture = false;
            if (completed) {
                finish.Show();
                AcceptButton = finish;
                CancelButton = finish;
                skip.Hide();
                UpdateFeedback("Ready to use! Flick stays in your system tray \u2014 press E on the dial to assign keys.");
                finish.Focus();
            } else {
                UpdateFeedback("Try again \u2014 hold right click and drag straight up.");
            }
        };
        practice.MouseCaptureChanged += delegate {
            if (!practice.Capture) CancelAttempt();
        };
        Deactivate += delegate { CancelAttempt(); };
        Shown += delegate { skip.Focus(); };
    }

    Label AddLabel(string text, Rectangle bounds, float size, Color color, bool bold = false)
    {
        var label = new Label {
            Text = text, Bounds = bounds, Font = Style.Font(size, bold), UseCompatibleTextRendering = true,
            ForeColor = color, TextAlign = ContentAlignment.MiddleLeft
        };
        Controls.Add(label);
        return label;
    }

    void AddButton(Chip button, Rectangle bounds)
    {
        button.Bounds = bounds;
        button.BackColor = Style.Paper;
        Controls.Add(button);
    }

    void CancelAttempt()
    {
        if (chord == null) return;
        chord = null;
        practice.Capture = false;
        UpdateFeedback("Hold right click and drag up to try again.");
    }

    void UpdateFeedback(string text)
    {
        feedbackActive = true;
        feedback.ForeColor = completed ? Style.Success : Style.Ink;
        if (feedback.Text != text) feedback.Text = text;
        practice.Invalidate();
    }

    public void ApplyTheme()
    {
        BackColor = Style.Paper;
        ForeColor = Style.Ink;
        Style.ApplyChromeNow(this);
        if (titleLabel != null) { titleLabel.BackColor = Style.Paper; titleLabel.ForeColor = Style.Ink; }
        if (subtitleLabel != null) { subtitleLabel.BackColor = Style.Paper; subtitleLabel.ForeColor = Style.Muted; }
        if (feedback != null) {
            feedback.BackColor = Style.Paper;
            feedback.ForeColor = !feedbackActive ? Style.Muted : (completed ? Style.Success : Style.Ink);
        }
        showOnLaunch.BackColor = Style.Paper;
        showOnLaunch.ForeColor = Style.Muted;
        finish.BackColor = Style.Paper;
        skip.BackColor = Style.Paper;
        openSettings.BackColor = Style.Paper;
        practice.BackColor = Style.Paper;
        Invalidate(true);
    }

    void DrawPractice(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Style.FillAndStroke(g, new Rectangle(0, 0, practice.Width - 1, practice.Height - 1), 10, Style.Surface, Style.Gray, 1f);

        // Subtle engineering crosshair grid
        using (var grid = new Pen(Style.GridLine, 1f)) {
            for (int x = 32; x < practice.Width; x += 32) g.DrawLine(grid, x, 12, x, practice.Height - 12);
            for (int y = 32; y < practice.Height; y += 32) g.DrawLine(grid, 12, y, practice.Width - 12, y);
        }

        int cx = practice.Width / 2;
        int cy = practice.Height / 2;

        if (completed) {
            Style.FillAndStroke(g, new Rectangle(cx - 28, cy - 42, 56, 56), 56, Style.SuccessTint, Style.Success, 1.5f);
            using (var mark = Stroke(Style.Success, 2.8f))
                g.DrawLines(mark, new[] { new Point(cx - 12, cy - 14), new Point(cx - 3, cy - 5), new Point(cx + 12, cy - 22) });
            Style.Label(g, "Up creates something new", new Rectangle(0, cy + 26, practice.Width, 26), 15f, Style.Success, true, true);
            Style.Label(g, "New tab in browsers  ·  New file in editors  ·  New chat in assistants", new Rectangle(0, cy + 52, practice.Width, 22), 12f, Style.Muted, false, true);
        } else if (chord == null) {
            // Clean minimal target dial ring on the left, precision mouse silhouette beside it.
            using (var ring = new Pen(Style.Edge, 1.2f) { DashStyle = DashStyle.Dash })
                g.DrawEllipse(ring, cx - 54, cy - 54, 108, 108);
            using (var arc = Stroke(Style.Accent, 2.6f))
                g.DrawArc(arc, cx - 54, cy - 54, 108, 108, -125, 70);

            DrawMouse(g, cx - 22, cy - 30);

            using (var arrow = Stroke(Style.Accent, 2.2f)) {
                g.DrawLine(arrow, cx + 32, cy + 22, cx + 32, cy - 32);
                g.DrawLines(arrow, new[] { new Point(cx + 24, cy - 23), new Point(cx + 32, cy - 32), new Point(cx + 40, cy - 23) });
            }

            Style.Label(g, "Hold right button here and flick up", new Rectangle(0, practice.Height - 40, practice.Width, 26), 12.5f, Style.Muted, true, true);
        } else {
            int dx = pointer.X - start.X, dy = pointer.Y - start.Y;
            bool hit = chord.Finish(dx, dy, threshold) == Command.Open;
            Color accent = hit ? Style.Success : Style.Accent;

            using (var ring = new Pen(Color.FromArgb(hit ? 140 : 80, accent), 1.2f) { DashStyle = DashStyle.Dash })
                g.DrawEllipse(ring, start.X - threshold, start.Y - threshold, threshold * 2, threshold * 2);

            var end = new Point(
                Math.Max(10, Math.Min(practice.Width - 10, pointer.X)),
                Math.Max(10, Math.Min(practice.Height - 10, pointer.Y)));
            using (var trail = Stroke(accent, 2.6f)) {
                g.DrawLine(trail, start, end);
                g.DrawEllipse(trail, start.X - 6, start.Y - 6, 12, 12);
            }
            Style.Fill(g, new Rectangle(end.X - 5, end.Y - 5, 10, 10), 10, Style.Ink);

            if (hit) {
                Style.Label(g, "RELEASE TO FINISH", new Rectangle(0, 14, practice.Width, 22), 11f, Style.Success, true, true);
            }
        }
    }

    static Pen Stroke(Color color, float width)
    {
        return new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    }

    static void DrawMouse(Graphics g, int x, int y)
    {
        var bounds = new Rectangle(x, y, 42, 62);
        using (var outline = Art.Round(bounds, 38))
        using (var fill = new SolidBrush(Style.Elevated))
        using (var border = Stroke(Style.Edge, 1.3f)) {
            g.FillPath(fill, outline);
            var state = g.Save();
            g.SetClip(outline);
            using (var rightButton = new SolidBrush(Style.Accent))
                g.FillRectangle(rightButton, x + 21, y, 22, 27);
            using (var seam = Stroke(Style.Surface, 1.8f)) {
                g.DrawLine(seam, x + 21, y, x + 21, y + 27);
                g.DrawLine(seam, x, y + 27, x + 42, y + 27);
            }
            g.Restore(state);
            g.DrawPath(border, outline);
        }
        Style.Fill(g, new Rectangle(x + 19, y + 9, 4, 12), 4, Style.Ink);
    }
}
