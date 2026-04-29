-- 广告发布参数扩展表
CREATE TABLE IF NOT EXISTS AdPublishParams (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    PublishRecordId INTEGER NOT NULL,
    PlatformType TEXT NOT NULL,
    ParamKey TEXT NOT NULL,
    ParamValue TEXT,
    ParamType TEXT NOT NULL DEFAULT 'String',
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (PublishRecordId) REFERENCES AdPublishRecords(Id)
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_AdPublishParams_TenantId ON AdPublishParams(TenantId);
CREATE INDEX IF NOT EXISTS IX_AdPublishParams_PublishRecordId ON AdPublishParams(PublishRecordId);
CREATE INDEX IF NOT EXISTS IX_AdPublishParams_PlatformType ON AdPublishParams(PlatformType);
CREATE UNIQUE INDEX IF NOT EXISTS IX_AdPublishParams_PublishRecordId_ParamKey ON AdPublishParams(PublishRecordId, ParamKey);

