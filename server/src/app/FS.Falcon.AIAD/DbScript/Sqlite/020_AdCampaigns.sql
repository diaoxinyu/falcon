-- 广告系列表
CREATE TABLE IF NOT EXISTS AdCampaigns (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    AdAccountId INTEGER,  -- 可空，创建时可选，发布时必须关联
    CampaignName TEXT NOT NULL,
    CampaignType TEXT NOT NULL DEFAULT 'NORMAL',
    Budget REAL,
    BudgetType TEXT,
    StartDate TEXT,
    EndDate TEXT,
    Status TEXT NOT NULL DEFAULT 'Draft',
    ConfigJson TEXT,
    CreatedBy INTEGER,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (AdAccountId) REFERENCES AdAccounts(Id),
    FOREIGN KEY (CreatedBy) REFERENCES Accounts(Id)
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_AdCampaigns_TenantId ON AdCampaigns(TenantId);
CREATE INDEX IF NOT EXISTS IX_AdCampaigns_AdAccountId ON AdCampaigns(AdAccountId);
CREATE INDEX IF NOT EXISTS IX_AdCampaigns_Status ON AdCampaigns(Status);
CREATE INDEX IF NOT EXISTS IX_AdCampaigns_CreatedBy ON AdCampaigns(CreatedBy);
CREATE INDEX IF NOT EXISTS IX_AdCampaigns_CreatedAt ON AdCampaigns(CreatedAt);

