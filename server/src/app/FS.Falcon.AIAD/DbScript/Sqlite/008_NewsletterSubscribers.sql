-- 邮件订阅表（系统表，非租户）
CREATE TABLE IF NOT EXISTS NewsletterSubscribers (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Email TEXT NOT NULL,
    Name TEXT,
    Status TEXT NOT NULL DEFAULT 'Active',
    CreatedAt TEXT NOT NULL,
    UnsubscribedAt TEXT
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_NewsletterSubscribers_Email ON NewsletterSubscribers(Email);
CREATE INDEX IF NOT EXISTS IX_NewsletterSubscribers_Status ON NewsletterSubscribers(Status);

