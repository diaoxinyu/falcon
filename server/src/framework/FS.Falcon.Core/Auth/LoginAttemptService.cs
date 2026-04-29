using FS.Falcon.Abstract.Auth;
using FS.Falcon.Abstract.Cache;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Core.Auth;

/// <summary>
/// 登录尝试服务实现
/// 使用缓存服务存储登录失败记录（默认使用内存缓存，可替换为 Redis）
/// </summary>
public class LoginAttemptService : ILoginAttemptService, ITransientDependency
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<LoginAttemptService> _logger;
    private const int MaxFailedAttempts = 3; // 失败3次后需要验证码
    private const int LockoutDurationMinutes = 15; // 锁定15分钟
    private const string CacheKeyPrefix = "login_attempt:";
    
    public LoginAttemptService(
        ICacheService cacheService,
        ILogger<LoginAttemptService> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
    }
    
    public async Task RecordFailedAttemptAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetCacheKey(identifier);
        var info = await _cacheService.GetAsync<LoginAttemptInfo>(cacheKey, cancellationToken);
        
        if (info == null)
        {
            info = new LoginAttemptInfo { Count = 1, LastAttempt = DateTime.UtcNow };
        }
        else
        {
            // 如果超过锁定时间，重置计数
            if (DateTime.UtcNow - info.LastAttempt > TimeSpan.FromMinutes(LockoutDurationMinutes))
            {
                info = new LoginAttemptInfo { Count = 1, LastAttempt = DateTime.UtcNow };
            }
            else
            {
                info.Count++;
                info.LastAttempt = DateTime.UtcNow;
            }
        }
        
        await _cacheService.SetAsync(cacheKey, info, TimeSpan.FromMinutes(LockoutDurationMinutes), cancellationToken);
        
        _logger.LogWarning("用户 {Identifier} 登录失败，失败次数: {Count}", identifier, info.Count);
    }
    
    public async Task ClearFailedAttemptsAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetCacheKey(identifier);
        await _cacheService.RemoveAsync(cacheKey, cancellationToken);
    }
    
    public async Task<bool> RequiresCaptchaAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var count = await GetFailedAttemptCountAsync(identifier, cancellationToken);
        return count >= MaxFailedAttempts;
    }
    
    public async Task<int> GetFailedAttemptCountAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetCacheKey(identifier);
        var info = await _cacheService.GetAsync<LoginAttemptInfo>(cacheKey, cancellationToken);
        
        if (info == null)
            return 0;
        
        // 如果超过锁定时间，返回0
        if (DateTime.UtcNow - info.LastAttempt > TimeSpan.FromMinutes(LockoutDurationMinutes))
        {
            await _cacheService.RemoveAsync(cacheKey, cancellationToken);
            return 0;
        }
        
        return info.Count;
    }
    
    private string GetCacheKey(string identifier) => $"{CacheKeyPrefix}{identifier}";
    
    private class LoginAttemptInfo
    {
        public int Count { get; set; }
        public DateTime LastAttempt { get; set; }
    }
}

