-- 租户申请表（全局表，非租户）
CREATE TABLE IF NOT EXISTS TenantApplications (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ApplicantAccountId INTEGER NOT NULL,
    TenantId TEXT,  -- null表示申请新租户，有值表示申请绑定现有租户
    ApplicationType TEXT NOT NULL DEFAULT 'New',  -- New: 新租户, Bind: 绑定现有
    CompanyName TEXT,
    CompanyDescription TEXT,
    ContactPerson TEXT,
    ContactPhone TEXT,
    ContactEmail TEXT,
    Status TEXT NOT NULL DEFAULT 'Pending',  -- Pending, Approved, Rejected
    ReviewedBy INTEGER,
    ReviewedAt TEXT,
    RejectedReason TEXT,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT,
    FOREIGN KEY (ApplicantAccountId) REFERENCES Accounts(Id)
);

-- 创建索引
CREATE INDEX IF NOT EXISTS IX_TenantApplications_Status ON TenantApplications(Status);
CREATE INDEX IF NOT EXISTS IX_TenantApplications_ApplicantAccountId ON TenantApplications(ApplicantAccountId);
CREATE INDEX IF NOT EXISTS IX_TenantApplications_TenantId ON TenantApplications(TenantId);
CREATE INDEX IF NOT EXISTS IX_TenantApplications_CreatedAt ON TenantApplications(CreatedAt);

