using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.MultiTenancy;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.Core.MultiTenancy
{
    /// <summary>
    /// 多租户中间件 - 从 JWT 或请求头中获取租户ID并设置到当前上下文
    /// </summary>
    [MiddlewareOrder(150)] // 在认证之后执行（JwtAuthMiddleware 是 100）
    public class TenantMiddleware : IWebMiddleware
    {
        private readonly ICurrentTenant _currentTenant;
        private readonly ILogger<TenantMiddleware> _logger;
        
        public TenantMiddleware(
            ICurrentTenant currentTenant,
            ILogger<TenantMiddleware> logger)
        {
            _currentTenant = currentTenant;
            _logger = logger;
        }
        
        public async Task<bool> InvokeAsync(IWebMiddlewareContext context, Func<Task<bool>> next)
        {
            Guid? tenantId = null;
            
            // 优先级1：从认证中间件设置的 Items 中获取租户ID（来自 JWT）
            if (context.Items.TryGetValue("TenantId", out var tenantIdObj) && 
                tenantIdObj is Guid jwtTenantId)
            {
                tenantId = jwtTenantId;
            }
            // 优先级2：从请求头获取（用于登录等场景）
            else
            {
                tenantId = GetTenantIdFromRequest(context);
            }
            
            if (tenantId.HasValue)
            {
                using (_currentTenant.Change(tenantId.Value))
                {
                    context.Items["TenantId"] = tenantId.Value;
                    _logger.LogDebug("设置当前租户: {TenantId}", tenantId.Value);
                    return await next();
                }
            }
            else
            {
                // 没有租户ID，可能是宿主租户或公开API
                _logger.LogDebug("未指定租户ID，使用宿主租户或公开访问");
                return await next();
            }
        }
        
        private Guid? GetTenantIdFromRequest(IWebMiddlewareContext context)
        {
            // 从请求头获取（用于登录等场景）
            var tenantIdHeader = context.GetHeaderValue("X-Tenant-Id") 
                              ?? context.GetHeaderValue("X-TenantId")
                              ?? context.GetHeaderValue("tenant-id");
            
            if (!string.IsNullOrEmpty(tenantIdHeader) && Guid.TryParse(tenantIdHeader, out var tenantId))
            {
                return tenantId;
            }
            
            return null;
        }
    }
}

