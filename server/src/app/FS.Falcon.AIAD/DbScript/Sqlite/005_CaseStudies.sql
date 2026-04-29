-- 成功案例表（系统表，非租户）
CREATE TABLE IF NOT EXISTS CaseStudies (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Title TEXT NOT NULL,
    Company TEXT NOT NULL,
    Industry TEXT NOT NULL,
    Challenge TEXT NOT NULL,
    Solution TEXT NOT NULL,
    Results TEXT NOT NULL,
    Logo TEXT,
    IsPublished INTEGER NOT NULL DEFAULT 1,
    DisplayOrder INTEGER NOT NULL DEFAULT 0,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_CaseStudies_IsPublished ON CaseStudies(IsPublished);
CREATE INDEX IF NOT EXISTS IX_CaseStudies_DisplayOrder ON CaseStudies(DisplayOrder);

