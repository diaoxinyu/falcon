namespace FS.Falcon.Abstract.Domain;

/// <summary>
/// 静态文件和 SPA 应用处理器接口
/// 插件可以实现此接口来自定义静态文件服务和 SPA fallback 逻辑
/// </summary>
public interface IStaticFileHandler
{
    /// <summary>
    /// 注册静态文件服务到 WebServer
    /// </summary>
    /// <param name="server">WebServer 实例（具体类型由实现决定，通常是 EmbedIO.WebServer）</param>
    /// <param name="staticFilesRoot">静态文件根目录</param>
    void RegisterStaticFiles(object server, string staticFilesRoot);

    /// <summary>
    /// 注册 SPA fallback 处理器到 WebServer
    /// 当访问前端应用路由时，如果文件不存在，返回对应的 index.html
    /// </summary>
    /// <param name="server">WebServer 实例（具体类型由实现决定，通常是 EmbedIO.WebServer）</param>
    /// <param name="staticFilesRoot">静态文件根目录</param>
    /// <param name="apiPrefix">API 路径前缀，用于区分 API 请求和前端请求</param>
    void RegisterSpaFallback(object server, string staticFilesRoot, string apiPrefix);
}

