namespace AIStudyQuest.Forms;

internal sealed class DashboardForm : StudyPage
{
    public DashboardForm(MainForm shell) : base(shell)
    {
        var r = App.Stats.Get();
        var p = r.Profile; var t = r.Totals;
        var queue = App.Errors.Queue();
        var plan = StatisticsService.Recommend(r, queue);
        var hero = Card(this, 24, 20, 908, 166, Wide, Hex("FAEDDF"));
        hero.Outline = false;
        hero.Art = Artwork.Landscape;
        LabelAt(hero, $"{Clip(p.Nickname, 8)}，{(t.Attempts == 0 ? "开始第一场闯关吧" : "今天继续加油！")}", 24, 15, 445, 41, 24, true);
        LabelAt(hero, $"连续学习 {p.Streak(DateTime.Today)} 天     ·     累计学习 {t.Days} 天     ·     已获 {p.TotalXP} XP", 25, 56, 420, 30, 14, false, Hex("74503B"));
        Btn(hero, "开始今日练习", 26, 102, 144, 42, () => Shell.Go(2), true);
        Btn(hero, "错题复习", 182, 102, 112, 42, () => Shell.Go(3));
        var cards = new List<Surface>();
        void Metric(string text, string value, string glyph, Color fg, Color bg)
        {
            var card = Card(this, 24 + cards.Count * 230, 202, 218, 103);
            card.Art = (g, w, h) =>
            {
                Box(g, bg, S(w - 57), S(17), S(39), S(39), S(11));
                if (glyph == "clock")
                {
                    using var hand = new Pen(fg, Math.Max(1, 1.6f * Zoom)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                    g.DrawEllipse(hand, S(w - 46), S(28), S(17), S(17));
                    g.DrawLines(hand, [new Point(S(w - 38), S(31)), new Point(S(w - 38), S(37)), new Point(S(w - 34), S(39))]);
                }
                else Symbol(g, glyph, w - 50, 24, 19, fg);
            };
            LabelAt(card, text, 17, 12, 135, 27, 14, false, Muted);
            LabelAt(card, value, 16, 42, 192, 46, value.Length > 6 ? 21 : 29, true);
            cards.Add(card);
        }
        Metric("累计答题", t.Attempts + " 次", "\uE9F9", Blue, Hex("EAF0FB"));
        Metric("正确率", Rate(t.Attempts, t.Correct), "\uE73E", Green, Mint);
        Metric("学习时长", Duration(t.Seconds), "clock", Rust, Peach);
        Metric("待复习", t.Pending + " 题", "\uE8F1", Hex("8A5E99"), Hex("F2ECF7"));
        var trend = Card(this, 24, 321, 520, 267, All);
        trend.Art = (g, w, h) => Artwork.Chart(g, w, h, r.Days, 77);
        LabelAt(trend, "近 7 天学习趋势", 20, 10, 210, 38, 17, true);
        LabelAt(trend, t.Attempts == 0 ? "完成首次练习后显示趋势" : "每日答题次数", 230, 12, 267, 34, 13, false, Muted, RightTop, ContentAlignment.MiddleRight);
        var daily = Card(this, 560, 321, 372, 267, RightTop | AnchorStyles.Bottom);
        LabelAt(daily, "今日学习建议", 21, 13, 180, 33, 17, true);
        Btn(daily, "调整目标", 260, 14, 90, 32, () => { Shell.Go(4); if (Shell.Current is LearningReportForm report) report.Preferences(p); });
        LabelAt(daily, Clip(p.Goal, 16) + "    /    " + p.Minutes + " 分钟", 21, 57, 330, 27, 14, false, Muted);
        LabelAt(daily, plan.Reason, 21, 89, 330, 35, 16, true, Green);
        LabelAt(daily, plan.Steps, 21, 128, 326, 59, 15, false, Ink, Wide, ContentAlignment.TopLeft);
        Btn(daily, plan.ReviewCount > 0 ? "开始推荐复习" : plan.Count > 0 ? "进入专项练习" : "添加题目", 22, 205, 327, 40, () =>
        {
            if (plan.Count == 0) { Shell.Go(1); return; }
            if (plan.ReviewCount > 0)
                Shell.Go(2, new QuizOptions(Count: plan.ReviewCount), queue.Select(x => x.Wrong.Question)
                    .Where(q => q.KnowledgePoint == plan.Topic).Take(plan.ReviewCount).ToList());
            else Shell.Go(2, new QuizOptions(plan.Topic, plan.Difficulty, plan.Count));
        }, false, Foot);
        Resize += (_, _) =>
        {
            int width = Width - S(48) + S(12); for (int i = 0; i < 4; i++) cards[i].SetBounds(
            S(24) + width * i / 4, S(202), width * (i + 1) / 4 - width * i / 4 - S(12), S(103));
        };
    }
}
