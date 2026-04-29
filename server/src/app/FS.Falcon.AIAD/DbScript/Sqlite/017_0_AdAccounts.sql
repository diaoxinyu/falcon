-- 广告账户表
CREATE TABLE IF NOT EXISTS AdAccounts (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    PlatformType TEXT NOT NULL,
    PlatformId INTEGER,
    PlatformAccountId TEXT NOT NULL,
    AccountName TEXT NOT NULL,
    AccountEmail TEXT,
    Currency TEXT,
    Timezone TEXT,
    AccessToken TEXT,
    RefreshToken TEXT,
    TokenExpiresAt TEXT,
    AppId TEXT,
    AppSecret TEXT,
    Status TEXT NOT NULL DEFAULT 'Active',
    CreatedBy INTEGER,
    OwnerAccountId INTEGER,
    LastSyncAt TEXT,
    SyncStatus TEXT,
    SyncErrorMessage TEXT,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (PlatformType) REFERENCES AdPlatforms(PlatformType),
    FOREIGN KEY (CreatedBy) REFERENCES Accounts(Id),
    FOREIGN KEY (OwnerAccountId) REFERENCES Accounts(Id)
);

CREATE INDEX IF NOT EXISTS IX_AdAccounts_TenantId ON AdAccounts(TenantId);
CREATE INDEX IF NOT EXISTS IX_AdAccounts_PlatformType ON AdAccounts(PlatformType);
CREATE INDEX IF NOT EXISTS IX_AdAccounts_PlatformAccountId ON AdAccounts(PlatformAccountId);
CREATE INDEX IF NOT EXISTS IX_AdAccounts_CreatedBy ON AdAccounts(CreatedBy);
CREATE INDEX IF NOT EXISTS IX_AdAccounts_OwnerAccountId ON AdAccounts(OwnerAccountId);

