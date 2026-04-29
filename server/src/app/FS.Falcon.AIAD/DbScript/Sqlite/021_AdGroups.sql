-- 广告组表
CREATE TABLE IF NOT EXISTS AdGroups (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    CampaignId INTEGER NOT NULL,
    AdGroupName TEXT NOT NULL,
    BidAmount REAL,
    BidType TEXT,
    BidStrategy TEXT,
    TargetCpa REAL,
    Status TEXT NOT NULL DEFAULT 'Draft',
    ConfigJson TEXT,
    PlatformAdGroupId TEXT,
    CreatedBy INTEGER,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (CampaignId) REFERENCES AdCampaigns(Id),
    FOREIGN KEY (CreatedBy) REFERENCES Accounts(Id)
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_AdGroups_TenantId ON AdGroups(TenantId);
CREATE INDEX IF NOT EXISTS IX_AdGroups_CampaignId ON AdGroups(CampaignId);
CREATE INDEX IF NOT EXISTS IX_AdGroups_Status ON AdGroups(Status);
CREATE INDEX IF NOT EXISTS IX_AdGroups_CreatedBy ON AdGroups(CreatedBy);
CREATE INDEX IF NOT EXISTS IX_AdGroups_CreatedAt ON AdGroups(CreatedAt);

