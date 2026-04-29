-- 广告归因 AI 优化建议记录表
-- 用于存储每次基于归因数据生成的 AI 优化建议（可追溯、可在广告详情页展示）
CREATE TABLE IF NOT EXISTS AdAttributionAiSuggestions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    AdId INTEGER NOT NULL,
    -- 分析使用的日期范围（可为空：表示未指定/使用默认范围）
    StartDate TEXT,
    EndDate TEXT,
    -- 本次分析使用的归因数据行数（用于追溯）
    AttributionTotalRows INTEGER,
    -- 归因摘要快照（JSON，避免存全量）
    AttributionSummaryJson TEXT,
    -- 发送给 AI 的提示词（可选，便于审计与复现）
    Prompt TEXT,
    -- AI 输出的优化建议（文本，支持多段）
    SuggestionText TEXT NOT NULL,
    -- AI 元信息
    Model TEXT,
    TokensUsed INTEGER,
    ResponseTimeMs INTEGER,
    -- 审计字段
    CreatedBy INTEGER,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);

-- 索引
CREATE INDEX IF NOT EXISTS IX_AdAttributionAiSuggestions_TenantId ON AdAttributionAiSuggestions(TenantId);
CREATE INDEX IF NOT EXISTS IX_AdAttributionAiSuggestions_AdId ON AdAttributionAiSuggestions(AdId);
CREATE INDEX IF NOT EXISTS IX_AdAttributionAiSuggestions_CreatedAt ON AdAttributionAiSuggestions(CreatedAt);

