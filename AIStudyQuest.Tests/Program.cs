using AIStudyQuest.Data;
using AIStudyQuest.Models;
using AIStudyQuest.Services;
using AIStudyQuest.Forms;
using AIStudyQuest.Helpers;
using Microsoft.Data.Sqlite;
using System.Net;
using System.Text.Json;
using System.Drawing.Imaging;
using System.Text;

namespace AIStudyQuest.Tests;

internal static partial class Program
{
    private static int checks;
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "AIStudyTests-" + Guid.NewGuid().ToString("N"));
    private static readonly DateTime Today = new(2026, 12, 14, 10, 0, 0);
    private static void Expect(bool ok, string name)
    {
        if (!ok) throw new Exception("未通过  " + name);
        Console.WriteLine($"通过 {++checks:00}  {name}");
    }
    private static void Throws<T>(Action f, string name) where T : Exception
    {
        try { f(); } catch (T) { Expect(true, name); return; }
        throw new Exception("未按预期拒绝  " + name);
    }
    private static StudyApp New(string name, bool seed = true, bool demo = false)
    {
        var db = new Database(Path.Combine(Root, name + ".db"));
        db.Initialize(seed);
        var session = db.NeedsSetup ? db.Register("testadmin", "local-test", true) : db.Login("testadmin", "local-test");
        return new StudyApp(session, demo);
    }
    private static Answer Right(Question q) => new(q, q.CorrectAnswer, 11);
    private static Answer Wrong(Question q) => new(q, q.CorrectAnswer == "A" ? "C" : "A", 14);

    [STAThread]
    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Directory.CreateDirectory(Root);
        try
        {
            var app = New("main"); var bank = app.Bank;
            var all = bank.Search();
            Expect(all.Count == 30 && all.Select(q => q.Title).Distinct().Count() == 30
                && all.GroupBy(q => q.KnowledgePoint).Count() == 5 && all.GroupBy(q => q.Difficulty).All(g => g.Count() == 10), "初始 30 题，5 个知识点，3 档难度");
            Expect(!app.Db.Initialize() && bank.Search().Count == 30, "重复初始化不重置题库");
            var item = all[0] with { Id = 0, Title = "新增一题测试 ' 引号 100% _" };
            int id = bank.Save(item);
            Expect(New("main").Bank.Search("100% _", item.KnowledgePoint, item.Difficulty).Single().Id == id, "新增、特殊字符搜索与重启");
            item = item with { Id = id, Title = "改动之后的题干", CorrectAnswer = "B" };
            bank.Save(item);
            Expect(bank.Search("改动之后").Single() == item && bank.Search("改动之后", "不存在").Count == 0, "编辑与组合筛选");
            bank.Delete(id);
            Expect(bank.Search().Count == 30, "删除未关联的题目");
            var empty = New("empty", false);
            Expect(empty.Quizzes.BuildPaper(new()).Questions.Count == 0, "题库为空时返回空卷");
            empty.Bank.Import(all.Take(3));
            Expect(empty.Quizzes.BuildPaper(new()).Questions.Count == 3, "不足 10 题时取实际 3 题");
            foreach (var row in empty.Bank.Search()) empty.Bank.Delete(row.Id);
            Expect(New("empty").Bank.Search().Count == 0, "清空题库后重启不重复播种");
            var paper = app.Quizzes.BuildPaper(new("SQLite", 1, 10));
            Expect(paper.Questions.Count == 10 && paper.Questions.Distinct().Count() == 10 && paper.Questions.Take(2).All(q => q.Difficulty == 1)
                && paper.Questions.Take(6).All(q => q.KnowledgePoint == "SQLite") && paper.Notice.Length > 0, "抽题去重，逐级放宽难度和知识点");
            var first = all[0]; var second = all[1];
            Guid session = Guid.NewGuid();
            var quiz = app.Quizzes;
            var result = quiz.Submit(session, [Right(first), Wrong(second), new(all[2], "", 30)], false, Today);
            Expect(result.Correct == 1 && result.EarnedXP == 32 && result.Score == 33 && result.Unlocked.SequenceEqual(["初次通关"]), "交卷判分和未答计 0 XP");
            Throws<InvalidOperationException>(() => quiz.Submit(session, [Right(first)]), "同一场次禁止重复提交");
            Throws<InvalidOperationException>(() => bank.Delete(second.Id), "禁止删除关联历史的题目");
            var queue = app.Errors.Queue(false, Today);
            Expect(queue.Count == 2 && queue.All(x => x.Priority == 6) && queue[0].Wrong.Question.Id == second.Id, "未答进错题本与同分稳定排序");
            quiz.Submit(Guid.NewGuid(), [Wrong(second)], true, Today);
            var w = app.Errors.Queue(false, Today).First();
            Expect(w.Priority == 8 && w.Wrong.WrongCount == 2 && w.Wrong.LastReviewedAt.HasValue, "错题合并与复习同秒再次答错");
            quiz.Submit(Guid.NewGuid(), [Right(second)], true, Today.AddMinutes(2));
            Expect(app.Errors.Queue(false, Today.AddMinutes(3)).First(x => x.Wrong.Question.Id == second.Id).Priority == 6, "复习答对后最近答错项归零");
            Expect(app.Errors.Queue(false, Today.AddDays(4)).First().Priority == 7, "超过 3 天增加逾期权重");
            app.Errors.Mark(second.Id, true);
            Expect(app.Errors.Queue().Count == 1 && app.Errors.Queue(true).Single().Wrong.Question.Id == second.Id, "已掌握从复习队列排除");
            quiz.Submit(Guid.NewGuid(), [Wrong(second)], false, Today.AddDays(1));
            Expect(app.Errors.Queue(true).Count == 0 && app.Errors.Queue().Count == 2, "再次答错自动取消掌握");
            var prior = app.Stats.Get(7, Today.AddDays(1));
            Expect(prior.Totals.Attempts == 6 && prior.Totals.Covered == 3 && prior.Totals.Reviews == 2
                && prior.Days[^1].Count == 1 && prior.Days[^2].Count == 5 && prior.Profile.StudyDays == 2, "答题次数、覆盖、复习、每日趋势及连续天数");
            Throws<SqliteException>(() => quiz.Submit(Guid.NewGuid(), [Wrong(first), Wrong(first with { Id = 99999 })]), "外键异常触发事务回滚");
            var after = app.Stats.Get();
            Expect(after.Totals == prior.Totals && after.Profile == prior.Profile, "失败时不留下半场记录、错题或 XP");
            var big = quiz.Submit(Guid.NewGuid(), all.Take(10).Select(Right).ToList(), false, Today.AddDays(2));
            Expect(big.Correct == 10 && big.Score == 100 && big.EarnedXP == 120 && big.Profile.StudyDays == 3
                && big.Profile.Level == big.Profile.TotalXP / 100 + 1 && big.Unlocked.Contains("连续学习"), "10 题全对、升级、连续学习达标");
            for (int i = 0; i < 18; i++) quiz.Submit(Guid.NewGuid(), [Right(second)], true, Today.AddDays(2));
            for (int i = 0; i < 3; i++) quiz.Submit(Guid.NewGuid(), all.Select(Right).ToList(), false, Today.AddDays(4));
            var end = New("main").Stats.Get();
            Expect(end.Badges.All(x => x.IsUnlocked) && end.Badges[0].UnlockedAt == Today && end.Profile.StudyDays == 1, "四项成就解锁、首次时间保留及连续中断");
            Expect(end.Topics.Sum(x => x.Count) == end.Totals.Attempts && end.Topics.Sum(x => x.Correct) == end.Totals.Correct, "按知识点汇总与总计一致");
            bank.Save(first with { Title = "改动历史题的内容" });
            Expect(app.Stats.History().Last().Answer.Question == first, "题面变更不覆盖历史快照");
            var backup = Path.Combine(Root, "backup.db"); app.Db.Backup(backup);
            Expect(New("backup").Stats.Get().Totals == end.Totals, "备份恢复可用");
            File.SetAttributes(backup, FileAttributes.ReadOnly);
            try { Throws<IOException>(() => New("backup"), "只读数据库阻止初始化"); }
            finally { File.SetAttributes(backup, FileAttributes.Normal); }
            var plan = StatisticsService.Recommend(end with { Profile = end.Profile with { Focus = "SQLite", Minutes = 5 } }, app.Errors.Queue());
            Expect(plan.Topic == "SQLite" && plan.Count <= 2, "个性化范围及时间预算");
            var broken = new Database(Path.Combine(Root, "bad.db"));
            File.WriteAllText(broken.FilePath, "not a database");
            Throws<SqliteException>(() => broken.Initialize(), "损坏数据库安全退出");
            var emptyAttempt = QuizService.Grade(new Answer(first, "", 30));
            Expect(!emptyAttempt.IsCorrect && emptyAttempt.XP == 0, "未作答独立计分");
            Expect(StatisticsService.Recommend(end with { Profile = end.Profile with { Focus = "SQLite", Skill = 1 } }, []).Difficulty <= 2, "按当前水平调整推荐难度");
            app.Notebook.Save("WinForms", "事件处理与计时");
            Expect(New("main").Notebook.Read()["WinForms"] == "事件处理与计时", "知识点笔记持久化");
            app.Notebook.Save("WinForms", "");
            Expect(app.Notebook.Read().Count == 0, "清空单个知识点笔记");
            var legacy = New("legacy");
            legacy.Db.Write(s => s.Exec("ALTER TABLE UserProfile DROP COLUMN TopicNotes; PRAGMA user_version=1;"));
            Expect(New("legacy").Notebook.Read().Count == 0 && legacy.Bank.Search().Count == 30, "旧数据库升级保留题库");
            TimerChecks(all);
            AiChecks(app).GetAwaiter().GetResult();
            ExtendedTimerChecks();
            VersionTwo();
            if (args.Length > 0 && args[0] == "--ui") UiChecks(args.Length > 1 ? args[1] : Root);
            Console.WriteLine($"ALL PASSED ({checks})");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally
        {
            foreach (string f in Directory.EnumerateFiles(Root, "*.db")) File.Delete(f);
            if (!Directory.EnumerateFileSystemEntries(Root).Any()) Directory.Delete(Root);
        }
    }

    private static void TimerChecks(List<Question> all)
    {
        long now = 0; var run = new QuizSession(all.Take(2).ToList(), 10, () => now);
        run.Choose(2); now = 6200; run.Move(1); now = 7900; run.Move(-1);
        Expect(run.Choice == "C" && run.Remaining == 4, "往返切题保留选择与耗时");
        now = 11800;
        Expect(!run.Choose(0) && run.Tick() && run.Index == 1 && run.Remaining == 9, "超时锁定选项并自动跳题");
        now = 21900;
        Expect(run.Tick() && run.Finished && run.Answers().All(a => a.Seconds == 10), "末题超时结束与耗时封顶");
        var single = new QuizSession([all[0]], 30, () => now);
        Expect(!single.Move(-1) && !single.Move(1) && single.Answered == 0, "单题上下界");
    }

    private static void ExtendedTimerChecks()
    {
        var app = New("long-quiz");
        var paper = app.Quizzes.BuildPaper(new(Count: 2, Seconds: 300));
        long now = 0;
        var run = new QuizSession(paper.Questions, 300, () => now);
        now = 61000;
        Expect(run.Remaining == 239 && run.Choose(1) && run.Move(1), "超过 30 秒仍可作答与换题");
        now += 89000;
        Expect(run.Move(-1) && run.Remaining == 239 && run.Choice == "B", "长时限逐题独立计时");
        now += 239000;
        Expect(run.Tick() && run.Remaining == 211 && run.Index == 1, "5 分钟到期自动换题");
        now += 212000;
        Expect(run.Tick() && run.Finished && run.Answers().All(a => a.Seconds == 300), "末题超时结束，单题封顶 300 秒");
        app.Quizzes.Submit(run.Id, run.Answers());
        var restored = New("long-quiz");
        Expect(restored.Stats.Get().Totals.Seconds == 600 && restored.Stats.History().All(h => h.Answer.Seconds == 300),
            "长时限交卷、历史与累计时长持久化");
        Throws<ArgumentException>(() => app.Quizzes.BuildPaper(new(Seconds: 9)), "组卷拒绝低于 10 秒");
        Throws<ArgumentException>(() => app.Quizzes.BuildPaper(new(Seconds: 301)), "组卷拒绝超过 300 秒");
        Throws<ArgumentException>(() => new QuizSession(paper.Questions, 301), "计时拒绝超过 300 秒");
        Throws<ArgumentException>(() => QuizService.Grade(new Answer(paper.Questions[0], "A", 301)), "判分拒绝超过 300 秒");
    }

    private static async Task AiChecks(StudyApp app)
    {
        string sample = Database.Resource("Assets.candidates.json");
        string raw = "以下为题目\n\u0060\u0060\u0060json\n" + sample + "\n\u0060\u0060\u0060";
        var drafts = QuestionJson.Parse(raw);
        Expect(drafts.Count == 3 && drafts.All(x => QuestionService.Error(x.Question) == ""), "代码围栏和 JSON 数组解析");
        var valid = drafts[0].Question;
        foreach (string answer in new[] { "", "AB", "E" })
            Throws<ArgumentException>(() => app.Bank.Import([valid, valid with { CorrectAnswer = answer }]), "拒绝非法答案 [" + answer + "]");
        Expect(app.Bank.Search().Count == 30, "非法批次不写库");
        var fixedRow = QuestionJson.Parse("[{\"difficulty\":0}]", "C#", "AI").Single();
        Expect(fixedRow.Question.Difficulty == 1 && fixedRow.Question.KnowledgePoint == "C#" && fixedRow.Warning.Length > 0
            && QuestionService.Error(fixedRow.Question) != "", "难度纠正、知识点补全及缺题干提示");
        Throws<InvalidDataException>(() => AiQuestionService.Decode("not json", "C#"), "无效 AI 响应错误提示");
        Expect(QuestionJson.Parse(QuestionJson.Export([valid]))[0].Question == valid, "题库 JSON 导入导出往返");
        var mock = new Mock(sample);
        using var http = new HttpClient(mock);
        var api = new AiQuestionService(new("https://example.invalid/v1/", "test", "test"), http);
        var result = await api.GenerateAsync("C#", "", 3, 1, default);
        Expect(result.Count == 3 && result[0].Question.Source == "AI" && mock.Calls == 2 && app.Bank.Search().Count == 30,
            "模拟超时重试一次，解析兼容接口，确认前不入库");
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        try { await api.GenerateAsync("C#", "", 1, 1, cancel.Token); throw new Exception("未响应用户取消"); }
        catch (OperationCanceledException) { Expect(mock.Calls == 2, "取消后不再发请求"); }
        using var limited = new HttpClient(new Limited(sample));
        var busyApi = new AiQuestionService(new("https://example.invalid", "test", "test"), limited);
        var recovered = await busyApi.GenerateAsync("SQL", "", 3, 2, default);
        Expect(recovered.Count == 3, "模拟限流一次后恢复");
        var responses = new AiConfig("https://example.invalid/v1/", "test", "test", AiProtocol.Responses);
        Expect((responses with { Url = "https://example.invalid/v1/responses/", Protocol = AiProtocol.Auto }).ResolveEndpoint().Protocol == AiProtocol.Responses,
            "完整 Responses 地址自动识别协议");
        Throws<ArgumentException>(() => (responses with { Url = "https://example.invalid/keys" }).ResolveEndpoint(), "密钥管理页在发请求前被拒绝");
        Throws<ArgumentException>(() => (responses with { Url = "https://example.invalid/v1/models" }).ResolveEndpoint(), "模型列表接口在发请求前被拒绝");
        Throws<ArgumentException>(() => (responses with { Url = "https://example.invalid/v1/chat/completions" }).ResolveEndpoint(), "地址与协议不一致时提示修改");
        using var responsesHttp = new HttpClient(new ResponsesMock(raw));
        var generated = await new AiQuestionService(responses, responsesHttp).GenerateAsync("Java", "", 3, 2, default);
        Expect(generated.Count == 3 && generated.All(item => item.Question.Source == "AI"), "Responses 线路补全并解析消息与推理混合响应");
        using var streamedHttp = new HttpClient(new ResponsesMock(raw, stream: true));
        var streamed = await new AiQuestionService(responses, streamedHttp).GenerateAsync("Java", "", 3, 2, default);
        Expect(streamed.SequenceEqual(generated) && app.Bank.Search().Count == 30, "Responses 流式完成事件生成同样的候选题，确认前不入库");
        using var deltaHttp = new HttpClient(new ResponsesMock(raw, stream: true, deltaOnly: true));
        var fromDelta = await new AiQuestionService(responses, deltaHttp).GenerateAsync("Java", "", 3, 2, default);
        Expect(fromDelta.SequenceEqual(generated), "完成事件省略题目正文时使用已收到的文本片段");
        using var cutOffHttp = new HttpClient(new ResponsesMock(raw, stream: true, cutOff: true));
        try
        {
            await new AiQuestionService(responses, cutOffHttp).GenerateAsync("Java", "", 3, 2, default);
            throw new Exception("流式连接提前关闭仍生成了候选题");
        }
        catch (InvalidDataException ex)
        {
            Expect(ex.Message.Contains("没有返回完整结果"), "流式连接提前关闭时提示不完整");
        }
        using var htmlHttp = new HttpClient(new ResponsesMock(raw, html: true));
        try
        {
            await new AiQuestionService(responses, htmlHttp).GenerateAsync("Java", "", 3, 2, default);
            throw new Exception("网页响应被误当作题目");
        }
        catch (InvalidDataException ex)
        {
            Expect(ex.Message.Contains("返回了网页（HTTP 200）") && !ex.Message.Contains("私有页面内容"), "HTML 网关响应提示核对线路和协议，不显示响应正文");
        }
        app.Bank.Import([result[0].Question]);
        Expect(app.Bank.Search().First().Source == "AI", "人工选择单题后保留 AI 来源");
    }

    private sealed class Limited(string sample) : HttpMessageHandler
    {
        int calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (calls++ > 0) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(sample) });
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(1));
            return Task.FromResult(response);
        }
    }

    private sealed class Mock(string content) : HttpMessageHandler
    {
        public int Calls;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (Calls++ == 0) throw new TaskCanceledException();
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            if (request.RequestUri!.AbsolutePath != "/v1/chat/completions" || !body.RootElement.TryGetProperty("messages", out _))
                throw new Exception("Chat Completions 地址或请求体错误");
            var json = JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } });
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) };
        }
    }

    private sealed class ResponsesMock(string content, bool html = false, bool stream = false, bool cutOff = false, bool deltaOnly = false) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            var payload = body.RootElement;
            if (request.RequestUri!.AbsolutePath != "/v1/responses" || payload.GetProperty("model").GetString() != "test" ||
                payload.GetProperty("input")[0].GetProperty("content")[0].GetProperty("type").GetString() != "input_text" ||
                !payload.GetProperty("stream").GetBoolean() || payload.GetProperty("store").GetBoolean() ||
                payload.TryGetProperty("messages", out _) || request.Headers.Authorization?.Scheme != "Bearer")
                throw new Exception("Responses 地址、请求体或鉴权头错误");
            if (html) return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("<!doctype html><html>私有页面内容</html>", Encoding.UTF8, "text/html")
            };
            var response = new
            {
                status = "completed",
                output = deltaOnly ? [] : new object[]
                {
                    new { type = "reasoning" },
                    new { type = "message", content = new[] { new { type = "output_text", text = content } } }
                }
            };
            if (!stream) return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(response)) };
            string delta = JsonSerializer.Serialize(new { type = "response.output_text.delta", delta = deltaOnly ? content : "[" });
            string events = $": relay heartbeat\r\nevent: response.output_text.delta\r\ndata: {delta}\r\n\r\n";
            if (!cutOff)
            {
                string completed = JsonSerializer.Serialize(new { type = "response.completed", response });
                events += $"event: response.completed\r\ndata: {completed}\r\n";
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(events, Encoding.UTF8, "text/event-stream") };
        }
    }

    private static IEnumerable<Control> All(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (Control c in All(child)) yield return c;
        }
    }
    private static void UiChecks(string folder)
    {
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Directory.CreateDirectory(folder);
        var app = New("demo", true, true); app.SeedDemo();
        Expect(app.Stats.Get().Totals.Attempts == 70 && app.Errors.Queue().Count > 0, "独立演示数据");
        using var main = new MainForm(app) { StartPosition = FormStartPosition.Manual, Location = new Point(-4500, -2900), ShowInTaskbar = false };
        main.Show();
        void Capture(string file, Form? dialog = null)
        {
            var f = dialog ?? main;
            if (f is MainForm)
            {
                // 等待 200 ms 页面过渡结束后再保存截图。
                var until = Environment.TickCount64 + 240;
                while (Environment.TickCount64 < until) { Application.DoEvents(); Thread.Sleep(8); }
            }
            Application.DoEvents(); f.Refresh();
            using var bmp = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            var origin = f.PointToScreen(Point.Empty);
            using var client = bmp.Clone(new Rectangle(origin.X - f.Left, origin.Y - f.Top, f.ClientSize.Width, f.ClientSize.Height), PixelFormat.Format32bppArgb);
            client.Save(Path.Combine(folder, file + ".png"), ImageFormat.Png);
            Console.WriteLine("Rendered " + file);
        }
        VersionTwoUI(Capture);
        for (int i = 0; i < 6; i++) { main.Go(i); Capture("page" + i); }
        using var settingsTimer = new System.Windows.Forms.Timer { Interval = 50 };
        bool displayedResolvedAddress = false;
        settingsTimer.Tick += (_, _) =>
        {
            var dialog = Application.OpenForms.Cast<Form>().FirstOrDefault(form => form.Text.StartsWith("接口设置", StringComparison.Ordinal));
            if (dialog == null) return;
            settingsTimer.Stop();
            var fields = All(dialog).OfType<TextBox>().ToArray();
            fields.Single(field => field.PlaceholderText.EndsWith("/v1", StringComparison.Ordinal)).Text = "https://example.invalid/v1";
            fields.Single(field => field.UseSystemPasswordChar).Text = "mock-test-key";
            fields.Single(field => !field.UseSystemPasswordChar && field.PlaceholderText == "").Text = "test-model";
            All(dialog).OfType<ComboBox>().Single().SelectedItem = "Responses";
            displayedResolvedAddress = All(dialog).OfType<Label>().Any(label => label.Text.EndsWith("/v1/responses", StringComparison.Ordinal));
            Capture("api-settings", dialog);
            All(dialog).OfType<Button>().Single(button => button.Text == "应用设置").PerformClick();
        };
        settingsTimer.Start();
        All(main).OfType<Button>().Single(button => button.Text == "接口设置").PerformClick();
        settingsTimer.Stop();
        Expect(displayedResolvedAddress && app.AiSettings.Model == "test-model" && app.AiSettings.Protocol == AiProtocol.Responses,
            "界面可选择并保存 Responses，显示完整请求地址");
        All(main).OfType<Button>().First(c => c.Text == "离线样例").PerformClick();
        Capture("candidates");
        Expect(All(main).OfType<DataGridView>().Single().Rows.Count == 3, "离线候选预览");
        using var selectionWindow = new MainForm(app) { StartPosition = FormStartPosition.Manual, Location = new Point(-4500, -2900), ShowInTaskbar = false };
        selectionWindow.Show();
        selectionWindow.Go(5);
        var candidatePage = (AiGeneratorForm)selectionWindow.Current!;
        var bulkSelect = All(candidatePage).OfType<Button>().Single(button => button.Text == "全选");
        var confirmImport = All(candidatePage).OfType<Button>().Single(button => button.Text.StartsWith("确认入库", StringComparison.Ordinal));
        Expect(!bulkSelect.Enabled && !confirmImport.Enabled, "候选题为空时禁用全选和入库");
        string sample = Database.Resource("Assets.candidates.json").TrimEnd();
        candidatePage.LoadLocal(sample[..^1] + ",{\"title\":\"缺少选项的候选题\"}]", "校验测试");
        var candidateRows = All(candidatePage).OfType<DataGridView>().Single().Rows;
        bulkSelect.PerformClick();
        Expect(bulkSelect.Text == "取消全选" && confirmImport.Enabled && confirmImport.Text == "确认入库（3）" &&
            candidateRows.Cast<DataGridViewRow>().Count(row => row.Cells[0].Value is true) == 3 &&
            candidateRows[3].Cells[0].Value is false && app.Bank.Search().Count == 30, "全选跳过校验失败的题目，等待确认入库");
        bulkSelect.PerformClick();
        Expect(bulkSelect.Text == "全选" && !confirmImport.Enabled &&
            candidateRows.Cast<DataGridViewRow>().All(row => row.Cells[0].Value is false), "取消全选同步复选框和待入库数量");
        using var demo = new MainForm(app) { StartPosition = FormStartPosition.Manual, Location = new Point(-4500, -2900), ShowInTaskbar = false };
        demo.Show();
        var list = app.Bank.Search();
        var grade = app.Quizzes.Submit(Guid.NewGuid(), [Right(list[0]), Wrong(list[1]), new Answer(list[2], "", 30)]);
        demo.Go(7, result: grade); Capture("result", demo);
        demo.Go(2);
        All(demo).OfType<Button>().First(b => b.Text == "开始闯关").PerformClick();
        var quiz = (QuizForm)demo.Current!;
        All(quiz).OfType<RadioButton>().First().PerformClick();
        All(quiz).OfType<Button>().First(b => b.Text == "下一题").PerformClick();
        Expect(quiz.Session.Index == 1 && quiz.Session.Answered == 1, "点击开始、选择与下一题");
        Capture("quiz", demo);
        using var form = new QuestionDialog(list[0], app.Bank.Topics()) { StartPosition = FormStartPosition.Manual, Location = new Point(-4500, -2900) };
        form.Show(); Capture("editor", form);
        using var big = new MainForm(New("fresh")) { StartPosition = FormStartPosition.Manual, Location = new Point(-4500, -2900), ShowInTaskbar = false };
        big.ClientSize = new Size(1410, 810);
        big.Show(); Capture("fresh", big);
        big.Go(1); Capture("bigbank", big);
        Expect(big.Current is QuestionManageForm, "空档案与宽屏页面");
        big.Play(new QuizOptions(Count: 1), [list[0] with { Title = new string('长', 300), OptionB = new string('乙', 300), Explanation = new string('析', 500) }], false);
        Capture("long", big);
        Expect(All(big).OfType<Button>().Any(b => b.Visible && b.Text == "交卷" && b.Enabled), "长题干与单题交卷按钮");
        using var notebook = new NotebookDialog(app, "面向对象") { StartPosition = FormStartPosition.Manual, Location = new Point(-4500, -2900) };
        notebook.Show(); Capture("notes", notebook);
        Expect(notebook.Topic == "面向对象", "按知识点查看讲义");
        UI.Zoom = 1.25f;
        using var dense = new MainForm(app) { StartPosition = FormStartPosition.Manual, Location = new Point(-4500, -2900), ShowInTaskbar = false };
        dense.Show(); dense.Go(4); Capture("scaled", dense);
        Expect(All(dense).OfType<DataGridView>().Single().Rows.Count == 5, "125% 缩放的报告页");
        var nav = All(dense).OfType<ActionButton>().Where(b => b.Nav).ToArray();
        foreach (int i in new[] { 0, 3, 5, 1, 2 }) nav[i].PerformClick();
        var setup = dense.Current!;
        var seconds = All(setup).OfType<NumericUpDown>().Single(n => n.Maximum == 300);
        Expect(seconds.Minimum == 10 && seconds.Value == 30, "普通闯关每题 10～300 秒，默认 30 秒");
        var shortcuts = All(setup).OfType<ActionButton>().Where(b => b.Text.EndsWith("分钟") || b.Text == "30 秒").ToList();
        foreach (var (label, time) in new[] { ("1 分钟", 60), ("2 分钟", 120), ("30 秒", 30), ("5 分钟", 300) })
        {
            var preset = shortcuts.Single(b => b.Text == label);
            preset.PerformClick();
            Expect(seconds.Value == time && shortcuts.Single(b => b.Active) == preset, $"快捷时限 {label}");
        }
        nav[2].PerformClick();
        Capture("setup300", dense);
        Expect(dense.Current == setup && nav.Single(b => b.Active) == nav[2] && setup.Parent!.Top == UI.S(70) &&
            seconds.Value == 300, "快速切换后定位正确，重复点击不重置设置");
        seconds.Value = 95;
        Expect(!shortcuts.Any(b => b.Active), "手动输入时限清除快捷选中状态");
        All(setup).OfType<Button>().Single(b => b.Text == "开始闯关").PerformClick();
        Expect(dense.Current is QuizForm q && q.Session.Seconds == 95 && q.Parent!.Top == UI.S(70), "自定义时限立即进入答题");
        using var review = new MainForm(app) { StartPosition = FormStartPosition.Manual, Location = new Point(-4500, -2900), ShowInTaskbar = false };
        review.Show();
        review.Go(2, new QuizOptions(Count: 1), [list[0]]);
        All(review).OfType<Button>().Single(b => b.Text == "5 分钟").PerformClick();
        All(review).OfType<Button>().Single(b => b.Text == "开始错题重练").PerformClick();
        Expect(review.Current is QuizForm retry && retry.Session.Seconds == 300 &&
            All(retry).OfType<Label>().Any(l => l.Text.Contains("05:00")), "错题重练支持 5 分钟并按分秒显示");
        Capture("review300", review);
        UI.Zoom = 1;
    }
}
