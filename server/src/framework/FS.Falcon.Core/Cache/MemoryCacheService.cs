using FS.Falcon.Abstract.Cache;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Core.Cache;

/// <summary>
/// 基于内存的缓存服务实现（默认实现）
/// 生产环境可以通过 ABP 的 Replace 方法替换为 Redis 实现
/// </summary>
public class MemoryCacheService : ICacheService, ISingletonDependency
{
    private readonly ConcurrentDictionary<string, CacheItem> _cache = new();
    private readonly ILogger<MemoryCacheService> _logger;
    private readonly Timer _cleanupTimer;
    
    public MemoryCacheService(ILogger<MemoryCacheService> logger)
    {
        _logger = logger;
        // 每5分钟清理一次过期缓存
        _cleanupTimer = new Timer(CleanupExpiredItems, null, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
    }
    
    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        if (!_cache.TryGetValue(key, out var item))
            return Task.FromResult<T?>(null);
        
        // 检查是否过期
        if (item.ExpiresAt.HasValue && DateTime.UtcNow > item.ExpiresAt.Value)
        {
            _cache.TryRemove(key, out _);
            return Task.FromResult<T?>(null);
        }
        
        return Task.FromResult(item.Value as T);
    }
    
    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class
    {
        var expiresAt = expiration.HasValue 
            ? DateTime.UtcNow.Add(expiration.Value) 
            : (DateTime?)null;
        
        _cache.AddOrUpdate(key,
            new CacheItem { Value = value, ExpiresAt = expiresAt },
            (k, existing) => new CacheItem { Value = value, ExpiresAt = expiresAt });
        
        return Task.CompletedTask;
    }
    
    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _cache.TryRemove(key, out _);
        return Task.CompletedTask;
    }
    
    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        if (!_cache.TryGetValue(key, out var item))
            return Task.FromResult(false);
        
        // 检查是否过期
        if (item.ExpiresAt.HasValue && DateTime.UtcNow > item.ExpiresAt.Value)
        {
            _cache.TryRemove(key, out _);
            return Task.FromResult(false);
        }
        
        return Task.FromResult(true);
    }
    
    public Task SetExpirationAsync(string key, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(key, out var item))
        {
            item.ExpiresAt = DateTime.UtcNow.Add(expiration);
        }
        return Task.CompletedTask;
    }
    
    private void CleanupExpiredItems(object? state)
    {
        var now = DateTime.UtcNow;
        var expiredKeys = _cache
            .Where(kvp => kvp.Value.ExpiresAt.HasValue && now > kvp.Value.ExpiresAt.Value)
            .Select(kvp => kvp.Key)
            .ToList();
        
        foreach (var key in expiredKeys)
        {
            _cache.TryRemove(key, out _);
        }
        
        if (expiredKeys.Count > 0)
        {
            _logger.LogDebug("清理了 {Count} 个过期缓存项", expiredKeys.Count);
        }
    }
    
    private class CacheItem
    {
        public object? Value { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }
}

