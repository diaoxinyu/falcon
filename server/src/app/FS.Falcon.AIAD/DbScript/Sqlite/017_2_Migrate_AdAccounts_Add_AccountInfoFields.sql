-- 迁移脚本：为 AdAccounts 表添加账户信息字段
-- 用于区分广告主ID、工作台账户ID等不同类型的账户信息
-- 执行日期：2025-01-XX

-- 添加广告主ID字段（用于巨量引擎API调用）
ALTER TABLE AdAccounts ADD COLUMN AdvertiserId TEXT;

-- 添加工作台账户ID字段（用于工作台相关操作）
ALTER TABLE AdAccounts ADD COLUMN CustomerCenterAccountId TEXT;

-- 添加账户角色字段（如：ADVERTISER, CUSTOMER_ADMIN, CUSTOMER_OPERATOR等）
ALTER TABLE AdAccounts ADD COLUMN AccountRole TEXT;

-- 添加账户类型字段（如：AD, ENTERPRISE, LOCAL, AWEME等）
ALTER TABLE AdAccounts ADD COLUMN AccountType TEXT;

-- 添加账户字符串ID字段（用于抖音号等特殊账户类型，如aweme_sec_uid）
ALTER TABLE AdAccounts ADD COLUMN AccountStringId TEXT;

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_AdAccounts_AdvertiserId ON AdAccounts(AdvertiserId);
CREATE INDEX IF NOT EXISTS IX_AdAccounts_CustomerCenterAccountId ON AdAccounts(CustomerCenterAccountId);
CREATE INDEX IF NOT EXISTS IX_AdAccounts_AccountRole ON AdAccounts(AccountRole);
CREATE INDEX IF NOT EXISTS IX_AdAccounts_AccountType ON AdAccounts(AccountType);

-- 注意：
-- 1. 对于已存在的记录，这些字段将保持为 NULL
-- 2. 新创建的账户记录将自动填充这些字段
-- 3. 可以通过重新同步账户来更新现有记录的这些字段

