using FS.Falcon.Abstract.Domain;
using System.Collections.Concurrent;

namespace FS.Falcon.AIAD;

/// <summary>
/// 访问频率限制中间件示例
/// 演示如何限制 API 的访问频率，防止滥用
/// </summary>
[MiddlewareOrder(200)] // 在权限验证之后执行
public class RateLimitMiddleware : IWebMiddleware
{
    // 简单的内存缓存（实际应用应该使用 Redis 等分布式缓存）
    private static readonly ConcurrentDictionary<string, RateLimitInfo> _rateLimitCache = new();

    // 配置：每分钟最大请求数
    private const int MaxRequestsPerMinute = 60;
    
    // 配置：时间窗口（分钟）
    private const int TimeWindowMinutes = 1;

    public async Task<bool> InvokeAsync(IWebMiddlewareContext context, Func<Task<bool>> next)
    {
        // 某些路径可能不需要频率限制
        if (IsExcludedPath(context.Path))
        {
            return await next();
        }

        // 获取客户端标识（IP、用户ID等）
        var clientId = GetClientIdentifier(context);

        // 检查是否超过频率限制
        if (IsRateLimited(clientId))
        {
            context.SetStatusCode(429); // Too Many Requests
            context.SetHeader("Retry-After", "60"); // 建议 60 秒后重试

            var response = new
            {
                error = "请求过于频繁",
                message = $"超过频率限制：{MaxRequestsPerMinute} 次/{TimeWindowMinutes} 分钟",
                retryAfter = 60
            };

            await context.WriteResponseAsync(
                System.Text.Json.JsonSerializer.Serialize(response),
                "application/json"
            );

            return false; // 中断处理链
        }

        // 记录本次请求
        RecordRequest(clientId);

        // 继续执行下一个中间件
        return await next();
    }

    /// <summary>
    /// 判断路径是否排除在频率限制之外
    /// </summary>
    private bool IsExcludedPath(string path)
    {
        // 示例：某些路径不限制频率
        var excludedPaths = new[]
        {
            "/api/health",
            "/api/metrics"
        };

        return excludedPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 获取客户端标识
    /// </summary>
    private string GetClientIdentifier(IWebMiddlewareContext context)
    {
        // 优先使用用户ID（如果已经通过认证中间件设置）
        if (context.Items.TryGetValue("UserId", out var userId) && userId != null)
        {
            return $"user_{userId}";
        }

        // 否则使用 IP 地址或其他标识
        // 注意：这里无法直接获取 IP，需要通过扩展 IWebMiddlewareContext 支持
        // 或者从其他来源获取（如请求头 X-Forwarded-For）
        
        // 示例：使用路径作为标识（实际应该使用真实 IP）
        return $"ip_{context.Path.GetHashCode()}";
    }

    /// <summary>
    /// 检查是否超过频率限制
    /// </summary>
    private bool IsRateLimited(string clientId)
    {
        var now = DateTime.UtcNow;
        var cacheKey = clientId;

        if (!_rateLimitCache.TryGetValue(cacheKey, out var rateLimitInfo))
        {
            // 首次请求，创建新的记录
            _rateLimitCache[cacheKey] = new RateLimitInfo
            {
                RequestCount = 0,
                WindowStart = now
            };
            return false;
        }

        // 检查时间窗口是否过期
        var windowStart = rateLimitInfo.WindowStart;
        var windowEnd = windowStart.AddMinutes(TimeWindowMinutes);

        if (now >= windowEnd)
        {
            // 时间窗口已过期，重置计数
            _rateLimitCache[cacheKey] = new RateLimitInfo
            {
                RequestCount = 0,
                WindowStart = now
            };
            return false;
        }

        // 检查是否超过限制
        return rateLimitInfo.RequestCount >= MaxRequestsPerMinute;
    }

    /// <summary>
    /// 记录本次请求
    /// </summary>
    private void RecordRequest(string clientId)
    {
        var now = DateTime.UtcNow;
        var cacheKey = clientId;

        _rateLimitCache.AddOrUpdate(
            cacheKey,
            new RateLimitInfo
            {
                RequestCount = 1,
                WindowStart = now
            },
            (key, existing) =>
            {
                // 如果时间窗口已过期，重置
                var windowEnd = existing.WindowStart.AddMinutes(TimeWindowMinutes);
                if (now >= windowEnd)
                {
                    return new RateLimitInfo
                    {
                        RequestCount = 1,
                        WindowStart = now
                    };
                }

                // 增加计数
                return new RateLimitInfo
                {
                    RequestCount = existing.RequestCount + 1,
                    WindowStart = existing.WindowStart
                };
            }
        );

        // 清理过期的缓存项（可选，防止内存泄漏）
        CleanupExpiredEntries();
    }

    /// <summary>
    /// 清理过期的缓存项
    /// </summary>
    private void CleanupExpiredEntries()
    {
        var now = DateTime.UtcNow;
        var expiredKeys = _rateLimitCache
            .Where(kvp =>
            {
                var windowEnd = kvp.Value.WindowStart.AddMinutes(TimeWindowMinutes);
                return now >= windowEnd.AddMinutes(5); // 保留5分钟缓冲区
            })
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in expiredKeys)
        {
            _rateLimitCache.TryRemove(key, out _);
        }
    }

    /// <summary>
    /// 频率限制信息
    /// </summary>
    private class RateLimitInfo
    {
        public int RequestCount { get; set; }
        public DateTime WindowStart { get; set; }
    }
}

