namespace AIStudyQuest.Forms;

internal sealed class LoginDialog : DialogBase
{
    internal Database? Session { get; private set; }
    internal bool CreatedAdmin { get; private set; }

    public LoginDialog(Database db, bool demo) : base("AI Study Quest 2.0.1" + (demo ? "  /  演示库" : ""), 530, 484)
    {
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        BackColor = Paper;
        bool first = db.NeedsSetup, registering = first;
        var top = new Panel { BackColor = Navy }.At(this, 0, 0, 530, 106);
        LabelAt(top, "AI Study Quest", 34, 15, 350, 44, 26, true, White);
        LabelAt(top, demo ? "演示数据库     /     2.0.1" : "本地学习空间     /     2.0.1", 36, 60, 430, 30, 14, false, Hex("FFBC8B"));
        var title = LabelAt(this, "", 36, 118, 455, 42, 21, true);
        var tip = LabelAt(this, "", 36, 158, 460, 45, 14, false, Muted);
        LabelAt(this, "账号", 36, 215, 94, 38, 15, true);
        LabelAt(this, "密码", 36, 269, 94, 38, 15, true);
        var repeat = LabelAt(this, "确认密码", 36, 323, 94, 38, 15, true);
        var name = Input(this, 138, 215, 354, "账号（2～24 个字符）", 38);
        var password = Input(this, 138, 269, 354, "密码（8～128 位）", 38);
        var again = Input(this, 138, 323, 354, "再次输入密码", 38);
        name.MaxLength = 24;
        password.UseSystemPasswordChar = again.UseSystemPasswordChar = true;
        password.MaxLength = again.MaxLength = 128;
        void Submit()
        {
            if (registering && again.Text != password.Text) throw new ArgumentException("两次输入的密码不一致。");
            Session = registering ? db.Register(name.Text, password.Text, first) : db.Login(name.Text, password.Text);
            CreatedAdmin = first;
            DialogResult = DialogResult.OK;
        }
        var submit = Btn(this, "", 38, 398, 280, 48, Submit, true);
        ActionButton mode = null!;
        mode = Btn(this, "", 330, 398, 162, 48, () => { registering = !registering; RefreshMode(); });
        void RefreshMode()
        {
            password.Clear(); again.Clear(); repeat.Visible = again.Visible = registering;
            title.Text = first ? "创建本机管理员" : registering ? "注册普通用户" : "登录学习账号";
            tip.Text = first ? "首次设置请由管理员操作，原有学习记录将归此账号。密码至少 8 位。"
                : registering ? "题库由大家共享。提交的新题需管理员审批，学习记录按账号保存。"
                : "登录后自动识别身份，继续上次的练习与复习。";
            submit.Text = first ? "创建管理员并进入" : registering ? "注册并进入" : "登录";
            submit.Width = S(first ? 454 : 280);
            mode.Visible = !first;
            mode.Text = registering ? "返回登录" : "注册普通用户";
        }
        RefreshMode();
        AcceptButton = submit;
        Shown += (_, _) => name.Focus();
    }
}
