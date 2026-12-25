namespace AIStudyQuest.Forms;

internal sealed class QuizResultForm : StudyPage
{
    private readonly System.Windows.Forms.Timer animation = new() { Interval = 24 };
    public QuizResultForm(MainForm shell, QuizResult result) : base(shell)
    {
        var p = result.Profile;
        var head = Card(this, 24, 20, 908, 126, Wide, Hex("E6F3EE")); head.Outline = false;
        LabelAt(head, result.Pending > 0 ? "待批改" : $"{result.Score} 分", 24, 16, 176, 61, 35, true, Green);
        LabelAt(head, result.Pending > 0 ? $"{result.Pending} 道主观题待批" : $"答对 {result.Correct} / {result.Details.Count} 题", 26, 75, 175, 30, 15, false, Green);
        LabelAt(head, $"+{result.EarnedXP} XP     ·     Lv. {p.Level} {(p.Level > result.OldLevel ? "  等级提升！" : "")}", 211, 17, 388, 36, 20, true, Ink);
        LabelAt(head, result.Unlocked.Count > 0 ? "新成就   " + string.Join("、", result.Unlocked) :
            $"本场用时 {Duration(result.Details.Sum(x => x.Answer.Seconds))}，连续学习 {p.StudyDays} 天", 211, 60, 433, 41, 14, false, Green);
        int percent = 0;
        head.Art = (g, w, h) => Bar(g, S(215), S(55), S(367), S(5), percent / 100d, Green);
        animation.Tick += (_, _) => { percent = Math.Min(p.Progress, percent + 3); head.Invalidate(); if (percent >= p.Progress) animation.Stop(); };
        animation.Start();
        Btn(head, "返回首页", 638, 41, 115, 43, () => Shell.Go(0), false, RightTop);
        Btn(head, "错题复习", 765, 41, 119, 43, () => Shell.Go(3), true, RightTop);
        var body = Card(this, 24, 164, 908, 424, All);
        LabelAt(body, "逐题回顾", 19, 12, 187, 39, 18, true);
        LabelAt(body, result.Pending > 0 ? "批改后请到“" + (App.Admin ? "审批与批改" : "申请与成绩") + "”查看总分和评语。" : "选择一行查看作答与解析", 201, 13, 630, 37, 14, false, Muted);
        var table = Table(body, 18, 64, 403, 339, ("题号", 66), ("选择", 70), ("答案", 70), ("结果", 91), ("XP", 0));
        table.Anchor = AnchorStyles.Top | Foot;
        var detail = Reading(body, 451, 70, 433, 329);
        table.SelectionChanged += (_, _) =>
        {
            if (table.CurrentRow?.Tag is QuizRecord r)
                detail.Text = Explain(r.Answer.Question, r.Answer.Choice) + $"\r\n\r\n本题用时  {r.Answer.Seconds} 秒";
        };
        int select = 0;
        foreach (var r in result.Details)
        {
            string choice = r.Answer.Choice;
            int row = table.Rows.Add(table.Rows.Count + 1, r.Pending ? "简答" : choice == "" ? "—" : choice, r.Pending ? "—" : r.Answer.Question.CorrectAnswer,
                r.Pending ? "待批改" : r.IsCorrect ? "正确" : choice == "" ? "未答" : "错误", r.Pending ? "—" : "+" + r.XP);
            table.Rows[row].Tag = r; table.Rows[row].Cells[3].Style.ForeColor = r.Pending ? Rust : r.IsCorrect ? Green : Red;
        }
        select = Math.Max(0, result.Details.FindIndex(x => !x.IsCorrect));
        table.CurrentCell = table.Rows[select].Cells[0];
        var item = result.Details[select].Answer;
        detail.Text = Explain(item.Question, item.Choice) + $"\r\n\r\n本题用时  {item.Seconds} 秒";
    }
    protected override void Dispose(bool disposing) { if (disposing) animation.Dispose(); base.Dispose(disposing); }
}
