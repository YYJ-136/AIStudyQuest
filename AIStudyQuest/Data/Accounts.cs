using System.Security.Cryptography;
namespace AIStudyQuest.Data;

public sealed record Account(int Id, string Username, bool IsAdmin);

public sealed partial class Database
{
    public Account? Account { get; private init; }
    internal int UserId => Account?.Id ?? 1; // Legacy data belongs to the first administrator.
    public bool NeedsSetup => Read(s => s.Int("SELECT COUNT(*) FROM Accounts") == 0);
    internal void RequireAdmin()
    {
        if (Account?.IsAdmin != true) throw new InvalidOperationException("该操作仅限管理员。");
    }

    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);

    public Database Register(string username, string password, bool initializeAdmin = false)
    {
        username = username.Trim();
        if (username.Length is < 2 or > 24 || username.Any(char.IsControl))
            throw new ArgumentException("账号长度为 2～24 个字符。");
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128)
            throw new ArgumentException("请输入 8～128 位密码。");
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Derive(password, salt);
        var account = Write(s => s.CreateUser(username, salt, hash, initializeAdmin));
        return new Database(FilePath) { Account = account };
    }

    public Database Login(string username, string password)
    {
        var row = Read(s => s.Credentials(username.Trim()));
        if (row == null || !CryptographicOperations.FixedTimeEquals(Derive(password, row.Value.Salt), row.Value.Hash))
            throw new ArgumentException("账号或密码不正确。");
        return new Database(FilePath) { Account = row.Value.User };
    }
}

internal sealed partial class Store
{
    internal (Account User, byte[] Salt, byte[] Hash)? Credentials(string username) =>
        Rows<(Account, byte[], byte[])?>("SELECT Id,Username,IsAdmin,Salt,PasswordHash FROM Accounts WHERE Username=$p0",
            r => (new Account(r.GetInt32(0),r.GetString(1),r.GetBoolean(2)), (byte[])r[3],(byte[])r[4]), username).SingleOrDefault();

    internal Account CreateUser(string username, byte[] salt, byte[] hash, bool first)
    {
        if (first != (Int("SELECT COUNT(*) FROM Accounts") == 0))
            throw new InvalidOperationException(first ? "管理员已初始化，请使用登录。" : "请先由管理员完成首次设置。");
        if (Int("SELECT COUNT(*) FROM Accounts WHERE Username=$p0", username) > 0)
            throw new ArgumentException("此账号已注册。");
        int id = 1;
        if (!first)
        {
            Exec("INSERT INTO UserProfile(Nickname) VALUES($p0)", username);
            id = Int("SELECT last_insert_rowid()");
            Exec("INSERT INTO Achievements(UserId,Name,Description) SELECT $p0,Name,Description FROM Achievements WHERE UserId=1", id);
        }
        Exec("INSERT INTO Accounts(Id,Username,Salt,PasswordHash,IsAdmin) VALUES($p0,$p1,$p2,$p3,$p4)",id,username,salt,hash,first);
        return new(id, username, first);
    }

    internal void BeginUpgrade() => Exec("""
        DROP INDEX IF EXISTS idx_questions_kp;
        DROP INDEX IF EXISTS idx_questions_diff;
        DROP INDEX IF EXISTS idx_quiz_question;
        DROP INDEX IF EXISTS idx_quiz_created;
        DROP INDEX IF EXISTS idx_wrong_mastered;
        ALTER TABLE Questions RENAME TO OldQuestions;
        ALTER TABLE WrongQuestions RENAME TO OldWrong;
        ALTER TABLE QuizRecords RENAME TO OldRecords;
        ALTER TABLE UserProfile RENAME TO OldProfile;
        ALTER TABLE Achievements RENAME TO OldBadges;
        """);

    internal void CopyLegacy() => Exec("""
        DELETE FROM Achievements;
        DELETE FROM UserProfile;
        INSERT INTO UserProfile SELECT Id,Nickname,TotalXP,Level,StudyDays,LastStudyDate,Goal,Focus,Skill,Minutes,TopicNotes FROM OldProfile;
        INSERT INTO Questions(Id,Title,OptionA,OptionB,OptionC,OptionD,CorrectAnswer,Explanation,KnowledgePoint,Difficulty,Source,CreatedAt)
            SELECT Id,Title,OptionA,OptionB,OptionC,OptionD,CorrectAnswer,Explanation,KnowledgePoint,Difficulty,Source,CreatedAt FROM OldQuestions;
        INSERT INTO QuizRecords(Id,UserId,QuestionId,UserAnswer,IsCorrect,Points,AnswerTimeSeconds,CreatedAt,SessionId,IsReview,Snapshot)
            SELECT Id,1,QuestionId,UserAnswer,IsCorrect,10*IsCorrect,AnswerTimeSeconds,CreatedAt,SessionId,IsReview,Snapshot FROM OldRecords;
        INSERT INTO WrongQuestions(Id,UserId,QuestionId,WrongCount,LastWrongAt,LastReviewedAt,Mastered)
            SELECT Id,1,QuestionId,WrongCount,LastWrongAt,LastReviewedAt,Mastered FROM OldWrong;
        INSERT INTO Achievements(Id,UserId,Name,Description,IsUnlocked,UnlockedAt)
            SELECT Id,1,Name,Description,IsUnlocked,UnlockedAt FROM OldBadges;
        DROP TABLE OldWrong;
        DROP TABLE OldRecords;
        DROP TABLE OldQuestions;
        DROP TABLE OldBadges;
        DROP TABLE OldProfile;
        """);
}
