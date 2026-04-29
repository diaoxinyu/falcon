using FS.Falcon.Abstract.Domain;
using System.Text;

namespace FS.Falcon.Core.Web;

/// <summary>
/// EmbedIO 中间件上下文适配器 - 将 EmbedIO 的 IHttpContext 适配为 IWebMiddlewareContext
/// </summary>
internal class EmbedIOMiddlewareContext : IWebMiddlewareContext
{
    private readonly EmbedIO.IHttpContext _context;
    private readonly Dictionary<string, object> _items = new();
    private bool _responseSent = false;
    
    public EmbedIOMiddlewareContext(EmbedIO.IHttpContext context)
    {
        _context = context;
    }
    
    public string HttpMethod => _context.Request.HttpMethod;
    public string Path => _context.RequestedPath;
    public string QueryString => _context.Request.QueryString?.ToString() ?? string.Empty;
    public IDictionary<string, object> Items => _items;
    public bool ResponseSent => _responseSent;
    
    public string? GetQueryValue(string key) => _context.Request.QueryString?[key];
    
    public string? GetHeaderValue(string name) => _context.Request.Headers[name];
    
    public async Task<string> ReadRequestBodyAsync()
    {
        using var reader = new StreamReader(_context.Request.InputStream, Encoding.UTF8);
        return await reader.ReadToEndAsync();
    }
    
    public void SetStatusCode(int statusCode) => _context.Response.StatusCode = statusCode;
    
    public void SetHeader(string name, string value) => _context.Response.Headers.Add(name, value);
    
    public async Task WriteResponseAsync(string content, string contentType = "application/json")
    {
        _context.Response.ContentType = contentType;
        var bytes = Encoding.UTF8.GetBytes(content);
        await _context.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
        await _context.Response.OutputStream.FlushAsync();
        _responseSent = true;
    }
}

