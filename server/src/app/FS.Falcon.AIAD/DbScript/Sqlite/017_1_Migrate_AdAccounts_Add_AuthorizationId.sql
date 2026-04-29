-- 迁移脚本：为 AdAccounts 表添加 AuthorizationId 字段
-- 注意：此脚本保留原有的授权字段，以便逐步迁移

-- 添加 AuthorizationId 字段
ALTER TABLE AdAccounts ADD COLUMN AuthorizationId INTEGER;

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_AdAccounts_AuthorizationId ON AdAccounts(AuthorizationId);

-- 添加外键约束（可选，如果数据库支持）
-- FOREIGN KEY (AuthorizationId) REFERENCES AdPlatformAuthorizations(Id)

