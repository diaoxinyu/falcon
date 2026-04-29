using FS.Falcon.Abstract.Auth;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.Core.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD;

/// <summary>
/// JWT 认证中间件
/// 验证 JWT 令牌并解析用户信息，实现滑动过期机制和单点登录
/// </summary>
[MiddlewareOrder(100)] // 在租户中间件之前执行
public class JwtAuthMiddleware : IWebMiddleware
{
    private readonly IJwtService _jwtService;
    private readonly AuthOptions _authOptions;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<JwtAuthMiddleware> _logger;
    
    public JwtAuthMiddleware(
        IJwtService jwtService,
        IOptions<AuthOptions> authOptions,
        ICurrentUser currentUser,
        ILogger<JwtAuthMiddleware> logger)
    {
        _jwtService = jwtService;
        _authOptions = authOptions.Value;
        _currentUser = currentUser;
        _logger = logger;
    }
    
    public async Task<bool> InvokeAsync(IWebMiddlewareContext context, Func<Task<bool>> next)
    {
        // 检查是否是公开路径
        if (IsPublicPath(context.Path))
        {
            return await next();
        }
        
        // 从请求头获取 JWT
        var authHeader = context.GetHeaderValue("Authorization");
        if (string.IsNullOrEmpty(authHeader))
        {
            context.SetStatusCode(401);
            await context.WriteResponseAsync("{\"error\":\"未授权\",\"message\":\"请提供认证令牌\"}", "application/json");
            return false;
        }
        
        // 提取 Bearer token
        var token = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? authHeader.Substring(7)
            : authHeader;
        
        if (string.IsNullOrEmpty(token))
        {
            context.SetStatusCode(401);
            await context.WriteResponseAsync("{\"error\":\"未授权\",\"message\":\"认证令牌格式错误\"}", "application/json");
            return false;
        }
        
        // 验证 JWT（包括缓存检查，检查是否被新登录踢掉）
        var claims = await _jwtService.ValidateTokenAsync(token);
        if (claims == null)
        {
            context.SetStatusCode(401);
            await context.WriteResponseAsync("{\"error\":\"未授权\",\"message\":\"令牌无效或已过期，或已被新登录踢掉\"}", "application/json");
            return false;
        }
        
        // 每次请求都延长 token 的缓存过期时间（滑动过期机制）
        // 从当前时间开始，延长 2 小时
        await _jwtService.ExtendTokenExpirationAsync(claims.AccountId);
        
        // 将用户信息存储到 Items 中，供后续中间件和 API 使用
        context.Items["UserId"] = claims.UserId;
        context.Items["AccountId"] = claims.AccountId;
        context.Items["Email"] = claims.Email;
        context.Items["TenantId"] = claims.TenantId;
        context.Items["IsPlatformAdmin"] = claims.IsPlatformAdmin;
        context.Items["IsTenantAdmin"] = claims.IsTenantAdmin;
        context.Items["UserClaims"] = claims;
        context.Items["Token"] = token; // 始终使用原 token，不再生成新 token
        
        // 设置当前用户上下文（使用 AsyncLocal，支持异步操作）
        if (int.TryParse(claims.AccountId, out var accountId))
        {
            using (_currentUser.Change(accountId, claims.UserId, claims.Email, claims.IsPlatformAdmin, claims.IsTenantAdmin))
            {
                return await next();
            }
        }
        else
        {
            return await next();
        }
    }
    
    private bool IsPublicPath(string path)
    {
        if (_authOptions.UsePrefixMatching)
        {
            return _authOptions.PublicPaths.Any(p => 
                path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            return _authOptions.PublicPaths.Contains(path, StringComparer.OrdinalIgnoreCase);
        }
    }
}

