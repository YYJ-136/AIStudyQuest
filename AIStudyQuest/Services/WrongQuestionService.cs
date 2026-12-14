namespace AIStudyQuest.Services;

public sealed class WrongQuestionService(Database db)
{
    public static ReviewItem Rank(WrongQuestion item, DateTime now)
    {
        bool overdue = item.LastReviewedAt == null || (now - item.LastReviewedAt.Value).TotalDays > 3;
        // 使用最新一条作答的判定。复习时再次答错会同时写入两个时间，单看时间差会漏计 R。
        int priority = 3 * item.WrongCount + (item.LastAttemptWrong ? 2 : 0) + (overdue ? 1 : 0);
        return new(item, priority, overdue);
    }
    public List<ReviewItem> Queue(bool mastered = false, DateTime? at = null)
    {
        var now = at ?? DateTime.Now;
        return db.Read(s => s.Mistakes()).Where(w => w.Mastered == mastered).Select(w => Rank(w, now))
            .OrderByDescending(x => x.Priority).ThenBy(x => x.Wrong.LastWrongAt).ThenBy(x => x.Wrong.Id).ToList();
    }
    public void Mark(int id, bool value) => db.Write(s => { s.Mark(id, value); return true; });
}
