using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 账号实体（平台级账号，不区分租户）
/// </summary>
[Table("Accounts")]
public class Account : IDbEntity
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Required]
    [Column("Email")]
    public string Email { get; set; } = string.Empty; // 唯一标识，用于登录
    
    [Column("PasswordHash")]
    [Required]
    public string PasswordHash { get; set; } = string.Empty; // 密码哈希
    
    [Column("Nickname")]
    public string? Nickname { get; set; } // 昵称
    
    [Column("Avatar")]
    public string? Avatar { get; set; } // 头像URL
    
    [Column("IsPlatformAdmin")]
    public bool IsPlatformAdmin { get; set; } = false; // 是否是平台管理员
    
    [Column("IsActive")]
    public bool IsActive { get; set; } = true; // 账号是否启用
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

