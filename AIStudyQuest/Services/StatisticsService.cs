namespace AIStudyQuest.Services;

public sealed class StatisticsService(Database db)
{
    public UserProfile Profile() => db.Read(s => s.Profile());
    public Report Get(int days = 7, DateTime? at = null)
    {
        DateTime begin = (at ?? DateTime.Today).Date.AddDays(1 - days);
        return db.Read(s =>
        {
            var data = s.Trend(begin).ToDictionary(x => x.Day);
            var trend = Enumerable.Range(0, days).Select(i => begin.AddDays(i))
                .Select(day => data.GetValueOrDefault(day, new DailyStat(day, 0, 0))).ToList();
            return new Report(s.Profile(), s.Totals(), trend, s.TopicStats(), s.Badges());
        });
    }
    public List<(DateTime Time, bool Review, Answer Answer, bool Correct)> History() => db.Read(s => s.History());

    public void SetPreferences(UserProfile p)
    {
        if (string.IsNullOrWhiteSpace(p.Nickname) || string.IsNullOrWhiteSpace(p.Goal) ||
            p.Minutes is < 5 or > 120 || p.Skill is < 1 or > 3) throw new ArgumentException("请填写昵称、目标与有效的练习设置。");
        db.Write(s => { s.Preferences(p); return true; });
    }

    // 先遵循个人范围，再结合历史正确率、覆盖比例和待复习数确定顺序。
    public static StudyPlan Recommend(Report r, IReadOnlyList<ReviewItem> queue)
    {
        var p = r.Profile;
        int Pending(string topic) => queue.Count(w => w.Wrong.Question.KnowledgePoint == topic);
        var t = r.Topics.OrderByDescending(t => t.Topic == p.Focus)
            .ThenByDescending(t => p.Goal.Contains(t.Topic, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(t => (t.Count == 0 ? 0.55 : 1 - t.Rate) + 0.25 * (1 - (double)t.Covered / t.Available)
                + 0.12 * Math.Min(Pending(t.Topic), 5)).ThenBy(t => t.Count).FirstOrDefault();
        if (t == null) return new("", 1, 0, 0, "题库是空的，请先添加题目。", "可以手工录入，也可以从 JSON 导入。");
        int difficulty = Math.Clamp(p.Skill + (t.Count == 0 ? 0 : t.Rate < 0.6 ? -1 : t.Rate >= 0.85 ? 1 : 0), 1, 3);
        int review = Math.Min(Pending(t.Topic), Math.Max(1, p.Minutes / 4));
        int count = Math.Min(t.Available, Math.Max(1, p.Minutes / 2 - review));
        string why = t.Count == 0 ? "尚未练习" : $"正确率 {t.Rate:P0}，还有 {Pending(t.Topic)} 道待复习";
        var steps = review > 0 ? $"先重练 {review} 道错题，再做 {count} 道专项题，最后回看解析。"
            : $"练习 {count} 道专项题，回看解析，明天再检验掌握情况。";
        return new(t.Topic, difficulty, count, review, $"{t.Topic} · {why}", steps);
    }
}

public sealed class StudyApp(Database database, bool demo = false)
{
    public Account User { get; } = database.Account ?? throw new InvalidOperationException("请先登录。");
    public bool Admin => User.IsAdmin;
    public ReviewService Reviews { get; } = new(database);
    public AiConfig AiSettings { get; set; } = database.Account?.IsAdmin == true ? AiConfig.Load() : new("", "", "");
    public Database Db { get; } = database;
    public QuestionService Bank { get; } = new(database);
    public QuizService Quizzes { get; } = new(database);
    public WrongQuestionService Errors { get; } = new(database);
    public NotebookService Notebook { get; } = new(database);
    public StatisticsService Stats { get; } = new(database);
    public bool Demo { get; } = demo;

    public void SeedDemo()
    {
        if (!Demo || Stats.Get().Totals.Attempts != 0) return;
        var all = Bank.Search().Where(q => !q.Subjective).OrderBy(q => q.Id).ToList();
        if (all.Count < 15) return;
        var profile = Stats.Profile();
        Stats.SetPreferences(profile with { Nickname = "小满" });
        int[] amounts = [6, 10, 8, 14, 9, 12, 7];
        for (int day = 0; day < amounts.Length; day++)
        {
            var selected = Enumerable.Range(0, amounts[day]).Select(i => all[(day * 4 + i) % all.Count]);
            var answers = selected.Select((q, i) => new Answer(q, (i + day) % 5 == 0 || (q.KnowledgePoint == "面向对象" && i % 2 == 0)
                ? (q.CorrectAnswer == "A" ? "C" : "A") : q.CorrectAnswer, 8 + (q.Id * 7 + day) % 19)).ToList();
            Quizzes.Submit(Guid.NewGuid(), answers, false, DateTime.Today.AddDays(day - 6).AddHours(Math.Min(8, DateTime.Now.Hour)));
        }
        var retry = Errors.Queue().Take(4).Select(x => x.Wrong.Question).ToList();
        if (retry.Count > 0) Quizzes.Submit(Guid.NewGuid(), retry.Select(q => new Answer(q, q.CorrectAnswer, 12)).ToArray(), true);
        foreach (var q in retry.Take(3)) Errors.Mark(q.Id, true);
    }
}
