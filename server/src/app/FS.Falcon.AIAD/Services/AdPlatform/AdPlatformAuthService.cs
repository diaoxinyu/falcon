using FS.Falcon.Abstract.AdPlatform;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.AIAD.Services.AdPlatform;

/// <summary>
/// 广告平台授权服务 - 提供统一的授权信息获取、Token刷新等功能
/// </summary>
public class AdPlatformAuthService : ISingletonDependency
{
    private readonly IDbEntityOperater<Entities.AdPlatformAuthorization> _authorizationOperater;
    private readonly IDbEntityOperater<Entities.AdAccount> _adAccountOperater;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<AdPlatformAuthService> _logger;
    
    public AdPlatformAuthService(
        IDbEntityOperater<Entities.AdPlatformAuthorization> authorizationOperater,
        IDbEntityOperater<Entities.AdAccount> adAccountOperater,
        ICurrentTenant currentTenant,
        ILogger<AdPlatformAuthService> logger)
    {
        _authorizationOperater = authorizationOperater;
        _adAccountOperater = adAccountOperater;
        _currentTenant = currentTenant;
        _logger = logger;
    }
    
    /// <summary>
    /// 从广告账户获取授权信息（从授权表获取）
    /// </summary>
    public async Task<AdPlatformAuth> GetAuthFromAccountAsync(Entities.AdAccount account)
    {
        // 必须有关联的授权记录
        if (!account.AuthorizationId.HasValue)
        {
            _logger.LogError("账户 {AccountId} 没有关联授权记录，请重新授权", account.Id);
            throw new InvalidOperationException($"账户 {account.Id} 没有关联授权记录，请重新授权广告账户。");
        }
        
        var authorization = await _authorizationOperater.GetByIdAsync(account.AuthorizationId.Value);
        if (authorization == null)
        {
            _logger.LogError("账户 {AccountId} 的授权记录 {AuthorizationId} 不存在，数据不一致", 
                account.Id, account.AuthorizationId.Value);
            throw new InvalidOperationException(
                $"账户 {account.Id} 的授权记录 {account.AuthorizationId.Value} 不存在，请重新授权。");
        }
        
        var scopes = new List<string>();
        if (!string.IsNullOrEmpty(authorization.Scopes))
        {
            try
            {
                scopes = System.Text.Json.JsonSerializer.Deserialize<List<string>>(authorization.Scopes) ?? new List<string>();
            }
            catch
            {
                // 如果解析失败，使用空列表
            }
        }
        
        return new AdPlatformAuth
        {
            AccessToken = authorization.AccessToken,
            RefreshToken = authorization.RefreshToken,
            TokenExpiresAt = authorization.TokenExpiresAt,
            AppId = authorization.AppId,
            AppSecret = authorization.AppSecret,
            Scopes = scopes
        };
    }
    
    /// <summary>
    /// 刷新 Token 并更新数据库
    /// </summary>
    public async Task<AdPlatformAuth> RefreshTokenAndUpdateAsync(
        Entities.AdAccount account,
        AdPlatformAuth currentAuth,
        IAdPlatformService platformService)
    {
        // 必须有关联的授权记录
        if (!account.AuthorizationId.HasValue)
        {
            _logger.LogError("账户 {AccountId} 没有关联授权记录，无法刷新 token，请重新授权", account.Id);
            throw new InvalidOperationException($"账户 {account.Id} 没有关联授权记录，无法刷新 token，请重新授权广告账户。");
        }
        
        var authorization = await _authorizationOperater.GetByIdAsync(account.AuthorizationId.Value);
        if (authorization == null)
        {
            _logger.LogError("账户 {AccountId} 的授权记录 {AuthorizationId} 不存在，无法刷新 token", 
                account.Id, account.AuthorizationId.Value);
            throw new InvalidOperationException(
                $"账户 {account.Id} 的授权记录 {account.AuthorizationId.Value} 不存在，无法刷新 token，请重新授权。");
        }
        
        // 使用授权记录中的 RefreshToken
        if (string.IsNullOrEmpty(authorization.RefreshToken))
        {
            throw new InvalidOperationException("无法刷新 token：授权记录中缺少 RefreshToken。请重新授权广告账户。");
        }
        
        _logger.LogInformation("检测到 token 过期，开始刷新 token: AdAccountId={AdAccountId}, AuthorizationId={AuthorizationId}", 
            account.Id, account.AuthorizationId);
        
        var refreshedAuth = await platformService.RefreshTokenAsync(authorization.RefreshToken);
        
        // 更新授权记录
        authorization.AccessToken = refreshedAuth.AccessToken ?? "";
        authorization.RefreshToken = refreshedAuth.RefreshToken ?? authorization.RefreshToken;
        authorization.TokenExpiresAt = refreshedAuth.TokenExpiresAt;
        authorization.LastRefreshedAt = DateTime.UtcNow;
        authorization.UpdatedAt = DateTime.UtcNow;
        await _authorizationOperater.UpdateAsync(authorization);
        
        _logger.LogInformation("Token 刷新成功: AuthorizationId={AuthorizationId}", authorization.Id);
        
        // 更新 auth 对象
        currentAuth.AccessToken = refreshedAuth.AccessToken;
        currentAuth.RefreshToken = refreshedAuth.RefreshToken ?? currentAuth.RefreshToken;
        currentAuth.TokenExpiresAt = refreshedAuth.TokenExpiresAt;
        
        return currentAuth;
    }
    
    /// <summary>
    /// 执行带 Token 刷新重试的平台操作
    /// </summary>
    public async Task<T> ExecuteWithTokenRefreshAsync<T>(
        Func<AdPlatformAuth, Task<T>> operation,
        AdPlatformAuth currentAuth,
        Entities.AdAccount account,
        IAdPlatformService platformService,
        int maxRetries = 1)
    {
        Exception? lastException = null;
        
        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                return await operation(currentAuth);
            }
            catch (Exception ex) when (attempt < maxRetries && AdPlatformErrorHelper.IsTokenError(ex))
            {
                _logger.LogWarning("Token 无效或过期，尝试刷新并重试 (尝试 {Attempt}/{MaxRetries}): {Error}", 
                    attempt + 1, maxRetries + 1, ex.Message);
                
                lastException = ex;
                
                try
                {
                    // 刷新 token
                    currentAuth = await RefreshTokenAndUpdateAsync(account, currentAuth, platformService);
                }
                catch (Exception refreshEx) when (AdPlatformErrorHelper.IsRefreshTokenExpired(refreshEx))
                {
                    // refresh_token已过期，无法继续，直接抛出
                    _logger.LogError("RefreshToken已过期，无法刷新AccessToken，需要重新授权: {Error}", refreshEx.Message);
                    throw new InvalidOperationException("RefreshToken已过期，无法刷新AccessToken。请重新授权广告账户。", refreshEx);
                }
                
                // 继续下一次尝试
                continue;
            }
            catch (Exception ex)
            {
                // 其他错误直接抛出
                throw;
            }
        }
        
        // 如果所有重试都失败，抛出最后一个异常
        throw lastException ?? new Exception("操作失败：未知错误");
    }
}

/// <summary>
/// 广告平台错误码辅助类
/// </summary>
public static class AdPlatformErrorHelper
{
    /// <summary>
    /// 检查是否是 Token 相关错误（需要刷新 Token）
    /// </summary>
    public static bool IsTokenError(Exception ex)
    {
        var message = ex.Message;
        return message.Contains("40102") || 
               message.Contains("40105") || 
               message.Contains("access_token已过期") || 
               message.Contains("access_token无效");
    }
    
    /// <summary>
    /// 检查是否是 RefreshToken 已过期错误
    /// </summary>
    public static bool IsRefreshTokenExpired(Exception ex)
    {
        var message = ex.Message;
        return message.Contains("40103") || 
               message.Contains("refresh_token已过期") ||
               message.Contains("RefreshToken已过期");
    }
}

