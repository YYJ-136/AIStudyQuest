namespace AIStudyQuest.Forms;

internal sealed class QuestionManageForm : StudyPage
{
    private readonly TextBox search;
    private readonly ComboBox topic, diff, kind;
    private readonly DataGridView table;
    private readonly Label footer, empty;
    private bool refreshing;
    private Question? Selected => table.CurrentRow?.Tag as Question;

    public QuestionManageForm(MainForm shell) : base(shell)
    {
        var body = Card(this, 24, 20, 908, 568, All);
        LabelAt(body, "共享题库", 18, 12, 200, 38, 18, true);
        Btn(body, "知识点学习", 395, 13, 121, 37, Notebook, false, RightTop);
        Btn(body, "导入 JSON", 528, 13, 109, 37, () => Shell.Go(5, import: true), false, RightTop);
        Btn(body, "导出 JSON", 648, 13, 109, 37, Export, false, RightTop);
        Btn(body, App.Admin ? "＋ 新增题目" : "申请加题", 768, 13, 120, 37, () => Edit(null), true, RightTop);
        LabelAt(body, "搜索", 17, 71, 54, 31, 14, true, Muted);
        search = Input(body, 73, 71, 210, "题干、知识点或解析");
        topic = Pick(body, 295, 71, 199, ["全部知识点"]);
        kind = Pick(body, 505, 71, 119, ["全部题型", "单选题", "主观题"]);
        diff = Pick(body, 636, 71, 124, ["全部难度", .. Difficulties]);
        Btn(body, "重置", 772, 68, 116, 35, () => { search.Clear(); topic.SelectedIndex = diff.SelectedIndex = kind.SelectedIndex = 0; });
        table = Table(body, 18, 120, 872, 368, ("编号", 66), ("题干", 0), ("知识点", 150), ("难度", 75), ("题型", 88), ("来源", 78));
        empty = LabelAt(body, "", 80, 230, 740, 58, 16, false, Muted, Wide, ContentAlignment.MiddleCenter);
        empty.BringToFront();
        footer = LabelAt(body, "", 18, 503, 405, 44, 14, false, Muted, Foot);
        Btn(body, "查看解析", 534, 507, 114, 39, () => With(q => { using var d = new DetailDialog(q); d.ShowDialog(this); }), false, End);
        if (App.Admin) Btn(body, "编辑", 660, 507, 108, 39, () => With(Edit), false, End);
        if (App.Admin) Btn(body, "删除", 780, 507, 108, 39, () => With(q =>
        {
            if (!Confirm("确定从题库删除这道题？\n" + Clip(q.Title, 70))) return;
            App.Bank.Delete(q.Id); Reload(true);
        }), false, End).Tint = Red;
        table.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Try(() => With(q => { if (App.Admin) Edit(q); else { using var d = new DetailDialog(q); d.ShowDialog(this); } })); };
        search.TextChanged += (_, _) => Try(() => Reload());
        topic.SelectedIndexChanged += (_, _) => Try(() => Reload());
        kind.SelectedIndexChanged += (_, _) => Try(() => Reload());
        diff.SelectedIndexChanged += (_, _) => Try(() => Reload());
        Reload(true);
    }
    private void Notebook()
    {
        using var d = new NotebookDialog(App, topic.SelectedIndex > 0 ? topic.Text : Selected?.KnowledgePoint);
        var choice = d.ShowDialog(this);
        if (choice == DialogResult.OK)
        {
            int n = App.Bank.Search("", d.Topic).Count;
            if (n > 0) Shell.Go(2, new QuizOptions(d.Topic, null, Math.Min(n, 10)));
        }
        else if (choice == DialogResult.Yes)
        {
            Shell.Go(5);
            if (Shell.Current is AiGeneratorForm ai) ai.FillMaterial(d.Topic, d.Material);
        }
    }
    private void With(Action<Question> action)
    {
        if (Selected is { } q) action(q); else Info("请选择一道题。");
    }
    private List<Question> Filter() => App.Bank.Search(search.Text, topic.SelectedIndex > 0 ? topic.Text : null,
        diff.SelectedIndex > 0 ? diff.SelectedIndex : null)
        .Where(q => kind.SelectedIndex == 0 || q.Subjective == (kind.SelectedIndex == 2)).ToList();
    private void Reload(bool reset = false, int selected = 0)
    {
        if (refreshing) return;
        refreshing = true;
        try
        {
            if (reset)
            {
                var previous = topic.Text;
                topic.Items.Clear(); topic.Items.Add("全部知识点"); topic.Items.AddRange(App.Bank.Topics().ToArray());
                topic.SelectedIndex = Math.Max(0, topic.Items.IndexOf(previous));
            }
            var rows = Filter();
            table.Rows.Clear();
            int focus = 0;
            foreach (var q in rows)
            {
                int i = table.Rows.Add(q.Id, q.Title, q.KnowledgePoint, Difficulties[q.Difficulty - 1], q.Kind, q.Source == "AI" ? "AI" : "本地");
                table.Rows[i].Tag = q;
                if (q.Id == selected) focus = i;
            }
            if (rows.Count > 0) table.CurrentCell = table.Rows[focus].Cells[1];
            empty.Visible = rows.Count == 0;
            empty.Text = topic.Items.Count == 1 ? "题库为空，请先新增题目或使用 AI 出题。" : "没有符合条件的题目，请尝试重置筛选。";
            footer.Text = $"共 {rows.Count} 道题     ·     " + (App.Admin ? "双击题目可编辑" : "双击查看解析，新增题目需审批");
        }
        finally { refreshing = false; }
    }
    private void Edit(Question? q)
    {
        using var editor = new QuestionDialog(q ?? (Question.Empty with { Subjective = kind.SelectedIndex == 2 }), App.Bank.Topics(), !App.Admin);
        if (editor.ShowDialog(this) != DialogResult.OK) return;
        if (!App.Admin)
        {
            App.Reviews.Apply([editor.Value]);
            Info("已提交申请，可在“申请与成绩”中查看审批结果。");
            Shell.Go(8);
            return;
        }
        int id = App.Bank.Save(editor.Value);
        refreshing = true; search.Clear(); kind.SelectedIndex = diff.SelectedIndex = topic.SelectedIndex = 0; refreshing = false;
        Reload(true, id);
    }
    private void Export()
    {
        var rows = Filter();
        if (rows.Count == 0) { Info("当前筛选没有题目。"); return; }
        using var file = new SaveFileDialog { Filter = "JSON 题库|*.json", FileName = "我的题库.json" };
        if (file.ShowDialog(this) == DialogResult.OK) File.WriteAllText(file.FileName, QuestionJson.Export(rows));
    }
}

internal sealed class QuestionDialog : DialogBase
{
    public Question Value { get; private set; }
    public QuestionDialog(Question q, List<string> topics, bool apply = false, bool revising = false) : base(revising ? "修改加题申请" : apply ? "申请添加题目" : q.Id == 0 ? "题目编辑 · 新题" : "题目编辑 · #" + q.Id, 694, 615)
    {
        Value = q;
        LabelAt(this, "题干", 23, 12, 120, 27, 15, true);
        var title = Input(this, 25, 43, 644, "请输入 5～300 个字符", 80, Wide, true); title.Text = q.Title;
        var kind = Pick(this, 473, 8, 195, ["单选题", "主观题"], q.Subjective ? 1 : 0);
        kind.Enabled = q.Id == 0;
        var choices = new Panel { BackColor = White }.At(this, 23, 130, 648, 219);
        List<TextBox> opts = [];
        for (int i = 0; i < 4; i++)
        {
            LabelAt(choices, Letters[i], 2, 6 + 53 * i, 32, 43, 16, true, Green);
            var input = Input(choices, 36, 5 + 53 * i, 610, "选项内容", 46, Wide, true); input.Text = q.Options[i]; opts.Add(input);
        }
        var referenceLabel = LabelAt(this, "参考答案（必填，最多 2000 字）", 25, 134, 540, 29, 15, true, Green);
        var reference = Input(this, 25, 169, 644, "允许等义表达，写明完整的参考答案。", 167, Wide, true);
        reference.MaxLength = 2000;
        if (q.Subjective) reference.Text = q.CorrectAnswer;
        var choiceLabel = LabelAt(this, "正确答案", 23, 349, 125, 25); LabelAt(this, "难度", 166, 349, 125, 25); LabelAt(this, "知识点（可输入新分类）", 318, 349, 327, 25);
        var answer = Pick(this, 25, 379, 123, Letters, Array.IndexOf(Letters, q.CorrectAnswer));
        var difficulty = Pick(this, 168, 379, 130, Difficulties, q.Difficulty - 1);
        var topic = Pick(this, 320, 379, 349, topics, -1, true); topic.Text = q.KnowledgePoint;
        var explainLabel = LabelAt(this, "答案解析", 23, 417, 620, 26);
        var explanation = Input(this, 25, 447, 644, "补充解题步骤，最多 500 个字符", 91, Wide, true);
        explanation.Text = q.Explanation;
        void ChangeType()
        {
            bool essay = kind.SelectedIndex == 1;
            choices.Visible = answer.Visible = choiceLabel.Visible = !essay;
            reference.Visible = referenceLabel.Visible = essay;
            explainLabel.Text = essay ? "评分要点（必填，分值合计 10 分）" : "答案解析";
            explanation.PlaceholderText = essay ? "例如：指出排序子句 4 分，解释升序参数 3 分，给出示例 3 分。" : "补充解题步骤，最多 500 个字符";
        }
        kind.SelectedIndexChanged += (_, _) => ChangeType();
        ChangeType();
        Btn(this, "取消", 440, 554, 104, 40, () => DialogResult = DialogResult.Cancel);
        Btn(this, revising ? "保存修改" : apply ? "提交申请" : "保存", 556, 554, 113, 40, () =>
        {
            var revised = q with
            {
                Title = title.Text,
                OptionA = opts[0].Text,
                OptionB = opts[1].Text,
                OptionC = opts[2].Text,
                OptionD = opts[3].Text,
                Subjective = kind.SelectedIndex == 1,
                CorrectAnswer = kind.SelectedIndex == 1 ? reference.Text : answer.Text,
                Difficulty = difficulty.SelectedIndex + 1,
                KnowledgePoint = topic.Text,
                Explanation = explanation.Text.Trim()
            };
            Value = QuestionService.Validate(revised);
            if (Value.Explanation.Length < 5 && !Confirm("解析较短，仍要保存吗？")) return;
            DialogResult = DialogResult.OK;
        }, true);
    }
}

internal sealed class DetailDialog : DialogBase
{
    public DetailDialog(Question q, string? choice = null, string extra = "") : base("题目与解析", 686, 510)
    {
        LabelAt(this, $"{q.KnowledgePoint}   /   {Difficulties[q.Difficulty - 1]}", 24, 15, 633, 33, 17, true, Green);
        var t = Reading(this, 28, 64, 628, 368); t.Font = Face(16);
        t.Text = Explain(q, choice) + (extra == "" ? "" : "\r\n\r\n" + extra);
        Btn(this, "关闭", 540, 450, 116, 39, () => Close(), true);
    }
}
