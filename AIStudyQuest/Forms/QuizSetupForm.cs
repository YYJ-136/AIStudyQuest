namespace AIStudyQuest.Forms;

internal sealed class QuizSetupForm : StudyPage
{
    public QuizSetupForm(MainForm shell, QuizOptions? initial, List<Question>? review) : base(shell)
    {
        var o = initial ?? new QuizOptions();
        bool retry = review != null;
        var topics = App.Bank.Topics();
        var body = Card(this, 24, 20, 550, 568, All);
        LabelAt(body, retry ? "错题重练" : "设置本场练习", 26, 23, 400, 42, 22, true);
        LabelAt(body, retry ? $"按队列练习，共 {review!.Count} 题" : "题型（每题独立计时）", 27, 72, 285, 33, 15, false, Muted);
        var kind = Pick(body, 312, 75, 206, ["混合题型", "仅单选题", "仅主观题"], o.Subjective == null ? 0 : o.Subjective.Value ? 2 : 1);
        if (retry) { kind.Items[0] = "按选中题型"; kind.SelectedIndex = 0; kind.Enabled = false; }
        LabelAt(body, "知识点", 26, 131, 150, 28, 15, true);
        var topic = Pick(body, 28, 167, 490, ["全部知识点", .. topics], topics.IndexOf(o.KnowledgePoint ?? "") + 1, false, Wide);
        LabelAt(body, "题目难度", 26, 227, 220, 28, 15, true);
        var difficulty = Pick(body, 28, 262, 490, ["混合难度", .. Difficulties], o.Difficulty ?? 0, false, Wide);
        if (retry)
        {
            topic.Items[0] = "已选错题"; difficulty.Items[0] = "按队列顺序";
            topic.SelectedIndex = difficulty.SelectedIndex = 0; topic.Enabled = difficulty.Enabled = false;
        }
        LabelAt(body, "题目数量", 26, 328, 178, 28, 15, true);
        LabelAt(body, $"每题时限（{QuizOptions.MinSeconds}～{QuizOptions.MaxSeconds} 秒）", 282, 328, 228, 28, 15, true);
        int max = retry ? Math.Min(100, review!.Count) : 100;
        var count = Number(body, 28, 364, 206, 1, max, Math.Min(o.Count, max));
        var time = Number(body, 284, 364, 234, QuizOptions.MinSeconds, QuizOptions.MaxSeconds, o.Seconds);
        time.AccessibleName = "每题时限（秒）";
        kind.SelectedIndexChanged += (_, _) =>
        {
            if (kind.SelectedIndex == 2 && time.Value == 30) time.Value = 120;
        };
        LabelAt(body, "快捷时限", 26, 405, 88, 34, 14, true, Muted);
        int[] presets = [30, 60, 120, QuizOptions.MaxSeconds];
        for (int i = 0; i < presets.Length; i++)
        {
            int seconds = presets[i];
            string label = seconds < 60 ? $"{seconds} 秒" : $"{seconds / 60} 分钟";
            var button = Btn(body, label, 123 + i * 101, 405, 92, 34, () => time.Value = seconds);
            button.SetSelected(time.Value == seconds, false);
            time.ValueChanged += (_, _) => button.SetSelected(time.Value == seconds);
        }
        LabelAt(body, retry ? "按队列顺序取前 N 题。" : "题量不足时，依次放宽难度和知识点，并在开始前提示。", 26, 444, 500, 36, 14, false, Muted);
        Btn(body, retry ? "开始错题重练" : "开始闯关", 28, 489, 490, 49, () =>
        {
            var options = new QuizOptions(topic.SelectedIndex > 0 ? topic.Text : null, difficulty.SelectedIndex > 0 ? difficulty.SelectedIndex : null,
                (int)count.Value, (int)time.Value, kind.SelectedIndex == 0 ? null : kind.SelectedIndex == 2);
            var paper = retry ? new QuizPaper(review!.Take(options.Count).ToList()) : App.Quizzes.BuildPaper(options);
            if (paper.Questions.Count == 0) { Info(paper.Notice); return; }
            if (paper.Notice != "" && !Confirm($"{paper.Notice}。\n按实际 {paper.Questions.Count} 题开始吗？")) return;
            Shell.Play(options, paper.Questions, retry);
        }, true, Foot | AnchorStyles.Right);
        var rules = Card(this, 590, 20, 342, 568, RightTop | AnchorStyles.Bottom);
        LabelAt(rules, "闯关规则", 23, 25, 260, 38, 19, true);
        string[] names = ["答对一题", "答错一题", "未作答", "完成一场"];
        int[] rewards = [AchievementService.CorrectXP, AchievementService.WrongXP, 0, AchievementService.FinishXP];
        for (int i = 0; i < 4; i++)
        {
            LabelAt(rules, names[i], 23, 86 + i * 48, 143, 35);
            LabelAt(rules, $"+{rewards[i]} XP", 185, 86 + i * 48, 127, 35, 16, true, Green, RightTop, ContentAlignment.MiddleRight);
        }
        LabelAt(rules, "每累计 100 XP 提升一级", 23, 288, 290, 39, 16, true, Rust);
        LabelAt(rules, "主观题每题 10 分，6 分达标。管理员确认后计分，未达标进入错题本。建议每题设为 2～5 分钟。\n\n切题保留用时，超时自动换题。中途退出不保存。", 24, 350, 282, 172, 15, false, Muted, Wide, ContentAlignment.TopLeft);
    }
}
