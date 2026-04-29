-- 租户表（全局表，非租户）
CREATE TABLE IF NOT EXISTS Tenants (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT,
    Status TEXT NOT NULL DEFAULT 'Active',
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_Tenants_Status ON Tenants(Status);
CREATE INDEX IF NOT EXISTS IX_Tenants_Name ON Tenants(Name);

