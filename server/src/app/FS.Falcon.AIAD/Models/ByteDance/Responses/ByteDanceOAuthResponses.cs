using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance.Responses;

/// <summary>
/// OAuth Token响应
/// </summary>
public class ByteDanceTokenResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("message")]
    public string? Message { get; set; }
    
    [JsonPropertyName("data")]
    public ByteDanceTokenData? Data { get; set; }
}

/// <summary>
/// Token数据
/// </summary>
public class ByteDanceTokenData
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; set; }
    
    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; set; }
    
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }
    
    [JsonPropertyName("refresh_token_expires_in")]
    public int? RefreshTokenExpiresIn { get; set; }
    
    [JsonPropertyName("advertiser_ids")]
    public List<long>? AdvertiserIds { get; set; }
    
    [JsonPropertyName("scope")]
    public string? Scope { get; set; }
}

/// <summary>
/// OAuth2.0获取已授权账户列表响应
/// 参考文档：https://open.oceanengine.com/labels/7/docs/1696710506574848
/// </summary>
public class ByteDanceOAuthAdvertiserListResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("message")]
    public string? Message { get; set; }
    
    [JsonPropertyName("data")]
    public ByteDanceOAuthAdvertiserListData? Data { get; set; }
}

/// <summary>
/// OAuth账户列表数据
/// </summary>
public class ByteDanceOAuthAdvertiserListData
{
    [JsonPropertyName("list")]
    public List<ByteDanceOAuthAdvertiser>? List { get; set; }
}

/// <summary>
/// OAuth2.0已授权账户信息
/// </summary>
public class ByteDanceOAuthAdvertiser
{
    [JsonPropertyName("advertiser_id")]
    public long AdvertiserId { get; set; }
    
    [JsonPropertyName("advertiser_name")]
    public string? AdvertiserName { get; set; }
    
    [JsonPropertyName("account_role")]
    public string? AccountRole { get; set; }
    
    [JsonPropertyName("is_valid")]
    public bool? IsValid { get; set; }
    
    [JsonPropertyName("company_list")]
    public List<ByteDanceCompanyInfo>? CompanyList { get; set; }
    
    [JsonPropertyName("account_string_id")]
    public string? AccountStringId { get; set; }
}

/// <summary>
/// 代理商账户下授权公司范围
/// </summary>
public class ByteDanceCompanyInfo
{
    [JsonPropertyName("customer_company_id")]
    public long? CustomerCompanyId { get; set; }
    
    [JsonPropertyName("customer_company_name")]
    public string? CustomerCompanyName { get; set; }
}

