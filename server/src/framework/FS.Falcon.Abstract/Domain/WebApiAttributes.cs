using System;

namespace FS.Falcon.Abstract.Domain;

/// <summary>
/// API 路由特性 - 标记在类上，定义 API 的基础路由
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class ApiRouteAttribute : Attribute
{
    /// <summary>
    /// 路由路径（例如：/user, /order）
    /// </summary>
    public string Route { get; }

    public ApiRouteAttribute(string route)
    {
        Route = route;
    }
}

/// <summary>
/// HTTP 方法特性 - 标记在方法上，定义 HTTP 方法和路由
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public class HttpGetAttribute : HttpMethodAttribute
{
    public HttpGetAttribute(string? route = null) : base("GET", route) { }
}

[AttributeUsage(AttributeTargets.Method)]
public class HttpPostAttribute : HttpMethodAttribute
{
    public HttpPostAttribute(string? route = null) : base("POST", route) { }
}

[AttributeUsage(AttributeTargets.Method)]
public class HttpPutAttribute : HttpMethodAttribute
{
    public HttpPutAttribute(string? route = null) : base("PUT", route) { }
}

[AttributeUsage(AttributeTargets.Method)]
public class HttpDeleteAttribute : HttpMethodAttribute
{
    public HttpDeleteAttribute(string? route = null) : base("DELETE", route) { }
}

[AttributeUsage(AttributeTargets.Method)]
public class HttpPatchAttribute : HttpMethodAttribute
{
    public HttpPatchAttribute(string? route = null) : base("PATCH", route) { }
}

/// <summary>
/// HTTP 方法特性基类
/// </summary>
public abstract class HttpMethodAttribute : Attribute
{
    public string Method { get; }
    public string? Route { get; }

    protected HttpMethodAttribute(string method, string? route = null)
    {
        Method = method;
        Route = route;
    }
}

/// <summary>
/// 从请求体获取参数
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public class FromBodyAttribute : Attribute
{
}

/// <summary>
/// 从查询字符串获取参数
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public class FromQueryAttribute : Attribute
{
}

/// <summary>
/// 从路由获取参数
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public class FromRouteAttribute : Attribute
{
}

/// <summary>
/// 标记公开 API（不需要认证的 API）
/// 插件可以使用此特性标记公开路径，系统会自动配置到认证中间件
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class PublicApiAttribute : Attribute
{
    /// <summary>
    /// 公开路径列表（相对于 /api 前缀）
    /// </summary>
    public string[] Paths { get; }
    
    /// <summary>
    /// 是否使用前缀匹配（true: StartsWith, false: 精确匹配）
    /// </summary>
    public bool UsePrefixMatching { get; set; } = true;
    
    public PublicApiAttribute(params string[] paths)
    {
        Paths = paths ?? throw new ArgumentNullException(nameof(paths));
    }
}

