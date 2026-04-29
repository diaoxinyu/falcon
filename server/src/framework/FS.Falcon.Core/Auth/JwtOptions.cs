namespace FS.Falcon.Core.Auth;

/// <summary>
/// JWT 配置选项
/// </summary>
public class JwtOptions
{
    /// <summary>
    /// 密钥（应该从配置文件读取，至少32个字符）
    /// </summary>
    public string SecretKey { get; set; } = "YourSecretKeyShouldBeAtLeast32CharactersLong!";
    
    /// <summary>
    /// 过期时间（小时）
    /// </summary>
    public int ExpirationHours { get; set; } = 24;
}

