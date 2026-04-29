-- 配置值表（支持多租户）
CREATE TABLE IF NOT EXISTS ConfigValues (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    MetadataId INTEGER NOT NULL DEFAULT 0,
    Key TEXT NOT NULL,
    ValueJson TEXT,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_ConfigValues_TenantId ON ConfigValues(TenantId);
CREATE INDEX IF NOT EXISTS IX_ConfigValues_Key ON ConfigValues(Key);
CREATE INDEX IF NOT EXISTS IX_ConfigValues_MetadataId ON ConfigValues(MetadataId);
-- 创建唯一索引：同一租户下配置键唯一（全局配置 TenantId 为 NULL 时也唯一）
CREATE UNIQUE INDEX IF NOT EXISTS IX_ConfigValues_TenantId_Key ON ConfigValues(TenantId, Key);

