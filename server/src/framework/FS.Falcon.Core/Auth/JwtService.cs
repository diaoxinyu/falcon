using FS.Falcon.Abstract.Auth;
using FS.Falcon.Abstract.Cache;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Core.Auth;

/// <summary>
/// JWT 服务实现
/// </summary>
public class JwtService : IJwtService, ISingletonDependency
{
    private readonly JwtOptions _options;
    private readonly ILogger<JwtService> _logger;
    private readonly ICacheService _cacheService;
    private const string TOKEN_CACHE_PREFIX = "token:";
    
    public JwtService(
        IOptions<JwtOptions> options, 
        ILogger<JwtService> logger,
        ICacheService cacheService)
    {
        _options = options.Value;
        _logger = logger;
        _cacheService = cacheService;
    }
    
    public string GenerateToken(UserClaims claims)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_options.SecretKey);
        
        var tokenClaims = new List<Claim>
        {
            new Claim("user_id", claims.UserId),
            new Claim("account_id", claims.AccountId),
            new Claim("email", claims.Email)
        };
        
        if (claims.TenantId.HasValue)
        {
            tokenClaims.Add(new Claim("tenant_id", claims.TenantId.Value.ToString()));
        }
        
        tokenClaims.Add(new Claim("is_platform_admin", claims.IsPlatformAdmin.ToString().ToLower()));
        tokenClaims.Add(new Claim("is_tenant_admin", claims.IsTenantAdmin.ToString().ToLower()));
        
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(tokenClaims),
            Expires = DateTime.UtcNow.AddHours(_options.ExpirationHours),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };
        
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
    
    public UserClaims? ValidateToken(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_options.SecretKey);
            
            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.Zero
            }, out SecurityToken validatedToken);
            
            var jwtToken = (JwtSecurityToken)validatedToken;
            
            var tenantIdClaim = jwtToken.Claims.FirstOrDefault(x => x.Type == "tenant_id");
            Guid? tenantId = null;
            if (tenantIdClaim != null && Guid.TryParse(tenantIdClaim.Value, out var parsedTenantId))
            {
                tenantId = parsedTenantId;
            }
            
            return new UserClaims
            {
                UserId = jwtToken.Claims.First(x => x.Type == "user_id").Value,
                AccountId = jwtToken.Claims.First(x => x.Type == "account_id").Value,
                Email = jwtToken.Claims.First(x => x.Type == "email").Value,
                TenantId = tenantId,
                IsPlatformAdmin = bool.Parse(jwtToken.Claims.First(x => x.Type == "is_platform_admin").Value),
                IsTenantAdmin = bool.Parse(jwtToken.Claims.First(x => x.Type == "is_tenant_admin").Value)
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "JWT 令牌验证失败");
            return null;
        }
    }
    
    /// <summary>
    /// 验证 token 是否有效（包括缓存检查）
    /// </summary>
    public async Task<UserClaims?> ValidateTokenAsync(string token)
    {
        // 先验证 JWT 本身
        var claims = ValidateToken(token);
        if (claims == null)
        {
            return null;
        }
        
        // 检查 token 是否在缓存中（是否有效）
        var cacheKey = $"{TOKEN_CACHE_PREFIX}{claims.AccountId}";
        var cachedToken = await _cacheService.GetAsync<string>(cacheKey);
        
        if (cachedToken == null || cachedToken != token)
        {
            // token 不在缓存中或与缓存中的不一致，说明已被新登录踢掉
            _logger.LogWarning("Token 已被新登录踢掉，AccountId: {AccountId}", claims.AccountId);
            return null;
        }
        
        return claims;
    }
    
    /// <summary>
    /// 将 token 标记为有效（存入缓存）
    /// </summary>
    public async Task SetTokenValidAsync(string accountId, string token)
    {
        var cacheKey = $"{TOKEN_CACHE_PREFIX}{accountId}";
        // 设置过期时间为 token 的过期时间（2小时）
        var expiration = TimeSpan.FromHours(_options.ExpirationHours);
        await _cacheService.SetAsync(cacheKey, token, expiration);
    }
    
    /// <summary>
    /// 使指定账户的所有 token 失效
    /// </summary>
    public async Task InvalidateUserTokensAsync(string accountId)
    {
        var cacheKey = $"{TOKEN_CACHE_PREFIX}{accountId}";
        await _cacheService.RemoveAsync(cacheKey);
    }
    
    /// <summary>
    /// 延长 token 的缓存过期时间（滑动过期机制）
    /// 从当前时间开始，延长 2 小时
    /// </summary>
    public async Task ExtendTokenExpirationAsync(string accountId)
    {
        var cacheKey = $"{TOKEN_CACHE_PREFIX}{accountId}";
        // 延长过期时间为 2 小时（从当前时间开始）
        var expiration = TimeSpan.FromHours(_options.ExpirationHours);
        await _cacheService.SetExpirationAsync(cacheKey, expiration);
    }
}

