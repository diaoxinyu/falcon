using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告组实体（多租户支持）
/// </summary>
[Table("AdGroups")]
public class AdGroup : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }

    [Column("TenantId")]
    public Guid? TenantId { get; set; }

    /// <summary>
    /// 关联的广告系列ID（关联 AdCampaigns.Id）
    /// </summary>
    [Column("CampaignId")]
    [Required]
    public int CampaignId { get; set; }

    /// <summary>
    /// 广告组名称
    /// </summary>
    [Column("AdGroupName")]
    [Required]
    public string AdGroupName { get; set; } = string.Empty;

    /// <summary>
    /// 出价金额
    /// </summary>
    [Column("BidAmount")]
    public decimal? BidAmount { get; set; }

    /// <summary>
    /// 出价类型（保留字段，平台特定）
    /// </summary>
    [Column("BidType")]
    public string? BidType { get; set; }

    /// <summary>
    /// 出价策略（如 CPC/CPM/CPA 等，平台特定）
    /// </summary>
    [Column("BidStrategy")]
    public string? BidStrategy { get; set; }

    /// <summary>
    /// 目标CPA（可选）
    /// </summary>
    [Column("TargetCpa")]
    public decimal? TargetCpa { get; set; }

    /// <summary>
    /// 状态（Draft/Published/Paused/Deleted...）
    /// </summary>
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Draft";

    /// <summary>
    /// 配置信息（JSON格式，存储平台/业务特定的配置：定向/关键词/版位/追踪等）
    /// </summary>
    [Column("ConfigJson")]
    public string? ConfigJson { get; set; }

    /// <summary>
    /// 平台广告组ID（可选；主要映射建议使用 AdPublishRecords）
    /// </summary>
    [Column("PlatformAdGroupId")]
    public string? PlatformAdGroupId { get; set; }

    /// <summary>
    /// 创建者账号ID（关联 Accounts.Id）
    /// </summary>
    [Column("CreatedBy")]
    public int? CreatedBy { get; set; }

    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

