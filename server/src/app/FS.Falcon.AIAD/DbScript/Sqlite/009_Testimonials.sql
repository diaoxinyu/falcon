-- 客户评价表（系统表，非租户）
CREATE TABLE IF NOT EXISTS Testimonials (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Author TEXT NOT NULL,
    Company TEXT NOT NULL,
    Position TEXT,
    Content TEXT NOT NULL,
    Rating INTEGER NOT NULL DEFAULT 5,
    Avatar TEXT,
    IsPublished INTEGER NOT NULL DEFAULT 1,
    DisplayOrder INTEGER NOT NULL DEFAULT 0,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_Testimonials_IsPublished ON Testimonials(IsPublished);
CREATE INDEX IF NOT EXISTS IX_Testimonials_DisplayOrder ON Testimonials(DisplayOrder);
CREATE INDEX IF NOT EXISTS IX_Testimonials_Rating ON Testimonials(Rating);

