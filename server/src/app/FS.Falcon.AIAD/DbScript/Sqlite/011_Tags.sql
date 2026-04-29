-- 标签表（多根树形结构）
CREATE TABLE IF NOT EXISTS Tags (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    ParentId INTEGER,
    Name TEXT NOT NULL,
    Description TEXT,
    Color TEXT,
    Icon TEXT,
    DisplayOrder INTEGER NOT NULL DEFAULT 0,
    Path TEXT NOT NULL,
    Level INTEGER NOT NULL DEFAULT 0,
    Status TEXT NOT NULL DEFAULT 'Active',
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (ParentId) REFERENCES Tags(Id) ON DELETE CASCADE
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_Tags_TenantId ON Tags(TenantId);
CREATE INDEX IF NOT EXISTS IX_Tags_ParentId ON Tags(ParentId);
CREATE INDEX IF NOT EXISTS IX_Tags_Path ON Tags(Path);
CREATE INDEX IF NOT EXISTS IX_Tags_Status ON Tags(Status);
CREATE INDEX IF NOT EXISTS IX_Tags_DisplayOrder ON Tags(DisplayOrder);
CREATE INDEX IF NOT EXISTS IX_Tags_Level ON Tags(Level);

