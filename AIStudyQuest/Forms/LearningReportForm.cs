namespace AIStudyQuest.Forms;

internal sealed class LearningReportForm : StudyPage
{
    public LearningReportForm(MainForm shell) : base(shell)
    {
        var r = App.Stats.Get(14);
        var t = r.Totals; var p = r.Profile;
        var header = Card(this, 24, 19, 908, 89, Wide);
        LabelAt(header, $"学习 {t.Days} 天    ·    完成 {t.Sessions} 场    ·    覆盖 {t.Covered} / {t.Questions} 题", 16, 9, 470, 33, 17, true);
        LabelAt(header, $"作答 {t.Attempts} 次，答对 {t.Correct} 次    /    正确率 {Rate(t.Attempts, t.Correct)}    /    错题重练 {t.Reviews} 次", 16, 45, 490, 30, 14, false, Muted);
        if (App.Admin) Btn(header, "备份数据", 520, 24, 109, 40, Backup, false, RightTop);
        Btn(header, "答题历史", 641, 24, 109, 40, History, false, RightTop);
        Btn(header, "学习目标", 762, 24, 125, 40, () => Preferences(p), true, RightTop);
        var chart = Card(this, 24, 123, 475, 211, Wide);
        LabelAt(chart, "近 14 天答题次数", 17, 10, 285, 36, 17, true);
        chart.Art = (g, w, h) => Artwork.Chart(g, w, h, r.Days, 66);
        var stats = Card(this, 24, 349, 475, 239, All);
        LabelAt(stats, "知识点掌握情况", 16, 6, 232, 40, 17, true);
        LabelAt(stats, "双击开始专项练习", 263, 7, 191, 38, 13, false, Muted, RightTop, ContentAlignment.MiddleRight);
        var table = Table(stats, 13, 46, 449, 183, ("知识点", 0), ("正确 / 总计", 101), ("覆盖", 80), ("正确率", 88));
        table.RowTemplate.Height = S(30); table.ColumnHeadersHeight = S(31);
        foreach (var item in r.Topics.OrderBy(x => x.Count > 0 ? x.Rate : 2))
        {
            int i = table.Rows.Add(item.Topic, $"{item.Correct} / {item.Count}", $"{item.Covered}/{item.Available}", Rate(item.Count, item.Correct));
            if (item.Count > 0) table.Rows[i].Cells[3].Style.ForeColor = item.Rate < 0.6 ? Red : Green;
            table.Rows[i].Tag = item;
        }
        table.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && table.Rows[e.RowIndex].Tag is TopicStat x)
                Try(() => Shell.Go(2, new QuizOptions(x.Topic, null, Math.Min(10, x.Available))));
        };
        var badges = Card(this, 515, 123, 417, 290, RightTop);
        LabelAt(badges, $"成长成就    {r.Badges.Count(x => x.IsUnlocked)} / 4", 17, 10, 218, 35, 17, true);
        LabelAt(badges, $"{p.TotalXP} XP", 250, 10, 146, 35, 16, true, Rust, RightTop, ContentAlignment.MiddleRight);
        for (int i = 0; i < r.Badges.Count; i++)
        {
            var badge = r.Badges[i]; int y = 55 + 55 * i;
            LabelAt(badges, badge.Name, 70, y, 160, 25, 15, true, badge.IsUnlocked ? Ink : Muted);
            LabelAt(badges, badge.Description, 70, y + 24, 239, 24, 13, false, Muted);
            LabelAt(badges, badge.UnlockedAt?.ToString("yyyy-MM-dd") ?? "未解锁", 283, y, 112, 34, 13, false,
                badge.IsUnlocked ? Green : Muted, RightTop, ContentAlignment.MiddleRight);
        }
        badges.Art = (g, w, h) =>
        {
            for (int i = 0; i < r.Badges.Count; i++)
            {
                bool earned = r.Badges[i].IsUnlocked;
                Box(g, earned ? Peach : Paper, S(18), S(59 + 55 * i), S(40), S(40), S(20));
                Symbol(g, earned ? "\uE735" : "\uE72E", 26, 67 + 55 * i, 18, earned ? Rust : Muted);
            }
        };
        var queue = App.Errors.Queue();
        var plan = StatisticsService.Recommend(r, queue);
        var next = Card(this, 515, 428, 417, 160, RightTop | AnchorStyles.Bottom);
        LabelAt(next, "个性化复习建议", 18, 12, 255, 30, 16, true);
        LabelAt(next, plan.Reason, 18, 48, 380, 26, 14, true, Green);
        LabelAt(next, plan.Steps, 18, 79, 250, 64, 14, false, Muted, Wide, ContentAlignment.TopLeft);
        Btn(next, plan.ReviewCount > 0 ? "开始复习" : "专项练习", 278, 90, 118, 41, () =>
        {
            if (plan.ReviewCount > 0) Shell.Go(2, new QuizOptions(Count: plan.ReviewCount),
                queue.Select(x => x.Wrong.Question).Where(q => q.KnowledgePoint == plan.Topic).Take(plan.ReviewCount).ToList());
            else if (plan.Count > 0) Shell.Go(2, new QuizOptions(plan.Topic, plan.Difficulty, plan.Count));
            else Shell.Go(1);
        }, false, RightTop);
    }
    private void Backup()
    {
        using var file = new SaveFileDialog { Filter = "SQLite 备份|*.db", FileName = $"study-{DateTime.Now:yyyyMMdd-HHmmss}.db" };
        if (file.ShowDialog(this) != DialogResult.OK) return;
        App.Db.Backup(file.FileName); Info("已保存数据库备份。");
    }
    private void History()
    {
        using var dialog = new DialogBase("答题历史 · 最近 300 条已批记录，双击查看作答时的题面", 900, 552);
        var grid = Table(dialog, 16, 20, 868, 468, ("时间", 173), ("类型", 76), ("题目", 0), ("选择", 67), ("答案", 65), ("用时", 67), ("结果", 71));
        foreach (var (time, review, a, correct) in App.Stats.History())
        {
            int i = grid.Rows.Add(time.ToString("yyyy-MM-dd HH:mm:ss"), review ? "重练" : "闯关", a.Question.Title,
                a.Choice == "" ? "—" : a.Question.Subjective ? "简答" : a.Choice, a.Question.Subjective ? "详见" : a.Question.CorrectAnswer, a.Seconds + " 秒", correct ? "正确" : "错误");
            grid.Rows[i].Tag = a;
        }
        if (grid.Rows.Count == 0) { Info("尚无答题记录。完成一场闯关后再来查看。"); return; }
        grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0 || grid.Rows[e.RowIndex].Tag is not Answer a) return;
            using var detail = new DetailDialog(a.Question, a.Choice); detail.ShowDialog(dialog);
        };
        Btn(dialog, "关闭", 760, 498, 116, 40, () => dialog.Close(), true);
        dialog.ShowDialog(this);
    }
    internal void Preferences(UserProfile p)
    {
        using var d = new DialogBase("学习目标与个人资料", 508, 480);
        LabelAt(d, "昵称", 24, 16, 160, 30); var nick = Input(d, 26, 51, 450); nick.Text = p.Nickname; nick.MaxLength = 16;
        LabelAt(d, "学习目标", 24, 99, 250, 29); var goal = Input(d, 26, 134, 450); goal.Text = p.Goal; goal.MaxLength = 40;
        var topics = App.Bank.Topics();
        LabelAt(d, "优先知识点", 24, 183, 250, 29);
        var focus = Pick(d, 26, 218, 450, ["按薄弱程度自动推荐", .. topics], topics.IndexOf(p.Focus) + 1);
        LabelAt(d, "当前水平", 24, 266, 205, 29); LabelAt(d, "每天可用时间（分钟）", 239, 266, 230, 29);
        var skill = Pick(d, 26, 301, 187, ["入门", "进阶", "熟练"], p.Skill - 1);
        var minutes = Number(d, 241, 301, 225, 5, 120, p.Minutes);
        LabelAt(d, "推荐会结合历史表现、题库覆盖率与错题数量调整。", 24, 349, 450, 33, 14, false, Muted);
        Btn(d, "保存并更新建议", 300, 408, 172, 43, () =>
        {
            App.Stats.SetPreferences(p with
            {
                Nickname = nick.Text.Trim(),
                Goal = goal.Text.Trim(),
                Focus = focus.SelectedIndex == 0 ? "" : focus.Text,
                Skill = skill.SelectedIndex + 1,
                Minutes = (int)minutes.Value
            }); d.DialogResult = DialogResult.OK;
        }, true);
        if (d.ShowDialog(this) == DialogResult.OK) Shell.Go(4);
    }
}
