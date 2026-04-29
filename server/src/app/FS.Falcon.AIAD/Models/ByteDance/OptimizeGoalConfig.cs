using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 优化目标配置
/// </summary>
public class OptimizeGoalConfig
{
    /// <summary>
    /// 事件管理资产 id，可通过该参数传入事件资产id以及备用事件资产id
    /// </summary>
    [JsonPropertyName("asset_ids")]
    public List<long>? AssetIds { get; set; }
    
    /// <summary>
    /// 优化目标，可通过【资产-事件管理-获取可用优化目标(体验版)】查询获取
    /// </summary>
    [JsonPropertyName("external_action")]
    public string? ExternalAction { get; set; }
    
    /// <summary>
    /// 关键行为ID
    /// </summary>
    [JsonPropertyName("game_addiction_id")]
    public string? GameAddictionId { get; set; }
    
    /// <summary>
    /// 字节提供的归因方式，允许值：1 启用；2 不启用（默认值）
    /// </summary>
    [JsonPropertyName("paid_switch")]
    public int? PaidSwitch { get; set; }
    
    /// <summary>
    /// 深度转化目标
    /// </summary>
    [JsonPropertyName("deep_external_action")]
    public string? DeepExternalAction { get; set; }
    
    /// <summary>
    /// 目标优化类型，允许值：OFF 表示不启用，ACTION 表示行为优化
    /// </summary>
    [JsonPropertyName("value_optimized_type")]
    public string? ValueOptimizedType { get; set; }
    
    /// <summary>
    /// 店铺停留时长，仅当推广目的=电商即landing_type =SHOP时可设置
    /// </summary>
    [JsonPropertyName("landing_page_stay_time")]
    public int? LandingPageStayTime { get; set; }
    
    /// <summary>
    /// 云图品牌ID
    /// </summary>
    [JsonPropertyName("yuntu_5a_brand_id")]
    public string? Yuntu5aBrandId { get; set; }
    
    /// <summary>
    /// 云图品牌版行业ID
    /// </summary>
    [JsonPropertyName("yuntu_5a_brand_main_industry_id")]
    public string? Yuntu5aBrandMainIndustryId { get; set; }
}

