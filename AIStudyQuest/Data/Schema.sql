CREATE TABLE IF NOT EXISTS Questions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Title TEXT NOT NULL,
    OptionA TEXT NOT NULL, OptionB TEXT NOT NULL, OptionC TEXT NOT NULL, OptionD TEXT NOT NULL,
    CorrectAnswer TEXT NOT NULL CHECK(CorrectAnswer IN ('A','B','C','D')),
    Explanation TEXT NOT NULL DEFAULT '',
    KnowledgePoint TEXT NOT NULL DEFAULT '',
    Difficulty INTEGER NOT NULL DEFAULT 1 CHECK (Difficulty BETWEEN 1 AND 3),
    Source TEXT NOT NULL DEFAULT 'Local' CHECK (Source IN ('Local','AI')),
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);
CREATE TABLE IF NOT EXISTS QuizRecords (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    QuestionId INTEGER NOT NULL REFERENCES Questions(Id),
    UserAnswer TEXT NOT NULL DEFAULT '' CHECK(UserAnswer IN ('','A','B','C','D')),
    IsCorrect INTEGER NOT NULL DEFAULT 0 CHECK(IsCorrect IN (0,1)),
    AnswerTimeSeconds INTEGER NOT NULL DEFAULT 0 CHECK(AnswerTimeSeconds >= 0),
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    SessionId TEXT NOT NULL,
    IsReview INTEGER NOT NULL DEFAULT 0 CHECK(IsReview IN (0,1)),
    Snapshot TEXT NOT NULL,
    UNIQUE(SessionId, QuestionId)
);
CREATE TABLE IF NOT EXISTS WrongQuestions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    QuestionId INTEGER NOT NULL UNIQUE REFERENCES Questions(Id),
    WrongCount INTEGER NOT NULL DEFAULT 1,
    LastWrongAt TEXT NOT NULL,
    LastReviewedAt TEXT,
    Mastered INTEGER NOT NULL DEFAULT 0 CHECK(Mastered IN (0,1))
);
CREATE TABLE IF NOT EXISTS UserProfile (
    Id INTEGER PRIMARY KEY CHECK(Id = 1),
    Nickname TEXT NOT NULL DEFAULT '学习者',
    TotalXP INTEGER NOT NULL DEFAULT 0,
    Level INTEGER NOT NULL DEFAULT 1,
    StudyDays INTEGER NOT NULL DEFAULT 0,
    LastStudyDate TEXT,
    Goal TEXT NOT NULL DEFAULT '期末复习',
    Focus TEXT NOT NULL DEFAULT '',
    Skill INTEGER NOT NULL DEFAULT 2,
    Minutes INTEGER NOT NULL DEFAULT 20,
    TopicNotes TEXT NOT NULL DEFAULT '{}'
);
CREATE TABLE IF NOT EXISTS Achievements (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE,
    Description TEXT NOT NULL,
    IsUnlocked INTEGER NOT NULL DEFAULT 0 CHECK(IsUnlocked IN (0,1)),
    UnlockedAt TEXT
);
CREATE INDEX IF NOT EXISTS idx_questions_kp ON Questions(KnowledgePoint);
CREATE INDEX IF NOT EXISTS idx_questions_diff ON Questions(Difficulty);
CREATE INDEX IF NOT EXISTS idx_quiz_question ON QuizRecords(QuestionId);
CREATE INDEX IF NOT EXISTS idx_quiz_created ON QuizRecords(CreatedAt);
CREATE INDEX IF NOT EXISTS idx_wrong_mastered ON WrongQuestions(Mastered);
INSERT OR IGNORE INTO UserProfile(Id) VALUES(1);
INSERT OR IGNORE INTO Achievements(Name,Description) VALUES
    ('初次通关','完成第一场闯关'), ('百题达人','累计作答 100 题'),
    ('纠错先锋','在错题复习中累计作答 20 题'), ('连续学习','连续学习 3 天');
PRAGMA user_version = 2;
