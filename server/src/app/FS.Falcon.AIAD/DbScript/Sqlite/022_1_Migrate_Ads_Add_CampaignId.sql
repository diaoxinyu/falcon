-- 迁移脚本：为 Ads 表添加 CampaignId 字段（如果不存在）
-- 此脚本用于修复缺少 CampaignId 列的旧数据库
-- 
-- 注意：SQLite 的 ALTER TABLE ADD COLUMN 不支持 IF NOT EXISTS
-- 如果列已存在，此语句会失败
-- 如果遇到 "duplicate column name" 错误，说明列已存在，可以安全忽略

-- 添加 CampaignId 字段
ALTER TABLE Ads ADD COLUMN CampaignId INTEGER;

-- 创建索引（如果不存在）
CREATE INDEX IF NOT EXISTS IX_Ads_CampaignId ON Ads(CampaignId);

