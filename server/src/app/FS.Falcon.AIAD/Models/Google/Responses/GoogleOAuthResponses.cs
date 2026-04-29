using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.Google.Responses;

/// <summary>
/// Google OAuth 2.0 Token 响应
/// </summary>
public class GoogleTokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;
    
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }
    
    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; set; }
    
    [JsonPropertyName("scope")]
    public string? Scope { get; set; }
    
    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = "Bearer";
    
    [JsonPropertyName("id_token")]
    public string? IdToken { get; set; }
}

/// <summary>
/// Google Token Info 响应（用于验证令牌）
/// </summary>
public class GoogleTokenInfo
{
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }
    
    [JsonPropertyName("scope")]
    public string? Scope { get; set; }
    
    [JsonPropertyName("audience")]
    public string? Audience { get; set; }
    
    [JsonPropertyName("user_id")]
    public string? UserId { get; set; }
    
    [JsonPropertyName("email")]
    public string? Email { get; set; }
}

/// <summary>
/// Google OAuth 错误响应
/// </summary>
public class GoogleOAuthError
{
    [JsonPropertyName("error")]
    public string Error { get; set; } = string.Empty;
    
    [JsonPropertyName("error_description")]
    public string? ErrorDescription { get; set; }
    
    [JsonPropertyName("error_uri")]
    public string? ErrorUri { get; set; }
}

