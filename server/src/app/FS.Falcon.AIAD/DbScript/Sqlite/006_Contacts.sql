-- 联系表单表（系统表，非租户）
CREATE TABLE IF NOT EXISTS Contacts (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Email TEXT NOT NULL,
    Phone TEXT,
    Company TEXT,
    Subject TEXT NOT NULL,
    Message TEXT NOT NULL,
    Status TEXT NOT NULL DEFAULT 'Pending',
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_Contacts_Status ON Contacts(Status);
CREATE INDEX IF NOT EXISTS IX_Contacts_CreatedAt ON Contacts(CreatedAt);

