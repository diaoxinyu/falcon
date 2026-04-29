namespace FS.Falcon.Abstract.Domain;

/// <summary>
/// Web 中间件上下文 - 封装 HTTP 请求和响应信息（不依赖 EmbedIO）
/// </summary>
public interface IWebMiddlewareContext
{
    /// <summary>
    /// HTTP 方法（GET, POST, PUT, DELETE 等）
    /// </summary>
    string HttpMethod { get; }
    
    /// <summary>
    /// 请求路径
    /// </summary>
    string Path { get; }
    
    /// <summary>
    /// 查询字符串
    /// </summary>
    string QueryString { get; }
    
    /// <summary>
    /// 获取查询参数
    /// </summary>
    string? GetQueryValue(string key);
    
    /// <summary>
    /// 获取请求头值
    /// </summary>
    string? GetHeaderValue(string name);
    
    /// <summary>
    /// 读取请求体内容
    /// </summary>
    Task<string> ReadRequestBodyAsync();
    
    /// <summary>
    /// 设置响应状态码
    /// </summary>
    void SetStatusCode(int statusCode);
    
    /// <summary>
    /// 设置响应头
    /// </summary>
    void SetHeader(string name, string value);
    
    /// <summary>
    /// 写入响应内容
    /// </summary>
    Task WriteResponseAsync(string content, string contentType = "application/json");
    
    /// <summary>
    /// 请求项字典（用于在中间件之间传递数据）
    /// </summary>
    IDictionary<string, object> Items { get; }
    
    /// <summary>
    /// 是否已发送响应
    /// </summary>
    bool ResponseSent { get; }
}

