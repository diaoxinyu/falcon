using System.Threading;

namespace FS.Falcon.Core.Web;

/// <summary>
/// 当前请求体的缓冲存储（AsyncLocal），用于在中间件提前读取请求体后供 WebApiRegistry 绑定 [FromBody] 时使用。
/// 解决流式等场景下请求体流已被消费导致无法反序列化的问题。
/// </summary>
public static class RequestBodyBuffer
{
    private static readonly AsyncLocal<string?> _body = new();

    /// <summary>
    /// 设置当前请求体内容（由中间件在管道最前读取并设置）。
    /// </summary>
    public static void Set(string? value) => _body.Value = value;

    /// <summary>
    /// 获取当前请求体内容；未设置时返回 null。
    /// </summary>
    public static string? Get() => _body.Value;

    /// <summary>
    /// 请求处理完成后由中间件调用，避免泄漏到后续请求。
    /// </summary>
    public static void Clear() => _body.Value = null;
}
