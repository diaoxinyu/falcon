namespace FS.Falcon.AIAD.Models.Google;

/// <summary>
/// Google 广告平台常量
/// </summary>
public static class GoogleConstants
{
    /// <summary>
    /// Google OAuth 2.0 授权端点
    /// </summary>
    public const string AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
    
    /// <summary>
    /// Google OAuth 2.0 Token 端点
    /// </summary>
    public const string TokenEndpoint = "https://oauth2.googleapis.com/token";
    
    /// <summary>
    /// Google Token Info 端点（用于验证令牌）
    /// </summary>
    public const string TokenInfoEndpoint = "https://www.googleapis.com/oauth2/v1/tokeninfo";
    
    /// <summary>
    /// Google Ads API 基础 URL
    /// </summary>
    public const string AdsApiBaseUrl = "https://googleads.googleapis.com/v16";
    
    /// <summary>
    /// Google Ads API 默认范围
    /// </summary>
    public const string DefaultScope = "https://www.googleapis.com/auth/adwords";
}

