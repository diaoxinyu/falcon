-- AI对话会话表
CREATE TABLE IF NOT EXISTS AIConversations (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    CreatedBy INTEGER,
    Title TEXT,
    Status TEXT NOT NULL DEFAULT 'Active',
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    LastMessageAt TEXT,
    FOREIGN KEY (CreatedBy) REFERENCES Accounts(Id)
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_AIConversations_TenantId ON AIConversations(TenantId);
CREATE INDEX IF NOT EXISTS IX_AIConversations_CreatedBy ON AIConversations(CreatedBy);
CREATE INDEX IF NOT EXISTS IX_AIConversations_Status ON AIConversations(Status);
CREATE INDEX IF NOT EXISTS IX_AIConversations_LastMessageAt ON AIConversations(LastMessageAt DESC);

