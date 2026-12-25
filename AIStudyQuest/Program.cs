using AIStudyQuest.Forms;

namespace AIStudyQuest;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Failure(e.Exception);
        try
        {
            using var measure = Graphics.FromHwnd(IntPtr.Zero);
            var area = Screen.PrimaryScreen?.WorkingArea.Size ?? new Size(1366, 728);
            Zoom = Math.Clamp(Math.Min(Math.Max(1, measure.DpiX / 96f),
                Math.Min((area.Width - 22) / 1160f, (area.Height - 48) / 680f)), 0.65f, 2.5f);
            bool demo = args.Contains("--demo");
            var db = new Database(Path.Combine(AppContext.BaseDirectory, demo ? "demo.db" : "study.db"));
            if (File.Exists(db.FilePath) && db.Read(s => s.Int("PRAGMA user_version")) is 1 or 2 or 3)
            {
                string backups = Path.Combine(AppContext.BaseDirectory, "backups");
                Directory.CreateDirectory(backups);
                db.BackupSnapshot(Path.Combine(backups, $"{Path.GetFileNameWithoutExtension(db.FilePath)}-before-v2-{DateTime.Now:yyyyMMddHHmmssfff}.db"));
            }
            bool first = db.Initialize();
            if (!demo && !first)
            {
                try { db.DailyBackup(); } catch (Exception e) { Log(e); Info("自动备份失败，可由管理员在学习报告页另存备份。"); }
            }
            while (true)
            {
                using var login = new LoginDialog(db, demo);
                if (login.ShowDialog() != DialogResult.OK || login.Session == null) break;
                var app = new StudyApp(login.Session, demo);
                if (demo && app.Admin && login.CreatedAdmin) app.SeedDemo();
                using var main = new MainForm(app);
                Application.Run(main);
                if (!main.SwitchAccount) break;
            }
        }
        catch (Exception e) { Failure(e, true); }
    }
}
