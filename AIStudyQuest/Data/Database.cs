namespace AIStudyQuest.Data;

public sealed partial class Database(string file)
{
    public string FilePath { get; } = Path.GetFullPath(file);

    private SqliteConnection Open()
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = FilePath,
            ForeignKeys = true,
            Pooling = false,
            DefaultTimeout = 4
        }.ToString());
        try { db.Open(); return db; }
        catch { db.Dispose(); throw; }
    }

    internal T Read<T>(Func<Store, T> read)
    {
        using var db = Open();
        return read(new Store(db, null, UserId));
    }

    // 写入委托中的任何异常都会使未提交的事务在 Dispose 时回滚。
    internal T Write<T>(Func<Store, T> write)
    {
        using var db = Open();
        using var transaction = db.BeginTransaction();
        T result = write(new Store(db, transaction, UserId));
        transaction.Commit();
        return result;
    }

    public static string Resource(string name)
    {
        using var stream = typeof(Database).Assembly.GetManifestResourceStream("AIStudyQuest." + name)
            ?? throw new FileNotFoundException(name);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public bool Initialize(bool seed = true)
    {
        if (File.Exists(FilePath) && new FileInfo(FilePath).IsReadOnly)
            throw new IOException("数据库为只读，请关闭只读属性，或将程序移到可写目录。");
        return Write(s =>
        {
            int version = s.Int("PRAGMA user_version");
            if (version > 4) throw new InvalidDataException("数据库版本较新，请用更新版本的程序打开。");
            bool first = version == 0 && s.Int("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Questions'") == 0;
            if (version == 0 && !first)
                throw new InvalidDataException("数据库格式不兼容，请先备份原库，再使用新的数据文件。");
            if (version == 1) s.Exec("ALTER TABLE UserProfile ADD COLUMN TopicNotes TEXT NOT NULL DEFAULT '{}'");
            bool migrate = version is 1 or 2 && s.Int("SELECT COUNT(*) FROM sqlite_master WHERE name='Accounts'") == 0;
            if (migrate) s.BeginUpgrade();
            if (version == 3)
                s.Exec("""
                    ALTER TABLE Proposals ADD COLUMN Revision INTEGER NOT NULL DEFAULT 0;
                    ALTER TABLE Proposals ADD COLUMN NoticeRead INTEGER NOT NULL DEFAULT 0 CHECK(NoticeRead IN (0,1));
                    ALTER TABLE QuizRecords ADD COLUMN NoticeRead INTEGER NOT NULL DEFAULT 0 CHECK(NoticeRead IN (0,1));
                    """);
            s.Exec(Resource("Data.Schema.sql"));
            if (migrate) s.CopyLegacy();
            if (first && seed)
            {
                foreach (var row in QuestionJson.Parse(Resource("Assets.questions.json")))
                    s.SaveQuestion(QuestionService.Validate(row.Question));
            }
            _ = s.Profile();
            _ = s.Totals();
            return first;
        });
    }

    public void Backup(string destination)
    {
        RequireAdmin();
        BackupSnapshot(destination);
    }

    internal void BackupSnapshot(string destination)
    {
        if (File.Exists(destination)) throw new IOException("请为备份选择新的文件名。");
        using var source = Open();
        using var target = new Database(destination).Open();
        source.BackupDatabase(target);
    }

    internal void DailyBackup()
    {
        string folder = Path.Combine(Path.GetDirectoryName(FilePath)!, "backups");
        string name = Path.GetFileNameWithoutExtension(FilePath);
        string target = Path.Combine(folder, $"{name}-{DateTime.Today:yyyyMMdd}.db");
        if (File.Exists(target)) return;
        Directory.CreateDirectory(folder);
        BackupSnapshot(target);
    }
}

internal sealed partial class Store(SqliteConnection db, SqliteTransaction? transaction, int owner)
{
    internal static string Stamp(DateTime date) => date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    internal static DateTime? Date(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetDateTime(i);

    // SQL 文本仅来自数据层。业务输入按位置绑定到 $p0、$p1 等占位符。
    private SqliteCommand Command(string sql, params object?[] values)
    {
        var cmd = db.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        if (sql.Contains("$owner", StringComparison.Ordinal)) cmd.Parameters.AddWithValue("$owner", owner);
        for (int i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue("$p" + i, values[i] ?? DBNull.Value);
        return cmd;
    }

    internal int Exec(string sql, params object?[] values)
    {
        using var cmd = Command(sql, values);
        return cmd.ExecuteNonQuery();
    }

    internal int Int(string sql, params object?[] values)
    {
        using var cmd = Command(sql, values);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private List<T> Rows<T>(string sql, Func<SqliteDataReader, T> read, params object?[] values)
    {
        using var cmd = Command(sql, values);
        using var reader = cmd.ExecuteReader();
        var list = new List<T>();
        while (reader.Read()) list.Add(read(reader));
        return list;
    }
}
