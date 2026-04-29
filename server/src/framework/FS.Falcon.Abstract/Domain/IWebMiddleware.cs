namespace FS.Falcon.Abstract.Domain;

/// <summary>
/// Web 中间件接口 - 插件可以实现此接口来创建自定义中间件
/// 用于处理权限验证、访问频率限制等功能
/// </summary>
public interface IWebMiddleware
{
    /// <summary>
    /// 执行中间件
    /// </summary>
    /// <param name="context">HTTP 上下文</param>
    /// <param name="next">下一个中间件的委托</param>
    /// <returns>是否继续处理（true=继续，false=中断）</returns>
    Task<bool> InvokeAsync(IWebMiddlewareContext context, Func<Task<bool>> next);
}

