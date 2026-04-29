using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance.Responses;

/// <summary>
/// 广告响应
/// </summary>
public class ByteDanceAdResponse
{
    [JsonPropertyName("list")]
    public List<ByteDanceAd>? List { get; set; }
}

/// <summary>
/// 广告信息
/// </summary>
public class ByteDanceAd
{
    [JsonPropertyName("ad_id")]
    public long AdId { get; set; }
    
    [JsonPropertyName("status")]
    public string? Status { get; set; }
    
    [JsonPropertyName("create_time")]
    public DateTime? CreateTime { get; set; }
}

/// <summary>
/// 广告列表响应
/// </summary>
public class ByteDanceAdListResponse
{
    [JsonPropertyName("list")]
    public List<ByteDanceAdDetail>? List { get; set; }
}

/// <summary>
/// 广告详细信息
/// </summary>
public class ByteDanceAdDetail
{
    [JsonPropertyName("ad_id")]
    public long AdId { get; set; }
    
    [JsonPropertyName("ad_name")]
    public string? AdName { get; set; }
    
    [JsonPropertyName("ad_type")]
    public string? AdType { get; set; }
    
    [JsonPropertyName("status")]
    public string? Status { get; set; }
    
    [JsonPropertyName("title")]
    public string? Title { get; set; }
    
    [JsonPropertyName("description")]
    public string? Description { get; set; }
    
    [JsonPropertyName("image_url")]
    public string? ImageUrl { get; set; }
    
    [JsonPropertyName("video_url")]
    public string? VideoUrl { get; set; }
    
    [JsonPropertyName("creative_id")]
    public long? CreativeId { get; set; }
    
    [JsonPropertyName("creative_type")]
    public string? CreativeType { get; set; }
}

/// <summary>
/// 广告更新响应
/// </summary>
public class ByteDanceAdUpdateResponse
{
    [JsonPropertyName("ad_id")]
    public long AdId { get; set; }
}

/// <summary>
/// 创建广告响应（v3.0 API）
/// </summary>
public class ByteDancePromotionCreateResponse
{
    [JsonPropertyName("promotion_id")]
    public long? PromotionId { get; set; }
    
    [JsonPropertyName("error_keywords_list")]
    public List<ByteDanceErrorKeyword>? ErrorKeywordsList { get; set; }
    
    [JsonPropertyName("request_id")]
    public string? RequestId { get; set; }
}

