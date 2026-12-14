namespace AIStudyQuest.Services;

public sealed class QuestionService(Database db)
{
    public List<Question> Search(string keyword = "", string? topic = null, int? difficulty = null) =>
        db.Read(s => s.Search(keyword.Trim(), topic, difficulty));
    public List<string> Topics() => db.Read(s => s.Topics());
    public void Delete(int id) => db.Write(s => { s.DeleteQuestion(id); return true; });
    public int Save(Question question) => db.Write(s => s.SaveQuestion(Validate(question)));

    public int Import(IEnumerable<Question> drafts)
    {
        var questions = drafts.Select(Validate).ToList();
        if (questions.Count == 0) throw new InvalidOperationException("请先勾选要入库的题目。");
        return db.Write(s =>
        {
            foreach (var q in questions) s.SaveQuestion(q with { Id = 0 });
            return questions.Count;
        });
    }

    public static string Error(Question q)
    {
        if (q.Title.Trim().Length is < 5 or > 300) return "题干应有 5～300 个字符";
        for (int i = 0; i < 4; i++)
            if (q.Options[i].Trim().Length is < 1 or > 300) return $"选项 {(char)('A' + i)} 需要填写 1～300 个字符";
        if (q.Options.Select(s => s.Trim()).Distinct().Count() < 4) return "请去除重复选项";
        if (q.CorrectAnswer is not ("A" or "B" or "C" or "D")) return "答案只能是 A、B、C、D 中的一个";
        if (q.KnowledgePoint.Trim().Length is < 1 or > 50) return "知识点应有 1～50 个字符";
        if (q.Difficulty is < 1 or > 3) return "难度应为 1～3";
        if (q.Explanation.Length > 500) return "解析最多 500 个字符";
        if (q.Source is not ("Local" or "AI")) return "未知的题目来源";
        return "";
    }

    public static Question Validate(Question q)
    {
        var error = Error(q);
        if (error != "") throw new ArgumentException(error);
        return q with
        {
            Title = q.Title.Trim(),
            OptionA = q.OptionA.Trim(),
            OptionB = q.OptionB.Trim(),
            OptionC = q.OptionC.Trim(),
            OptionD = q.OptionD.Trim(),
            KnowledgePoint = q.KnowledgePoint.Trim(),
            Explanation = q.Explanation.Trim()
        };
    }
}
