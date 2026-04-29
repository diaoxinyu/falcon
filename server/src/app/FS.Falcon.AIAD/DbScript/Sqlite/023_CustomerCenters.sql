-- 工作台表（Customer Center Account）
CREATE TABLE IF NOT EXISTS CustomerCenters (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    PlatformType TEXT NOT NULL,
    CcAccountId TEXT NOT NULL,
    WorkspaceName TEXT NOT NULL,
    Description TEXT,
    AuthorizationId INTEGER,
    Status TEXT NOT NULL DEFAULT 'Active',
    CreatedBy INTEGER,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (PlatformType) REFERENCES AdPlatforms(PlatformType),
    FOREIGN KEY (AuthorizationId) REFERENCES AdPlatformAuthorizations(Id),
    FOREIGN KEY (CreatedBy) REFERENCES Accounts(Id)
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_CustomerCenters_TenantId ON CustomerCenters(TenantId);
CREATE INDEX IF NOT EXISTS IX_CustomerCenters_PlatformType ON CustomerCenters(PlatformType);
CREATE INDEX IF NOT EXISTS IX_CustomerCenters_CcAccountId ON CustomerCenters(CcAccountId);
CREATE INDEX IF NOT EXISTS IX_CustomerCenters_AuthorizationId ON CustomerCenters(AuthorizationId);

-- 唯一约束：同一平台、同一租户下，cc_account_id 唯一
CREATE UNIQUE INDEX IF NOT EXISTS IX_CustomerCenters_PlatformType_CcAccountId_TenantId 
    ON CustomerCenters(PlatformType, CcAccountId, TenantId);

