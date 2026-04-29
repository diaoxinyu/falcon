using FS.Falcon.Abstract.Domain;

namespace FS.Falcon.Core.Web;

/// <summary>
/// 在管道最前将 POST/PUT/PATCH 的请求体读入 <see cref="RequestBodyBuffer"/>，
/// 确保后续 API 绑定 [FromBody] 时能拿到 body（避免被流式响应等场景提前消费）。
/// </summary>
[MiddlewareOrder(50)] // 早于 JWT(100)、租户(150)，保证先读 body
public class RequestBodyBufferMiddleware : IWebMiddleware
{
    public async Task<bool> InvokeAsync(IWebMiddlewareContext context, Func<Task<bool>> next)
    {
        var method = context.HttpMethod?.ToUpperInvariant();
        if (method is "POST" or "PUT" or "PATCH")
        {
            try
            {
                var body = await context.ReadRequestBodyAsync();
                RequestBodyBuffer.Set(body ?? string.Empty);
            }
            catch
            {
                RequestBodyBuffer.Set(string.Empty);
            }
        }

        try
        {
            return await next();
        }
        finally
        {
            RequestBodyBuffer.Clear();
        }
    }
}
