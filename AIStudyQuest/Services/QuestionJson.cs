using System.Text.Encodings.Web;
namespace AIStudyQuest.Services;

public static class QuestionJson
{
    public static string Export(IEnumerable<Question> items) =>
        JsonSerializer.Serialize(items.Select(q => new
        {
            q.Subjective,
            q.Title,
            q.OptionA,
            q.OptionB,
            q.OptionC,
            q.OptionD,
            q.CorrectAnswer,
            q.Explanation,
            q.KnowledgePoint,
            q.Difficulty
        }), new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

    public static List<Draft> Parse(string raw, string topic = "", string source = "Local")
    {
        string json = raw.Trim();
        const string fence = "\u0060\u0060\u0060";
        int start = json.IndexOf(fence, StringComparison.Ordinal);
        if (start >= 0 && !json.StartsWith('['))
        {
            int end = json.IndexOf(fence, start + 3, StringComparison.Ordinal);
            if (end > start) json = json[(start + 3)..end].Trim();
            if (json.StartsWith("json", StringComparison.OrdinalIgnoreCase)) json = json[4..].Trim();
        }
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true });
        if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() is < 1 or > 1000)
            throw new InvalidDataException("需要包含 1～1000 道题的 JSON 数组。");
        var drafts = new List<Draft>();
        foreach (var row in doc.RootElement.EnumerateArray())
        {
            var fields = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
            if (row.ValueKind == JsonValueKind.Object)
                foreach (var field in row.EnumerateObject()) fields[field.Name] = field.Value;
            string Field(string name) => fields.TryGetValue(name, out var v) && v.ValueKind == JsonValueKind.String
                ? v.GetString()!.Trim() : "";
            List<string> notices = [];
            string kp = Field("knowledgePoint");
            if (kp == "" && topic != "") { kp = topic.Trim(); notices.Add("已补知识点"); }
            if (!fields.TryGetValue("difficulty", out var d) || d.ValueKind != JsonValueKind.Number
                || !d.TryGetInt32(out int difficulty) || difficulty is < 1 or > 3)
            { difficulty = 1; notices.Add("难度已改为简单"); }
            bool essay = fields.TryGetValue("subjective", out var kind) && kind.ValueKind == JsonValueKind.True;
            var q = new Question(Field("title"), Field("optionA"), Field("optionB"), Field("optionC"), Field("optionD"),
                essay ? Field("correctAnswer") : Field("correctAnswer").ToUpperInvariant(), Field("explanation"), kp, difficulty, source, Subjective: essay);
            if (q.Explanation.Length < 5) notices.Add("建议补充解析");
            drafts.Add(new Draft(q, string.Join("，", notices)));
        }
        return drafts;
    }
}
