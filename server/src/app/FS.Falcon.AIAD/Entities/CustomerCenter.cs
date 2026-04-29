using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 工作台实体（Customer Center Account）
/// 工作台是用于管理多个广告主的组织单元
/// </summary>
[Table("CustomerCenters")]
public class CustomerCenter : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    [Column("PlatformType")]
    [Required]
    public string PlatformType { get; set; } = string.Empty; // ByteDanceAds等
    
    /// <summary>
    /// 工作台账户ID（cc_account_id），来自平台的唯一标识符
    /// </summary>
    [Column("CcAccountId")]
    [Required]
    public string CcAccountId { get; set; } = string.Empty; // 工作台账户ID
    
    /// <summary>
    /// 工作台名称
    /// </summary>
    [Column("WorkspaceName")]
    [Required]
    public string WorkspaceName { get; set; } = string.Empty; // 工作台名称
    
    /// <summary>
    /// 工作台描述
    /// </summary>
    [Column("Description")]
    public string? Description { get; set; } // 工作台描述
    
    /// <summary>
    /// 授权ID（关联AdPlatformAuthorizations.Id）
    /// </summary>
    [Column("AuthorizationId")]
    public int? AuthorizationId { get; set; } // 关联 AdPlatformAuthorizations.Id
    
    /// <summary>
    /// 状态
    /// </summary>
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Active"; // Active, Inactive
    
    /// <summary>
    /// 创建者账号ID（关联Accounts.Id）
    /// </summary>
    [Column("CreatedBy")]
    public int? CreatedBy { get; set; } // 关联 Accounts.Id
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

