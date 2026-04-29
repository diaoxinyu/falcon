-- 资源项和标签关联表（多对多关系）
CREATE TABLE IF NOT EXISTS ResourceItemTags (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ResourceItemId INTEGER NOT NULL,
    TagId INTEGER NOT NULL,
    CreatedAt TEXT NOT NULL,
    FOREIGN KEY (ResourceItemId) REFERENCES ResourceItems(Id) ON DELETE CASCADE,
    FOREIGN KEY (TagId) REFERENCES Tags(Id) ON DELETE CASCADE,
    UNIQUE(ResourceItemId, TagId) -- 防止重复关联
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_ResourceItemTags_ResourceItemId ON ResourceItemTags(ResourceItemId);
CREATE INDEX IF NOT EXISTS IX_ResourceItemTags_TagId ON ResourceItemTags(TagId);

