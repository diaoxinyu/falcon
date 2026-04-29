using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance.Responses;

/// <summary>
/// 归因数据响应
/// </summary>
public class ByteDanceAttributionResponse
{
    [JsonPropertyName("list")]
    public List<ByteDanceAttributionItem>? List { get; set; }
}

/// <summary>
/// 归因数据项
/// </summary>
public class ByteDanceAttributionItem
{
    [JsonPropertyName("attribution_id")]
    public string? AttributionId { get; set; }
    
    [JsonPropertyName("campaign_id")]
    public long? CampaignId { get; set; }
    
    [JsonPropertyName("ad_id")]
    public long? AdId { get; set; }
    
    [JsonPropertyName("event_type")]
    public string? EventType { get; set; }
    
    [JsonPropertyName("event_time")]
    public DateTime? EventTime { get; set; }
    
    [JsonPropertyName("click_id")]
    public string? ClickId { get; set; }
    
    [JsonPropertyName("conversion_id")]
    public string? ConversionId { get; set; }
    
    [JsonPropertyName("conversion_type")]
    public string? ConversionType { get; set; }
    
    [JsonPropertyName("conversion_value")]
    public decimal? ConversionValue { get; set; }
    
    [JsonPropertyName("attribution_model")]
    public string? AttributionModel { get; set; }
    
    [JsonPropertyName("user_id")]
    public string? UserId { get; set; }
    
    [JsonPropertyName("device_id")]
    public string? DeviceId { get; set; }
    
    [JsonPropertyName("data")]
    public string? DataJson { get; set; }
}

