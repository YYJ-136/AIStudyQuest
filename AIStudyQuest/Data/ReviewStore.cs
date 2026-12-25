namespace AIStudyQuest.Data;

internal sealed partial class Store
{
    internal ReviewCounts ReviewCounts(bool admin) => Rows("""
        WITH applications AS (
            SELECT COUNT(*) FILTER (WHERE Approved IS NULL) AS pending,
                   COUNT(*) FILTER (WHERE NoticeRead=0 AND (Approved IS NULL)=$p0) AS unread
            FROM Proposals WHERE $p0 OR Applicant=$owner
        ), papers AS (
            SELECT COUNT(*) FILTER (WHERE Points IS NULL) AS pending,
                   COUNT(*) FILTER (WHERE NoticeRead=0 AND (Points IS NULL)=$p0) AS unread
            FROM QuizRecords WHERE (Points IS NULL OR GradedBy IS NOT NULL) AND ($p0 OR UserId=$owner)
        )
        SELECT applications.pending+papers.pending,applications.unread,papers.unread,
               EXISTS(SELECT 1 FROM QuizRecords WHERE (Points IS NULL OR GradedBy IS NOT NULL) AND ($p0 OR UserId=$owner))
               AND NOT EXISTS(SELECT 1 FROM Proposals WHERE $p0 OR Applicant=$owner)
        FROM applications,papers
        """, r => new ReviewCounts(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2)) { OnlyPapers = r.GetBoolean(3) }, admin).Single();

    internal Question DraftById(int id) => Rows("SELECT Draft FROM Proposals WHERE Id=$p0",
        r => JsonSerializer.Deserialize<Question>(r.GetString(0))!, id).Single();

    internal List<Proposal> Applications(bool all) => Rows("""
        SELECT p.Id,a.Username,p.Draft,p.Submitted,p.Approved,p.Comment,p.Revision,
            p.NoticeRead=0 AND (p.Approved IS NULL)=$p0 AS Unread
        FROM Proposals p JOIN Accounts a ON a.Id=p.Applicant WHERE $p0 OR p.Applicant=$owner
        ORDER BY p.Approved IS NULL DESC, p.Submitted DESC,p.Id DESC
        """, r => new Proposal(r.GetInt32(0), r.GetString(1), JsonSerializer.Deserialize<Question>(r.GetString(2))!,
            r.GetDateTime(3), r.IsDBNull(4) ? null : r.GetBoolean(4), r.GetString(5), r.GetInt32(6), r.GetBoolean(7)), all);

    internal (Question Question, string Text) PendingPaper(int id)
    {
        var items = Rows("SELECT Snapshot,UserAnswer FROM QuizRecords WHERE Id=$p0 AND Points IS NULL",
            r => (JsonSerializer.Deserialize<Question>(r.GetString(0))!, r.GetString(1)), id);
        if (items.Count != 1) throw new InvalidOperationException("该作答已批改或不存在。");
        return items[0];
    }

    // Objective and subjective questions are weighted equally. A session score exists only after all grades are final.
    internal List<Submission> Papers(bool all) => Rows("""
        WITH scores AS (
            SELECT UserId,SessionId,CASE WHEN COUNT(Points)=COUNT(*) THEN ROUND(AVG(Points)*10) END AS Score
            FROM QuizRecords WHERE $p0 OR UserId=$owner GROUP BY UserId,SessionId
        )
        SELECT r.Id,a.Username,r.CreatedAt,r.Snapshot,r.UserAnswer,r.Points,r.Suggested,r.Suggestion,r.Comment,s.Score,
            r.NoticeRead=0 AND (r.Points IS NULL)=$p0 AS Unread
        FROM QuizRecords r JOIN Accounts a ON a.Id=r.UserId
        JOIN scores s ON s.UserId=r.UserId AND s.SessionId=r.SessionId
        WHERE (r.Points IS NULL OR r.GradedBy IS NOT NULL) AND ($p0 OR r.UserId=$owner)
        ORDER BY r.Points IS NULL DESC,r.Id DESC
        """, r => new Submission(r.GetInt32(0),r.GetString(1),r.GetDateTime(2),
            JsonSerializer.Deserialize<Question>(r.GetString(3))!,r.GetString(4),r.IsDBNull(5) ? null : r.GetInt32(5),
            !all || r.IsDBNull(6) ? null : r.GetInt32(6),all ? r.GetString(7) : "",r.GetString(8),
            r.IsDBNull(9) ? null : r.GetInt32(9),r.GetBoolean(10)), all);

    internal void FinalizeGrade(int id, int points, string comment)
    {
        var pending = PendingPaper(id);
        if (string.IsNullOrWhiteSpace(pending.Text) && points != 0)
            throw new ArgumentException("未作答的主观题只能记 0 分。");
        var now = DateTime.Now;
        bool passed = points >= ReviewService.Pass;
        if (Exec("""
            UPDATE QuizRecords SET Points=$p0, IsCorrect=$p1, Comment=$p2, GradedBy=$owner, GradedAt=$p3, NoticeRead=0
            WHERE Id=$p4 AND Points IS NULL
            """, points, passed, comment, Stamp(now), id) != 1)
            throw new InvalidOperationException("这道题已经批改。");

        var a = Rows("SELECT UserId,QuestionId,IsReview,CreatedAt FROM QuizRecords WHERE Id=$p0",
            r => (User:r.GetInt32(0), Question:r.GetInt32(1), Review:r.GetBoolean(2), Time:r.GetString(3)), id).Single();
        // Switch only the owner, keeping the administrator's transaction for the whole operation.
        var student = new Store(db, transaction, a.User);
        student.UpdateMistake(a.Question, passed, a.Review, a.Time);
        var profile = student.Profile();
        int reward = passed ? AchievementService.CorrectXP :
            string.IsNullOrWhiteSpace(pending.Text) ? 0 : AchievementService.WrongXP;
        var updated = profile with { TotalXP = checked(profile.TotalXP + reward) };
        student.Growth(updated);
        AchievementService.Check(student, updated, now);
    }
}
