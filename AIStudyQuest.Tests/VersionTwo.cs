using AIStudyQuest.Data;
using AIStudyQuest.Helpers;
using AIStudyQuest.Forms;
using AIStudyQuest.Models;
using AIStudyQuest.Services;
using System.Text.Json;

namespace AIStudyQuest.Tests;

internal static partial class Program
{
    private static Question Essay => Question.Empty with
    {
        Title = "请解释 ORDER BY 和 GROUP BY 的区别。", Subjective = true,
        KnowledgePoint = "SQLite", CorrectAnswer = "前者排序，后者分组。", Explanation = "排序 5 分，分组 5 分。"
    };

    private static void VersionTwo()
    {
        var db = new Database(Path.Combine(Root, "accounts.db"));
        db.Initialize();
        Throws<InvalidOperationException>(() => db.Register("小张", "student1"), "首次使用必须先创建管理员");
        var admin = new StudyApp(db.Register("老师", "password-a", true));
        Throws<InvalidOperationException>(() => db.Register("假管理员", "password-b", true), "阻止重复初始化管理员");
        Throws<ArgumentException>(() => db.Login("老师", "password-b"), "错误密码不能登录");
        var user = new StudyApp(db.Register("小张", "student1"));
        var other = new StudyApp(db.Register("小王", "student2"));
        Throws<ArgumentException>(() => db.Register("小张", "student2"), "重复账号被拒绝");
        Expect(!user.Admin && admin.Admin && db.Login("小张", "student1").Account == user.User, "登录自动识别身份");
        var choice = admin.Bank.Search()[0];
        Throws<InvalidOperationException>(() => user.Bank.Save(Essay), "禁止普通用户新增");
        Throws<InvalidOperationException>(() => user.Bank.Save(choice), "禁止普通用户编辑");
        Throws<InvalidOperationException>(() => user.Bank.Import([choice]), "禁止普通用户通过导入直接入库");
        Throws<InvalidOperationException>(() => user.Bank.Delete(choice.Id), "禁止普通用户删除题目");
        Throws<InvalidOperationException>(() => user.Db.Backup(Path.Combine(Root, "unauthorized.db")), "普通用户不能导出全库备份");
        Throws<ArgumentException>(() => user.Reviews.Apply([choice, Essay with { Explanation = "" }]), "主观题缺少评分要点时整批申请失败");
        Expect(user.Reviews.Applications().Count == 0, "失败申请未残留");
        user.Reviews.Apply([choice, Essay]);
        db.Write(s => s.Exec("""
            ALTER TABLE Proposals DROP COLUMN Revision;
            ALTER TABLE Proposals DROP COLUMN NoticeRead;
            ALTER TABLE QuizRecords DROP COLUMN NoticeRead;
            PRAGMA user_version=3;
            """));
        db.Initialize();
        var requests = admin.Reviews.Applications();
        Expect(admin.Reviews.Counts().Unread == 2 && user.Reviews.Counts().Unread == 0 &&
            requests.All(p => p.Unread), "升级 2.0 保留原申请，只有管理员收到待审提醒");
        var stale = requests[0];
        admin.Reviews.MarkRead(stale);
        admin.Reviews.MarkRead(stale);
        Expect(admin.Reviews.Counts() == new ReviewCounts(2, 1, 0) && !admin.Reviews.Applications()[0].Unread,
            "重复阅读只减少一次未读，待审数不变");
        Throws<InvalidOperationException>(() => other.Reviews.Revise(stale, Essay), "禁止修改其他人的申请");
        Throws<ArgumentException>(() => user.Reviews.Revise(stale, Essay with { Explanation = "" }), "修改时校验评分要点");
        user.Reviews.Revise(stale, Essay with { Title = "解释排序与分组的差异。" });
        admin.Reviews.MarkRead(stale);
        Throws<InvalidOperationException>(() => admin.Reviews.Decide(stale, true, ""), "旧详情不能批准改动后的题目");
        Throws<InvalidOperationException>(() => user.Reviews.Revise(stale, Essay), "防止旧编辑覆盖更新的申请");
        var changed = admin.Reviews.Applications().Single(a => a.Id == stale.Id);
        Expect(changed.Unread && changed.Question.Title.Contains("差异") && admin.Reviews.Counts().Applications == 2,
            "更新原申请后重新提醒管理员，旧详情不能清除新提醒");
        user.Reviews.Revise(changed, Essay);
        requests = admin.Reviews.Applications();
        admin.Reviews.MarkRead(requests[0]);
        Expect(requests.Count == 2 && other.Reviews.Applications().Count == 0 && user.Bank.Search().Count == 30, "加题待审与申请人隔离");
        Throws<InvalidOperationException>(() => user.Reviews.Decide(requests[0], true, ""), "禁止自行审批");
        admin.Reviews.Decide(requests[1], false, "题目重复");
        admin.Reviews.Decide(requests[0], true, "通过");
        Throws<InvalidOperationException>(() => admin.Reviews.Decide(requests[0], true, ""), "重复审批不能重复入库");
        Expect(user.Reviews.Applications().Any(r => r.Comment == "题目重复" && r.Approved == false) &&
            user.Bank.Search().Count == 31, "仅通过的申请入库，退回意见可见");
        Throws<InvalidOperationException>(() => user.Reviews.Revise(requests[0], Essay), "已通过的题目不可改");
        Throws<InvalidOperationException>(() => user.Reviews.Revise(requests[1], Essay), "退回的原记录保留");
        other.Reviews.MarkRead(user.Reviews.Applications()[0]);
        Expect(admin.Reviews.Counts().Unread == 0 && user.Reviews.Counts().Applications == 2 &&
            other.Reviews.Counts().Unread == 0, "审批结果仅通知申请人");
        foreach (var item in user.Reviews.Applications()) user.Reviews.MarkRead(item);
        Expect(new StudyApp(db.Login("小张","student1")).Reviews.Counts().Unread == 0, "重新登录保留已读状态");
        var essay = user.Quizzes.BuildPaper(new(Subjective:true)).Questions.Single();
        Expect(essay.Subjective && user.Quizzes.BuildPaper(new(Count:50,Subjective:false)).Questions.All(q => !q.Subjective), "按题型抽题不会跨类型补题");
        Expect(QuestionJson.Parse(QuestionJson.Export([essay])).Single().Question == Essay, "主观题与参考答案导入导出往返");
        long now = 0;
        var quiz = new QuizSession([essay, choice], 60, () => now);
        quiz.WriteText("ORDER BY 表示排序");
        now = 12000;
        quiz.Move(1); quiz.Move(-1);
        Expect(quiz.Remaining == 48 && quiz.Choice.Contains("排序") && !quiz.Choose(0), "切题保留文本与耗时，主观题拒绝选择字母");
        now = 61000;
        Expect(!quiz.WriteText("超时修改") && quiz.Answers()[0].Choice.Contains("排序"), "超时锁定主观题文本");
        var result = user.Quizzes.Submit(Guid.NewGuid(), [Right(choice), quiz.Answers()[0]]);
        var record = admin.Reviews.Papers().Single();
        Expect(record.Unread && admin.Reviews.Counts().Papers == 1 && user.Reviews.Counts().Papers == 0,
            "混合卷只提醒管理员待批主观题");
        admin.Reviews.MarkRead(record);
        Expect(admin.Reviews.Counts().Pending == 1 && !admin.Reviews.Papers().Single().Unread, "已读答卷仍待批改");
        Expect(result.Score == null && result.Pending == 1 && user.Errors.Queue().Count == 0 &&
            user.Stats.Get().Totals.Attempts == 1 && user.Stats.Profile().TotalXP == 30, "混合场待批改题不计错，暂不公布总分");
        Expect(other.Reviews.Papers().Count == 0 && other.Stats.Get().Totals.Attempts == 0 && !other.Stats.Get().Badges.Any(a => a.IsUnlocked), "隔离答卷、成就和报告");
        Throws<InvalidOperationException>(() => user.Reviews.Confirm(record.Id, 10, "满分"), "阻止普通用户自行确认分数");
        Throws<ArgumentException>(() => admin.Reviews.Confirm(record.Id, 11, "越界"), "拒绝非法人工分数");
        const string response = """{"points":5,"feedback":"排序正确，未解释分组。"}""";
        var config = new AiConfig("https://example.invalid/v1", "test", "test");
        using var client = new HttpClient(new Mock(response));
        var suggestion = admin.Reviews.SuggestAsync(record.Id, new(config, client), default).GetAwaiter().GetResult();
        Expect(suggestion.Points == 5 && user.Reviews.Papers().Single().Suggested == null && admin.Reviews.Papers().Single().Suggested == 5
            && user.Stats.Profile().TotalXP == 30 && user.Reviews.Papers().Single().Score == null, "AI 建议持久化，仅管理员可见，未确认不计分");
        using var stream = new HttpClient(new ResponsesMock(response,stream:true));
        var api = new AiQuestionService(config with { Protocol = AiProtocol.Responses }, stream);
        Expect(api.SuggestAsync(essay, "回答", default).GetAwaiter().GetResult() == suggestion, "Responses 流式评分建议");
        using var bad = new HttpClient(new Mock("""{"points":12,"feedback":"异常"}"""));
        Throws<InvalidDataException>(() => admin.Reviews.SuggestAsync(record.Id, new(config, bad),default).GetAwaiter().GetResult(), "异常 AI 分数不会覆盖人工结果");
        using var generation = new HttpClient(new Mock(QuestionJson.Export([Essay])));
        var drafts = new AiQuestionService(config, generation).GenerateAsync("SQL", "", 1, 1, default, true).GetAwaiter().GetResult();
        Expect(drafts.Single().Question.Subjective && drafts.Single().Question.Source == "AI", "AI 生成主观题及评分要点");
        admin.Reviews.Confirm(record.Id, 4, "补充解释分组");
        var final = user.Reviews.Papers().Single();
        Expect(final.Unread && user.Reviews.Counts().Papers == 1 && admin.Reviews.Counts().Unread == 0, "确认分数后通知答题人");
        user.Reviews.MarkRead(final);
        Expect(user.Reviews.Counts().Unread == 0 && !user.Reviews.Papers().Single().Unread, "查看成绩后清除答题人的红点");
        Expect(final.Points == 4 && final.Score == 70 && final.Comment.Contains("补充") &&
            user.Stats.Profile().TotalXP == 32 && user.Errors.Queue().Single().Priority == 6, "人工改分后按部分分折算，错题和 XP 归答题账号");
        Throws<InvalidOperationException>(() => admin.Reviews.Confirm(record.Id,10,"重复"), "重复批改不重复结算");
        user.Quizzes.Submit(Guid.NewGuid(), [new(essay, "分组和排序", 12)], true);
        admin.Reviews.Confirm(admin.Reviews.Papers().First().Id, 6, "达标");
        Expect(user.Errors.Queue().Single().Priority == 3 && user.Stats.Profile().TotalXP == 62 &&
            user.Stats.Get().Totals.Correct == 2 && user.Reviews.Papers().First().Score == 60, "主观题重练及 6 分达标边界");
        user.Notebook.Save("SQLite", "个人笔记");
        other.Quizzes.Submit(Guid.NewGuid(), [new(essay, "", 10)]);
        int empty = admin.Reviews.Papers().First().Id;
        Throws<ArgumentException>(() => admin.Reviews.Confirm(empty, 9, "未答"), "空白答案只能零分");
        admin.Reviews.Confirm(empty, 0, "未作答");
        other.Errors.Mark(essay.Id, true);
        Expect(other.Notebook.Read().Count == 0 && other.Errors.Queue(true).Count == 1 && user.Errors.Queue().Count == 1 &&
            other.Stats.Profile().TotalXP == 20 && admin.Stats.Profile().TotalXP == 0, "同题错题、掌握状态、笔记和 XP 按账号隔离");
        admin.Db.Initialize();
        Expect(new StudyApp(db.Login("小张","student1")).Reviews.Papers().Count == 2, "重启后保留账号、审批和主观成绩");
        LegacyUpgrade();
    }

    private static void LegacyUpgrade()
    {
        var db = new Database(Path.Combine(Root, "upgrade.db"));
        db.Write(s =>
        {
            s.Exec("""
                CREATE TABLE Questions(Id INTEGER PRIMARY KEY,Title,OptionA,OptionB,OptionC,OptionD,CorrectAnswer,Explanation,KnowledgePoint,Difficulty,Source,CreatedAt);
                INSERT INTO Questions VALUES(7,'测试升级题干','a','b','c','d','A','旧解析','C#',1,'Local','2026-01-01');
                CREATE TABLE UserProfile(Id INTEGER PRIMARY KEY CHECK(Id=1),Nickname,TotalXP,Level,StudyDays,LastStudyDate,Goal,Focus,Skill,Minutes,TopicNotes);
                INSERT INTO UserProfile VALUES(1,'旧昵称',22,1,1,'2026-01-01','复习','',2,20,'{"C#":"旧笔记"}');
                CREATE TABLE Achievements(Id INTEGER PRIMARY KEY,Name,Description,IsUnlocked,UnlockedAt);
                INSERT INTO Achievements VALUES(1,'初次通关','完成第一场闯关',1,'2026-01-01');
                CREATE TABLE QuizRecords(Id INTEGER PRIMARY KEY,QuestionId REFERENCES Questions(Id),UserAnswer,IsCorrect,AnswerTimeSeconds,CreatedAt,SessionId,IsReview,Snapshot);
                CREATE TABLE WrongQuestions(Id INTEGER PRIMARY KEY,QuestionId REFERENCES Questions(Id),WrongCount,LastWrongAt,LastReviewedAt,Mastered);
                INSERT INTO WrongQuestions VALUES(1,7,1,'2026-01-01',NULL,0);
                PRAGMA user_version=2;
                """);
            return s.Exec("INSERT INTO QuizRecords VALUES(1,7,'B',0,5,'2026-01-01','old',0,$p0)",JsonSerializer.Serialize(Question.Empty with { Id = 7 }));
        });
        db.Initialize();
        var migrated = new StudyApp(db.Register("原用户","test-old",true));
        Expect(migrated.Bank.Search().Single().Id == 7 && migrated.Stats.Profile().TotalXP == 22 &&
            migrated.Errors.Queue().Count == 1 && migrated.Notebook.Read()["C#"] == "旧笔记" &&
            migrated.Stats.History().Count == 1 && migrated.Stats.Get().Badges.First().IsUnlocked, "升级旧 SQLite 后保留题库、档案、成就、错题与历史");
    }

    private static void VersionTwoUI(Action<string, Form?> capture)
    {
        var admin = New("review-ui");
        var user = new StudyApp(admin.Db.Register("同学一","pass-demo"));
        var q = Essay with { Id = admin.Bank.Save(Essay) };
        user.Reviews.Apply([q]);
        var result = user.Quizzes.Submit(Guid.NewGuid(), [new(q,"ORDER BY 是排序",21)]);
        void Show(Form f)
        {
            f.ShowInTaskbar = false;
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-4500,-2900);
            f.Show();
        }
        using var login = new LoginDialog(admin.Db, false);
        Show(login); capture("login", login);
        using var editor = new QuestionDialog(q,admin.Bank.Topics());
        Show(editor); capture("subjective",editor);
        UI.Zoom = 1.5f;
        using (var blank = new QuestionDialog(Question.Empty with { Subjective = true },admin.Bank.Topics()))
        {
            Show(blank);
            capture("empty-essay", blank);
        }
        UI.Zoom = 1;
        using var learner = new MainForm(user);
        Show(learner); learner.Go(1); capture("student-bank",learner);
        Expect(!All(learner).OfType<Button>().Any(b=>b.Text is "编辑" or "删除") &&
            All(learner).OfType<Button>().Any(b=>b.Text == "申请加题"), "用户题库界面展示申请入口");
        learner.Go(7,result:result); capture("waiting",learner);
        learner.Go(8); capture("student-results",learner);
        var update = All(learner).OfType<Button>().Single(b => b.Text == "修改申请");
        Expect(update.Visible && update.Enabled, "用户可从待审批列表修改申请");
        learner.Play(new(Count:1,Seconds:300),[q],false);
        var field = All(learner.Current!).OfType<TextBox>().Single(t => !t.ReadOnly && t.Visible);
        field.Text = "作答示例";
        Expect(((QuizForm)learner.Current!).Session.Choice == field.Text, "主观题文本框同步到当前作答");
        capture("essay",learner);
        using var manager = new MainForm(admin);
        Show(manager); manager.Go(8); capture("manager",manager);
        var grid = All(manager).OfType<DataGridView>().Single();
        var nav = All(manager).OfType<ActionButton>().Single(b => b.Text == "审批与批改");
        Expect(nav.UnreadCount == 2 && grid.Rows[0].Cells[0].InheritedStyle.SelectionBackColor == UI.Waiting,
            "进入列表保留未读数与淡红底");
        void OpenAndClose(MainForm window, string button)
        {
            using var timer = new System.Windows.Forms.Timer { Interval = 80 };
            timer.Tick += (_, _) =>
            {
                var dialog = Application.OpenForms.OfType<DialogBase>().LastOrDefault(f => f.Modal);
                if (dialog != null) { timer.Stop(); dialog.Close(); }
            };
            timer.Start();
            All(window).OfType<Button>().Single(b => b.Text == button).PerformClick();
        }
        OpenAndClose(manager, "查看 / 审批");
        Expect(nav.UnreadCount == 1 && grid.Rows[0].Tag is Proposal { Unread: false, Approved: null } &&
            grid.Rows[0].Cells[0].InheritedStyle.SelectionBackColor == UI.Waiting, "查看申请后去掉红点并保留待审底色");
        All(manager).OfType<Button>().Single(b => b.Text == "主观题批改").PerformClick();
        OpenAndClose(manager, "查看 / 批改");
        Expect(nav.UnreadCount == 0 && admin.Reviews.Counts().Pending == 2, "打开答卷清除角标，保留全部待处理数");
        using var grade = new GradeDialog(admin,admin.Reviews.Papers().Single());
        Show(grade); capture("grading",grade);
        admin.Reviews.Decide(admin.Reviews.Applications().Single(), true, "已通过");
        admin.Reviews.Confirm(admin.Reviews.Papers().Single().Id, 5, "补充分组");
        using var results = new MainForm(user);
        Show(results); results.Go(8); capture("notices",results);
        var approved = All(results).OfType<DataGridView>().Single().Rows[0].Cells[3].InheritedStyle;
        Expect(approved.SelectionForeColor == UI.Green && approved.SelectionBackColor == UI.White &&
            !All(results).OfType<Button>().Single(b => b.Text == "修改申请").Enabled, "选中已通过记录时保留白底绿字并禁止编辑");
        All(results).OfType<ComboBox>().Single().SelectedIndex = 3;
        OpenAndClose(results, "查看详情");
        Expect(All(results).OfType<DataGridView>().Single().Rows.Count == 0 && user.Reviews.Counts().Unread == 1,
            "仅看未读时打开审批结果会移出该行，保留成绩通知");
        Expect(All(grade).OfType<Button>().Any(b=>b.Visible && b.Text=="确认成绩"), "管理员可人工批改主观题");
    }
}
