using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 投放版位配置
/// </summary>
public class DeliveryRangeConfig
{
    /// <summary>
    /// 广告位大类，允许值：MANUAL 首选媒体，UNIVERSAL_SMART 通投智选
    /// </summary>
    [JsonPropertyName("inventory_catalog")]
    public string? InventoryCatalog { get; set; }
    
    /// <summary>
    /// 广告投放位置（首选媒体），inventory_catalog = MANUAL 首选媒体有效且必填
    /// </summary>
    [JsonPropertyName("inventory_type")]
    public List<string>? InventoryType { get; set; }
    
    /// <summary>
    /// 投放形式（穿山甲视频创意类型）
    /// 允许值：ORIGINAL_VIDEO 原生视频、REWARDED_VIDEO 激励视频、SPLASH_VIDEO 开屏视频
    /// </summary>
    [JsonPropertyName("union_video_type")]
    public string? UnionVideoType { get; set; }
}

