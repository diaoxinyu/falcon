using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告归因数据实体（多租户支持）
/// 用于存储广告的归因和效果数据
/// </summary>
[Table("AdAttributionData")]
public class AdAttributionData : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    /// <summary>
    /// 数据日期
    /// </summary>
    [Column("DataDate")]
    [Required]
    public DateTime DataDate { get; set; }
    
    /// <summary>
    /// 关联的广告ID（关联Ads表）
    /// </summary>
    [Column("AdId")]
    public int? AdId { get; set; }
    
    /// <summary>
    /// 广告名称（冗余字段，便于查询）
    /// </summary>
    [Column("AdName")]
    public string? AdName { get; set; }
    
    /// <summary>
    /// 广告文案（冗余字段）
    /// </summary>
    [Column("AdDescription")]
    public string? AdDescription { get; set; }
    
    /// <summary>
    /// 广告系列名称
    /// </summary>
    [Column("CampaignName")]
    public string? CampaignName { get; set; }
    
    /// <summary>
    /// 广告系列ID（平台ID）
    /// </summary>
    [Column("CampaignId")]
    public string? CampaignId { get; set; }
    
    /// <summary>
    /// 广告组名称
    /// </summary>
    [Column("AdGroupName")]
    public string? AdGroupName { get; set; }
    
    /// <summary>
    /// 广告组ID（平台ID）
    /// </summary>
    [Column("AdGroupId")]
    public string? AdGroupId { get; set; }
    
    /// <summary>
    /// 广告ID（平台ID）
    /// </summary>
    [Column("PlatformAdId")]
    public string? PlatformAdId { get; set; }

    /// <summary>
    /// 平台类型（如 ByteDanceAds / GoogleAds）
    /// </summary>
    [Column("PlatformType")]
    public string? PlatformType { get; set; }

    /// <summary>
    /// 本地广告账户ID（可选，关联 AdAccounts.Id）
    /// </summary>
    [Column("AdAccountId")]
    public int? AdAccountId { get; set; }

    /// <summary>
    /// 导入批次ID（用于将一次导入的多行数据归为一批，便于追溯）
    /// </summary>
    [Column("ImportBatchId")]
    public string? ImportBatchId { get; set; }
    
    /// <summary>
    /// 状态
    /// </summary>
    [Column("Status")]
    public string? Status { get; set; }
    
    /// <summary>
    /// 广告类型
    /// </summary>
    [Column("AdType")]
    public string? AdType { get; set; }
    
    /// <summary>
    /// 广告系列类型
    /// </summary>
    [Column("CampaignType")]
    public string? CampaignType { get; set; }
    
    // ========== 展示和点击数据 ==========
    
    /// <summary>
    /// 展示次数
    /// </summary>
    [Column("Impressions")]
    public long? Impressions { get; set; }
    
    /// <summary>
    /// 点击次数
    /// </summary>
    [Column("Clicks")]
    public long? Clicks { get; set; }
    
    /// <summary>
    /// 点击率（百分比，如2.50表示2.50%）
    /// </summary>
    [Column("ClickThroughRate")]
    public decimal? ClickThroughRate { get; set; }
    
    /// <summary>
    /// 互动次数
    /// </summary>
    [Column("Interactions")]
    public long? Interactions { get; set; }
    
    /// <summary>
    /// 互动率（百分比）
    /// </summary>
    [Column("InteractionRate")]
    public decimal? InteractionRate { get; set; }
    
    // ========== 费用数据 ==========
    
    /// <summary>
    /// 费用（USD）
    /// </summary>
    [Column("Cost")]
    public decimal? Cost { get; set; }
    
    /// <summary>
    /// 平均每次点击费用
    /// </summary>
    [Column("AverageCpc")]
    public decimal? AverageCpc { get; set; }
    
    /// <summary>
    /// 平均每千次展示费用
    /// </summary>
    [Column("AverageCpm")]
    public decimal? AverageCpm { get; set; }
    
    // ========== 深度互动数据 ==========
    
    /// <summary>
    /// 深度互动次数
    /// </summary>
    [Column("DeepInteractions")]
    public long? DeepInteractions { get; set; }
    
    /// <summary>
    /// 深度互动率（百分比）
    /// </summary>
    [Column("DeepInteractionRate")]
    public decimal? DeepInteractionRate { get; set; }
    
    /// <summary>
    /// 平均每次深度互动费用
    /// </summary>
    [Column("AverageDeepInteractionCost")]
    public decimal? AverageDeepInteractionCost { get; set; }
    
    // ========== 展示相关数据 ==========
    
    /// <summary>
    /// 不可见展示次数
    /// </summary>
    [Column("InvisibleImpressions")]
    public long? InvisibleImpressions { get; set; }
    
    /// <summary>
    /// 可衡量展示次数
    /// </summary>
    [Column("MeasurableImpressions")]
    public long? MeasurableImpressions { get; set; }
    
    /// <summary>
    /// 不可衡量展示次数
    /// </summary>
    [Column("UnmeasurableImpressions")]
    public long? UnmeasurableImpressions { get; set; }
    
    /// <summary>
    /// 可见展示次数
    /// </summary>
    [Column("VisibleImpressions")]
    public long? VisibleImpressions { get; set; }
    
    /// <summary>
    /// 可见展示的点击
    /// </summary>
    [Column("VisibleClicks")]
    public long? VisibleClicks { get; set; }
    
    /// <summary>
    /// 平均每千次可见展示费用
    /// </summary>
    [Column("AverageVisibleCpm")]
    public decimal? AverageVisibleCpm { get; set; }
    
    // ========== 会话数据 ==========
    
    /// <summary>
    /// 每次会话浏览页数（UA）
    /// </summary>
    [Column("PagesPerSession")]
    public decimal? PagesPerSession { get; set; }
    
    /// <summary>
    /// 平均会话时长（秒）
    /// </summary>
    [Column("AverageSessionDuration")]
    public long? AverageSessionDuration { get; set; }
    
    /// <summary>
    /// 新会话占比（百分比）
    /// </summary>
    [Column("NewSessionRate")]
    public decimal? NewSessionRate { get; set; }
    
    /// <summary>
    /// 感兴趣的会话占比（百分比）
    /// </summary>
    [Column("EngagedSessionRate")]
    public decimal? EngagedSessionRate { get; set; }
    
    /// <summary>
    /// 每个会话事件数
    /// </summary>
    [Column("EventsPerSession")]
    public decimal? EventsPerSession { get; set; }
    
    /// <summary>
    /// 每次会话平均互动时长（秒）
    /// </summary>
    [Column("AverageEngagementTime")]
    public long? AverageEngagementTime { get; set; }
    
    // ========== 转化数据 ==========
    
    /// <summary>
    /// 转化率（百分比）
    /// </summary>
    [Column("ConversionRate")]
    public decimal? ConversionRate { get; set; }
    
    /// <summary>
    /// 转化次数
    /// </summary>
    [Column("Conversions")]
    public long? Conversions { get; set; }
    
    /// <summary>
    /// 每次转化费用
    /// </summary>
    [Column("CostPerConversion")]
    public decimal? CostPerConversion { get; set; }
    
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
