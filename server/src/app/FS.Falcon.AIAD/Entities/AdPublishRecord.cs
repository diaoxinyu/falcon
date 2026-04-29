using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告发布状态记录实体（多租户支持）
/// 用于记录广告对象（系列、组、广告）在各个平台的发布状态
/// </summary>
[Table("AdPublishRecords")]
public class AdPublishRecord : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    /// <summary>
    /// 对象类型（Campaign: 广告系列, AdGroup: 广告组, Ad: 广告）
    /// </summary>
    [Column("ItemType")]
    [Required]
    public string ItemType { get; set; } = string.Empty;
    
    /// <summary>
    /// 本地对象ID（关联到 AdCampaigns.Id、AdGroups.Id 或 Ads.Id）
    /// </summary>
    [Column("ItemId")]
    [Required]
    public int ItemId { get; set; }
    
    /// <summary>
    /// 关联的广告账户ID（关联 AdAccounts.Id）
    /// </summary>
    [Column("AdAccountId")]
    [Required]
    public int AdAccountId { get; set; }
    
    /// <summary>
    /// 平台类型（ByteDanceAds等，关联 AdPlatforms.PlatformType）
    /// </summary>
    [Column("PlatformType")]
    [Required]
    public string PlatformType { get; set; } = string.Empty;
    
    /// <summary>
    /// 平台端的对象ID（平台返回的对象ID）
    /// </summary>
    [Column("PlatformItemId")]
    public string? PlatformItemId { get; set; }
    
    /// <summary>
    /// 发布状态（Draft: 草稿, Publishing: 发布中, Published: 已发布, Failed: 发布失败, Rejected: 已拒绝, Paused: 已暂停, Deleted: 已删除）
    /// </summary>
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Draft";
    
    /// <summary>
    /// 发布时间
    /// </summary>
    [Column("PublishedAt")]
    public DateTime? PublishedAt { get; set; }
    
    /// <summary>
    /// 发布错误消息（发布失败时记录错误信息）
    /// </summary>
    [Column("PublishErrorMessage")]
    public string? PublishErrorMessage { get; set; }
    
    /// <summary>
    /// 拒绝原因（审核被拒绝时记录）
    /// </summary>
    [Column("RejectReason")]
    public string? RejectReason { get; set; }
    
    /// <summary>
    /// 最后同步时间（从平台同步状态的时间）
    /// </summary>
    [Column("LastSyncAt")]
    public DateTime? LastSyncAt { get; set; }
    
    /// <summary>
    /// 同步状态（Success: 成功, Failed: 失败）
    /// </summary>
    [Column("SyncStatus")]
    public string? SyncStatus { get; set; }
    
    /// <summary>
    /// 同步错误消息
    /// </summary>
    [Column("SyncErrorMessage")]
    public string? SyncErrorMessage { get; set; }
    
    /// <summary>
    /// 额外的发布信息（JSON格式，存储平台特定的发布信息）
    /// </summary>
    [Column("AdditionalInfoJson")]
    public string? AdditionalInfoJson { get; set; }
    
    /// <summary>
    /// 发布者账号ID（关联 Accounts.Id）
    /// </summary>
    [Column("PublishedBy")]
    public int? PublishedBy { get; set; }
    
    /// <summary>
    /// 创建时间
    /// </summary>
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// 更新时间
    /// </summary>
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

