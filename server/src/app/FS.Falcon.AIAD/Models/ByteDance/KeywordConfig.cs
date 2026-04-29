using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 搜索关键词配置
/// </summary>
public class KeywordConfig
{
    /// <summary>
    /// 关键词,关键词长度不超过30
    /// </summary>
    [JsonPropertyName("word")]
    public string? Word { get; set; }
    
    /// <summary>
    /// 出价类型，允许值：
    /// FEED_TO_SEARCH 搜索快投（默认值）
    /// CUSTOM 自定义出价
    /// WITH_PROMOTION 随项目/广告出价
    /// </summary>
    [JsonPropertyName("bid_type")]
    public string? BidType { get; set; }
    
    /// <summary>
    /// 匹配类型，允许值：PHRASE 短语匹配, EXTENSIVE 广泛匹配, PRECISION 精准匹配
    /// </summary>
    [JsonPropertyName("match_type")]
    public string? MatchType { get; set; }
    
    /// <summary>
    /// 出价，取值范围：0.2至999.0
    /// 当keywords.bid_type = CUSTOM 时有效且必填
    /// </summary>
    [JsonPropertyName("bid")]
    public float? Bid { get; set; }
    
    /// <summary>
    /// 智能拓流，允许值：ON 开启, OFF 关闭
    /// 当ad_type = SEARCH 且 delivery_type = DURATION 时有效且必填
    /// </summary>
    [JsonPropertyName("auto_extend_traffic")]
    public string? AutoExtendTraffic { get; set; }
}

