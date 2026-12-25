CREATE TABLE IF NOT EXISTS Questions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Title TEXT NOT NULL,
    OptionA TEXT NOT NULL, OptionB TEXT NOT NULL, OptionC TEXT NOT NULL, OptionD TEXT NOT NULL,
    Subjective INTEGER NOT NULL DEFAULT 0 CHECK(Subjective IN (0,1)),
    CorrectAnswer TEXT NOT NULL CHECK((Subjective=1 AND length(CorrectAnswer)>0) OR CorrectAnswer IN ('A','B','C','D')),
    Explanation TEXT NOT NULL DEFAULT '',
    KnowledgePoint TEXT NOT NULL DEFAULT '',
    Difficulty INTEGER NOT NULL DEFAULT 1 CHECK (Difficulty BETWEEN 1 AND 3),
    Source TEXT NOT NULL DEFAULT 'Local' CHECK (Source IN ('Local','AI')),
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);
CREATE TABLE IF NOT EXISTS QuizRecords (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    QuestionId INTEGER NOT NULL REFERENCES Questions(Id),
    UserId INTEGER NOT NULL REFERENCES UserProfile(Id),
    UserAnswer TEXT NOT NULL DEFAULT '',
    Points INTEGER CHECK(Points BETWEEN 0 AND 10),
    Suggested INTEGER CHECK(Suggested BETWEEN 0 AND 10),
    Suggestion TEXT NOT NULL DEFAULT '',
    Comment TEXT NOT NULL DEFAULT '',
    GradedBy INTEGER REFERENCES Accounts(Id),
    GradedAt TEXT,
    NoticeRead INTEGER NOT NULL DEFAULT 0 CHECK(NoticeRead IN (0,1)),
    IsCorrect INTEGER CHECK(IsCorrect IN (0,1)),
    AnswerTimeSeconds INTEGER NOT NULL DEFAULT 0 CHECK(AnswerTimeSeconds >= 0),
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    SessionId TEXT NOT NULL,
    IsReview INTEGER NOT NULL DEFAULT 0 CHECK(IsReview IN (0,1)),
    Snapshot TEXT NOT NULL,
    CHECK((Points IS NULL) = (IsCorrect IS NULL)),
    UNIQUE(UserId, SessionId, QuestionId)
);
CREATE TABLE IF NOT EXISTS WrongQuestions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL REFERENCES UserProfile(Id),
    QuestionId INTEGER NOT NULL REFERENCES Questions(Id),
    WrongCount INTEGER NOT NULL DEFAULT 1,
    LastWrongAt TEXT NOT NULL,
    LastReviewedAt TEXT,
    Mastered INTEGER NOT NULL DEFAULT 0 CHECK(Mastered IN (0,1)),
    UNIQUE(UserId,QuestionId)
);
CREATE TABLE IF NOT EXISTS UserProfile (
    Id INTEGER PRIMARY KEY,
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
    UserId INTEGER NOT NULL DEFAULT 1 REFERENCES UserProfile(Id),
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    IsUnlocked INTEGER NOT NULL DEFAULT 0 CHECK(IsUnlocked IN (0,1)),
    UnlockedAt TEXT,
    UNIQUE(UserId,Name)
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
CREATE TABLE IF NOT EXISTS Accounts (
    Id INTEGER PRIMARY KEY REFERENCES UserProfile(Id),
    Username TEXT NOT NULL UNIQUE COLLATE NOCASE,
    Salt BLOB NOT NULL, PasswordHash BLOB NOT NULL,
    IsAdmin INTEGER NOT NULL CHECK(IsAdmin IN (0,1))
);
CREATE TABLE IF NOT EXISTS Proposals (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Applicant INTEGER NOT NULL REFERENCES Accounts(Id),
    Draft TEXT NOT NULL,
    Submitted TEXT NOT NULL,
    Approved INTEGER CHECK(Approved IN (0,1)),
    Comment TEXT NOT NULL DEFAULT '',
    Reviewer INTEGER REFERENCES Accounts(Id),
    Decided TEXT,
    Revision INTEGER NOT NULL DEFAULT 0,
    NoticeRead INTEGER NOT NULL DEFAULT 0 CHECK(NoticeRead IN (0,1))
);
CREATE INDEX IF NOT EXISTS idx_owner_quiz ON QuizRecords(UserId,QuestionId,Id);
CREATE INDEX IF NOT EXISTS idx_owner_status ON QuizRecords(UserId,Points);
CREATE INDEX IF NOT EXISTS idx_owner_drafts ON Proposals(Applicant,Approved);
PRAGMA user_version = 4;
