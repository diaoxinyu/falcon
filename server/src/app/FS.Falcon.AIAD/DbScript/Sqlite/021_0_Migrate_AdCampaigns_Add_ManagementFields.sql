-- 迁移脚本：为 AdCampaigns 表添加广告系列管理相关字段
-- 执行时间：2024

-- 添加广告系列状态字段（启用/禁用）
ALTER TABLE AdCampaigns ADD COLUMN IsActive INTEGER DEFAULT 1;

-- 添加特殊广告类别字段
ALTER TABLE AdCampaigns ADD COLUMN SpecialAdCategory TEXT;

-- 添加赋能型广告系列预算优化字段
ALTER TABLE AdCampaigns ADD COLUMN BudgetOptimization INTEGER DEFAULT 0;

-- 添加花费限额类型字段
ALTER TABLE AdCampaigns ADD COLUMN SpendingLimitType TEXT DEFAULT 'unlimited';

-- 添加花费限额金额字段
ALTER TABLE AdCampaigns ADD COLUMN SpendingLimit REAL;

-- 添加花费限额货币单位字段
ALTER TABLE AdCampaigns ADD COLUMN SpendingLimitCurrency TEXT;
