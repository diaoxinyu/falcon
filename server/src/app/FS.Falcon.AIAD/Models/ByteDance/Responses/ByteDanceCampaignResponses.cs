using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance.Responses;

/// <summary>
/// 广告系列列表响应
/// </summary>
public class ByteDanceCampaignListResponse
{
    [JsonPropertyName("list")]
    public List<ByteDanceCampaign>? List { get; set; }
}

/// <summary>
/// 广告系列信息
/// </summary>
public class ByteDanceCampaign
{
    [JsonPropertyName("campaign_id")]
    public long CampaignId { get; set; }
    
    [JsonPropertyName("campaign_name")]
    public string? CampaignName { get; set; }
    
    [JsonPropertyName("campaign_type")]
    public string? CampaignType { get; set; }
    
    [JsonPropertyName("status")]
    public string? Status { get; set; }
    
    [JsonPropertyName("budget")]
    public decimal? Budget { get; set; }
    
    [JsonPropertyName("budget_mode")]
    public string? BudgetType { get; set; }
    
    [JsonPropertyName("start_time")]
    public DateTime? StartTime { get; set; }
    
    [JsonPropertyName("end_time")]
    public DateTime? EndTime { get; set; }
    
    [JsonPropertyName("objective")]
    public string? Objective { get; set; }
    
    [JsonPropertyName("landing_type")]
    public string? LandingType { get; set; }
}

/// <summary>
/// 创建广告系列响应
/// </summary>
public class ByteDanceCampaignCreateResponse
{
    [JsonPropertyName("campaign_id")]
    public long CampaignId { get; set; }
}

/// <summary>
/// 项目列表响应（v3.0 API）
/// </summary>
public class ByteDanceProjectListResponse
{
    [JsonPropertyName("list")]
    public List<ByteDanceProject>? List { get; set; }
}

/// <summary>
/// 项目信息
/// </summary>
public class ByteDanceProject
{
    [JsonPropertyName("project_id")]
    public long ProjectId { get; set; }
    
    [JsonPropertyName("project_name")]
    public string? ProjectName { get; set; }
    
    [JsonPropertyName("delivery_mode")]
    public string? DeliveryMode { get; set; }
    
    [JsonPropertyName("status")]
    public string? Status { get; set; }
    
    [JsonPropertyName("budget")]
    public decimal? Budget { get; set; }
    
    [JsonPropertyName("budget_mode")]
    public string? BudgetMode { get; set; }
    
    [JsonPropertyName("start_time")]
    public DateTime? StartTime { get; set; }
    
    [JsonPropertyName("end_time")]
    public DateTime? EndTime { get; set; }
    
    [JsonPropertyName("landing_type")]
    public string? LandingType { get; set; }
    
    [JsonPropertyName("marketing_goal")]
    public string? MarketingGoal { get; set; }
    
    [JsonPropertyName("ad_type")]
    public string? AdType { get; set; }
}

/// <summary>
/// 创建项目响应（v3.0 API）
/// </summary>
public class ByteDanceProjectCreateResponse
{
    [JsonPropertyName("project_id")]
    public long ProjectId { get; set; }
}

