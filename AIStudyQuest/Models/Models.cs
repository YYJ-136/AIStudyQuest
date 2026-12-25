namespace AIStudyQuest.Models;

public sealed record Question(string Title, string OptionA, string OptionB, string OptionC, string OptionD,
    string CorrectAnswer, string Explanation, string KnowledgePoint, int Difficulty, string Source = "Local", int Id = 0, bool Subjective = false)
{
    public string Kind => Subjective ? "主观题" : "单选题";
    public string[] Options => [OptionA, OptionB, OptionC, OptionD];
    public static Question Empty => new("", "", "", "", "", "", "", "", 1);
    public string AnswerText(string letter) => letter.Length == 1 && "ABCD".Contains(letter)
        ? $"{letter}. {Options[letter[0] - 'A']}" : "未作答";
}

public sealed record UserProfile(string Nickname, int TotalXP, int StudyDays, DateTime? LastStudyDate,
    string Goal, string Focus, int Skill, int Minutes)
{
    public int Level => TotalXP / AchievementService.PerLevel + 1;
    public int Progress => TotalXP % AchievementService.PerLevel;
    public int Streak(DateTime today) => LastStudyDate < today.Date.AddDays(-1) ? 0 : StudyDays;
}
public sealed record Achievement(string Name, string Description, bool IsUnlocked, DateTime? UnlockedAt);
public sealed record WrongQuestion(int Id, Question Question, int WrongCount, DateTime LastWrongAt,
    DateTime? LastReviewedAt, bool Mastered, bool LastAttemptWrong, DateTime LastAttemptAt, string LastWrongAnswer);
public sealed record ReviewItem(WrongQuestion Wrong, int Priority, bool Overdue);
public sealed record QuizOptions(string? KnowledgePoint = null, int? Difficulty = null, int Count = 10, int Seconds = 30, bool? Subjective = null)
{
    public const int MinSeconds = 10, MaxSeconds = 300;
    public static bool ValidTime(int seconds) => seconds is >= MinSeconds and <= MaxSeconds;
}
public sealed record QuizPaper(List<Question> Questions, string Notice = "");
public sealed record Answer(Question Question, string Choice, int Seconds);
public sealed record QuizRecord(Answer Answer, bool IsCorrect, int XP, bool Pending = false);
public sealed record QuizResult(List<QuizRecord> Details, int EarnedXP, int OldLevel, UserProfile Profile, List<string> Unlocked)
{
    public int Correct => Details.Count(x => x.IsCorrect);
    public int Pending => Details.Count(x => x.Pending);
    public int? Score => Pending > 0 ? null : (int)Math.Round(100d * Correct / Details.Count, MidpointRounding.AwayFromZero);
}
public sealed record TopicStat(string Topic, int Count, int Correct, int Covered, int Available)
{
    public double Rate => Count == 0 ? 0 : (double)Correct / Count;
}
public sealed record DailyStat(DateTime Day, int Count, int Correct);
public sealed record Totals(int Attempts, int Correct, int Covered, int Seconds, int Days, int Reviews,
    int Questions, int Pending, int Mastered, int Sessions)
{
    public double Rate => Attempts == 0 ? 0 : (double)Correct / Attempts;
}
public sealed record Report(UserProfile Profile, Totals Totals, List<DailyStat> Days,
    List<TopicStat> Topics, List<Achievement> Badges);
public sealed record StudyPlan(string Topic, int Difficulty, int Count, int ReviewCount, string Reason,
    string Steps);
public sealed record Draft(Question Question, string Warning = "");
