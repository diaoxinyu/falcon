using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告系列实体（多租户支持）
/// </summary>
[Table("AdCampaigns")]
public class AdCampaign : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    /// <summary>
    /// 关联的广告账户ID（关联 AdAccounts.Id）
    /// 可选：创建时可以不选择，但发布时必须关联
    /// </summary>
    [Column("AdAccountId")]
    public int? AdAccountId { get; set; }
    
    /// <summary>
    /// 系列名称
    /// </summary>
    [Column("CampaignName")]
    [Required]
    public string CampaignName { get; set; } = string.Empty;
    
    /// <summary>
    /// 系列类型（如：NORMAL, SMART等）
    /// </summary>
    [Column("CampaignType")]
    [Required]
    public string CampaignType { get; set; } = "NORMAL";
    
    /// <summary>
    /// 预算
    /// </summary>
    [Column("Budget")]
    public decimal? Budget { get; set; }
    
    /// <summary>
    /// 预算类型（Daily: 日预算, Lifetime: 总预算）
    /// </summary>
    [Column("BudgetType")]
    public string? BudgetType { get; set; }
    
    /// <summary>
    /// 预算货币单位（如：USD, CNY, EUR等）
    /// </summary>
    [Column("BudgetCurrency")]
    public string? BudgetCurrency { get; set; }
    
    /// <summary>
    /// 广告系列竞价策略（MAXIMIZE: 最高数量, TARGET_COST: 单次成效费用目标, BID_CAP: 竞价上限）
    /// </summary>
    [Column("BiddingStrategy")]
    public string? BiddingStrategy { get; set; }
    
    /// <summary>
    /// 投放时段（ALL_DAY: 全天投放, SCHEDULED: 分时段投放）
    /// </summary>
    [Column("DeliveryPeriod")]
    public string? DeliveryPeriod { get; set; }
    
    /// <summary>
    /// 投放类型（EVENLY: 匀速, ACCELERATE: 加速）
    /// </summary>
    [Column("DeliveryType")]
    public string? DeliveryType { get; set; }
    
    /// <summary>
    /// 开始时间
    /// </summary>
    [Column("StartDate")]
    public DateTime? StartDate { get; set; }
    
    /// <summary>
    /// 结束时间
    /// </summary>
    [Column("EndDate")]
    public DateTime? EndDate { get; set; }
    
    /// <summary>
    /// 状态（Draft: 草稿, Published: 已发布, Paused: 已暂停, Deleted: 已删除）
    /// </summary>
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Draft";
    
    /// <summary>
    /// 广告系列状态（启用/禁用，对应界面的开关）
    /// true: 启用, false: 禁用
    /// </summary>
    [Column("IsActive")]
    public bool IsActive { get; set; } = true;
    
    /// <summary>
    /// 特殊广告类别（CREDIT: 金融, EMPLOYMENT: 就业, HOUSING: 住房）
    /// </summary>
    [Column("SpecialAdCategory")]
    public string? SpecialAdCategory { get; set; }
    
    /// <summary>
    /// 赋能型广告系列预算优化（CBO）
    /// </summary>
    [Column("BudgetOptimization")]
    public bool BudgetOptimization { get; set; } = false;
    
    /// <summary>
    /// 花费限额类型（unlimited: 不限, custom: 自定义）
    /// </summary>
    [Column("SpendingLimitType")]
    public string? SpendingLimitType { get; set; } = "unlimited";
    
    /// <summary>
    /// 花费限额金额（当SpendingLimitType为custom时使用）
    /// </summary>
    [Column("SpendingLimit")]
    public decimal? SpendingLimit { get; set; }
    
    /// <summary>
    /// 花费限额货币单位（如：CNY, USD, EUR等）
    /// </summary>
    [Column("SpendingLimitCurrency")]
    public string? SpendingLimitCurrency { get; set; }
    
    /// <summary>
    /// 配置信息（JSON格式，存储平台特定的配置）
    /// </summary>
    [Column("ConfigJson")]
    public string? ConfigJson { get; set; }
    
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

