-- 用户表（全局表，非租户）
-- Account 和 Tenant 的关联表
CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,  -- 可空，支持宿主租户（null 表示宿主租户）
    AccountId INTEGER NOT NULL,
    IsTenantAdmin INTEGER NOT NULL DEFAULT 0,
    Status TEXT NOT NULL DEFAULT 'Active',
    JoinedAt TEXT NOT NULL,
    LastLoginAt TEXT,
    FOREIGN KEY (AccountId) REFERENCES Accounts(Id)
);

-- 创建索引（多租户查询优化）
CREATE INDEX IF NOT EXISTS IX_Users_TenantId ON Users(TenantId);
CREATE INDEX IF NOT EXISTS IX_Users_AccountId ON Users(AccountId);
CREATE INDEX IF NOT EXISTS IX_Users_TenantId_Status ON Users(TenantId, Status);

