using FS.Falcon.Abstract.Domain;
using FS.Falcon.Core.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Reflection;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Core.Web;

/// <summary>
/// Web 中间件管理器 - 负责扫描、注册和执行所有中间件
/// </summary>
public class WebMiddlewareManager : ISingletonDependency
{
    private readonly ClassFinder _classFinder;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<WebMiddlewareManager> _logger;
    private List<MiddlewareInfo> _middlewares = new();
    
    public WebMiddlewareManager(
        ClassFinder classFinder,
        IServiceProvider serviceProvider,
        ILogger<WebMiddlewareManager> logger)
    {
        _classFinder = classFinder ?? throw new ArgumentNullException(nameof(classFinder));
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }
    
    /// <summary>
    /// 扫描并注册所有中间件
    /// </summary>
    public void RegisterAllMiddlewares()
    {
        var middlewareTypes = _classFinder.FindAllType<IWebMiddleware>(t => !t.IsAbstract && !t.IsInterface);
        
        _middlewares = middlewareTypes
            .Select(type => new MiddlewareInfo
            {
                Type = type,
                Order = GetMiddlewareOrder(type)
            })
            .OrderBy(m => m.Order)
            .ToList();
        
        _logger.LogInformation("已注册 {Count} 个中间件", _middlewares.Count);
        foreach (var mw in _middlewares)
        {
            _logger.LogDebug("中间件: {Type} (Order: {Order})", mw.Type.Name, mw.Order);
        }
    }
    
    /// <summary>
    /// 执行所有中间件
    /// </summary>
    /// <param name="context">中间件上下文</param>
    /// <param name="finalHandler">最终处理器（在所有中间件之后执行）</param>
    /// <returns>是否继续处理（true=继续，false=中断）</returns>
    public async Task<bool> InvokeAllAsync(IWebMiddlewareContext context, Func<Task<bool>> finalHandler)
    {
        if (_middlewares.Count == 0)
        {
            return await finalHandler();
        }
        
        int index = 0;
        
        Func<Task<bool>> invokeNext = null!;
        invokeNext = async () =>
        {
            if (index >= _middlewares.Count)
            {
                return await finalHandler();
            }
            
            var middlewareInfo = _middlewares[index++];
            var middleware = (IWebMiddleware)_serviceProvider.GetRequiredService(middlewareInfo.Type);
            
            return await middleware.InvokeAsync(context, invokeNext);
        };
        
        return await invokeNext();
    }
    
    /// <summary>
    /// 获取中间件的执行顺序
    /// </summary>
    private int GetMiddlewareOrder(Type middlewareType)
    {
        var attr = middlewareType.GetCustomAttribute<MiddlewareOrderAttribute>();
        return attr?.Order ?? 1000; // 默认顺序
    }
    
    /// <summary>
    /// 中间件信息
    /// </summary>
    private class MiddlewareInfo
    {
        public Type Type { get; set; } = null!;
        public int Order { get; set; }
    }
}

