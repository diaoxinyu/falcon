namespace FS.Falcon.Core.Web;


/// <summary>
/// Web 服务器配置选项
/// </summary>
public class WebServerOptions
{
    /// <summary>
    /// 监听地址（默认：http://localhost:9696）
    /// </summary>
    public string Url { get; set; } = "http://localhost:9696";
    
    /// <summary>
    /// 静态文件根目录（默认：wwwroot）
    /// </summary>
    public string StaticFilesRoot { get; set; } = "wwwroot";
    
    /// <summary>
    /// API 路由前缀（默认：/api）
    /// </summary>
    public string ApiPrefix { get; set; } = "/api";
    
    /// <summary>
    /// WebSocket 路由前缀（默认：/ws）
    /// </summary>
    public string WebSocketPrefix { get; set; } = "/ws";
    
    /// <summary>
    /// 是否启用 CORS
    /// </summary>
    public bool EnableCors { get; set; } = true;
    
    /// <summary>
    /// CORS 允许的来源（默认：*，允许所有来源）
    /// </summary>
    public string[] CorsOrigins { get; set; } = { "*" };
}

