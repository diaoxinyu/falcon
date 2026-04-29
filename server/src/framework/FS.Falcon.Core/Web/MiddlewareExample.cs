using FS.Falcon.Abstract.Domain;

namespace FS.Falcon.Core.Web;

/// <summary>
/// 中间件使用示例
/// 在插件中，你可以创建类似的中间件类
/// </summary>
/*
// 示例 1: 权限验证中间件
[MiddlewareOrder(100)] // 顺序越小越先执行
public class AuthMiddleware : IWebMiddleware
{
    public async Task<bool> InvokeAsync(IWebMiddlewareContext context, Func<Task<bool>> next)
    {
        // 检查是否有权限
        if (!CheckAuth(context))
        {
            context.SetStatusCode(401);
            await context.WriteResponseAsync("{\"error\":\"未授权\"}");
            return false; // 中断处理链
        }
        
        // 继续下一个中间件
        return await next();
    }
    
    private bool CheckAuth(IWebMiddlewareContext context)
    {
        // 实现权限检查逻辑
        return true;
    }
}

// 示例 2: 访问频率限制中间件
[MiddlewareOrder(200)]
public class RateLimitMiddleware : IWebMiddleware
{
    public async Task<bool> InvokeAsync(IWebMiddlewareContext context, Func<Task<bool>> next)
    {
        // 检查访问频率
        if (IsRateLimited(context))
        {
            context.SetStatusCode(429);
            await context.WriteResponseAsync("{\"error\":\"请求过于频繁\"}");
            return false; // 中断处理链
        }
        
        // 继续下一个中间件
        return await next();
    }
    
    private bool IsRateLimited(IWebMiddlewareContext context)
    {
        // 实现频率限制逻辑
        return false;
    }
}

// 示例 3: 日志记录中间件
[MiddlewareOrder(50)] // 较早执行，记录所有请求
public class LoggingMiddleware : IWebMiddleware
{
    public async Task<bool> InvokeAsync(IWebMiddlewareContext context, Func<Task<bool>> next)
    {
        // 记录请求开始
        var startTime = DateTime.UtcNow;
        
        // 继续处理
        var result = await next();
        
        // 记录请求完成
        var duration = DateTime.UtcNow - startTime;
        // Log.Info($"请求 {context.HttpMethod} {context.Path} 耗时 {duration.TotalMilliseconds}ms");
        
        return result;
    }
}

// 示例 4: 使用 Items 在中间件之间传递数据
[MiddlewareOrder(150)]
public class UserContextMiddleware : IWebMiddleware
{
    public async Task<bool> InvokeAsync(IWebMiddlewareContext context, Func<Task<bool>> next)
    {
        // 从请求头或其他地方获取用户信息
        var userId = context.GetQueryValue("userId");
        
        // 将用户信息存储到 Items 中，供后续中间件或 API 使用
        if (!string.IsNullOrEmpty(userId))
        {
            context.Items["UserId"] = userId;
        }
        
        // 继续下一个中间件
        return await next();
    }
}
*/

