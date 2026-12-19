using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Practice uses the same recognizer as the hook without dispatching input.
sealed class Guide : Form {
    const int Threshold = 56;
    static readonly Color Board = Color.FromArgb(26, 35, 49);
    static readonly Color Grid = Color.FromArgb(62, 79, 102);
    static readonly Color Success = Color.FromArgb(151, 235, 189);
    readonly Pad practice = new Pad();
    readonly Chip finish = new Chip { Text = "Done", Primary = true, Visible = false };
    readonly Chip skip = new Chip { Text = "Skip practice" };
    readonly Label feedback;
    Chord chord;
    Point start, pointer;
    bool completed;

    public Guide(bool windows){
        Style.Dark(this);
        Text = "Flick / Quick start";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(706, 436);
        BackColor = Style.Paper;
        ForeColor = Style.Ink;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        DoubleBuffered = true;

        AddLabel("FLICK  /  QUICK START", new Rectangle(32, 21, 400, 24), 13, Style.Blue, true);
        AddLabel("Try your first gesture", new Rectangle(32, 46, 642, 51), 36, Style.Ink, true);
        AddLabel("Hold the right mouse button, drag up, then release.", new Rectangle(32, 99, 642, 29), 18, Style.Ink);

        practice.Bounds = new Rectangle(32, 148, 642, 199);
        practice.AccessibleName = "Gesture practice area";
        practice.AccessibleDescription = "Hold the right mouse button here, drag up, then release.";
        Controls.Add(practice);
        feedback = AddLabel("Safe to try here. In a browser, this opens a new tab. In an editor, a new file.", new Rectangle(32, 356, 635, 25), 16, Style.Muted);

        AddButton(skip, new Rectangle(536, 389, 138, 36));
        AddButton(finish, new Rectangle(536, 389, 138, 36));
        skip.Click += delegate { Close(); };
        finish.Click += delegate { Close(); };
        CancelButton = skip;

        practice.Paint += DrawPractice;
        practice.MouseDown += delegate(object sender, MouseEventArgs e){
            if(completed)return;
            if(e.Button == MouseButtons.Right){
                start = pointer = e.Location;
                chord = new Chord(windows);
                practice.Focus();
                practice.Capture = true;
                UpdateFeedback("Drag up while holding the right button.");
            } else if(e.Button == MouseButtons.Left && chord != null) {
                chord.Tap(Environment.TickCount, SystemInformation.DoubleClickTime);
            }
        };
        practice.MouseMove += delegate(object sender, MouseEventArgs e){
            if(chord == null)return;
            pointer = e.Location;
            int dx = pointer.X - start.X, dy = pointer.Y - start.Y;
            chord.Move(dx, dy, Threshold);
            UpdateFeedback(chord.Finish(dx, dy, Threshold) == Command.Open
                ? "Release to finish."
                : "Drag up while holding the right button.");
        };
        practice.MouseWheel += delegate(object sender, MouseEventArgs e){
            if(chord == null)return;
            chord.Scroll(e.Delta);
            UpdateFeedback("Release, then try the upward drag again.");
        };
        practice.MouseUp += delegate(object sender, MouseEventArgs e){
            if(chord == null)return;
            if(e.Button == MouseButtons.Left){ practice.Capture = true; return; }
            if(e.Button != MouseButtons.Right)return;

            completed = chord.Finish(e.X - start.X, e.Y - start.Y, Threshold) == Command.Open;
            chord = null;
            practice.Capture = false;
            if(completed){
                finish.Show();
                AcceptButton = finish;
                CancelButton = finish;
                skip.Hide();
                UpdateFeedback("Try it in your browser. Hold right and pause to see the other gestures.");
                finish.Focus();
            } else {
                UpdateFeedback("Try again. Hold right and drag straight up.");
            }
        };
        practice.MouseCaptureChanged += delegate {
            if(!practice.Capture)CancelAttempt();
        };
        Deactivate += delegate { CancelAttempt(); };
        Shown += delegate { skip.Focus(); };
    }

    Label AddLabel(string text, Rectangle bounds, int size, Color color, bool bold = false){
        var label = new Label {
            Text = text, Bounds = bounds, Font = Style.Font(size, bold), UseCompatibleTextRendering = true,
            ForeColor = color, TextAlign = ContentAlignment.MiddleLeft
        };
        Controls.Add(label);
        return label;
    }

    void AddButton(Chip button, Rectangle bounds){
        button.Bounds = bounds;
        button.BackColor = Style.Paper;
        Controls.Add(button);
    }

    void CancelAttempt(){
        if(chord == null)return;
        chord = null;
        practice.Capture = false;
        UpdateFeedback("Hold right and drag up to try again.");
    }

    void UpdateFeedback(string text){
        feedback.ForeColor = completed ? Success : Style.Ink;
        if(feedback.Text != text)feedback.Text = text;
        practice.Invalidate();
    }

    void DrawPractice(object sender, PaintEventArgs e){
        var g = e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        Style.Fill(g, practice.ClientRectangle, 24, Board);
        using(var dot = new SolidBrush(Grid))
            for(int x = 17; x < practice.Width - 10; x += 16)
                for(int y = 17; y < practice.Height - 10; y += 16)
                    g.FillEllipse(dot, x, y, 2, 2);

        if(completed){
            Style.Fill(g, new Rectangle(293, 62, 56, 56), 56, Success);
            using(var mark = Stroke(Board, 3.5f))
                g.DrawLines(mark, new[]{new Point(309, 90), new Point(318, 99), new Point(334, 82)});
            Style.Label(g, "Up creates something new", new Rectangle(0, 128, 642, 31), 18, Success, true, true);
        } else if(chord == null){
            DrawMouse(g);
            using(var arrow = Stroke(Style.Blue, 3)){
                g.DrawLine(arrow, 364, 103, 364, 50);
                g.DrawLines(arrow, new[]{new Point(354, 60), new Point(364, 50), new Point(374, 60)});
            }
            Style.Label(g, "Start here", new Rectangle(0, 143, 642, 30), 18, Style.Ink, true, true);
        } else {
            var end = new Point(Math.Max(10, Math.Min(practice.Width - 10, pointer.X)),
                Math.Max(10, Math.Min(practice.Height - 10, pointer.Y)));
            using(var trail = Stroke(Style.Blue, 3)){
                g.DrawLine(trail, start, end);
                g.DrawEllipse(trail, start.X - 6, start.Y - 6, 12, 12);
            }
            Style.Fill(g, new Rectangle(end.X - 5, end.Y - 5, 10, 10), 10, Style.Ink);
        }
    }

    static Pen Stroke(Color color, float width){
        return new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    }

    static void DrawMouse(Graphics g){
        var bounds = new Rectangle(272, 38, 68, 96);
        using(var outline = Art.Round(bounds, 60))
        using(var fill = new SolidBrush(Color.FromArgb(48, 65, 86)))
        using(var border = Stroke(Style.Blue, 1.5f)){
            g.FillPath(fill, outline);
            var state = g.Save();
            g.SetClip(outline);
            using(var rightButton = new SolidBrush(Style.Blue))
                g.FillRectangle(rightButton, 306, 38, 34, 43);
            using(var seam = Stroke(Board, 2)){
                g.DrawLine(seam, 306, 38, 306, 81);
                g.DrawLine(seam, 272, 81, 340, 81);
            }
            g.Restore(state);
            g.DrawPath(border, outline);
        }
        Style.Fill(g, new Rectangle(302, 52, 8, 19), 8, Style.Ink);
    }
}
