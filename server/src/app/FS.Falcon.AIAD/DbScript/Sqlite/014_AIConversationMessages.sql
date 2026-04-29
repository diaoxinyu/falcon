-- AI对话消息表
CREATE TABLE IF NOT EXISTS AIConversationMessages (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TenantId TEXT,
    ConversationId INTEGER NOT NULL,
    Role TEXT NOT NULL,
    Content TEXT NOT NULL,
    MessageType TEXT DEFAULT 'Text',
    ImageUrl TEXT,
    Model TEXT,
    TokensUsed INTEGER,
    CreatedAt TEXT NOT NULL,
    FOREIGN KEY (ConversationId) REFERENCES AIConversations(Id) ON DELETE CASCADE
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_AIConversationMessages_TenantId ON AIConversationMessages(TenantId);
CREATE INDEX IF NOT EXISTS IX_AIConversationMessages_ConversationId ON AIConversationMessages(ConversationId);
CREATE INDEX IF NOT EXISTS IX_AIConversationMessages_CreatedAt ON AIConversationMessages(CreatedAt);

