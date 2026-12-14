namespace AIStudyQuest.Services;

public sealed class NotebookService(Database database)
{
    private static readonly Dictionary<string, string> Guides = new()
    {
        ["C# 基础"] = """
            表达式的类型决定运行结果

            先看运算符两侧的类型。7 / 2 的两个操作数都是 int，结果为 3。若希望得到 3.5，可以写 7.0 / 2 或 (double)7 / 2。写成 (double)(7 / 2) 会在整数除法结束后才进行转换，丢失的小数部分无法恢复。

            阅读含有 ++ 的代码时，分开记录表达式的值和变量最终的值。假设 a 为 5，b = a++ 会先把 5 赋给 b，随后 a 变为 6。换成 ++a，b 则得到 6。

            自查练习
            当 n 为 0 时，n != 0 && 12 / n > 2 会不会抛出异常？左侧为 false，右侧会被短路，因此不会执行除法。
            """,
        ["面向对象"] = """
            继承关系与运行时多态

            把不同题型共有的题干和解析放进基类，让不同类型实现各自的判分方法。基类用 virtual 提供可重写行为，派生类用 override 参与动态分派。若基类只声明行为，可使用 abstract，由具体派生类实现。

            以 Animal a = new Cat() 为例。假设 Animal.Speak 是虚方法，Cat 重写了它，调用 a.Speak() 会执行 Cat 的版本。若 Cat 仅用 new 隐藏同名方法，通过 Animal 变量调用会使用基类的版本。

            自查练习
            为什么服务用接口抽象？调用者只需要知道服务能做什么，就能在真实实现与测试实现之间切换。
            """,
        ["集合与 LINQ"] = """
            根据访问方式选择集合

            List<T> 适合有序且允许重复的记录，HashSet<T> 适合判重。Dictionary<TKey,TValue> 通过键定位值，使用 TryGetValue 可以同时判断是否存在并取出结果。

            Where 用于筛选，Select 改变每项的形状，GroupBy 将相同键的项分组。许多 LINQ 查询会延迟到枚举时才运行。调用 ToArray 或 ToList 可以马上保存此时的结果。

            自查练习
            序列是 3、1、3、2。Count() 得到 4，Distinct().Count() 得到 3。对应到本项目，同一道题多次练习会增加答题次数，覆盖题数只增加一次。
            """,
        ["WinForms"] = """
            控件、事件与界面响应

            窗体通过消息循环分发事件。按钮 Click 收集用户输入后交给服务层处理，再把结果显示到控件。网络等待期间用 await 让 UI 线程继续处理重绘、移动与点击。

            后台线程不能直接改写窗体控件。可通过 BeginInvoke 将更新操作交回创建控件的线程。计时器触发频率也会受到消息循环影响，限时答题应比较实际经过的时间。

            自查练习
            如果界面忙了两秒，计时器只触发一次，直接将倒计时减一会怎样？用户会额外得到一秒。读取单调时钟计算差值可以避免这种漂移。
            """,
        ["SQLite"] = """
            记录历史与维护汇总

            每次作答都插入一行 QuizRecords，因此 COUNT(*) 表示答题次数。COUNT(DISTINCT QuestionId) 得到实际练过的题目数。按日期或知识点分组，可以得到趋势和薄弱项。

            错题表对 QuestionId 设置唯一约束。首次答错插入新行，再次答错触发 ON CONFLICT 更新累计错误数。当前掌握状态可以改变，以前的答题记录仍然保留。

            自查练习
            如果写入了答题记录，更新经验值时却失败了，应该如何恢复？将全部写入使用同一事务，失败后回滚，成功后一起提交。
            """
    };

    public static string Guide(string topic) => Guides.GetValueOrDefault(topic,
        "这是自定义知识点。可以在下方记录定义、示例和容易混淆的概念，再用自己的笔记准备候选题。");
    public Dictionary<string, string> Read() => database.Read(s => s.Notes());
    public void Save(string topic, string text)
    {
        if (string.IsNullOrWhiteSpace(topic) || topic.Length > 50 || text.Length > 5000) throw new ArgumentException("请检查知识点名称和笔记长度。");
        database.Write(s =>
        {
            var all = s.Notes();
            if (string.IsNullOrWhiteSpace(text)) all.Remove(topic); else all[topic] = text;
            s.SetNotes(all); return true;
        });
    }
}
