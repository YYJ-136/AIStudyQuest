namespace AIStudyQuest.Forms;

internal sealed class NotebookDialog : DialogBase
{
    public string Topic { get; private set; }
    public string Material { get; private set; } = "";
    private readonly TextBox guide, notes;
    private readonly NotebookService notebook;
    private string original = "";
    public NotebookDialog(StudyApp app, string? initial) : base("知识点学习与笔记", 764, 616)
    {
        notebook = app.Notebook;
        var available = app.Bank.Topics();
        var keys = available.Union(notebook.Read().Keys).ToList();
        if (keys.Count == 0) keys.Add("C# 基础");
        Topic = initial != null && keys.Contains(initial) ? initial : keys[0];
        LabelAt(this, "知识点", 22, 19, 93, 34, 16, true);
        var topic = Pick(this, 108, 22, 300, keys, keys.IndexOf(Topic));
        var stats = LabelAt(this, "", 437, 19, 301, 32, 14, false, Green, RightTop, ContentAlignment.MiddleRight);
        guide = Reading(this, 26, 75, 714, 237);
        LabelAt(this, "我的笔记", 22, 327, 201, 30, 16, true);
        LabelAt(this, "保存在当前学习档案中，最多 5000 字", 335, 328, 400, 28, 13, false, Muted, RightTop, ContentAlignment.MiddleRight);
        notes = Input(this, 25, 366, 714, "写下自己的理解、例题与疑问", 151, Wide, true); notes.MaxLength = 5000;
        var save = Btn(this, "保存笔记", 25, 546, 117, 42, () => { SaveNote(); Info("笔记已保存。"); });
        var ai = Btn(this, "带到 AI 出题", 416, 546, 148, 42, () =>
        {
            SaveNote();
            Material = notes.Text.Trim().Length > 0 ? notes.Text.Trim() : guide.Text;
            DialogResult = DialogResult.Yes;
        });
        var practice = Btn(this, "专项练习", 578, 546, 161, 42, () =>
        {
            SaveNote(); DialogResult = DialogResult.OK;
        }, true);
        void ShowTopic()
        {
            guide.Text = NotebookService.Guide(Topic).ReplaceLineEndings("\r\n");
            original = notes.Text = notebook.Read().GetValueOrDefault(Topic, "");
            var t = app.Stats.Get().Topics.FirstOrDefault(x => x.Topic == Topic);
            stats.Text = t == null ? "该知识点暂无题目" : $"已练 {t.Covered} / {t.Available} 题     正确率 {Rate(t.Count, t.Correct)}";
            practice.Enabled = t != null;
        }
        topic.SelectionChangeCommitted += (_, _) => Try(() =>
        {
            if (!AllowChange()) { topic.SelectedIndex = keys.IndexOf(Topic); return; }
            Topic = keys[topic.SelectedIndex]; ShowTopic();
        });
        FormClosing += (_, e) => { if (!AllowChange()) e.Cancel = true; };
        ShowTopic();
    }
    private void SaveNote()
    {
        if (notes.Text == original) return;
        notebook.Save(Topic, notes.Text); original = notes.Text;
    }
    private bool AllowChange()
    {
        if (notes.Text == original) return true;
        var option = MessageBox.Show(this, "笔记已修改，是否保存？", "学习笔记", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (option == DialogResult.Yes)
        {
            try { SaveNote(); } catch (Exception e) { Failure(e); return false; }
        }
        return option != DialogResult.Cancel;
    }
}
