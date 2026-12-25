namespace AIStudyQuest.Forms;

internal sealed class AiGeneratorForm : StudyPage
{
    private readonly TextBox topic, notes, preview;
    private readonly ComboBox difficulty, kind;
    private readonly NumericUpDown count;
    private readonly ActionButton generate, save, stop, selectAll;
    private readonly DataGridView table;
    private readonly Label status;
    private readonly List<Draft> rows = [];
    private readonly HashSet<int> selected = [];
    private int selectableCount;
    private AiConfig config { get => App.AiSettings; set => App.AiSettings = value; }
    private CancellationTokenSource? pending;
    private int Index => table.CurrentRow?.Index ?? -1;

    public AiGeneratorForm(MainForm shell) : base(shell)
    {
        var top = Card(this, 24, 20, 908, 208, Wide);
        LabelAt(top, "AI 出题中心", 18, 9, 242, 36, 18, true);
        LabelAt(top, "题型", 314, 10, 50, 31, 14, true, Muted);
        kind = Pick(top, 366, 11, 120, ["单选题", "主观题"]);
        Btn(top, "接口设置", 778, 10, 110, 33, Configure, false, RightTop);
        LabelAt(top, "知识点", 18, 54, 65, 30, 14, true, Muted);
        topic = Input(top, 85, 56, 218, "例如 C# 继承与多态");
        topic.MaxLength = 50;
        LabelAt(top, "难度", 314, 54, 50, 30, 14, true, Muted);
        difficulty = Pick(top, 366, 56, 96, Difficulties, 1);
        LabelAt(top, "题数", 473, 55, 46, 32, 14, false, Muted);
        count = Number(top, 522, 56, 75, 1, 20, 5);
        LabelAt(top, "笔记", 18, 101, 64, 30, 14, true, Muted);
        LabelAt(top, "选填", 18, 131, 64, 25, 12, false, Muted);
        notes = Input(top, 85, 102, 511, "也可以粘贴笔记。点击生成后，笔记和知识点会发送给所设接口。", 81, Wide, true);
        notes.MaxLength = 6000;
        generate = Btn(top, "生成候选题", 626, 56, 155, 40, () => _ = Generate(), true, RightTop);
        stop = Btn(top, "取消", 789, 56, 98, 40, () => pending?.Cancel(), false, RightTop);
        Btn(top, "导入 JSON", 626, 106, 126, 35, LoadFile, false, RightTop);
        Btn(top, "离线样例", 761, 106, 126, 35, () => LoadLocal(kind.SelectedIndex == 1 ? EssayExample : Database.Resource("Assets.candidates.json"), "本地样例，未调用 AI"), false, RightTop);
        Btn(top, "使用本地题库", 626, 149, 261, 35, () => Shell.Go(1), false, RightTop);

        var main = Card(this, 24, 243, 908, 345, All);
        status = LabelAt(main, "", 16, 5, 873, 46, 13, false, Muted, Wide);
        table = Table(main, 16, 54, 491, 211, ("选", 49), ("序号", 62), ("候选题", 0), ("检查结果", 157));
        table.Anchor = AnchorStyles.Top | Foot;
        table.Columns.RemoveAt(0);
        table.Columns.Insert(0, new DataGridViewCheckBoxColumn { HeaderText = "选", Width = S(45), ReadOnly = true });
        table.CellClick += (_, e) => { if (e.RowIndex >= 0 && e.ColumnIndex == 0) Toggle(e.RowIndex); };
        table.KeyDown += (_, e) => { if (e.KeyCode == Keys.Space && Index >= 0) { e.Handled = true; Toggle(Index); } };
        table.SelectionChanged += (_, _) => Detail();
        table.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && e.ColumnIndex > 0) Try(Edit); };
        preview = Reading(main, 524, 59, 361, 205);
        Btn(main, "编辑选中题", 16, 284, 127, 39, Edit, false, Foot);
        Btn(main, "清空候选", 155, 284, 119, 39, () =>
        {
            if (!ReplaceAllowed()) return;
            rows.Clear(); selected.Clear(); RefreshTable(); Hint();
        }, false, Foot);
        selectAll = Btn(main, "全选", 286, 284, 112, 39, ToggleAll, false, Foot);
        save = Btn(main, "确认入库", 707, 284, 178, 39, Save, false, End);
        Hint(); RefreshTable();
    }
    private const string EssayExample = """
        [{"subjective":true,"title":"请说明 SQL 中 GROUP BY 和 ORDER BY 的区别，并写出按成绩升序排列的示例。","knowledgePoint":"SQLite","difficulty":2,
        "correctAnswer":"GROUP BY 用于按列分组，ORDER BY 用于排序。示例：SELECT * FROM Students ORDER BY Score ASC。",
        "explanation":"正确解释分组 3 分，解释排序 3 分，给出能按成绩升序排列的 SQL 示例 4 分。"}]
        """;
    internal void FillMaterial(string knowledge, string material)
    {
        topic.Text = knowledge; notes.Text = material;
        Status(config.Ready ? "已填入学习资料，核对内容后点击生成。" : "已填入学习资料。请先配置接口，点击生成后才会发送。");
    }
    private void Hint()
    {
        generate.Enabled = config.Ready && pending == null;
        stop.Enabled = pending != null;
        CountSelected();
        Status(config.Ready ? "请核对题目的答案和解析。可逐题勾选，也可点击全选，再按账号权限入库或提交审核。" : "未配置 AI 服务。请打开接口设置，或用离线样例、JSON 文件练习审核。");
    }
    private void Status(string text, bool error = false)
    {
        status.Text = text; status.ForeColor = error ? Red : Muted;
    }
    private void Configure()
    {
        if (pending != null) return;
        using var d = new DialogBase("接口设置 · 仅本次运行有效", 624, 450);
        LabelAt(d, "API 基础地址或完整接口地址", 23, 15, 570, 34, 15, true);
        var url = Input(d, 25, 56, 570, "https://服务地址/v1"); url.Text = config.Url;
        LabelAt(d, "例如 https://ai.hongyun.chat/v1。可在平台的「使用密钥」里核对接口协议与模型 ID。", 23, 91, 575, 48, 13, false, Muted);
        LabelAt(d, "接口协议", 23, 149, 250, 27);
        var protocol = Pick(d, 25, 183, 260, ["按地址判断（基础地址默认 Chat）", "Chat Completions", "Responses"], (int)config.Protocol);
        LabelAt(d, "模型 API ID", 303, 149, 290, 27);
        var model = Input(d, 305, 183, 290); model.Text = config.Model;
        LabelAt(d, "API Key", 23, 234, 380, 27);
        var key = Input(d, 25, 268, 570); key.UseSystemPasswordChar = true; key.Text = config.Key;
        LabelAt(d, "若平台示例写着 wire_api = responses，请选 Responses。密钥仅在本次运行中使用。", 23, 311, 575, 28, 13, false, Muted);
        var endpoint = LabelAt(d, "", 23, 343, 575, 34, 13, false, Muted);
        AiConfig ReadConfig() => new(url.Text.Trim(), model.Text.Trim(), key.Text.Trim(), (AiProtocol)protocol.SelectedIndex);
        void PreviewEndpoint()
        {
            try
            {
                endpoint.Text = string.IsNullOrWhiteSpace(url.Text) ? "填入地址后可预览实际请求地址。" :
                    "实际请求  " + ReadConfig().ResolveEndpoint().Uri.GetLeftPart(UriPartial.Path);
                endpoint.ForeColor = Muted;
            }
            catch (ArgumentException ex)
            {
                endpoint.Text = ex.Message;
                endpoint.ForeColor = Red;
            }
        }
        url.TextChanged += (_, _) => PreviewEndpoint();
        protocol.SelectedIndexChanged += (_, _) => PreviewEndpoint();
        PreviewEndpoint();
        Btn(d, "应用设置", 448, 387, 146, 41, () =>
        {
            var updated = ReadConfig();
            if (updated.Url.Length > 0) updated.ResolveEndpoint();
            config = updated;
            d.Close();
            Hint();
        }, true);
        d.ShowDialog(this);
    }
    private bool ReplaceAllowed() => pending == null && (rows.Count == 0 || Confirm("这会替换当前候选题，是否继续？"));
    public void LoadFile()
    {
        if (pending != null) return;
        using var file = new OpenFileDialog { Filter = "JSON 题库|*.json" };
        if (file.ShowDialog(this) != DialogResult.OK) return;
        if (new FileInfo(file.FileName).Length > 5_000_000) { Status("文件超过 5 MB，请分批导入。", true); return; }
        LoadLocal(File.ReadAllText(file.FileName), "来自本地 JSON");
    }
    internal void LoadLocal(string raw, string caption)
    {
        if (!ReplaceAllowed()) return;
        try { Replace(QuestionJson.Parse(raw, topic.Text), caption); }
        catch (JsonException) { Status("JSON 格式无法解析，请检查数组结构与引号。现有候选题已保留。", true); }
    }
    private async Task Generate()
    {
        if (!ReplaceAllowed() || !config.Ready) return;
        using var cts = new CancellationTokenSource(); pending = cts;
        Hint(); Status("正在生成候选题…   可随时取消。");
        var api = new AiQuestionService(config);
        try
        {
            var result = await api.GenerateAsync(topic.Text.Trim(), notes.Text, (int)count.Value, difficulty.SelectedIndex + 1, cts.Token, kind.SelectedIndex == 1);
            if (!IsDisposed && !cts.IsCancellationRequested) Replace(result, "来自 AI，入库前请人工核对");
        }
        catch (Exception e)
        {
            if (!IsDisposed) Status(e switch
            {
                OperationCanceledException => cts.IsCancellationRequested ? "请求已取消。" : "请求超时，已重试一次。可先使用本地题库。",
                ArgumentException or InvalidOperationException or InvalidDataException => e.Message,
                _ => "网络或接口异常，未写入数据库。请检查地址和模型设置，也可使用本地题库。"
            }, true);
        }
        finally
        {
            pending = null;
            if (!IsDisposed) { generate.Enabled = config.Ready; stop.Enabled = false; CountSelected(); }
        }
    }
    private void Replace(List<Draft> items, string caption)
    {
        rows.Clear(); rows.AddRange(items); selected.Clear();
        RefreshTable(); Status($"共 {items.Count} 道候选题，{caption}。可单独勾选或全选，双击可编辑。");
    }
    private void RefreshTable(int current = 0)
    {
        table.Rows.Clear();
        selectableCount = 0;
        foreach (var draft in rows)
        {
            string error = QuestionService.Error(draft.Question);
            int i = table.Rows.Count;
            string note = error != "" ? error : draft.Warning == "" ? "待确认" : draft.Warning;
            table.Rows.Add(selected.Contains(i), i + 1, draft.Question.Title, note);
            table.Rows[i].Tag = error;
            if (error.Length == 0) selectableCount++;
            table.Rows[i].Cells[3].Style.ForeColor = error != "" ? Red : draft.Warning == "" ? Green : Rust;
        }
        if (rows.Count > 0) table.CurrentCell = table.Rows[Math.Min(current, rows.Count - 1)].Cells[2];
        Detail(); CountSelected();
    }
    private void Detail()
    {
        if (preview == null) return;
        if (Index < 0 || Index >= rows.Count) { preview.Text = "请先生成或导入题目。\r\n\r\n选中一行即可核对题面、参考答案和知识点。"; return; }
        var d = rows[Index]; var q = d.Question;
        string issue = QuestionService.Error(q);
        preview.Text = $"第 {Index + 1} 题    {q.KnowledgePoint} / {Difficulties[q.Difficulty - 1]}\r\n{(issue == "" ? d.Warning : issue)}\r\n{Explain(q)}";
    }
    private void CountSelected()
    {
        save.Text = (App.Admin ? "确认入库" : "提交申请") + $"（{selected.Count}）";
        save.Enabled = pending == null && selected.Count > 0;
        selectAll.Text = selectableCount > 0 && selected.Count == selectableCount ? "取消全选" : "全选";
        selectAll.Enabled = pending == null && selectableCount > 0;
    }
    private void ToggleAll()
    {
        if (pending != null || selectableCount == 0) return;
        bool select = selected.Count < selectableCount;
        selected.Clear();
        foreach (DataGridViewRow row in table.Rows)
        {
            bool check = select && row.Tag is "";
            if (check) selected.Add(row.Index);
            row.Cells[0].Value = check;
        }
        CountSelected();
        int skipped = rows.Count - selectableCount;
        Status(!select ? "已取消所有勾选。" : skipped == 0
            ? $"已勾选全部 {selected.Count} 道题，请核对后提交。"
            : $"已勾选 {selected.Count} 道题，另有 {skipped} 道校验未通过，请编辑后勾选。");
    }
    private void Toggle(int i)
    {
        if (pending != null) return;
        string issue = (string)table.Rows[i].Tag!;
        if (issue != "") { Status($"第 {i + 1} 题：{issue}，请编辑后再勾选。", true); return; }
        if (!selected.Add(i)) selected.Remove(i);
        table.Rows[i].Cells[0].Value = selected.Contains(i); CountSelected();
        Status($"已勾选 {selected.Count} 道题，确认前请核对题干、选项与正确答案。");
    }
    private void Edit()
    {
        int i = Index; if (i < 0 || pending != null) return;
        using var dialog = new QuestionDialog(rows[i].Question, App.Bank.Topics());
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        rows[i] = new(dialog.Value, dialog.Value.Explanation.Length < 5 ? "建议补充解析" : "");
        selected.Remove(i); RefreshTable(i); Status("题目已更新，请重新核对并勾选。");
    }
    private void Save()
    {
        if (pending != null || selected.Count == 0) return;
        var items = selected.Order().Select(i => rows[i].Question).ToList();
        if (!App.Admin)
        {
            if (!Confirm($"将 {items.Count} 道题提交给管理员审批吗？审核通过后才会加入共享题库。")) return;
            int count = App.Reviews.Apply(items);
            Shell.UpdatePending();
            foreach (int i in selected.OrderDescending()) rows.RemoveAt(i);
            selected.Clear(); RefreshTable();
            Status($"已提交 {count} 道题，可在“申请与成绩”查看进度。");
            return;
        }
        var warn = items.Count(q => q.Explanation.Length < 5);
        if (!Confirm($"已核对所选 {items.Count} 题的题面与答案，确认写入题库吗？" + (warn > 0 ? $"\n其中 {warn} 题缺少详细解析。" : ""))) return;
        int n = App.Bank.Import(items);
        foreach (int i in selected.OrderDescending()) rows.RemoveAt(i);
        selected.Clear(); RefreshTable(); Status($"已保存 {n} 题。可以到题库查看或继续审核。");
    }
    public override bool CanLeave()
    {
        bool leave = (pending == null && rows.Count == 0) || Confirm("离开会取消正在进行的请求，并放弃尚未入库的候选题。确定离开吗？");
        if (leave) pending?.Cancel();
        return leave;
    }
    protected override void Dispose(bool disposing) { if (disposing) pending?.Cancel(); base.Dispose(disposing); }
}
