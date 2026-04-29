-- 广告发布状态记录表
-- 用于记录广告对象（系列、组、广告）在各个平台的发布状态
CREATE TABLE IF NOT EXISTS AdPublishRecords (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    ItemType TEXT NOT NULL,
    ItemId INTEGER NOT NULL,
    AdAccountId INTEGER NOT NULL,
    PlatformType TEXT NOT NULL,
    PlatformItemId TEXT,
    Status TEXT NOT NULL DEFAULT 'Draft',
    PublishedAt TEXT,
    PublishErrorMessage TEXT,
    RejectReason TEXT,
    LastSyncAt TEXT,
    SyncStatus TEXT,
    SyncErrorMessage TEXT,
    AdditionalInfoJson TEXT,
    PublishedBy INTEGER,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (AdAccountId) REFERENCES AdAccounts(Id),
    FOREIGN KEY (PlatformType) REFERENCES AdPlatforms(PlatformType),
    FOREIGN KEY (PublishedBy) REFERENCES Accounts(Id)
);

-- 创建索引以提高查询性能
CREATE INDEX IF NOT EXISTS IX_AdPublishRecords_TenantId ON AdPublishRecords(TenantId);
CREATE INDEX IF NOT EXISTS IX_AdPublishRecords_ItemType_ItemId ON AdPublishRecords(ItemType, ItemId);
CREATE INDEX IF NOT EXISTS IX_AdPublishRecords_AdAccountId ON AdPublishRecords(AdAccountId);
CREATE INDEX IF NOT EXISTS IX_AdPublishRecords_PlatformType ON AdPublishRecords(PlatformType);
CREATE INDEX IF NOT EXISTS IX_AdPublishRecords_Status ON AdPublishRecords(Status);
CREATE INDEX IF NOT EXISTS IX_AdPublishRecords_PublishedBy ON AdPublishRecords(PublishedBy);
CREATE INDEX IF NOT EXISTS IX_AdPublishRecords_CreatedAt ON AdPublishRecords(CreatedAt);

