-- 广告表
CREATE TABLE IF NOT EXISTS Ads (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    CampaignId INTEGER NOT NULL,
    AdName TEXT NOT NULL,
    AdType TEXT NOT NULL DEFAULT 'IMAGE',
    Headline TEXT,
    Description TEXT,
    ImageUrl TEXT,
    VideoUrl TEXT,
    DisplayUrl TEXT,
    FinalUrl TEXT,
    Status TEXT NOT NULL DEFAULT 'Draft',
    CreativeJson TEXT,
    PlatformAdId TEXT,
    CreatedBy INTEGER,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (CampaignId) REFERENCES AdCampaigns(Id),
    FOREIGN KEY (CreatedBy) REFERENCES Accounts(Id)
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_Ads_TenantId ON Ads(TenantId);
CREATE INDEX IF NOT EXISTS IX_Ads_CampaignId ON Ads(CampaignId);
CREATE INDEX IF NOT EXISTS IX_Ads_Status ON Ads(Status);
CREATE INDEX IF NOT EXISTS IX_Ads_CreatedBy ON Ads(CreatedBy);
CREATE INDEX IF NOT EXISTS IX_Ads_CreatedAt ON Ads(CreatedAt);

