using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告实体（多租户支持）
/// </summary>
[Table("Ads")]
public class Ad : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    /// <summary>
    /// 关联的广告系列ID（本地，关联 AdCampaigns.Id）
    /// 说明：平台侧的 CampaignId 请统一存放在 AdPublishRecords（映射表）或归因数据中。
    /// </summary>
    [Column("CampaignId")]
    public int? CampaignId { get; set; }
    
    /// <summary>
    /// 关联的广告组ID（本地，关联 AdGroups.Id）
    /// 说明：平台侧的 AdGroupId 请统一存放在 AdPublishRecords（映射表）或归因数据中。
    /// </summary>
    [Column("AdGroupId")]
    public int? AdGroupId { get; set; }
    
    /// <summary>
    /// 广告名称
    /// </summary>
    [Column("AdName")]
    [Required]
    public string AdName { get; set; } = string.Empty;
    
    /// <summary>
    /// 广告类型（IMAGE: 图片广告, VIDEO: 视频广告, TEXT: 文字广告等）
    /// </summary>
    [Column("AdType")]
    [Required]
    public string AdType { get; set; } = "IMAGE";
    
    /// <summary>
    /// 标题
    /// </summary>
    [Column("Headline")]
    public string? Headline { get; set; }
    
    /// <summary>
    /// 描述
    /// </summary>
    [Column("Description")]
    public string? Description { get; set; }
    
    /// <summary>
    /// 图片URL
    /// </summary>
    [Column("ImageUrl")]
    public string? ImageUrl { get; set; }
    
    /// <summary>
    /// 视频URL
    /// </summary>
    [Column("VideoUrl")]
    public string? VideoUrl { get; set; }
    
    /// <summary>
    /// 展示URL
    /// </summary>
    [Column("DisplayUrl")]
    public string? DisplayUrl { get; set; }
    
    /// <summary>
    /// 最终跳转URL
    /// </summary>
    [Column("FinalUrl")]
    public string? FinalUrl { get; set; }
    
    /// <summary>
    /// 状态（Draft: 草稿, Publishing: 发布中, Published: 已发布, Pending: 审核中, Rejected: 已拒绝, Paused: 已暂停, Deleted: 已删除）
    /// </summary>
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Draft";
    
    /// <summary>
    /// 创意配置信息（JSON格式，存储平台特定的创意配置）
    /// </summary>
    [Column("CreativeJson")]
    public string? CreativeJson { get; set; }
    
    /// <summary>
    /// 平台广告ID（可选，用于兼容或快速查询，主要平台ID存储在 AdPublishRecord 中）
    /// </summary>
    [Column("PlatformAdId")]
    public string? PlatformAdId { get; set; }
    
    /// <summary>
    /// 创建者账号ID（关联 Accounts.Id）
    /// </summary>
    [Column("CreatedBy")]
    public int? CreatedBy { get; set; }
    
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

