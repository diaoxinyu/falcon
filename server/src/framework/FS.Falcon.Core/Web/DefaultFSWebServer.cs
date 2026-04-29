using EmbedIO;
using EmbedIO.Cors;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.Core.Web;

/// <summary>
/// 默认的 Web 服务器实现
/// </summary>
public class DefaultFSWebServer : BaseFSWebServer
{
    public DefaultFSWebServer(
        ILogger<BaseFSWebServer> logger,
        IOptions<WebServerOptions> options,
        IServiceProvider serviceProvider,
        WebApiRegistry apiRegistry,
        WebMiddlewareManager middlewareManager)
        : base(logger, options, serviceProvider, apiRegistry, middlewareManager)
    {
    }

    public override WebServer CreateWebServer()
    {
        // 注册所有中间件
        _middlewareManager.RegisterAllMiddlewares();
        
        var url = _options.Url;
        var server = new WebServer(url);

        // 启用 CORS（如果配置了）
        if (_options.EnableCors)
        {
            server.WithCors();
        }

        // 注册 API 处理器
        RegisterApiHandler(server);

        return server;
    }

}

