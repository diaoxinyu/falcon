using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 用户实体（Account 和 Tenant 的关联，全局实体）
/// </summary>
[Table("Users")]
public class User : IDbEntity
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 租户ID
    
    [Column("AccountId")]
    [Required]
    public int AccountId { get; set; } // 关联的账号ID
    
    [Column("IsTenantAdmin")]
    public bool IsTenantAdmin { get; set; } = false; // 是否是租户管理员
    
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Active"; // 状态：Active, Inactive, Suspended
    
    [Column("JoinedAt")]
    [Required]
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow; // 加入租户的时间
    
    [Column("LastLoginAt")]
    public DateTime? LastLoginAt { get; set; } // 最后登录时间
}

