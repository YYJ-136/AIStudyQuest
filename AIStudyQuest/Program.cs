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
            var app = new StudyApp(db, demo);
            bool first = db.Initialize();
            if (demo && first) app.SeedDemo();
            if (!demo && !first)
            {
                try { db.DailyBackup(); } catch (Exception e) { Log(e); Info("自动备份失败，可在学习报告页另存备份。"); }
            }
            Application.Run(new MainForm(app));
        }
        catch (Exception e) { Failure(e, true); }
    }
}
