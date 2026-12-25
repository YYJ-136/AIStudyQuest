namespace AIStudyQuest.Services;

public sealed record Proposal(int Id, string User, Question Question, DateTime Submitted, bool? Approved, string Comment, int Revision, bool Unread);
public sealed record Suggestion(int Points, string Feedback);
public sealed record Submission(int Id, string User, DateTime Time, Question Question, string Text, int? Points,
    int? Suggested, string Suggestion, string Comment, int? Score, bool Unread);

public sealed record ReviewCounts(int Pending, int Applications, int Papers)
{
    internal bool OnlyPapers { get; init; }
    public int Unread => Applications + Papers;
}

public sealed class ReviewService(Database db)
{
    public const int Pass = 6;
    private Account User => db.Account ?? throw new InvalidOperationException("请先登录。");

    public int Apply(IEnumerable<Question> drafts)
    {
        _ = User;
        var items = drafts.Select(q => QuestionService.Validate(q with { Id = 0 })).ToList();
        if (items.Count == 0) throw new ArgumentException("请至少选择一道候选题。");
        return db.Write(s =>
        {
            foreach (var q in items)
                s.Exec("INSERT INTO Proposals(Applicant,Draft,Submitted) VALUES($owner,$p0,$p1)",
                    JsonSerializer.Serialize(q), Store.Stamp(DateTime.Now));
            return items.Count;
        });
    }

    public List<Proposal> Applications() => db.Read(s => s.Applications(User.IsAdmin));
    public List<Submission> Papers() => db.Read(s => s.Papers(User.IsAdmin));
    public ReviewCounts Counts() => db.Read(s => s.ReviewCounts(User.IsAdmin));

    public void Revise(Proposal original, Question changes)
    {
        if (User.IsAdmin) throw new InvalidOperationException("管理员不能修改用户申请。");
        var draft = QuestionService.Validate(changes with { Id = 0 });
        if (db.Write(s => s.Exec("""
            UPDATE Proposals SET Draft=$p0, Submitted=$p1, Revision=Revision+1, NoticeRead=0
            WHERE Id=$p2 AND Applicant=$owner AND Approved IS NULL AND Revision=$p3
            """, JsonSerializer.Serialize(draft), Store.Stamp(DateTime.Now), original.Id, original.Revision)) != 1)
            throw new InvalidOperationException("只能修改本人待审批的最新申请，请刷新后重试。");
    }

    // Each record has one recipient at a time. A decision resets the flag for the applicant.
    public void MarkRead(Proposal proposal)
    {
        bool admin = User.IsAdmin;
        db.Write(s => s.Exec("""
            UPDATE Proposals SET NoticeRead=1 WHERE Id=$p0 AND Revision=$p1 AND NoticeRead=0
            AND (($p2 AND Approved IS NULL) OR (NOT $p2 AND Applicant=$owner AND Approved IS NOT NULL))
            """, proposal.Id, proposal.Revision, admin));
    }

    public void MarkRead(Submission paper)
    {
        bool admin = User.IsAdmin;
        db.Write(s => s.Exec("""
            UPDATE QuizRecords SET NoticeRead=1 WHERE Id=$p0 AND NoticeRead=0
            AND (($p1 AND Points IS NULL) OR (NOT $p1 AND UserId=$owner AND GradedBy IS NOT NULL))
            """, paper.Id, admin));
    }

    public void Decide(Proposal proposal, bool approved, string comment)
    {
        int id = proposal.Id;
        db.RequireAdmin();
        comment = comment.Trim();
        if (!approved && comment.Length == 0) throw new ArgumentException("请填写退回原因。");
        if (comment.Length > 500) throw new ArgumentException("审批意见最多 500 字。");
        db.Write(s =>
        {
            if (s.Exec("""
                UPDATE Proposals SET Approved=$p0, Comment=$p1, Reviewer=$owner, Decided=$p2, NoticeRead=0
                WHERE Id=$p3 AND Approved IS NULL AND Revision=$p4
                """, approved, comment, Store.Stamp(DateTime.Now), id, proposal.Revision) != 1)
                throw new InvalidOperationException("申请已修改或已处理，请刷新后重新查看。");
            if (approved) s.SaveQuestion(QuestionService.Validate(s.DraftById(id)) with { Id = 0 });
            return true;
        });
    }

    public async Task<Suggestion> SuggestAsync(int id, AiQuestionService api, CancellationToken token)
    {
        db.RequireAdmin();
        var item = db.Read(s => s.PendingPaper(id));
        var advice = await api.SuggestAsync(item.Question, item.Text, token);
        token.ThrowIfCancellationRequested();
        int n = db.Write(s => s.Exec("UPDATE QuizRecords SET Suggested=$p0,Suggestion=$p1 WHERE Id=$p2 AND Points IS NULL",
            advice.Points, advice.Feedback, id));
        if (n != 1) throw new InvalidOperationException("该题已批改，请刷新。");
        return advice;
    }

    public void Confirm(int id, int points, string comment)
    {
        db.RequireAdmin();
        if (points is < 0 or > 10) throw new ArgumentException("单题分数应为 0～10 分。");
        if (comment.Trim().Length is < 1 or > 1000) throw new ArgumentException("请填写评语，最多 1000 字。");
        db.Write(s => { s.FinalizeGrade(id, points, comment.Trim()); return true; });
    }
}
