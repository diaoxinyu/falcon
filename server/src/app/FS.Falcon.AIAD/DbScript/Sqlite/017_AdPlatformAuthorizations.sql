-- 广告平台授权表（存储OAuth授权信息）
-- 一个授权可以对应多个广告账户
CREATE TABLE IF NOT EXISTS AdPlatformAuthorizations (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    PlatformType TEXT NOT NULL,
    AccessToken TEXT NOT NULL,
    RefreshToken TEXT,
    TokenExpiresAt TEXT,
    AppId TEXT NOT NULL,
    AppSecret TEXT,
    Scopes TEXT,
    Status TEXT NOT NULL DEFAULT 'Active',
    AuthorizedBy INTEGER,
    AuthorizedAt TEXT NOT NULL,
    LastRefreshedAt TEXT,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (PlatformType) REFERENCES AdPlatforms(PlatformType),
    FOREIGN KEY (AuthorizedBy) REFERENCES Accounts(Id)
);

CREATE INDEX IF NOT EXISTS IX_AdPlatformAuthorizations_TenantId ON AdPlatformAuthorizations(TenantId);
CREATE INDEX IF NOT EXISTS IX_AdPlatformAuthorizations_PlatformType ON AdPlatformAuthorizations(PlatformType);
CREATE INDEX IF NOT EXISTS IX_AdPlatformAuthorizations_Status ON AdPlatformAuthorizations(Status);
CREATE INDEX IF NOT EXISTS IX_AdPlatformAuthorizations_AuthorizedBy ON AdPlatformAuthorizations(AuthorizedBy);
CREATE INDEX IF NOT EXISTS IX_AdPlatformAuthorizations_TokenExpiresAt ON AdPlatformAuthorizations(TokenExpiresAt);

