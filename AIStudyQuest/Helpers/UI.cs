namespace AIStudyQuest.Helpers;

internal static class UI
{
    public static float Zoom = 1f;
    public static int S(float pixels) => (int)Math.Round(pixels * Zoom);
    public static int U(float pixels) => (int)Math.Round(pixels / Zoom);
    public static Color Hex(string value) => ColorTranslator.FromHtml("#" + value);
    public static readonly Color Navy = Hex("1A2330"), Orange = Hex("D4875A"), Ink = Hex("1F2937"), Muted = Hex("697589"),
        Green = Hex("2E7D6B"), Red = Hex("C0392B"), Paper = Hex("F5F7FA"), Line = Hex("E2E7ED"), White = Color.White,
        Peach = Hex("FCF0E7"), Mint = Hex("E4F3EF"), Rust = Hex("A44C22"), Blue = Hex("48689A");
    public static readonly Color Notice = Hex("CC4759"), Waiting = Hex("FFF1F2"), Rose = Hex("A44957");
    public const AnchorStyles Wide = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
    public const AnchorStyles RightTop = AnchorStyles.Top | AnchorStyles.Right;
    public const AnchorStyles All = Wide | AnchorStyles.Bottom;
    public const AnchorStyles Foot = AnchorStyles.Bottom | AnchorStyles.Left;
    public const AnchorStyles End = AnchorStyles.Bottom | AnchorStyles.Right;
    public static readonly string[] Difficulties = ["简单", "中等", "困难"];
    public static readonly string[] Letters = ["A", "B", "C", "D"];

    private static readonly Dictionary<(int, bool, string), Font> Fonts = [];
    public static Font Face(int size = 15, bool bold = false, string family = "Microsoft YaHei UI")
    {
        var key = (S(size), bold, family);
        if (!Fonts.TryGetValue(key, out var font))
            Fonts[key] = font = new Font(family, key.Item1, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        return font;
    }

    public static T At<T>(this T item, Control parent, int x, int y, int w, int h,
        AnchorStyles anchor = AnchorStyles.Top | AnchorStyles.Left) where T : Control
    {
        item.SetBounds(S(x), S(y), S(w), S(h));
        parent.Controls.Add(item);
        item.Anchor = anchor;
        return item;
    }
    public static Surface Card(Control c, int x, int y, int w, int h, AnchorStyles anchor = AnchorStyles.Top | AnchorStyles.Left,
        Color? fill = null) => new Surface { Fill = fill ?? White }.At(c, x, y, w, h, anchor);

    public static Label LabelAt(Control c, string text, int x, int y, int w, int h, int size = 15, bool bold = false, Color? color = null,
        AnchorStyles anchor = AnchorStyles.Top | AnchorStyles.Left, ContentAlignment alignment = ContentAlignment.MiddleLeft) =>
        new Label
        {
            Text = text,
            Font = Face(size, bold),
            ForeColor = color ?? Ink,
            BackColor = Color.Transparent,
            TextAlign = alignment,
            UseMnemonic = false,
            AutoEllipsis = true
        }.At(c, x, y, w, h, anchor);

    public static ActionButton Btn(Control c, string text, int x, int y, int w, int h, Action action,
        bool primary = false, AnchorStyles anchor = AnchorStyles.Top | AnchorStyles.Left)
    {
        var button = new ActionButton { Text = text, Primary = primary, Font = Face(14, true), Cursor = Cursors.Hand }
            .At(c, x, y, w, h, anchor);
        button.Click += (_, _) => Try(action);
        return button;
    }
    public static TextBox Input(Control c, int x, int y, int w, string hint = "", int h = 32,
        AnchorStyles anchor = AnchorStyles.Top | AnchorStyles.Left, bool multi = false)
    {
        int padY = multi ? 5 : Math.Max(1, (h - U(Face(15).Height)) / 2);
        return new FramedInput
        {
            FramePadding = S(padY),
            PlaceholderText = hint,
            Font = Face(15),
            ForeColor = Ink,
            AutoSize = false,
            BorderStyle = BorderStyle.None,
            Multiline = multi,
            ScrollBars = multi ? ScrollBars.Vertical : ScrollBars.None,
            AcceptsReturn = multi
        }
            .At(c, x + 6, y + padY, w - 12, h - padY * 2, anchor);
    }

    public static ComboBox Pick(Control c, int x, int y, int w, IEnumerable<string> items, int index = 0, bool edit = false,
        AnchorStyles anchor = AnchorStyles.Top | AnchorStyles.Left)
    {
        var combo = new ComboBox
        {
            DropDownStyle = edit ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList,
            Font = Face(15),
            ForeColor = Ink,
            IntegralHeight = true,
            MaxDropDownItems = 10
        }
            .At(c, x, y, w, 32, anchor);
        combo.Items.AddRange(items.Cast<object>().ToArray());
        if (index >= 0 && index < combo.Items.Count) combo.SelectedIndex = index;
        return combo;
    }
    public static NumericUpDown Number(Control c, int x, int y, int w, int min, int max, int value) =>
        new NumericUpDown { Minimum = min, Maximum = max, Value = value, Font = Face(16), ForeColor = Ink }.At(c, x, y, w, 32);

    public static DataGridView Table(Control c, int x, int y, int w, int h, params (string Title, int Size)[] cols)
    {
        var g = new SmoothTable
        {
            Font = Face(14),
            BackgroundColor = White,
            GridColor = Line,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = S(40),
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Paper,
                ForeColor = Muted,
                Font = Face(13, true),
                SelectionBackColor = Paper,
                SelectionForeColor = Muted,
                Padding = new Padding(S(6), 0, 0, 0)
            },
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = White,
                ForeColor = Ink,
                SelectionBackColor = Peach,
                SelectionForeColor = Ink,
                Padding = new Padding(S(6), 0, 0, 0)
            }
        };
        g.RowTemplate.Height = S(44);
        foreach (var (title, width) in cols)
            g.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = title,
                Width = S(Math.Max(50, width)),
                AutoSizeMode = width == 0 ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        return g.At(c, x, y, w, h, All);
    }

    public static TextBox Reading(Control c, int x, int y, int w, int h, AnchorStyles anchor = All)
    {
        var t = new TextBox
        {
            Font = Face(15), ForeColor = Ink, BorderStyle = BorderStyle.None,
            Multiline = true, ScrollBars = ScrollBars.Vertical
        }.At(c, x, y, w, h, anchor);
        t.ReadOnly = true;
        t.BackColor = White;
        t.WordWrap = true;
        t.TabStop = false;
        return t;
    }
    public static string Explain(Question q, string? choice = null)
    {
        if (q.Subjective)
        {
            string text = choice == null ? "" : "\r\n\r\n作答\r\n" + (string.IsNullOrWhiteSpace(choice) ? "未作答" : choice);
            return $"{q.Title}{text}\r\n\r\n参考答案\r\n{q.CorrectAnswer}\r\n\r\n评分要点（10 分）\r\n{q.Explanation}";
        }
        var list = q.Options.Select((s, i) => $"{Letters[i]}.  {s}");
        string reply = choice == null ? "" : $"你的答案  {(choice.Length == 0 ? "未作答" : choice)}      ";
        return $"{q.Title}\r\n\r\n{string.Join("\r\n", list)}\r\n\r\n{reply}正确答案  {q.CorrectAnswer}\r\n解析  {(q.Explanation.Length == 0 ? "暂无解析" : q.Explanation)}";
    }
    public static string Clip(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
    public static string Duration(int seconds) => seconds < 60 ? $"{seconds} 秒" : seconds < 3600 ?
        $"{seconds / 60} 分 {seconds % 60} 秒" : $"{seconds / 3600} 时 {seconds % 3600 / 60} 分";
    public static string Rate(int n, int correct) => n == 0 ? "—" : (100d * correct / n).ToString("0.#", CultureInfo.InvariantCulture) + "%";
    public static void Info(string message) => MessageBox.Show(Form.ActiveForm, message, "AI Study", MessageBoxButtons.OK, MessageBoxIcon.Information);
    public static bool Confirm(string message) => MessageBox.Show(Form.ActiveForm, message, "请确认", MessageBoxButtons.YesNo,
        MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    public static void Try(Action action)
    {
        try { action(); } catch (Exception ex) { Failure(ex); }
    }
    public static void Log(Exception ex)
    {
        try
        {
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "study.log"),
            $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {ex.GetType().Name} {ex.HResult} {ex.StackTrace}\n");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    public static void Failure(Exception ex, bool startup = false)
    {
        Log(ex);
        string message = ex switch
        {
            SqliteException or UnauthorizedAccessException => "无法访问数据库。请检查文件权限和可用空间，关闭占用数据库的程序。如果文件损坏，请从备份恢复。",
            JsonException => "JSON 格式错误，请检查题库文件。",
            ArgumentException or InvalidOperationException or InvalidDataException or IOException => ex.Message,
            _ => "操作没有完成。请重试，或查看程序目录下的 study.log。"
        };
        MessageBox.Show(Form.ActiveForm, message, startup ? "初始化失败 · AI Study" : "操作提示 · AI Study", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
    public static GraphicsPath Round(RectangleF rect, int radius)
    {
        float d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
        var path = new GraphicsPath();
        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
    public static void Box(Graphics g, Color color, float x, float y, float w, float h, int radius = 8)
    {
        if (w <= 0 || h <= 0) return;
        using var brush = new SolidBrush(color);
        using var path = Round(new RectangleF(x, y, w, h), radius);
        g.FillPath(brush, path);
    }

    public static void Write(Graphics g, string text, Font font, Color color, int x, int y, int w, int h, bool center = false, bool right = false)
    {
        TextRenderer.DrawText(g, text, font, new Rectangle(x, y, w, h), color,
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | (center ? TextFormatFlags.HorizontalCenter : right ? TextFormatFlags.Right : TextFormatFlags.Left));
    }
    public static void Symbol(Graphics g, string glyph, int x, int y, int sz, Color color) =>
        Write(g, glyph, Face(sz, false, "Segoe MDL2 Assets"), color, S(x), S(y), S(sz + 6), S(sz + 6), true);
    public static void Bar(Graphics g, float x, float y, float w, int h, double ratio, Color color)
    {
        Box(g, Line, x, y, w, h, h / 2);
        if (ratio > 0) Box(g, color, x, y, (float)(w * Math.Min(1, ratio)), h, h / 2);
    }
}

// Draw outside the native edit area so empty fields keep their outline while showing a placeholder.
internal sealed class FramedInput : TextBox
{
    internal int FramePadding;
    private Control? host;
    private Rectangle outline;

    protected override void OnParentChanged(EventArgs e)
    {
        if (host != null) host.Paint -= DrawFrame;
        base.OnParentChanged(e);
        host = Parent;
        if (host != null) host.Paint += DrawFrame;
        RefreshFrame();
    }

    protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); RefreshFrame(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); RefreshFrame(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); RefreshFrame(); }
    protected override void OnLocationChanged(EventArgs e) { base.OnLocationChanged(e); RefreshFrame(); }
    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); RefreshFrame(); }

    private void RefreshFrame()
    {
        if (host == null || host.IsDisposed || host.Disposing) return;
        if (!outline.IsEmpty) host.Invalidate(outline);
        outline = Rectangle.Inflate(Bounds, S(6), FramePadding);
        host.Invalidate(outline);
    }

    private void DrawFrame(object? sender, PaintEventArgs e)
    {
        if (!Visible || !outline.IntersectsWith(e.ClipRectangle)) return;
        var g = e.Graphics;
        var saved = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var frame = Round(Rectangle.Inflate(outline, -1, -1), S(4));
        using var fill = new SolidBrush(BackColor);
        using var stroke = new Pen(Focused ? Blue : Hex("A3B1C2"), Math.Max(1f, UI.Zoom * (Focused ? 1.6f : 1f)));
        g.FillPath(fill, frame);
        g.DrawPath(stroke, frame);
        g.Restore(saved);
    }
}

internal sealed class SmoothTable : DataGridView
{
    public SmoothTable() { DoubleBuffered = true; }
}

internal class Surface : Panel
{
    internal Color Fill = White;
    internal int Radius = 14;
    internal bool Outline = true;
    internal Action<Graphics, int, int>? Art;
    public Surface() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Color.Transparent; }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 2 || Height < 2) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Round(new Rectangle(0, 0, Width - 1, Height - 1), Math.Max(1, S(Radius)));
        using var brush = new SolidBrush(Fill);
        g.FillPath(brush, path);
        var saved = g.Save();
        g.SetClip(path, CombineMode.Intersect);
        Art?.Invoke(g, U(Width), U(Height));
        g.Restore(saved);
        if (Outline) { using var pen = new Pen(Line); g.DrawPath(pen, path); }
        base.OnPaint(e);
    }
}

// 每次从当前画面开始过渡。按经过时间计算进度，主线程繁忙时不会堆积动画。
internal sealed class Transition : IDisposable
{
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
    private Action<float>? draw;
    private long start;
    private int duration;

    public Transition() => timer.Tick += (_, _) =>
    {
        float t = Math.Clamp((Environment.TickCount64 - start) / (float)duration, 0, 1);
        if (t >= 1) { Finish(); return; }
        draw?.Invoke(1 - (1 - t) * (1 - t) * (1 - t));
    };

    public void Run(int milliseconds, Action<float> frame)
    {
        timer.Stop();
        draw = frame;
        if (milliseconds <= 0 || !SystemInformation.IsMenuAnimationEnabled || SystemInformation.HighContrast)
        {
            Finish();
            return;
        }
        start = Environment.TickCount64;
        duration = milliseconds;
        frame(0);
        timer.Start();
    }
    private void Finish()
    {
        timer.Stop();
        var last = draw;
        draw = null;
        last?.Invoke(1);
    }
    public void Dispose() { timer.Dispose(); draw = null; }
}

internal sealed class ActionButton : Button
{
    private readonly Transition transition = new();
    private bool hover, pressed;
    private float warmth, selection;
    internal bool Primary;
    internal bool Nav;
    internal bool Active { get; private set; }
    internal string Glyph = "";
    internal Color? Tint;
    internal int UnreadCount { get; private set; }

    internal void SetUnread(int count)
    {
        UnreadCount = count;
        AccessibleDescription = count > 0 ? $"未读 {count} 条" : "";
        Invalidate();
    }

    public ActionButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque, true);
    }
    internal void SetSelected(bool value, bool animate = true)
    {
        if (Active == value) return;
        Active = value;
        Animate(animate ? 180 : 0);
    }
    private void Animate(int milliseconds = 130)
    {
        if (IsDisposed || Disposing) return;
        float from = warmth, selected = selection;
        float target = hover && Enabled ? 1 : 0, active = Active ? 1 : 0;
        transition.Run(IsHandleCreated && Visible ? milliseconds : 0, t =>
        {
            warmth = from + (target - from) * t;
            selection = selected + (active - selected) * t;
            Invalidate();
        });
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Animate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Animate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); }
        base.OnMouseDown(e);
    }
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        pressed = false; Invalidate();
        base.OnMouseCaptureChanged(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        pressed = false; Invalidate();
        base.OnMouseUp(e);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) transition.Dispose();
        base.Dispose(disposing);
    }

    private static Color Mix(Color a, Color b, float t) => Color.FromArgb(
        (int)Math.Round(a.R + (b.R - a.R) * t), (int)Math.Round(a.G + (b.G - a.G) * t),
        (int)Math.Round(a.B + (b.B - a.B) * t));

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 8 || Height < 8) return;
        var g = e.Graphics;
        // 圆角外也要绘制父容器底色，防止透明按钮留下黑边。
        g.Clear(Parent is Surface card ? card.Fill : Parent?.BackColor ?? White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float hot = Enabled ? warmth : 0;
        bool down = pressed && hover && Enabled;
        int inset = down ? S(2) : 0;
        int y = down ? S(1) : 0;
        Color fill, fg, border;
        if (Nav)
        {
            fill = Mix(Mix(Navy, Hex("29394B"), hot), Hex("3B414A"), selection);
            fg = Mix(Mix(Hex("D0DAE8"), White, hot), Hex("FFC395"), selection);
            border = Mix(fill, Hex("5E514A"), selection);
        }
        else
        {
            fill = !Enabled ? Hex("EEF1F4") : Primary ? Mix(Hex("BD6132"), Hex("A64C20"), hot)
                : Mix(White, Peach, Math.Max(selection, hot * .7f));
            fg = !Enabled ? Hex("98A1AE") : Tint ?? (Primary ? White : Mix(Ink, Rust, selection));
            border = Primary ? fill : Mix(Hex("D8DFE6"), Orange, Math.Max(hot, selection));
        }
        using var path = Round(new Rectangle(1 + inset, 1 + inset, Width - 3 - 2 * inset, Height - 3 - 2 * inset), S(Nav ? 12 : 9));
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
        using var pen = new Pen(border, Math.Max(1, Zoom));
        g.DrawPath(pen, path);
        if (Nav)
        {
            int shift = S(hot * 4 + selection * 3);
            Write(g, Glyph, Face(18, false, "Segoe MDL2 Assets"), fg, S(14) + shift, y, S(24), Height, true);
            Write(g, Text, Font, fg, S(50) + shift, y, Width - S(82), Height);
            float show = Math.Max(hot * .6f, selection);
            if (show > 0 && UnreadCount == 0)
            {
                float x = Width - S(24 - 4 * show), mid = Height / 2f + y;
                using var arrow = new Pen(Mix(fill, fg, show), Math.Max(1, 1.6f * Zoom)) { LineJoin = LineJoin.Round };
                g.DrawLines(arrow, new PointF[] { new(x, mid - S(4)), new(x + S(4), mid), new(x, mid + S(4)) });
            }
        }
        else Write(g, Text, Font, fg, S(4), y, Width - S(UnreadCount > 0 ? 30 : 8), Height, true);
        if (UnreadCount > 0)
        {
            string count = UnreadCount > 99 ? "99+" : UnreadCount.ToString();
            int h = S(19), w = S(count.Length == 1 ? 19 : count.Length == 2 ? 24 : 30);
            int left = Width - w - S(7), top = Nav ? (Height - h) / 2 : S(5);
            Box(g, Notice, left, top, w, h, h / 2);
            Write(g, count, Face(11, true), White, left, top, w, h, true);
        }
        if (Focused && ShowFocusCues && Width > S(14) && Height > S(14))
        {
            using var focus = Round(Rectangle.Inflate(ClientRectangle, -S(4), -S(4)), S(Nav ? 9 : 6));
            using var outline = new Pen(Nav ? Hex("F0AA76") : fg, Math.Max(1, Zoom)) { DashStyle = DashStyle.Dot };
            g.DrawPath(outline, focus);
        }
    }
}

internal class DialogBase : Form
{
    public DialogBase(string title, int w, int h)
    {
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(S(w), S(h));
        Text = title;
        BackColor = White;
        Font = Face();
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = ShowInTaskbar = ShowIcon = false;
        var cancel = new Button { DialogResult = DialogResult.Cancel, Visible = false };
        Controls.Add(cancel); CancelButton = cancel;
    }
}
