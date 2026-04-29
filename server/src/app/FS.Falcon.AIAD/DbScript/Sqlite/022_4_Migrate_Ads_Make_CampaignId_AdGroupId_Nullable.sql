-- 迁移脚本：将 Ads 表的 CampaignId 和 AdGroupId 字段改为可空
-- 因为已经去掉了广告系列和广告组的实体概念
-- 
-- 注意：SQLite 不支持直接修改列的约束，需要重建表
-- 执行此脚本前请备份数据库！

-- 步骤1：如果 AdGroupId 字段不存在，先添加它
-- （如果字段已存在，此语句会失败，可以安全忽略）
-- 注意：在 SQLite 中，如果列已存在，ALTER TABLE ADD COLUMN 会报错
-- 如果遇到 "duplicate column name" 错误，说明列已存在，可以安全忽略
-- 在实际执行时，可以使用 try-catch 或先检查列是否存在
ALTER TABLE Ads ADD COLUMN AdGroupId INTEGER;

-- 步骤2：重建表以修改约束（使 CampaignId 和 AdGroupId 可空）
-- 由于 SQLite 限制，需要以下步骤：

-- 1. 创建新表（CampaignId 和 AdGroupId 为可空）
CREATE TABLE Ads_new (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    CampaignId INTEGER,  -- 改为可空
    AdGroupId INTEGER,   -- 改为可空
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
    FOREIGN KEY (CreatedBy) REFERENCES Accounts(Id)
    -- 注意：移除了 CampaignId 和 AdGroupId 的外键约束
);

-- 2. 复制数据（将现有的 CampaignId 和 AdGroupId 值复制过去，0 值转为 NULL）
-- 注意：如果 AdGroupId 字段不存在，使用 NULL
INSERT INTO Ads_new 
SELECT 
    Id,
    TenantId,
    CASE WHEN CampaignId = 0 THEN NULL ELSE CampaignId END as CampaignId,
    CASE 
        WHEN AdGroupId = 0 THEN NULL 
        WHEN AdGroupId IS NULL THEN NULL 
        ELSE AdGroupId 
    END as AdGroupId,
    AdName,
    AdType,
    Headline,
    Description,
    ImageUrl,
    VideoUrl,
    DisplayUrl,
    FinalUrl,
    Status,
    CreativeJson,
    PlatformAdId,
    CreatedBy,
    CreatedAt,
    UpdatedAt
FROM Ads;

-- 3. 删除旧表
DROP TABLE Ads;

-- 4. 重命名新表
ALTER TABLE Ads_new RENAME TO Ads;

-- 5. 重建索引
CREATE INDEX IF NOT EXISTS IX_Ads_TenantId ON Ads(TenantId);
CREATE INDEX IF NOT EXISTS IX_Ads_CampaignId ON Ads(CampaignId);
CREATE INDEX IF NOT EXISTS IX_Ads_AdGroupId ON Ads(AdGroupId);
CREATE INDEX IF NOT EXISTS IX_Ads_Status ON Ads(Status);
CREATE INDEX IF NOT EXISTS IX_Ads_CreatedBy ON Ads(CreatedBy);
CREATE INDEX IF NOT EXISTS IX_Ads_CreatedAt ON Ads(CreatedAt);

