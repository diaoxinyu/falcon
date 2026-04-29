using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance.Responses;

/// <summary>
/// 工作台账户列表响应
/// 参考文档：https://open.oceanengine.com/labels/7/docs/1696710520884224
/// </summary>
public class ByteDanceWorkspaceAccountListResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("message")]
    public string? Message { get; set; }
    
    [JsonPropertyName("data")]
    public ByteDanceWorkspaceAccountListData? Data { get; set; }
    
    [JsonPropertyName("request_id")]
    public string? RequestId { get; set; }
}

/// <summary>
/// 工作台账户列表数据
/// </summary>
public class ByteDanceWorkspaceAccountListData
{
    [JsonPropertyName("list")]
    public List<ByteDanceWorkspaceAccount>? List { get; set; }
    
    [JsonPropertyName("page_info")]
    public ByteDancePageInfo? PageInfo { get; set; }
}

/// <summary>
/// 工作台账户信息
/// </summary>
public class ByteDanceWorkspaceAccount
{
    [JsonPropertyName("advertiser_id")]
    public long? AdvertiserId { get; set; }
    
    [JsonPropertyName("advertiser_name")]
    public string? AdvertiserName { get; set; }
    
    [JsonPropertyName("advertiser_type")]
    public string? AdvertiserType { get; set; }
    
    [JsonPropertyName("e_douyin_id")]
    public string? EDouyinId { get; set; }
    
    [JsonPropertyName("e_douyin_name")]
    public string? EDouyinName { get; set; }
}

/// <summary>
/// 广告主列表响应
/// </summary>
public class ByteDanceAdvertiserListResponse
{
    [JsonPropertyName("list")]
    public List<ByteDanceAdvertiser>? List { get; set; }
}

/// <summary>
/// 广告主信息
/// </summary>
public class ByteDanceAdvertiser
{
    [JsonPropertyName("advertiser_id")]
    public long AdvertiserId { get; set; }
    
    [JsonPropertyName("advertiser_name")]
    public string? Name { get; set; }
    
    [JsonPropertyName("status")]
    public string? Status { get; set; }
}

/// <summary>
/// 广告主详细信息响应
/// </summary>
public class ByteDanceAdvertiserInfoResponse
{
    [JsonPropertyName("list")]
    public List<ByteDanceAdvertiserInfo>? List { get; set; }
}

/// <summary>
/// 广告主详细信息
/// </summary>
public class ByteDanceAdvertiserInfo
{
    [JsonPropertyName("advertiser_id")]
    public long AdvertiserId { get; set; }
    
    [JsonPropertyName("advertiser_name")]
    public string? Name { get; set; }
    
    [JsonPropertyName("email")]
    public string? Email { get; set; }
    
    [JsonPropertyName("timezone")]
    public string? Timezone { get; set; }
    
    [JsonPropertyName("status")]
    public string? Status { get; set; }
    
    [JsonPropertyName("balance")]
    public decimal? Balance { get; set; }
}

