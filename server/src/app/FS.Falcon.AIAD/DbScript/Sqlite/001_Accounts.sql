-- 账号表（系统表，非租户）
-- 平台级账号，不区分租户
CREATE TABLE IF NOT EXISTS Accounts (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Email TEXT NOT NULL,
    PasswordHash TEXT NOT NULL,
    Nickname TEXT,
    Avatar TEXT,
    IsPlatformAdmin INTEGER NOT NULL DEFAULT 0,
    IsActive INTEGER NOT NULL DEFAULT 1,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_Accounts_Email ON Accounts(Email);
