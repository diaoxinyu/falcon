using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告账户实体（多租户支持）
/// </summary>
[Table("AdAccounts")]
public class AdAccount : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    [Column("PlatformType")]
    [Required]
    public string PlatformType { get; set; } = string.Empty; // ByteDanceAds等（关联AdPlatform.PlatformType）
    
    /// <summary>
    /// 平台ID（关联AdPlatforms.Id）
    /// 此字段用于兼容旧数据库结构，新代码主要使用 PlatformType
    /// </summary>
    [Column("PlatformId")]
    public int? PlatformId { get; set; } // 关联 AdPlatforms.Id（兼容旧数据库）
    
    [Column("PlatformAccountId")]
    [Required]
    public string PlatformAccountId { get; set; } = string.Empty; // 平台侧的账户ID（通用标识符）
    
    /// <summary>
    /// 广告主ID（仅当账户类型为广告主时有效）
    /// 在巨量引擎中，这是广告投放的核心标识符，用于API调用
    /// </summary>
    [Column("AdvertiserId")]
    public string? AdvertiserId { get; set; } // 广告主ID
    
    /// <summary>
    /// 工作台账户ID（仅当账户类型为工作台账户时有效）
    /// 用于管理多个广告主的组织单元标识符
    /// </summary>
    [Column("CustomerCenterAccountId")]
    public string? CustomerCenterAccountId { get; set; } // 工作台账户ID
    
    /// <summary>
    /// 工作台ID（关联CustomerCenters.Id）
    /// 当账户属于某个工作台时，此字段指向工作台记录
    /// </summary>
    [Column("CustomerCenterId")]
    public int? CustomerCenterId { get; set; } // 关联 CustomerCenters.Id
    
    /// <summary>
    /// 账户角色（如：ADVERTISER, CUSTOMER_ADMIN, CUSTOMER_OPERATOR等）
    /// 参考：https://open.oceanengine.com/labels/7/docs/1696710506574848
    /// </summary>
    [Column("AccountRole")]
    public string? AccountRole { get; set; } // 账户角色
    
    /// <summary>
    /// 账户类型（AD/ENTERPRISE/LOCAL/AWEME/AGENT等）
    /// AD: 广告主账户
    /// ENTERPRISE: 企业号账户
    /// LOCAL: 本地推账户
    /// AWEME: 抖音号
    /// AGENT: 代理商
    /// </summary>
    [Column("AccountType")]
    public string? AccountType { get; set; } // 账户类型
    
    /// <summary>
    /// 账户字符串ID（仅当 account_role=PLATFORM_ROLE_AWEME 抖音号时有效）
    /// 即为 aweme_sec_uid，可用于Dou+接口调用
    /// </summary>
    [Column("AccountStringId")]
    public string? AccountStringId { get; set; } // 账户字符串ID
    
    [Column("AccountName")]
    [Required]
    public string AccountName { get; set; } = string.Empty; // 账户名称
    
    [Column("AccountEmail")]
    public string? AccountEmail { get; set; } // 账户邮箱
    
    [Column("Currency")]
    public string? Currency { get; set; } // 货币类型
    
    [Column("Timezone")]
    public string? Timezone { get; set; } // 时区
    
    // ========== 授权关联 ==========
    
    /// <summary>
    /// 授权ID（关联AdPlatformAuthorizations.Id）
    /// 多个账户可以共享同一个授权
    /// </summary>
    [Column("AuthorizationId")]
    public int? AuthorizationId { get; set; } // 关联 AdPlatformAuthorizations.Id
    
    // 注意：以下字段保留用于向后兼容，但新代码应使用 AuthorizationId 关联的授权信息
    // 这些字段将在未来版本中移除
    [Column("AccessToken")]
    [Obsolete("请使用 AuthorizationId 关联的授权信息")]
    public string? AccessToken { get; set; } // OAuth访问令牌（加密）- 已废弃
    
    [Column("RefreshToken")]
    [Obsolete("请使用 AuthorizationId 关联的授权信息")]
    public string? RefreshToken { get; set; } // OAuth刷新令牌（加密）- 已废弃
    
    [Column("TokenExpiresAt")]
    [Obsolete("请使用 AuthorizationId 关联的授权信息")]
    public DateTime? TokenExpiresAt { get; set; } // 令牌过期时间 - 已废弃
    
    [Column("AppId")]
    [Obsolete("请使用 AuthorizationId 关联的授权信息")]
    public string? AppId { get; set; } // 应用ID - 已废弃
    
    [Column("AppSecret")]
    [Obsolete("请使用 AuthorizationId 关联的授权信息")]
    public string? AppSecret { get; set; } // 应用密钥（加密）- 已废弃
    
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Active"; // Active, Paused, Suspended, Disconnected
    
    // ========== 与Account的关系字段 ==========
    
    /// <summary>
    /// 创建者账号ID（关联Accounts.Id）
    /// </summary>
    [Column("CreatedBy")]
    public int? CreatedBy { get; set; } // 关联 Accounts.Id
    
    /// <summary>
    /// 所有者账号ID（关联Accounts.Id）
    /// 广告账户的所有者，拥有最高权限
    /// 如果为空，则CreatedBy为所有者
    /// </summary>
    [Column("OwnerAccountId")]
    public int? OwnerAccountId { get; set; } // 关联 Accounts.Id
    
    // ========== 同步相关字段 ==========
    
    [Column("LastSyncAt")]
    public DateTime? LastSyncAt { get; set; } // 最后同步时间
    
    [Column("SyncStatus")]
    public string? SyncStatus { get; set; } // Success, Failed, InProgress
    
    [Column("SyncErrorMessage")]
    public string? SyncErrorMessage { get; set; } // 同步错误信息
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
    
    /// <summary>
    /// 获取所有者账号ID（如果OwnerAccountId为空，返回CreatedBy）
    /// </summary>
    public int? GetOwnerAccountId()
    {
        return OwnerAccountId ?? CreatedBy;
    }
}

