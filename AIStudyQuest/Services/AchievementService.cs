namespace AIStudyQuest.Services;

public static class AchievementService
{
    public const int PerLevel = 100, CorrectXP = 10, WrongXP = 2, FinishXP = 20;

    public static UserProfile Advance(UserProfile p, int xp, DateTime now)
    {
        int streak = p.LastStudyDate?.Date == now.Date ? p.StudyDays
            : p.LastStudyDate?.Date == now.Date.AddDays(-1) ? p.StudyDays + 1 : 1;
        return p with { TotalXP = checked(p.TotalXP + xp), StudyDays = streak, LastStudyDate = now.Date };
    }

    internal static List<string> Check(Store s, UserProfile profile, DateTime now)
    {
        Totals totals = s.Totals();
        List<string> earned = [];
        void Award(string name, bool achieved)
        {
            if (achieved && s.Unlock(name, now)) earned.Add(name);
        }
        Award("初次通关", totals.Sessions >= 1);
        Award("百题达人", totals.Attempts >= 100);
        Award("纠错先锋", totals.Reviews >= 20);
        Award("连续学习", profile.StudyDays >= 3);
        return earned;
    }
}
