using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 租户申请实体（全局实体）
/// </summary>
[Table("TenantApplications")]
public class TenantApplication : IDbEntity
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("ApplicantAccountId")]
    [Required]
    public int ApplicantAccountId { get; set; } // 申请人账号ID
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // null表示申请新租户，有值表示申请绑定现有租户
    
    [Column("ApplicationType")]
    [Required]
    public string ApplicationType { get; set; } = "New"; // New: 新租户, Bind: 绑定现有
    
    // 新租户申请字段
    [Column("CompanyName")]
    public string? CompanyName { get; set; }
    
    [Column("CompanyDescription")]
    public string? CompanyDescription { get; set; }
    
    [Column("ContactPerson")]
    public string? ContactPerson { get; set; }
    
    [Column("ContactPhone")]
    public string? ContactPhone { get; set; }
    
    [Column("ContactEmail")]
    public string? ContactEmail { get; set; }
    
    // 审批状态
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
    
    [Column("ReviewedBy")]
    public int? ReviewedBy { get; set; } // 审批人账号ID（平台管理员或租户管理员）
    
    [Column("ReviewedAt")]
    public DateTime? ReviewedAt { get; set; }
    
    [Column("RejectedReason")]
    public string? RejectedReason { get; set; }
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

