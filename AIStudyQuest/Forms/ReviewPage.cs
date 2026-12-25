namespace AIStudyQuest.Forms;

internal sealed class ReviewPage : StudyPage
{
    private readonly DataGridView table;
    private readonly ComboBox filter;
    private readonly ActionButton applications, papers, open, revise;
    private readonly Label hint;
    private bool grading;

    internal ReviewPage(MainForm shell) : base(shell)
    {
        var body = Card(this, 24, 20, 908, 568, All);
        applications = Btn(body, "加题申请", 18, 18, 139, 40, () => LoadRows(false));
        papers = Btn(body, App.Admin ? "主观题批改" : "主观题成绩", 168, 18, 142, 40, () => LoadRows(true));
        filter = Pick(body, 603, 24, 150, ["全部记录", "待处理", "已处理", "仅看未读"], 0, false, RightTop);
        Btn(body, "刷新", 765, 18, 123, 40, () => LoadRows(grading), false, RightTop);
        hint = LabelAt(body, "", 18, 65, 868, 44, 14, false, Muted, Wide);
        table = Table(body, 18, 117, 870, 362, ("时间", 144), ("账号", 107), ("题目", 0), ("状态", 108), ("总分", 85));
        table.Columns[0].DefaultCellStyle.Padding = new Padding(S(24), 0, 0, 0);
        table.Columns[0].HeaderCell.Style.Padding = new Padding(S(24), 0, 0, 0);
        table.RowPostPaint += PaintIndicators;
        open = Btn(body, "查看详情", 714, 500, 174, 43, Inspect, true, End);
        revise = Btn(body, "修改申请", 553, 500, 147, 43, () =>
        {
            if (table.CurrentRow?.Tag is Proposal { Approved: null } p && EditRequest(this, p))
                LoadRows(false, p.Id);
        }, false, End);
        LabelAt(body, "红点表示未读，淡红底表示待处理。双击可查看详情。", 18, 498, 524, 43, 14, false, Muted, Foot);
        table.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Try(Inspect); };
        table.CurrentCellChanged += (_, _) => revise.Enabled = table.CurrentRow?.Tag is Proposal { Approved: null };
        filter.SelectedIndexChanged += (_, _) => Try(() => LoadRows(grading));
        LoadRows(null);
    }

    private void PaintIndicators(object? sender, DataGridViewRowPostPaintEventArgs e)
    {
        var row = table.Rows[e.RowIndex];
        var bounds = e.RowBounds;
        if (row.Selected)
        {
            using var accent = new SolidBrush(Blue);
            e.Graphics.FillRectangle(accent, bounds.Left, bounds.Top + S(5), S(3), bounds.Height - S(10));
        }
        if (row.Tag is Proposal { Unread: true } or Submission { Unread: true })
        {
            var saved = e.Graphics.Save();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var dot = new SolidBrush(Notice);
            e.Graphics.FillEllipse(dot, bounds.Left + S(11), bounds.Top + (bounds.Height - S(8)) / 2, S(8), S(8));
            e.Graphics.Restore(saved);
        }
    }

    private ReviewCounts UpdateCounts()
    {
        var counts = Shell.UpdatePending();
        applications.SetUnread(counts.Applications);
        papers.SetUnread(counts.Papers);
        return counts;
    }

    private void LoadRows(bool? grades, int? keepId = null)
    {
        var counts = UpdateCounts();
        grading = grades ?? (counts.Applications == 0 && (counts.Papers > 0 || counts.OnlyPapers));
        applications.SetSelected(!grading);
        papers.SetSelected(grading);
        open.Text = !App.Admin ? "查看详情" : grading ? "查看 / 批改" : "查看 / 审批";
        revise.Visible = !App.Admin && !grading;
        int top = keepId.HasValue ? table.FirstDisplayedScrollingRowIndex : 0;
        int focus = 0;
        table.Rows.Clear();
        table.Columns[4].HeaderText = grading ? "整场分" : "题型";
        void Add(object item, int id, DateTime time, string user, string title, bool pending, bool unread, string status, string last, Color color)
        {
            if (filter.SelectedIndex == 1 && !pending || filter.SelectedIndex == 2 && pending ||
                filter.SelectedIndex == 3 && !unread) return;
            int i = table.Rows.Add(time.ToString("MM-dd HH:mm"), user, title, status, last);
            if (id == keepId) focus = i;
            var row = table.Rows[i];
            row.Tag = item;
            var style = row.DefaultCellStyle;
            style.SelectionBackColor = style.BackColor = pending ? Waiting : White;
            row.Cells[0].ToolTipText = unread ? "未读消息" : "";
            var state = row.Cells[3].Style;
            state.Font = Face(14, true);
            state.SelectionForeColor = state.ForeColor = color;
        }
        if (grading)
        {
            foreach (var p in App.Reviews.Papers())
                Add(p, p.Id, p.Time, p.User, p.Question.Title, p.Points == null, p.Unread,
                    p.Points == null ? "待批改" : p.Points + " / 10", p.Score?.ToString() ?? "待定",
                    p.Points == null ? Rose : p.Points >= ReviewService.Pass ? Green : Blue);
            hint.Text = "主观题 6 分达标。整场全部批完后，按各题实际得分折算为百分制。";
        }
        else
        {
            foreach (var a in App.Reviews.Applications())
                Add(a, a.Id, a.Submitted, a.User, a.Question.Title, a.Approved == null, a.Unread,
                    a.Approved == null ? "待审批" : a.Approved.Value ? "已通过" : "已退回", a.Question.Kind,
                    a.Approved == true ? Green : Rose);
            hint.Text = App.Admin ? "请核对题意和参考答案。通过的题目会立即加入共享题库。" :
                "待审批时可以修改原申请。被退回后，可在详情中修改并重新申请。";
        }
        open.Enabled = table.Rows.Count > 0;
        if (!open.Enabled) hint.Text = filter.SelectedIndex == 3 ? "本栏消息已全部读完。" : "当前没有符合条件的记录。";
        if (open.Enabled)
        {
            table.CurrentCell = table.Rows[focus].Cells[2];
            if (top > 0 && top <= focus && top < table.Rows.Count) table.FirstDisplayedScrollingRowIndex = top;
        }
        revise.Enabled = table.CurrentRow?.Tag is Proposal { Approved: null };
    }

    private bool EditRequest(Control owner, Proposal proposal)
    {
        bool pending = proposal.Approved == null;
        using var editor = new QuestionDialog(proposal.Question, App.Bank.Topics(), true, pending);
        if (editor.ShowDialog(owner) != DialogResult.OK) return false;
        if (pending)
        {
            if (editor.Value == proposal.Question) return false;
            App.Reviews.Revise(proposal, editor.Value);
        }
        else App.Reviews.Apply([editor.Value]);
        return true;
    }

    private void Inspect()
    {
        if (table.CurrentRow is not { } row) return;
        if (row.Tag is Proposal proposal)
        {
            using var d = new DialogBase("加题申请 · " + proposal.User, 754, 599);
            LabelAt(d, $"{proposal.Question.Kind}    /    {proposal.Question.KnowledgePoint}    /    {Difficulties[proposal.Question.Difficulty-1]}", 24, 12, 704, 40, 18, true, Green);
            Reading(d, 26, 61, 702, 287).Text = Explain(proposal.Question);
            bool edit = App.Admin && proposal.Approved == null;
            LabelAt(d, edit ? "审批意见（退回时必填）" : "审批意见", 24, 364, 460, 30, 15, true);
            LabelAt(d, proposal.Approved switch { true => "已通过", false => "已退回", _ => "待审批" },
                506, 364, 220, 30, 15, true, proposal.Approved == true ? Green : Rose, RightTop, ContentAlignment.MiddleRight);
            var comment = Input(d, 26, 403, 702, "", 93, Wide, true);
            comment.MaxLength = 500;
            comment.ReadOnly = !edit;
            comment.Text = edit ? "" : proposal.Comment.Length > 0 ? proposal.Comment : proposal.Approved == null ? "等待管理员审批" : "已通过";
            void Decide(bool accept)
            {
                if (!Confirm(accept ? "确认通过并写入共享题库？" : "确认退回给申请人？")) return;
                App.Reviews.Decide(proposal, accept, comment.Text);
                d.DialogResult = DialogResult.OK;
            }
            if (edit)
            {
                Btn(d, "退回", 450, 528, 122, 43, () => Decide(false)).Tint = Red;
                Btn(d, "通过并入库", 585, 528, 143, 43, () => Decide(true), true);
            }
            else if (!App.Admin && proposal.Approved != true && proposal.User == App.User.Username)
                Btn(d, proposal.Approved == null ? "修改申请" : "修改后重新申请", 527, 528, 201, 43, () =>
                {
                    if (EditRequest(d, proposal)) d.DialogResult = DialogResult.OK;
                }, true);
            Btn(d, "关闭", 26, 528, 108, 43, d.Close);
            if (proposal.Unread)
            {
                App.Reviews.MarkRead(proposal);
                row.Tag = proposal with { Unread = false };
                UpdateCounts();
                table.InvalidateRow(row.Index);
            }
            d.ShowDialog(this);
            LoadRows(false, proposal.Id);
        }
        else if (row.Tag is Submission paper)
        {
            using var d = new GradeDialog(App, paper);
            if (paper.Unread)
            {
                App.Reviews.MarkRead(paper);
                row.Tag = paper with { Unread = false };
                UpdateCounts();
                table.InvalidateRow(row.Index);
            }
            d.ShowDialog(this);
            LoadRows(true, paper.Id);
        }
    }
}

internal sealed class GradeDialog : DialogBase
{
    private readonly StudyApp app;
    private readonly Submission paper;
    private readonly TextBox advice, feedback;
    private readonly NumericUpDown points;
    private readonly ActionButton suggest, submit;
    private CancellationTokenSource? active;

    internal GradeDialog(StudyApp app, Submission paper) : base("主观题 · " + paper.User, 968, 619)
    {
        this.app = app;
        this.paper = paper;
        bool edit = app.Admin && paper.Points == null;
        LabelAt(this, paper.Question.KnowledgePoint + "    /    " + paper.Time.ToString("yyyy-MM-dd HH:mm"), 24, 15, 634, 38, 18, true, Green);
        LabelAt(this, paper.Points == null ? "待批改" : $"本题 {paper.Points} / 10    整场 {paper.Score?.ToString() ?? "待定"}",
            648, 15, 291, 38, 17, true, paper.Points == null ? Rose : paper.Points >= ReviewService.Pass ? Green : Blue, RightTop, ContentAlignment.MiddleRight);
        Reading(this, 26, 67, 915, 85, Wide).Text = paper.Question.Title;
        LabelAt(this, "提交的回答", 24, 160, 450, 31, 16, true);
        LabelAt(this, "参考答案与评分要点", 505, 160, 430, 31, 16, true);
        Reading(this, 26, 201, 440, 137).Text = string.IsNullOrWhiteSpace(paper.Text) ? "未作答" : paper.Text;
        Reading(this, 507, 201, 434, 137).Text = paper.Question.CorrectAnswer + "\r\n\r\n" + paper.Question.Explanation;
        LabelAt(this, app.Admin ? "AI 建议（仅供参考）" : "成绩说明", 24, 349, 450, 37, 16, true);
        advice = Reading(this, 26, 395, 441, 125);
        advice.Text = !app.Admin ? "每题 10 分，6 分达标。管理员确认后才会更新成绩和错题记录。"
            : paper.Suggested.HasValue ? $"{paper.Suggested} 分  {paper.Suggestion}"
            : edit ? "点击“获取 AI 建议”后将把题干、参考答案、评分要点和本次回答发送给已配置的接口。请先确认资料可发送。断网时可直接人工评分。"
            : "本题由管理员独立评分。";
        LabelAt(this, "管理员评语", 505, 349, 170, 37, 16, true);
        if (edit || paper.Points.HasValue) LabelAt(this, "得分（0～10）", 706, 349, 126, 37, 14, true);
        points = Number(this, 842, 354, 98, 0, 10, paper.Points ?? paper.Suggested ?? 0);
        points.Enabled = edit;
        points.Visible = edit || paper.Points.HasValue;
        feedback = Input(this, 507, 395, 434, "请填写评语，并确认上方分数。", 125, Wide, true);
        feedback.MaxLength = 1000;
        feedback.ReadOnly = !edit;
        feedback.Text = edit ? paper.Suggestion : paper.Points.HasValue ? paper.Comment : "等待管理员确认。";
        suggest = Btn(this, app.AiSettings.Ready ? "获取 AI 建议" : "先配置 AI 接口", 26, 551, 175, 42, () => _ = Request());
        suggest.Visible = edit;
        submit = Btn(this, "确认成绩", 788, 551, 153, 42, () =>
        {
            if (string.IsNullOrWhiteSpace(feedback.Text)) throw new ArgumentException("请确认分数并填写评语。");
            if (!Confirm($"确认记为 {points.Value} / 10 分？提交后将更新用户的成绩、经验和错题记录。")) return;
            app.Reviews.Confirm(paper.Id, (int)points.Value, feedback.Text);
            DialogResult = DialogResult.OK;
        }, true);
        submit.Visible = edit;
        Btn(this, "关闭", 650, 551, 124, 42, Close);
        FormClosing += (_, _) => active?.Cancel();
    }

    private async Task Request()
    {
        if (active != null) { active.Cancel(); return; }
        if (!app.AiSettings.Ready) { Info("请在左侧“AI 出题”中打开“接口设置”，配置后再来批改。也可直接填写分数与评语。"); return; }
        if (!Confirm("将向配置的 AI 服务发送本题、参考答案、评分要点与学生回答，返回的建议会填入当前评分栏。继续吗？")) return;
        using var cts = new CancellationTokenSource();
        active = cts;
        suggest.Text = "取消请求";
        submit.Enabled = feedback.Enabled = points.Enabled = false;
        advice.Text = "正在获取评分建议…";
        try
        {
            var result = await app.Reviews.SuggestAsync(paper.Id, new AiQuestionService(app.AiSettings), cts.Token);
            if (IsDisposed || cts.IsCancellationRequested) return;
            advice.Text = $"{result.Points} 分  {result.Feedback}";
            points.Value = result.Points;
            feedback.Text = result.Feedback;
        }
        catch (Exception e)
        {
            if (!IsDisposed) advice.Text = cts.IsCancellationRequested ? "已取消。" :
                (e is InvalidDataException or InvalidOperationException or ArgumentException ? e.Message : "接口不可用或响应格式有误。") + " 可手动评分。";
        }
        finally
        {
            active = null;
            if (!IsDisposed)
            {
                suggest.Text = "重新获取建议";
                submit.Enabled = feedback.Enabled = points.Enabled = true;
            }
        }
    }
}
