using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance.Responses;

/// <summary>
/// 更新状态响应
/// </summary>
public class ByteDanceUpdateStatusResponse
{
    [JsonPropertyName("success")]
    public bool? Success { get; set; }
}

/// <summary>
/// 更新响应
/// </summary>
public class ByteDanceUpdateResponse
{
    [JsonPropertyName("success")]
    public bool? Success { get; set; }
}

/// <summary>
/// 分页信息
/// </summary>
public class ByteDancePageInfo
{
    [JsonPropertyName("page")]
    public int Page { get; set; }
    
    [JsonPropertyName("page_size")]
    public int PageSize { get; set; }
    
    [JsonPropertyName("total_number")]
    public int TotalNumber { get; set; }
    
    [JsonPropertyName("total_page")]
    public int TotalPage { get; set; }
}

/// <summary>
/// 错误关键词信息
/// </summary>
public class ByteDanceErrorKeyword
{
    [JsonPropertyName("error_keyword")]
    public string? ErrorKeyword { get; set; }
    
    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; set; }
}

