namespace AIStudyQuest.Data;

internal sealed partial class Store
{
    public Dictionary<string, string> Notes() => Rows("SELECT TopicNotes FROM UserProfile WHERE Id=$owner",
        r => JsonSerializer.Deserialize<Dictionary<string, string>>(r.GetString(0)) ?? []).Single();
    public void SetNotes(Dictionary<string, string> notes) => Exec("UPDATE UserProfile SET TopicNotes=$p0 WHERE Id=$owner", JsonSerializer.Serialize(notes));
    public UserProfile Profile() => Rows("""
        SELECT Nickname,TotalXP,StudyDays,LastStudyDate,Goal,Focus,Skill,Minutes FROM UserProfile WHERE Id=$owner
        """, r => new UserProfile(r.GetString(0), r.GetInt32(1), r.GetInt32(2), Date(r, 3), r.GetString(4),
        r.GetString(5), r.GetInt32(6), r.GetInt32(7))).Single();

    public void Preferences(UserProfile p) => Exec("""
        UPDATE UserProfile SET Nickname=$p0,Goal=$p1,Focus=$p2,Skill=$p3,Minutes=$p4 WHERE Id=$owner
        """, p.Nickname, p.Goal, p.Focus, p.Skill, p.Minutes);

    public void Growth(UserProfile p) => Exec("""
        UPDATE UserProfile SET TotalXP=$p0,Level=$p1,StudyDays=$p2,LastStudyDate=$p3 WHERE Id=$owner
        """, p.TotalXP, p.Level, p.StudyDays, Stamp(p.LastStudyDate!.Value));

    public bool HasSession(Guid id) => Int("SELECT EXISTS(SELECT 1 FROM QuizRecords WHERE UserId=$owner AND SessionId=$p0)", id.ToString()) != 0;

    public void Record(Guid id, QuizRecord record, bool review, DateTime now)
    {
        var a = record.Answer;
        string time = Stamp(now);
        Exec("""
            INSERT INTO QuizRecords(QuestionId,UserAnswer,IsCorrect,AnswerTimeSeconds,CreatedAt,SessionId,IsReview,Snapshot,UserId,Points)
            VALUES($p0,$p1,$p2,$p3,$p4,$p5,$p6,$p7,$owner,$p8)
            """, a.Question.Id, a.Choice, record.Pending ? null : record.IsCorrect, a.Seconds, time, id.ToString(), review,
            JsonSerializer.Serialize(a.Question), record.Pending ? null : record.IsCorrect ? 10 : 0);
        if (!record.Pending) UpdateMistake(a.Question.Id, record.IsCorrect, review, time);
    }

    private void UpdateMistake(int questionId, bool correct, bool review, string time)
    {
        if (!correct)
            Exec("""
                INSERT INTO WrongQuestions(UserId,QuestionId,LastWrongAt) VALUES($owner,$p0,$p1)
                ON CONFLICT(UserId,QuestionId) DO UPDATE SET WrongCount=WrongCount+1,
                    LastWrongAt=MAX(LastWrongAt,$p1),Mastered=CASE WHEN $p1>=LastWrongAt THEN 0 ELSE Mastered END
                """, questionId, time);
        if (review)
            Exec("UPDATE WrongQuestions SET LastReviewedAt=MAX(COALESCE(LastReviewedAt,''),$p0) WHERE UserId=$owner AND QuestionId=$p1", time, questionId);
    }

    public List<Achievement> Badges() => Rows("""
        SELECT Name,Description,IsUnlocked,UnlockedAt FROM Achievements WHERE UserId=$owner ORDER BY Id
        """, r => new Achievement(r.GetString(0), r.GetString(1), r.GetBoolean(2), Date(r, 3)));

    public bool Unlock(string name, DateTime now) => Exec("""
        UPDATE Achievements SET IsUnlocked=1,UnlockedAt=$p0 WHERE UserId=$owner AND Name=$p1 AND IsUnlocked=0
        """, Stamp(now), name) == 1;

    public Totals Totals() => Rows("""
        SELECT COUNT(*),COALESCE(SUM(IsCorrect),0),COUNT(DISTINCT QuestionId),COALESCE(SUM(AnswerTimeSeconds),0),
            COUNT(DISTINCT date(CreatedAt)),COALESCE(SUM(IsReview),0),
            (SELECT COUNT(*) FROM Questions),(SELECT COUNT(*) FROM WrongQuestions WHERE UserId=$owner AND Mastered=0),
            (SELECT COUNT(*) FROM WrongQuestions WHERE UserId=$owner AND Mastered=1),COUNT(DISTINCT SessionId) FROM QuizRecords WHERE UserId=$owner AND Points IS NOT NULL
        """, r => new Totals(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4),
        r.GetInt32(5), r.GetInt32(6), r.GetInt32(7), r.GetInt32(8), r.GetInt32(9))).Single();

    public List<DailyStat> Trend(DateTime from) => Rows("""
        SELECT date(CreatedAt),COUNT(*),SUM(IsCorrect) FROM QuizRecords
        WHERE UserId=$owner AND Points IS NOT NULL AND CreatedAt >= $p0 GROUP BY date(CreatedAt) ORDER BY date(CreatedAt)
        """, r => new DailyStat(r.GetDateTime(0), r.GetInt32(1), r.GetInt32(2)), Stamp(from.Date));

    public List<TopicStat> TopicStats() => Rows("""
        SELECT q.KnowledgePoint,COUNT(r.Id),COALESCE(SUM(r.IsCorrect),0),COUNT(DISTINCT r.QuestionId),COUNT(DISTINCT q.Id)
        FROM Questions q LEFT JOIN QuizRecords r ON r.QuestionId=q.Id AND r.UserId=$owner AND r.Points IS NOT NULL GROUP BY q.KnowledgePoint
        ORDER BY q.KnowledgePoint
        """, r => new TopicStat(r.GetString(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4)));

    public List<(DateTime Time, bool Review, Answer Answer, bool Correct)> History() => Rows("""
        SELECT CreatedAt,IsReview,Snapshot,UserAnswer,AnswerTimeSeconds,IsCorrect FROM QuizRecords WHERE UserId=$owner AND Points IS NOT NULL ORDER BY Id DESC LIMIT 300
        """, r => (r.GetDateTime(0), r.GetBoolean(1), new Answer(JsonSerializer.Deserialize<Question>(r.GetString(2))!,
            r.GetString(3), r.GetInt32(4)), r.GetBoolean(5)));
}
