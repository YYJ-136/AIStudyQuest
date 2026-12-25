namespace AIStudyQuest.Forms;

internal sealed class WrongQuestionForm : StudyPage
{
    private readonly ComboBox mode, topic;
    private readonly DataGridView table;
    private readonly Label summary, empty, priority;
    private readonly ActionButton mark, start, one;
    private List<ReviewItem> items = [];
    private bool Mastered => mode.SelectedIndex == 1;
    private ReviewItem? Selected => table.CurrentRow?.Tag as ReviewItem;

    public WrongQuestionForm(MainForm shell) : base(shell)
    {
        var body = Card(this, 24, 20, 908, 568, All);
        summary = LabelAt(body, "", 18, 11, 482, 43, 19, true);
        mode = Pick(body, 20, 70, 132, ["待复习", "已掌握"]);
        topic = Pick(body, 165, 70, 191, ["全部知识点", .. App.Bank.Topics()]);
        LabelAt(body, "优先级  P = 3W + 2R + M", 372, 65, 312, 36, 14, true, Green);
        start = Btn(body, "按优先级重练", 712, 39, 173, 44, () => Practice(false), true, RightTop);
        table = Table(body, 18, 118, 872, 312, ("优先级", 78), ("题干", 0), ("知识点", 126), ("错次", 61),
            ("最近答错", 124), ("最近复习", 124));
        empty = LabelAt(body, "", 39, 207, 824, 74, 16, false, Muted, Wide, ContentAlignment.MiddleCenter); empty.BringToFront();
        priority = LabelAt(body, "", 19, 437, 861, 47, 14, false, Muted, Foot | AnchorStyles.Right);
        Btn(body, "查看解析", 20, 505, 122, 41, Detail, false, Foot);
        mark = Btn(body, "标为已掌握", 154, 505, 134, 41, () =>
        {
            if (Selected is not { } x) return;
            App.Errors.Mark(x.Wrong.Question.Id, !Mastered); Reload();
        }, false, Foot);
        one = Btn(body, "重练选中题", 747, 505, 138, 41, () => Practice(true), false, End);
        table.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Try(Detail); };
        table.SelectionChanged += (_, _) => ShowReason();
        mode.SelectedIndexChanged += (_, _) => Try(Reload); topic.SelectedIndexChanged += (_, _) => Try(Reload);
        Reload();
    }
    private void Reload()
    {
        items = App.Errors.Queue(Mastered).Where(x => topic.SelectedIndex == 0 || x.Wrong.Question.KnowledgePoint == topic.Text).ToList();
        summary.Text = $"{mode.Text}  /  {items.Count} 道题";
        table.Rows.Clear();
        foreach (var x in items)
        {
            var w = x.Wrong;
            int i = table.Rows.Add(Mastered ? "—" : x.Priority, w.Question.Title, w.Question.KnowledgePoint, w.WrongCount,
                w.LastWrongAt.ToString("MM-dd HH:mm"), w.LastReviewedAt?.ToString("MM-dd HH:mm") ?? "未复习");
            table.Rows[i].Tag = x; table.Rows[i].Cells[0].Style.ForeColor = Rust;
        }
        mark.Text = Mastered ? "移回待复习" : "标为已掌握";
        empty.Visible = items.Count == 0;
        empty.Text = Mastered ? "还没有标记为已掌握的题目。" : "当前没有待复习的错题，可以去闯关答题。";
        start.Enabled = one.Enabled = items.Count > 0 && !Mastered;
        mark.Enabled = items.Count > 0;
        ShowReason();
    }
    private void ShowReason()
    {
        if (Selected is not { } x) { priority.Text = ""; return; }
        var w = x.Wrong;
        priority.Text = Mastered ? "已掌握的题不会进入复习队列。再次答错会重新加入。" :
            $"累计错 {w.WrongCount} 次 (W)      最近答错 {(w.LastAttemptWrong ? 1 : 0)} (R)      逾期或未复习 {(x.Overdue ? 1 : 0)} (M)      优先级 {x.Priority}      ·      答对后可手动标为已掌握";
    }
    private void Detail()
    {
        if (Selected is not { } x) { Info("请先选择一道错题。"); return; }
        var w = x.Wrong;
        using var d = new DetailDialog(w.Question, w.LastWrongAnswer, $"上方显示最近一次未达标的作答及当前题面。\r\n最近作答  {w.LastAttemptAt:yyyy-MM-dd HH:mm:ss}   {(w.LastAttemptWrong ? "答错或未答" : "答对")}\r\n最近复习  {w.LastReviewedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "未复习"}");
        d.ShowDialog(this);
    }
    private void Practice(bool selected)
    {
        List<Question> questions = selected && Selected is { } x ? [x.Wrong.Question] : items.Select(i => i.Wrong.Question).ToList();
        if (questions.Count > 0) Shell.Go(2, new QuizOptions(Count: Math.Min(10, questions.Count)), questions);
    }
}
