namespace FS.Falcon.Core.Auth;

/// <summary>
/// 认证配置选项
/// </summary>
public class AuthOptions
{
    /// <summary>
    /// 公开路径列表（不需要认证的路径）
    /// </summary>
    public List<string> PublicPaths { get; set; } = new()
    {
        "/api/auth/login",
        "/api/auth/register",
        "/api/auth/captcha",
        "/api/auth/check-captcha",
        "/api/health",
        "/api/public"
    };
    
    /// <summary>
    /// 是否启用路径前缀匹配（true: StartsWith, false: 精确匹配）
    /// </summary>
    public bool UsePrefixMatching { get; set; } = true;
}

