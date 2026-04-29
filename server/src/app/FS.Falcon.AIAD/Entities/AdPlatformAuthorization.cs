using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告平台授权实体（存储OAuth授权信息）
/// 一个授权可以对应多个广告账户
/// </summary>
[Table("AdPlatformAuthorizations")]
public class AdPlatformAuthorization : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    [Column("PlatformType")]
    [Required]
    public string PlatformType { get; set; } = string.Empty; // ByteDanceAds等（关联AdPlatform.PlatformType）
    
    // OAuth授权信息（加密存储）
    [Column("AccessToken")]
    [Required]
    public string AccessToken { get; set; } = string.Empty; // OAuth访问令牌（加密）
    
    [Column("RefreshToken")]
    public string? RefreshToken { get; set; } // OAuth刷新令牌（加密）
    
    [Column("TokenExpiresAt")]
    public DateTime? TokenExpiresAt { get; set; } // 令牌过期时间
    
    [Column("AppId")]
    [Required]
    public string AppId { get; set; } = string.Empty; // 应用ID
    
    [Column("AppSecret")]
    public string? AppSecret { get; set; } // 应用密钥（加密）
    
    [Column("Scopes")]
    public string? Scopes { get; set; } // 授权范围（JSON数组格式存储）
    
    // 授权状态
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Active"; // Active, Expired, Revoked
    
    // 授权者信息
    [Column("AuthorizedBy")]
    public int? AuthorizedBy { get; set; } // 谁授权的（AccountId，关联Accounts.Id）
    
    [Column("AuthorizedAt")]
    [Required]
    public DateTime AuthorizedAt { get; set; } = DateTime.UtcNow; // 授权时间
    
    [Column("LastRefreshedAt")]
    public DateTime? LastRefreshedAt { get; set; } // 最后刷新时间
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

