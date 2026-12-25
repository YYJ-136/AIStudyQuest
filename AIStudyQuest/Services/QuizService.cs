namespace AIStudyQuest.Services;

public sealed class QuizService(Database db)
{
    public QuizPaper BuildPaper(QuizOptions o)
    {
        if (o.Count is < 1 or > 100 || !QuizOptions.ValidTime(o.Seconds) || o.Difficulty is < 1 or > 3)
            throw new ArgumentException("请检查题量、难度和时限。");
        var rows = db.Read(s => s.Draw(o));
        if (rows.Count == 0) return new(rows, "所选题型暂无题目，请切换题型或先添加题目。");
        List<string> notes = [];
        var cross = rows.Count(x => o.KnowledgePoint != null && x.KnowledgePoint != o.KnowledgePoint);
        var harder = rows.Count(x => (o.KnowledgePoint == null || x.KnowledgePoint == o.KnowledgePoint)
            && o.Difficulty.HasValue && x.Difficulty != o.Difficulty);
        if (harder > 0) notes.Add($"放宽难度补充 {harder} 题");
        if (cross > 0) notes.Add($"跨知识点补充 {cross} 题");
        if (rows.Count < o.Count) notes.Add($"题库共 {rows.Count} 题");
        return new(rows, string.Join("，", notes));
    }

    public static QuizRecord Grade(Answer a)
    {
        if (a.Question.Subjective)
        {
            if (a.Choice.Length > 4000 || a.Seconds is < 0 or > QuizOptions.MaxSeconds)
                throw new ArgumentException("主观题回答超过 4000 字或计时异常。");
            return new(a, false, 0, Pending: true);
        }
        if (a.Choice is not ("" or "A" or "B" or "C" or "D") || a.Seconds is < 0 or > QuizOptions.MaxSeconds)
            throw new ArgumentException("答案或计时数据异常。");
        bool right = a.Choice == a.Question.CorrectAnswer;
        int xp = right ? AchievementService.CorrectXP : a.Choice.Length == 0 ? 0 : AchievementService.WrongXP;
        return new(a, right, xp);
    }

    public QuizResult Submit(Guid sessionId, IReadOnlyList<Answer> answers, bool review = false, DateTime? at = null)
    {
        if (answers.Count == 0 || sessionId == Guid.Empty || answers.Select(a => a.Question.Id).Distinct().Count() != answers.Count)
            throw new ArgumentException("试卷为空或存在重复题目。");
        DateTime now = at ?? DateTime.Now;
        var graded = answers.Select(Grade).ToList();
        int xp = graded.Sum(x => x.XP) + AchievementService.FinishXP;
        return db.Write(s =>
        {
            if (s.HasSession(sessionId)) throw new InvalidOperationException("本场已交卷，不能重复计分。");
            var before = s.Profile();
            foreach (var grade in graded) s.Record(sessionId, grade, review, now);
            var profile = AchievementService.Advance(before, xp, now);
            s.Growth(profile);
            return new QuizResult(graded, xp, before.Level, profile, AchievementService.Check(s, profile, now));
        });
    }
}

// 每题使用独立的累计耗时。计时基于单调时钟，窗口失焦或界面繁忙不会延长时限。
public sealed class QuizSession
{
    private readonly Func<long> clock;
    private readonly long[] used;
    private readonly string[] choices;
    private long since;
    private long Limit => Seconds * 1000L;
    public Guid Id { get; } = Guid.NewGuid();
    public IReadOnlyList<Question> Questions { get; }
    public int Seconds { get; }
    public int Index { get; private set; }
    public int Answered => choices.Count(c => !string.IsNullOrWhiteSpace(c));
    public bool Finished { get; private set; }
    public string Choice => choices[Index];
    public bool Expired => used[Index] >= Limit;
    public int Remaining => (int)Math.Ceiling(Math.Max(0, Limit - Elapsed) / 1000d);
    private long Elapsed => used[Index] + (Finished || Expired ? 0 : Math.Max(0, clock() - since));

    public QuizSession(IReadOnlyList<Question> questions, int seconds, Func<long>? time = null)
    {
        if (questions.Count == 0 || !QuizOptions.ValidTime(seconds)) throw new ArgumentException("试卷或计时参数无效。");
        Questions = questions;
        Seconds = seconds;
        choices = Enumerable.Repeat("", questions.Count).ToArray();
        used = new long[questions.Count];
        clock = time ?? (() => Environment.TickCount64);
        since = clock();
    }

    public bool WriteText(string text)
    {
        if (!Questions[Index].Subjective || Finished || Elapsed >= Limit || text.Length > 4000) return false;
        choices[Index] = text;
        return true;
    }

    public bool Choose(int index)
    {
        if (Questions[Index].Subjective || Finished || Elapsed >= Limit || index is < 0 or > 3) return false;
        choices[Index] = "ABCD"[index].ToString();
        return true;
    }

    public bool Move(int delta)
    {
        int target = Index + delta;
        if (Finished || target < 0 || target >= Questions.Count || (!Expired && Elapsed >= Limit)) return false;
        used[Index] = Math.Min(Limit, Elapsed);
        Index = target;
        since = clock();
        return true;
    }

    public bool Tick()
    {
        if (Finished || Expired || Elapsed < Limit) return false;
        used[Index] = Limit;
        int next = Index + 1;
        while (next < used.Length && used[next] >= Limit) next++;
        if (next == used.Length) Finished = true;
        else { Index = next; since = clock(); }
        return true;
    }

    public List<Answer> Answers() => Questions.Select((q, i) => new Answer(q, choices[i],
        (int)Math.Ceiling(Math.Min(Limit, i == Index ? Elapsed : used[i]) / 1000d))).ToList();
}
