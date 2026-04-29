-- 迁移脚本：为 AdAccounts 表添加 CustomerCenterId 字段
-- 用于关联到工作台表

-- 添加工作台ID字段（关联CustomerCenters.Id）
ALTER TABLE AdAccounts ADD COLUMN CustomerCenterId INTEGER;

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_AdAccounts_CustomerCenterId ON AdAccounts(CustomerCenterId);

-- 添加外键约束（可选，如果数据库支持）
-- FOREIGN KEY (CustomerCenterId) REFERENCES CustomerCenters(Id)

