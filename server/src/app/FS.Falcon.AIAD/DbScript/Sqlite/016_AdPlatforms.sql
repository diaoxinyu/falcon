-- 广告平台表
CREATE TABLE IF NOT EXISTS AdPlatforms (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PlatformType TEXT NOT NULL,
    PlatformName TEXT NOT NULL,
    Description TEXT,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    ConfigJson TEXT,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);

CREATE UNIQUE INDEX IF NOT EXISTS IX_AdPlatforms_PlatformType ON AdPlatforms(PlatformType);
CREATE INDEX IF NOT EXISTS IX_AdPlatforms_IsEnabled ON AdPlatforms(IsEnabled);

