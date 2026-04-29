-- 归因数据表增强：补充平台/账户维度，便于与发布记录（AdPublishRecords）稳定对齐
-- 注意：SQLite 的 ALTER TABLE ADD COLUMN 不支持 IF NOT EXISTS
-- 如果遇到 "duplicate column name" 错误，说明列已存在，可以安全忽略

ALTER TABLE AdAttributionData ADD COLUMN PlatformType TEXT;
ALTER TABLE AdAttributionData ADD COLUMN AdAccountId INTEGER;
ALTER TABLE AdAttributionData ADD COLUMN ImportBatchId TEXT;

-- 索引（若已存在则不会重复创建）
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_PlatformType ON AdAttributionData(PlatformType);
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_AdAccountId ON AdAttributionData(AdAccountId);
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_ImportBatchId ON AdAttributionData(ImportBatchId);
CREATE INDEX IF NOT EXISTS IX_AdAttributionData_PlatformType_PlatformAdId ON AdAttributionData(PlatformType, PlatformAdId);

