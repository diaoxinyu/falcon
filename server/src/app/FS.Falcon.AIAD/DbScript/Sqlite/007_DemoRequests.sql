-- 演示请求表（系统表，非租户）
CREATE TABLE IF NOT EXISTS DemoRequests (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Email TEXT NOT NULL,
    Phone TEXT NOT NULL,
    Company TEXT NOT NULL,
    Requirements TEXT,
    PreferredDate TEXT,
    PreferredTime TEXT,
    Status TEXT NOT NULL DEFAULT 'Pending',
    ScheduledAt TEXT,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_DemoRequests_Status ON DemoRequests(Status);
CREATE INDEX IF NOT EXISTS IX_DemoRequests_Email ON DemoRequests(Email);
CREATE INDEX IF NOT EXISTS IX_DemoRequests_CreatedAt ON DemoRequests(CreatedAt);

