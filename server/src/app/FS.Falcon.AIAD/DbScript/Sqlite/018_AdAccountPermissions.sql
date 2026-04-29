-- 广告账户权限表
CREATE TABLE IF NOT EXISTS AdAccountPermissions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    AdAccountId INTEGER NOT NULL,
    AccountId INTEGER NOT NULL,
    PermissionType TEXT NOT NULL DEFAULT 'View',
    SpecificPermissions TEXT,
    GrantedBy INTEGER,
    GrantedAt TEXT NOT NULL,
    ExpiresAt TEXT,
    Status TEXT NOT NULL DEFAULT 'Active',
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (AdAccountId) REFERENCES AdAccounts(Id),
    FOREIGN KEY (AccountId) REFERENCES Accounts(Id),
    FOREIGN KEY (GrantedBy) REFERENCES Accounts(Id),
    UNIQUE(AdAccountId, AccountId)
);

CREATE INDEX IF NOT EXISTS IX_AdAccountPermissions_TenantId ON AdAccountPermissions(TenantId);
CREATE INDEX IF NOT EXISTS IX_AdAccountPermissions_AdAccountId ON AdAccountPermissions(AdAccountId);
CREATE INDEX IF NOT EXISTS IX_AdAccountPermissions_AccountId ON AdAccountPermissions(AccountId);
CREATE INDEX IF NOT EXISTS IX_AdAccountPermissions_Status ON AdAccountPermissions(Status);

