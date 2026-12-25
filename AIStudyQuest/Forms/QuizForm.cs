namespace AIStudyQuest.Forms;

internal sealed class QuizForm : StudyPage
{
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 100 };
    private readonly Label position, clock, meta;
    private readonly Surface progress, body;
    private readonly TextBox question, essay;
    private bool loading;
    private readonly RadioButton[] options = new RadioButton[4];
    private readonly Panel scroll;
    private readonly ActionButton previous, next, handIn;
    private bool submitting, committed, prompting;
    private readonly bool review;
    internal QuizSession Session { get; }

    public QuizForm(MainForm shell, QuizOptions o, List<Question> questions, bool retry) : base(shell)
    {
        review = retry;
        Session = new QuizSession(questions, o.Seconds);
        body = Card(this, 24, 20, 908, 568, All);
        position = LabelAt(body, "", 26, 13, 180, 42, 20, true);
        meta = LabelAt(body, "", 202, 16, 484, 37, 14, false, Muted, Wide);
        clock = LabelAt(body, "", 692, 11, 186, 46, 22, true, Green, RightTop, ContentAlignment.MiddleRight);
        progress = Card(body, 28, 66, 850, 8, Wide, Line);
        progress.Outline = false;
        progress.Art = (g, w, h) => Bar(g, 0, 0, S(w), S(h), (Session.Index + 1d) / questions.Count, Orange);
        question = Reading(body, 30, 101, 848, 103, Wide); question.Font = Face(18, true);
        scroll = new Panel { AutoScroll = true, BackColor = White }.At(body, 28, 217, 852, 255, All);
        for (int i = 0; i < 4; i++)
        {
            var option = new RadioButton
            {
                Font = Face(16),
                ForeColor = Ink,
                BackColor = Paper,
                Cursor = Cursors.Hand,
                Padding = new Padding(S(15), S(6), S(12), S(6)),
                AutoCheck = false,
                UseMnemonic = false,
                AutoSize = false
            };
            int index = i;
            option.Click += (_, _) => { if (Session.Choose(index)) ShowChoice(); else UpdateTime(); };
            options[i] = option;
            scroll.Controls.Add(option);
        }
        essay = Input(body, 30, 218, 846,  "在这里输入你的回答（最多 4000 字）。提交后由管理员批改，可使用 AI 辅助。", 252, All, true);
        essay.MaxLength = 4000;
        essay.Font = Face(17);
        essay.TextChanged += (_, _) =>
        {
            if (loading) return;
            if (Session.WriteText(essay.Text)) ShowChoice();
            else UpdateTime();
        };
        previous = Btn(body, "上一题", 26, 501, 116, 42, () => Navigate(-1), false, Foot);
        handIn = Btn(body, "提前交卷", 605, 501, 126, 42, () => Submit(false), false, End);
        next = Btn(body, "下一题", 746, 501, 134, 42, () =>
        {
            if (Session.Finished || Session.Index == questions.Count - 1) Submit(false); else Navigate(1);
        }, true, End);
        scroll.SizeChanged += (_, _) => ArrangeOptions();
        timer.Tick += (_, _) => UpdateTime();
        ShowQuestion();
    }
    public override void EnterPage() => timer.Start();
    private void ArrangeOptions()
    {
        if (options[3] == null) return;
        scroll.SuspendLayout();
        scroll.AutoScrollPosition = Point.Empty;
        int width = scroll.Width - S(24), y = 0;
        foreach (var option in options)
        {
            int height = TextRenderer.MeasureText(option.Text, option.Font, new Size(Math.Max(S(100), width - S(80)), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl).Height;
            int h = Math.Max(S(53), height + S(25));
            option.SetBounds(0, y, width, h); y += h + S(10);
        }
        scroll.ResumeLayout();
    }
    private void ShowQuestion()
    {
        var q = Session.Questions[Session.Index];
        position.Text = $"第 {Session.Index + 1} / {Session.Questions.Count} 题";
        progress.Invalidate();
        question.Text = q.Title; question.Select(0, 0); question.ScrollToCaret();
        for (int i = 0; i < 4; i++)
        {
            options[i].Text = $"  {Letters[i]}.   {q.Options[i]}";
            options[i].Enabled = !Session.Expired;
        }
        scroll.Visible = !q.Subjective;
        essay.Visible = q.Subjective;
        loading = true;
        essay.Text = q.Subjective ? Session.Choice : "";
        essay.ReadOnly = Session.Expired;
        loading = false;
        if (q.Subjective) essay.Focus();
        previous.Enabled = Session.Index > 0;
        handIn.Visible = Session.Index != Session.Questions.Count - 1;
        next.Text = handIn.Visible ? "下一题" : "交卷";
        if (!q.Subjective) ArrangeOptions();
        ShowChoice(); ShowClock();
    }
    private void ShowChoice()
    {
        var q = Session.Questions[Session.Index];
        meta.Text = $"{(review ? "重练 " + q.Kind : q.Kind)}    /    {q.KnowledgePoint}    /    {Difficulties[q.Difficulty - 1]}        已答 {Session.Answered} 题";
        for (int i = 0; i < 4; i++)
        {
            bool chosen = Session.Choice == Letters[i];
            options[i].Checked = chosen; options[i].BackColor = chosen ? Mint : Paper; options[i].ForeColor = chosen ? Green : Ink;
        }
    }
    private void ShowClock()
    {
        int left = Session.Remaining;
        clock.Text = Session.Expired ? "已超时" : $"剩余  {left / 60:00}:{left % 60:00}";
        clock.ForeColor = left <= 10 ? Red : Green;
    }
    private void UpdateTime()
    {
        if (submitting || prompting || IsDisposed) return;
        if (Session.Tick())
        {
            if (Session.Finished) { Submit(true); return; }
            ShowQuestion();
        }
        else ShowClock();
    }
    private void Navigate(int delta)
    {
        if (Session.Move(delta)) ShowQuestion(); else UpdateTime();
    }
    private bool Ask(string text)
    {
        prompting = true;
        try { return Confirm(text); }
        finally { prompting = false; }
    }
    private void Submit(bool automatic)
    {
        if (submitting || committed) return;
        string prompt = Session.Questions.Any(q => q.Subjective) ? "主观题将由管理员批改，可使用 AI 辅助。确认交卷吗？" : "确认交卷并计分吗？";
        if (!automatic && !Ask($"本场共 {Session.Questions.Count} 题，还有 {Session.Questions.Count - Session.Answered} 题未作答。\n{prompt}"))
        { UpdateTime(); return; }
        submitting = true; timer.Stop(); next.Enabled = handIn.Enabled = false;
        try
        {
            var result = App.Quizzes.Submit(Session.Id, Session.Answers(), review);
            committed = true; Shell.Go(7, result: result);
        }
        catch (Exception ex)
        {
            Failure(ex); submitting = false;
            next.Enabled = handIn.Enabled = true;
            if (Session.Finished)
            {
                previous.Enabled = false; essay.ReadOnly = true; foreach (var item in options) item.Enabled = false;
                next.Text = "重试交卷";
            }
            else timer.Start();
        }
    }
    public override bool CanLeave() => committed || (!submitting && Ask("本场还未交卷，离开将丢弃本场作答。确定离开吗？"));
    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
}
