namespace AIStudyQuest.Forms;

internal sealed class MainForm : Form
{
    internal readonly StudyApp App;
    internal bool SwitchAccount { get; private set; }
    private readonly ActionButton reviews;
    private readonly Panel host;
    private readonly Surface marker;
    private readonly Transition navigation = new();
    private int currentPage = -1;
    private readonly ActionButton[] nav = new ActionButton[6];
    private readonly Label title, sub, account;
    private readonly Surface level;
    private readonly string[] titles = ["学习首页", "题库管理", "闯关答题", "我的错题", "学习报告", "AI 出题"];
    private readonly string[] glyphs = ["\uE80F", "\uE8F1", "\uE7FC", "\uE70B", "\uE9D2", "\uE945"];
    internal StudyPage? Current { get; private set; }

    public MainForm(StudyApp app)
    {
        App = app;
        AutoScaleMode = AutoScaleMode.None;
        Text = "AI Study Quest  ·  AI 学习闯关与个性化错题分析系统" + (app.Demo ? "  [演示库]" : "");
        using var iconStream = typeof(MainForm).Assembly.GetManifestResourceStream("AIStudyQuest.Assets.app.ico")!;
        Icon = new Icon(iconStream, new Size(64, 64));
        BackColor = Paper; Font = Face(); DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(S(1160), S(680)); MinimumSize = Size;
        var sidebar = new Panel { BackColor = Navy }.At(this, 0, 0, 204, 680, AnchorStyles.Top | Foot);
        sidebar.Paint += (_, e) =>
        {
            if (Icon != null) e.Graphics.DrawIcon(Icon, new Rectangle(S(18), S(19), S(48), S(48)));
            using var pen = new Pen(Hex("364050"));
            e.Graphics.DrawLine(pen, S(18), S(89), S(186), S(89));
            e.Graphics.DrawLine(pen, S(18), sidebar.Height - S(100), S(186), sidebar.Height - S(100));
        };
        LabelAt(sidebar, "AI Study", 72, 18, 122, 30, 22, true, White);
        LabelAt(sidebar, "学习闯关系统", 74, 49, 118, 19, 12, false, Hex("B7C2D0"));
        LabelAt(sidebar, "学习空间", 29, 107, 130, 25, 12, true, Hex("8E9DB2"));
        marker = Card(sidebar, 8, 155, 4, 26, fill: Hex("FFB27A"));
        marker.Outline = false;
        for (int i = 0; i < nav.Length; i++)
        {
            int index = i;
            var button = Btn(sidebar, titles[i], 18, 145 + i * 54, 172, 46, () =>
            {
                // 重复点击当前栏目时保留筛选、时限和未入库的候选题。
                if (currentPage != index) Go(index);
            });
            button.Nav = true; button.Glyph = glyphs[i]; button.Font = Face(15, true); nav[i] = button;
        }
        reviews = Btn(sidebar, "", 18, 480, 172, 42, () => Go(8));
        reviews.Nav = true;
        reviews.Glyph = "\uE9D5";
        Btn(sidebar, "切换账号", 22, 535, 160, 34, () => { SwitchAccount = true; Close(); });
        account = LabelAt(sidebar, "", 22, 596, 177, 28, 14, true, White, Foot);
        LabelAt(sidebar, app.Demo ? "演示数据库     v2.0.1" : "本地数据库     v2.0.1", 25, 626, 165, 28, 13, false,
            app.Demo ? Hex("FFBC8B") : Hex("A9B8CC"), Foot);
        var header = new Panel { BackColor = White }.At(this, 204, 0, 956, 70, Wide);
        header.Paint += (_, e) => { using var pen = new Pen(Line); e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1); };
        title = LabelAt(header, "", 26, 8, 202, 52, 22, true);
        sub = LabelAt(header, "", 232, 14, 380, 40, 13, false, Muted);
        level = Card(header, 634, 12, 298, 46, RightTop);
        level.Outline = false;
        host = new Panel { BackColor = Paper }.At(this, 204, 70, 956, 610, All);
        Go(0);
    }

    internal void Go(int page, QuizOptions? options = null, List<Question>? review = null, QuizResult? result = null,
        bool import = false, bool retry = false)
    {
        if (Current?.CanLeave() == false) return;
        StudyPage next = page switch
        {
            0 => new DashboardForm(this),
            1 => new QuestionManageForm(this),
            2 => new QuizSetupForm(this, options, review),
            3 => new WrongQuestionForm(this),
            4 => new LearningReportForm(this),
            5 => new AiGeneratorForm(this),
            6 => new QuizForm(this, options!, review!, retry),
            7 => new QuizResultForm(this, result!),
            8 => new ReviewPage(this),
            _ => throw new ArgumentOutOfRangeException(nameof(page))
        };
        int section = page >= 6 ? 2 : page;
        var p = result?.Profile ?? App.Stats.Profile();
        string reviewTitle = App.Admin ? "审批与批改" : "申请与成绩";
        if (page != 8) UpdatePending();
        title.Text = page == 8 ? reviewTitle : page == 7 ? "闯关结算" : titles[section];
        account.Text = (App.Admin ? "管理员  " : "用户  ") + Clip(App.User.Username, 8);
        level.Art = (g, w, h) =>
        {
            Box(g, Peach, 0, S(7), S(65), S(32), S(15));
            Write(g, $"Lv. {p.Level}", Face(14, true), Rust, 0, 0, S(65), S(h), true);
            Bar(g, S(78), S(19), S(106), S(8), p.Progress / 100d, Orange);
            Write(g, $"{p.Progress} / 100 XP", Face(14, true), Ink, S(190), 0, S(107), S(h), false, true);
        };
        level.Invalidate();
        bool animate = Visible && currentPage >= 0 && currentPage != page;
        currentPage = page;
        for (int i = 0; i < nav.Length; i++) nav[i].SetSelected(page != 8 && i == section, animate);
        reviews.SetSelected(page == 8, animate);
        var active = page == 8 ? reviews : nav[section];
        if (nav.Any(button => button.Focused)) active.Focus();
        int from = marker.Top;
        int target = active.Top + (active.Height - marker.Height) / 2;
        // 计时答题直接显示，避免进场动画占用答题时间。
        int offset = page == 6 || import ? 0 : S(14);
        host.SuspendLayout();
        Current?.Dispose();
        Current = next;
        next.Dock = DockStyle.Fill;
        host.Controls.Add(next);
        host.ResumeLayout(true);
        navigation.Run(animate ? 200 : 0, t =>
        {
            marker.Top = from + (int)Math.Round((target - from) * t);
            host.Top = S(70) + (int)Math.Round(offset * (1 - t));
        });
        next.EnterPage();
        if (import && next is AiGeneratorForm ai) ai.LoadFile();
    }

    internal ReviewCounts UpdatePending()
    {
        var counts = App.Reviews.Counts();
        reviews.Text = App.Admin ? "审批与批改" : "申请与成绩";
        reviews.SetUnread(counts.Unread);
        sub.Text = counts.Pending + counts.Unread > 0
            ? $"{reviews.Text}    ·    未读 {counts.Unread} 条    ·    {(App.Admin ? "待处理" : "等待处理")} {counts.Pending} 项" :
            DateTime.Now.ToString("yyyy 年 M 月 d 日    dddd", CultureInfo.GetCultureInfo("zh-CN"));
        return counts;
    }

    internal void Play(QuizOptions options, List<Question> questions, bool review)
    {
        Go(6, options, questions, retry: review);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) navigation.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && Current?.CanLeave() == false) e.Cancel = true;
        base.OnFormClosing(e);
        if (e.Cancel) SwitchAccount = false;
    }
}
internal abstract class StudyPage : UserControl
{
    protected readonly MainForm Shell;
    protected StudyApp App => Shell.App;
    protected StudyPage(MainForm shell)
    {
        Shell = shell;
        AutoScaleMode = AutoScaleMode.None;
        Size = new Size(S(956), S(610)); Font = Face(); BackColor = Paper; DoubleBuffered = true;
    }
    public virtual bool CanLeave() => true;
    public virtual void EnterPage() { }
}
