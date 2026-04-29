using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告账户权限实体（管理哪些Account用户可以访问哪些AdAccount）
/// </summary>
[Table("AdAccountPermissions")]
public class AdAccountPermission : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; }
    
    [Column("AdAccountId")]
    [Required]
    public int AdAccountId { get; set; } // 关联AdAccount
    
    [Column("AccountId")]
    [Required]
    public int AccountId { get; set; } // 关联Account（谁有权限）
    
    [Column("PermissionType")]
    [Required]
    public string PermissionType { get; set; } = "View"; // View, Edit, Admin, Owner
    
    // 细粒度权限（JSON格式存储，用于未来扩展）
    [Column("SpecificPermissions")]
    public string? SpecificPermissions { get; set; } // JSON数组，存储细粒度权限（保留字段）
    
    [Column("GrantedBy")]
    public int? GrantedBy { get; set; } // 谁授予的权限（AccountId）
    
    [Column("GrantedAt")]
    [Required]
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    
    [Column("ExpiresAt")]
    public DateTime? ExpiresAt { get; set; } // 权限过期时间（可选）
    
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Active"; // Active, Revoked
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

