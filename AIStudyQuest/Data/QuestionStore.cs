namespace AIStudyQuest.Data;

internal sealed partial class Store
{
    private const string Columns = """
        q.Title,q.OptionA,q.OptionB,q.OptionC,q.OptionD,q.CorrectAnswer,q.Explanation,
        q.KnowledgePoint,q.Difficulty,q.Source,q.Id,q.Subjective
        """;

    private static Question MapQuestion(SqliteDataReader r) => new(r.GetString(0), r.GetString(1), r.GetString(2),
        r.GetString(3), r.GetString(4), r.GetString(5), r.GetString(6), r.GetString(7), r.GetInt32(8), r.GetString(9), r.GetInt32(10),r.GetBoolean(11));

    public List<Question> Search(string keyword, string? topic, int? difficulty) => Rows($"""
        SELECT {Columns} FROM Questions q
        WHERE ($p0='' OR instr(lower(q.Title||' '||q.KnowledgePoint||' '||q.Explanation),lower($p0))>0)
          AND ($p1 IS NULL OR KnowledgePoint=$p1) AND ($p2 IS NULL OR Difficulty=$p2)
        ORDER BY q.Id DESC
        """, MapQuestion, keyword, topic, difficulty);

    // 精确匹配优先，第二批放宽难度，最后跨知识点补题。单次查询天然去重。
    public List<Question> Draw(QuizOptions o) => Rows($"""
        SELECT {Columns} FROM Questions q WHERE ($p3 IS NULL OR q.Subjective=$p3) ORDER BY
        CASE WHEN $p0 IS NOT NULL AND KnowledgePoint<>$p0 THEN 2
             WHEN $p1 IS NOT NULL AND Difficulty<>$p1 THEN 1 ELSE 0 END,
        RANDOM() LIMIT $p2
        """, MapQuestion, o.KnowledgePoint, o.Difficulty, o.Count, o.Subjective);

    public List<string> Topics() => Rows("SELECT DISTINCT KnowledgePoint FROM Questions ORDER BY KnowledgePoint", r => r.GetString(0));

    public int SaveQuestion(Question q)
    {
        object[] values = [q.Title, q.OptionA, q.OptionB, q.OptionC, q.OptionD, q.CorrectAnswer, q.Explanation, q.KnowledgePoint, q.Difficulty, q.Source, q.Subjective];
        if (q.Id == 0)
        {
            Exec("""
                INSERT INTO Questions(Title,OptionA,OptionB,OptionC,OptionD,CorrectAnswer,Explanation,KnowledgePoint,Difficulty,Source,Subjective)
                VALUES($p0,$p1,$p2,$p3,$p4,$p5,$p6,$p7,$p8,$p9,$p10)
                """, values);
            return Int("SELECT last_insert_rowid()");
        }
        if (Exec("""
            UPDATE Questions SET Title=$p0,OptionA=$p1,OptionB=$p2,OptionC=$p3,OptionD=$p4,CorrectAnswer=$p5,
                Explanation=$p6,KnowledgePoint=$p7,Difficulty=$p8,Source=$p9,Subjective=$p10 WHERE Id=$p11
            """, [.. values, q.Id]) != 1) throw new InvalidOperationException("题目已不存在，请刷新题库。");
        return q.Id;
    }

    public void DeleteQuestion(int id)
    {
        if (Int("SELECT EXISTS(SELECT 1 FROM QuizRecords WHERE QuestionId=$p0)", id) != 0)
            throw new InvalidOperationException("这道题已有作答历史，可编辑内容，不能删除。");
        Exec("DELETE FROM Questions WHERE Id=$p0", id);
    }

    public List<WrongQuestion> Mistakes() => Rows($"""
        SELECT {Columns}, w.Id,w.WrongCount,w.LastWrongAt,w.LastReviewedAt,w.Mastered,
               r.IsCorrect,r.CreatedAt,
               (SELECT x.UserAnswer FROM QuizRecords x WHERE x.UserId=$owner AND x.QuestionId=q.Id AND x.IsCorrect=0 ORDER BY x.Id DESC LIMIT 1)
        FROM WrongQuestions w JOIN Questions q ON q.Id=w.QuestionId
        JOIN QuizRecords r ON r.Id=(SELECT MAX(Id) FROM QuizRecords WHERE UserId=$owner AND QuestionId=q.Id AND Points IS NOT NULL)
        WHERE w.UserId=$owner
        """, r => new WrongQuestion(r.GetInt32(12), MapQuestion(r), r.GetInt32(13), r.GetDateTime(14), Date(r, 15),
        r.GetBoolean(16), !r.GetBoolean(17), r.GetDateTime(18), r.GetString(19)));

    public void Mark(int questionId, bool mastered) =>
        Exec("UPDATE WrongQuestions SET Mastered=$p0 WHERE UserId=$owner AND QuestionId=$p1", mastered, questionId);
}
