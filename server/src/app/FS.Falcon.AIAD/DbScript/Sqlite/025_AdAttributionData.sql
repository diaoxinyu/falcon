-- 广告归因数据表
-- 用于存储广告的归因和效果数据
CREATE TABLE IF NOT EXISTS AdAttributionData (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    DataDate TEXT NOT NULL,
    AdId INTEGER,
    AdName TEXT,
    AdDescription TEXT,
    CampaignName TEXT,
    CampaignId TEXT,
    AdGroupName TEXT,
    AdGroupId TEXT,
    PlatformAdId TEXT,
    Status TEXT,
    AdType TEXT,
    CampaignType TEXT,
    -- 展示和点击数据
    Impressions INTEGER,
    Clicks INTEGER,
    ClickThroughRate REAL,
    Interactions INTEGER,
    InteractionRate REAL,
    -- 费用数据
    Cost REAL,
    AverageCpc REAL,
    AverageCpm REAL,
    -- 深度互动数据
    DeepInteractions INTEGER,
    DeepInteractionRate REAL,
    AverageDeepInteractionCost REAL,
    -- 展示相关数据
    InvisibleImpressions INTEGER,
    MeasurableImpressions INTEGER,
    UnmeasurableImpressions INTEGER,
    VisibleImpressions INTEGER,
    VisibleClicks INTEGER,
    AverageVisibleCpm REAL,
    -- 会话数据
    PagesPerSession REAL,
    AverageSessionDuration INTEGER,
    NewSessionRate REAL,
    EngagedSessionRate REAL,
    EventsPerSession REAL,
    AverageEngagementTime INTEGER,
    -- 转化数据
    ConversionRate REAL,
    Conversions INTEGER,
    CostPerConversion REAL,
    -- 时间戳
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
    -- 注意：SQLite 默认不启用外键约束，且每次连接都是新的，PRAGMA 可能不起作用
    -- 因此暂时注释掉外键约束，应用层保证数据完整性
    -- FOREIGN KEY (AdId) REFERENCES Ads(Id)
);

-- 创建索引以提高查询性能
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_TenantId ON AdAttributionData(TenantId);
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_DataDate ON AdAttributionData(DataDate);
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_AdId ON AdAttributionData(AdId);
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_CampaignId ON AdAttributionData(CampaignId);
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_PlatformAdId ON AdAttributionData(PlatformAdId);
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_TenantId_DataDate ON AdAttributionData(TenantId, DataDate);
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_AdId_DataDate ON AdAttributionData(AdId, DataDate);
