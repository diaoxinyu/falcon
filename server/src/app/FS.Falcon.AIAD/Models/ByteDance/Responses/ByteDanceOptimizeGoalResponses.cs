using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance.Responses;

/// <summary>
/// 获取可用优化目标响应
/// </summary>
public class ByteDanceOptimizeGoalListResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("message")]
    public string? Message { get; set; }
    
    [JsonPropertyName("data")]
    public ByteDanceOptimizeGoalListData? Data { get; set; }
}

/// <summary>
/// 优化目标列表数据
/// </summary>
public class ByteDanceOptimizeGoalListData
{
    [JsonPropertyName("goals")]
    public List<OptimizeGoalItem>? Goals { get; set; }
    
    [JsonPropertyName("asset_ids")]
    public List<long>? AssetIds { get; set; }
}

/// <summary>
/// 优化目标项
/// </summary>
public class OptimizeGoalItem
{
    [JsonPropertyName("optimization_name")]
    public string? OptimizationName { get; set; }
    
    [JsonPropertyName("external_action")]
    public string? ExternalAction { get; set; }
    
    [JsonPropertyName("asset_types")]
    public List<string>? AssetTypes { get; set; }
    
    [JsonPropertyName("history_back")]
    public bool HistoryBack { get; set; }
    
    [JsonPropertyName("twenty_four_hour_back")]
    public bool TwentyFourHourBack { get; set; }
    
    [JsonPropertyName("value_type")]
    public string? ValueType { get; set; }
    
    [JsonPropertyName("deep_goals")]
    public List<DeepGoalItem>? DeepGoals { get; set; }
    
    [JsonPropertyName("need_app_force")]
    public bool? NeedAppForce { get; set; }
}

/// <summary>
/// 深度优化目标项
/// </summary>
public class DeepGoalItem
{
    [JsonPropertyName("optimization_name")]
    public string? OptimizationName { get; set; }
    
    [JsonPropertyName("deep_external_action")]
    public string? DeepExternalAction { get; set; }
    
    [JsonPropertyName("asset_types")]
    public List<string>? AssetTypes { get; set; }
    
    [JsonPropertyName("history_back")]
    public bool HistoryBack { get; set; }
    
    [JsonPropertyName("twenty_four_hour_back")]
    public bool TwentyFourHourBack { get; set; }
}

