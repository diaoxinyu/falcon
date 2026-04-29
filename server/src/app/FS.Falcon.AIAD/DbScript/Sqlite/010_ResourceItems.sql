-- 资源项表（支持图片和文本记录）
CREATE TABLE IF NOT EXISTS ResourceItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    ResourceType TEXT NOT NULL DEFAULT 'Image',
    Title TEXT NOT NULL,
    Description TEXT,
    ImageUrl TEXT,
    ImageThumbnailUrl TEXT,
    ImageWidth INTEGER,
    ImageHeight INTEGER,
    ImageSize INTEGER,
    ImageFormat TEXT,
    TextContent TEXT,
    TextFormat TEXT,
    Status TEXT NOT NULL DEFAULT 'Active',
    CreatedBy INTEGER,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (CreatedBy) REFERENCES Accounts(Id)
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_ResourceItems_TenantId ON ResourceItems(TenantId);
CREATE INDEX IF NOT EXISTS IX_ResourceItems_ResourceType ON ResourceItems(ResourceType);
CREATE INDEX IF NOT EXISTS IX_ResourceItems_Status ON ResourceItems(Status);
CREATE INDEX IF NOT EXISTS IX_ResourceItems_CreatedAt ON ResourceItems(CreatedAt);
CREATE INDEX IF NOT EXISTS IX_ResourceItems_CreatedBy ON ResourceItems(CreatedBy);

