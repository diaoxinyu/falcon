using EmbedIO;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.Core.Web;

/// <summary>
/// 基于 EmbedIO 的 Web 服务器实现
/// </summary>
public abstract class BaseFSWebServer : IFSWebServer, IDisposable
{
    protected readonly ILogger<BaseFSWebServer> _logger;
    protected readonly WebServerOptions _options;
    protected readonly IServiceProvider _serviceProvider;
    protected readonly WebApiRegistry _apiRegistry;
    protected readonly WebMiddlewareManager _middlewareManager;
    protected WebServer? _webServer;
    protected bool _disposed;
    protected readonly CancellationTokenSource _cancellationTokenSource = new();

    public BaseFSWebServer(
        ILogger<BaseFSWebServer> logger,
        IOptions<WebServerOptions> options,        
        IServiceProvider serviceProvider,
        WebApiRegistry apiRegistry,
        WebMiddlewareManager middlewareManager)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _apiRegistry = apiRegistry ?? throw new ArgumentNullException(nameof(apiRegistry));
        _middlewareManager = middlewareManager ?? throw new ArgumentNullException(nameof(middlewareManager));
    }

    public virtual bool IsRunning => _webServer?.State == WebServerState.Listening;
    
    public virtual string Url => _options.Url;

    public virtual async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_webServer != null && _webServer.State == WebServerState.Listening)
        {
            _logger.LogWarning("Web 服务器已经在运行中");
            return;
        }

        try
        {
            _logger.LogInformation("正在启动 Web 服务器: {Url}", _options.Url);

            // 注册所有 API
            _apiRegistry.RegisterAllApis(_options.ApiPrefix);

            // 创建 Web 服务器
            _webServer = CreateWebServer();
            
            // 监听状态变化
            _webServer.StateChanged += (s, e) => 
                _logger.LogInformation("Web 服务器状态变化: {OldState} -> {NewState}", e.OldState, e.NewState);

            // 启动服务器（在后台运行，RunAsync 是阻塞的）
            _ = Task.Run(async () =>
            {
                try
                {
                    await _webServer.RunAsync(_cancellationTokenSource.Token);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Web 服务器已取消");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Web 服务器运行错误");
                }
            }, cancellationToken);
            
            // 等待服务器启动（轮询检查状态）
            var maxWaitTime = TimeSpan.FromSeconds(5);
            var startTime = DateTime.UtcNow;
            while (_webServer.State != WebServerState.Listening && 
                   DateTime.UtcNow - startTime < maxWaitTime)
            {
                await Task.Delay(100, cancellationToken);
            }
            
            if (_webServer.State == WebServerState.Listening)
            {
                _logger.LogInformation("Web 服务器已启动: {Url}", _options.Url);
            }
            else
            {
                _logger.LogWarning("Web 服务器启动超时，当前状态: {State}", _webServer.State);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "启动 Web 服务器失败");
            throw;
        }
    }

    public virtual async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_webServer == null)
        {
            return;
        }

        try
        {
            _logger.LogInformation("正在停止 Web 服务器");
            _cancellationTokenSource.Cancel();
            _webServer.Dispose();
            _logger.LogInformation("Web 服务器已停止");
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "停止 Web 服务器失败");
            throw;
        }
    }

    public abstract WebServer CreateWebServer();

    /// <summary>
    /// 注册 API 路由处理器到 EmbedIO WebServer
    /// </summary>
    protected void RegisterApiHandler(WebServer server)
    {
        server.OnAny(async (context) =>
        {
            var method = context.Request.HttpMethod;
            // 使用 RequestedPath 获取路径（不包含查询字符串）
            var path = context.RequestedPath;
            
            // 规范化路径：移除末尾斜杠（除非是根路径）
            if (path.Length > 1 && path.EndsWith('/'))
            {
                path = path.TrimEnd('/');
            }

            // 添加调试日志
            _logger.LogDebug("处理请求: {Method} {Path}", method, path);

            // 只处理以 API 前缀开头的路径
            var apiPrefix = _options.ApiPrefix;
            if (string.IsNullOrEmpty(apiPrefix) || !path.StartsWith(apiPrefix, StringComparison.OrdinalIgnoreCase))
            {
                // 不是 API 路径，让其他模块处理
                return;
            }

            // 创建中间件上下文
            var middlewareContext = new EmbedIOMiddlewareContext(context);
            
            // 执行中间件链
            var continueProcessing = await _middlewareManager.InvokeAllAsync(
                middlewareContext,
                async () =>
                {
                    // 最终处理器（API 处理逻辑）
                    if (middlewareContext.ResponseSent)
                    {
                        // 中间件已经处理了响应，直接返回
                        return true;
                    }
                    
                    // 尝试处理 API 请求
                    var handled = await _apiRegistry.HandleRequestAsync(method, path, context);
                    
                    if (!handled)
                    {
                        _logger.LogDebug("未找到匹配的 API 端点: {Method} {Path}", method, path);
                        context.Response.StatusCode = 404;
                        await context.SendStringAsync("Not Found", "text/plain", System.Text.Encoding.UTF8);
                    }
                    
                    return true;
                }
            );
        });
    }

    public virtual void Dispose()
    {
        if (_disposed)
            return;

        _cancellationTokenSource.Cancel();
        _webServer?.Dispose();
        _cancellationTokenSource.Dispose();
        _disposed = true;
    }
}




