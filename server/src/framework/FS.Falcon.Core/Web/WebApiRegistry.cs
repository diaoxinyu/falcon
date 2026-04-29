using FS.Falcon.Abstract.Domain;
using FS.Falcon.Core.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using EmbedIO;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Core.Web;

/// <summary>
/// Web API 注册器
/// 负责扫描和注册所有实现 IWebApi 的类
/// </summary>
public class WebApiRegistry : ISingletonDependency
{
    private readonly ClassFinder _classFinder;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<WebApiRegistry> _logger;
    private readonly Dictionary<string, ApiEndpointInfo> _endpoints = new();
    private readonly JsonSerializerOptions _jsonOptions;

    public WebApiRegistry(
        ClassFinder classFinder,
        IServiceProvider serviceProvider,
        ILogger<WebApiRegistry> logger)
    {
        _classFinder = classFinder;
        _serviceProvider = serviceProvider;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true, // 请求体反序列化时 conversationId 等可正确绑定
            WriteIndented = false,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
    }

    /// <summary>
    /// 扫描并注册所有 API
    /// </summary>
    public void RegisterAllApis(string apiPrefix)
    {
        var apiTypes = _classFinder.FindAllType<IWebApi>(t => !t.IsAbstract && !t.IsInterface);

        foreach (var apiType in apiTypes)
        {
            RegisterApi(apiType, apiPrefix);
        }

        _logger.LogInformation("已注册 {Count} 个 API 端点", _endpoints.Count);
    }

    /// <summary>
    /// 注册单个 API 类
    /// </summary>
    private void RegisterApi(Type apiType, string apiPrefix)
    {
        // 获取类级别的路由
        var classRouteAttr = apiType.GetCustomAttribute<ApiRouteAttribute>();
        var baseRoute = classRouteAttr?.Route ?? string.Empty;

        // 获取所有标记了 HTTP 方法特性的方法
        var methods = apiType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any());

        foreach (var method in methods)
        {
            var httpAttrs = method.GetCustomAttributes<HttpMethodAttribute>();
            foreach (var httpAttr in httpAttrs)
            {
                var methodRoute = httpAttr.Route ?? method.Name;
                var fullRoute = CombineRoute(apiPrefix, baseRoute, methodRoute);

                var endpointInfo = new ApiEndpointInfo
                {
                    ApiType = apiType,
                    Method = method,
                    HttpMethod = httpAttr.Method,
                    Route = fullRoute,
                    RoutePattern = BuildRoutePattern(fullRoute)
                };

                var key = $"{httpAttr.Method}:{fullRoute}";
                _endpoints[key] = endpointInfo;

                _logger.LogDebug("注册 API: {Method} {Route} -> {ApiType}.{MethodName}",
                    httpAttr.Method, fullRoute, apiType.Name, method.Name);
            }
        }
    }

    /// <summary>
    /// 组合路由路径
    /// 如果方法路由以 / 开头，则忽略类级别路由（绝对路径）
    /// </summary>
    private string CombineRoute(string prefix, string baseRoute, string methodRoute)
    {
        var parts = new List<string> { prefix.TrimEnd('/') };

        // 如果方法路由以 / 开头，表示绝对路径，忽略类级别路由
        if (!string.IsNullOrEmpty(methodRoute) && methodRoute.StartsWith('/'))
        {
            // 绝对路径：只使用 prefix 和 methodRoute
            parts.Add(methodRoute.TrimStart('/'));
        }
        else
        {
            // 相对路径：组合 prefix、baseRoute 和 methodRoute
            if (!string.IsNullOrEmpty(baseRoute))
                parts.Add(baseRoute.Trim('/'));

            if (!string.IsNullOrEmpty(methodRoute))
                parts.Add(methodRoute.Trim('/'));
        }

        var route = string.Join("/", parts.Where(p => !string.IsNullOrEmpty(p)));
        // 确保返回的路径以 / 开头
        return route.StartsWith('/') ? route : "/" + route;
    }

    /// <summary>
    /// 构建路由模式（用于匹配带参数的路径）
    /// </summary>
    private string BuildRoutePattern(string route)
    {
        // 规范化路由：移除前导和尾随斜杠，然后重新添加前导斜杠
        route = route.Trim('/');
        
        // 将路由分割为部分，处理路由参数
        var pattern = new StringBuilder();
        var parts = route.Split('/');
        
        // 确保模式以 / 开头，因为实际请求路径总是以 / 开头
        pattern.Append('/');
        
        foreach (var part in parts)
        {
            if (string.IsNullOrEmpty(part))
                continue;
                
            if (pattern.Length > 1) // 如果已经有内容（不只是 /），添加分隔符
                pattern.Append('/');
                
            // 检查是否是路由参数 {param}
            if (part.StartsWith("{") && part.EndsWith("}"))
            {
                pattern.Append("([^/]+)");
            }
            else
            {
                // 转义普通路径段
                pattern.Append(Regex.Escape(part));
            }
        }
        
        return "^" + pattern.ToString() + "$";
    }

    /// <summary>
    /// 处理 HTTP 请求
    /// </summary>
    public async Task<bool> HandleRequestAsync(string method, string path, EmbedIO.IHttpContext context)
    {
        // 规范化 HTTP 方法（转大写，确保匹配）
        var normalizedMethod = method.ToUpperInvariant();
        
        // 先尝试精确匹配
        var exactKey = $"{normalizedMethod}:{path}";
        if (_endpoints.TryGetValue(exactKey, out var endpoint))
        {
            return await InvokeEndpointAsync(endpoint, path, context);
        }

        // 尝试路由模式匹配（支持路由参数）
        foreach (var kvp in _endpoints)
        {
            if (!kvp.Key.StartsWith($"{normalizedMethod}:", StringComparison.OrdinalIgnoreCase))
                continue;

            var endpointInfo = kvp.Value;
            var match = Regex.Match(path, endpointInfo.RoutePattern);
            if (match.Success)
            {
                return await InvokeEndpointAsync(endpointInfo, path, context, match);
            }
        }

        return false; // 未找到对应的端点
    }

    /// <summary>
    /// 调用 API 端点
    /// </summary>
    private async Task<bool> InvokeEndpointAsync(
        ApiEndpointInfo endpoint,
        string path,
        EmbedIO.IHttpContext context,
        Match? routeMatch = null)
    {
        try
        {
            // 从 DI 容器获取 API 实例
            var apiInstance = _serviceProvider.GetRequiredService(endpoint.ApiType);

            // 准备方法参数
            var parameters = await PrepareParametersAsync(endpoint.Method, context, endpoint.Route, routeMatch);

            // 调用方法
            var result = endpoint.Method.Invoke(apiInstance, parameters);

            // 处理返回值
            if (result is Task task)
            {
                await task;
                var resultProperty = task.GetType().GetProperty("Result");
                if (resultProperty != null)
                {
                    result = resultProperty.GetValue(task);
                }
                else
                {
                    result = null;
                }
            }

            // 某些端点（例如 SSE / 手动写入 OutputStream）会自行写响应头与响应体。
            // 这类端点执行完毕后，如果我们再按“普通 JSON API”调用 SendResponseAsync，
            // 会触发 InvalidOperationException（响应头已发送）并产生误导性 warning。
            if (IsManualResponse(endpoint, context))
            {
                return true;
            }

            // 返回响应
            // 如果 SendResponseAsync 成功，响应已经发送
            // 如果它抛出异常，我们需要捕获并尝试发送错误响应
            try
            {
                await SendResponseAsync(context, result);
                return true;
            }
            catch (Exception sendEx)
            {
                // 发送响应时发生异常，尝试发送错误响应
                _logger.LogError(sendEx, "发送响应失败: {Method} {Path}", endpoint.HttpMethod, path);
                await SendErrorResponseAsync(context, sendEx);
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理 API 请求失败: {Method} {Path}", endpoint.HttpMethod, path);
            await SendErrorResponseAsync(context, ex);
            return true; // 已处理，返回 true
        }
    }

    private static bool IsManualResponse(ApiEndpointInfo endpoint, EmbedIO.IHttpContext context)
    {
        // SSE：端点会自行写入输出流
        var contentType = context.Response.ContentType ?? string.Empty;
        if (contentType.StartsWith("text/event-stream", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // 如果方法显式接收 IHttpContext 且返回 void/Task（非 Task<T>），通常表示自行处理响应
        var hasContextParam = endpoint.Method.GetParameters()
            .Any(p => p.ParameterType == typeof(EmbedIO.IHttpContext));

        if (!hasContextParam)
        {
            return false;
        }

        return endpoint.Method.ReturnType == typeof(void) || endpoint.Method.ReturnType == typeof(Task);
    }

    /// <summary>
    /// 准备方法参数
    /// </summary>
    private async Task<object?[]> PrepareParametersAsync(
        MethodInfo method,
        EmbedIO.IHttpContext context,
        string route,
        Match? routeMatch)
    {
        var parameters = method.GetParameters();
        var args = new object?[parameters.Length];

        // 提取路由参数名
        var routeParamNames = new List<string>();
        var routeParamMatches = Regex.Matches(route, @"\{([^}]+)\}");
        foreach (Match match in routeParamMatches)
        {
            routeParamNames.Add(match.Groups[1].Value);
        }

        for (int i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];
            var paramType = param.ParameterType;

            // 检查是否有 FromBody, FromQuery, FromRoute 特性
            var fromBody = param.GetCustomAttribute<FromBodyAttribute>() != null;
            var fromQuery = param.GetCustomAttribute<FromQueryAttribute>() != null;
            var fromRoute = param.GetCustomAttribute<FromRouteAttribute>() != null;

            if (fromBody)
            {
                // 优先使用中间件预读的请求体（避免流式等场景下 InputStream 已被消费）
                string bodyText = RequestBodyBuffer.Get() ?? string.Empty;
                if (string.IsNullOrEmpty(bodyText))
                {
                    try
                    {
                        using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                        bodyText = await reader.ReadToEndAsync();
                    }
                    catch
                    {
                        bodyText = string.Empty;
                    }
                }
                
                if (!string.IsNullOrEmpty(bodyText))
                {
                    try
                    {
                        args[i] = JsonSerializer.Deserialize(bodyText, paramType, _jsonOptions);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "反序列化请求体失败: {BodyText}", bodyText);
                        args[i] = paramType.IsValueType ? Activator.CreateInstance(paramType) : null;
                    }
                }
                else
                {
                    args[i] = paramType.IsValueType ? Activator.CreateInstance(paramType) : null;
                }
            }
            else if (fromRoute || routeParamNames.Contains(param.Name, StringComparer.OrdinalIgnoreCase))
            {
                // 从路由参数读取
                if (routeMatch != null && routeMatch.Success)
                {
                    var paramIndex = routeParamNames.FindIndex(name => 
                        name.Equals(param.Name, StringComparison.OrdinalIgnoreCase));
                    // Groups[0] 是整个匹配，Groups[1] 是第一个捕获组
                    if (paramIndex >= 0 && paramIndex + 1 < routeMatch.Groups.Count)
                    {
                        var routeValue = routeMatch.Groups[paramIndex + 1].Value;
                        args[i] = ConvertValue(routeValue, paramType);
                    }
                    else
                    {
                        args[i] = paramType.IsValueType ? Activator.CreateInstance(paramType) : null;
                    }
                }
                else
                {
                    args[i] = paramType.IsValueType ? Activator.CreateInstance(paramType) : null;
                }
            }
            else if (fromQuery)
            {
                // 从查询字符串读取
                var queryValue = context.Request.QueryString[param.Name];
                args[i] = ConvertValue(queryValue, paramType);
            }
            else if (paramType == typeof(IHttpContext))
            {
                // 直接注入 HttpContext
                args[i] = context;
            }
            else
            {
                // 默认尝试从查询字符串读取
                var queryValue = context.Request.QueryString[param.Name];
                args[i] = ConvertValue(queryValue, paramType);
            }
        }

        return args;
    }

    /// <summary>
    /// 转换值类型
    /// </summary>
    private object? ConvertValue(string? value, Type targetType)
    {
        if (string.IsNullOrEmpty(value))
        {
            if (targetType.IsValueType)
            {
                var underlyingType = Nullable.GetUnderlyingType(targetType);
                if (underlyingType != null)
                    return null;
                return Activator.CreateInstance(targetType);
            }
            return null;
        }

        if (targetType == typeof(string))
            return value;

        var underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;

        // Guid 需要显式解析（Convert.ChangeType 不支持从 string 转 Guid）
        if (underlying == typeof(Guid))
        {
            if (Guid.TryParse(value, out var guid))
                return guid;
            return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;
        }

        if (underlying.IsEnum)
        {
            try
            {
                return Enum.Parse(underlying, value, true);
            }
            catch
            {
                return Activator.CreateInstance(targetType);
            }
        }

        try
        {
            return Convert.ChangeType(value, underlying);
        }
        catch
        {
            return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;
        }
    }

    /// <summary>
    /// 发送响应
    /// </summary>
    private async Task SendResponseAsync(EmbedIO.IHttpContext context, object? result)
    {
        try
        {
            // 尝试设置状态码和响应头
            // 如果响应头已经发送，这里会抛出 InvalidOperationException
            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json; charset=utf-8";

            if (result != null)
            {
                var json = JsonSerializer.Serialize(result, _jsonOptions);
                await context.SendStringAsync(json, "application/json", Encoding.UTF8);
            }
            else
            {
                await context.SendStringAsync("{}", "application/json", Encoding.UTF8);
            }
        }
        catch (InvalidOperationException)
        {
            // 响应头已经发送，无法再修改
            // 这种情况通常发生在：
            // 1. 中间件已经发送了响应
            // 2. 之前已经尝试发送过响应
            // 此时只能记录警告，无法再发送响应
            _logger.LogWarning("无法发送响应，响应头已发送");
            // 不重新抛出异常，避免导致双重异常处理
        }
    }

    /// <summary>
    /// 发送错误响应
    /// </summary>
    private async Task SendErrorResponseAsync(EmbedIO.IHttpContext context, Exception ex)
    {
        try
        {
            // 根据异常类型设置合适的HTTP状态码
            int statusCode = 500;
            if (ex is UnauthorizedAccessException)
            {
                statusCode = 401;
            }
            else if (ex is System.Security.SecurityException)
            {
                statusCode = 403; // 禁止访问
            }
            else if (ex is System.IO.FileNotFoundException || ex is System.Collections.Generic.KeyNotFoundException)
            {
                statusCode = 404; // 未找到
            }
            // ArgumentException 和 InvalidOperationException 也返回 500
            // 其他所有异常默认返回 500

            // 尝试设置状态码和响应头
            // 如果响应头已经发送，这里会抛出 InvalidOperationException
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json; charset=utf-8";

            var errorResponse = new
            {
                error = ex.Message
                // 不暴露堆栈信息，确保生产环境安全
            };

            var json = JsonSerializer.Serialize(errorResponse, _jsonOptions);
            await context.SendStringAsync(json, "application/json", Encoding.UTF8);
        }
        catch (InvalidOperationException)
        {
            // 响应头已经发送，无法再修改
            // 这种情况通常发生在：
            // 1. 在 SendResponseAsync 中已经发送了响应，但随后发生了异常
            // 2. 中间件已经发送了响应
            // 此时只能记录错误，无法再发送错误响应
            _logger.LogWarning("无法发送错误响应，响应头已发送: {Exception}", ex.Message);
        }
    }

    /// <summary>
    /// API 端点信息
    /// </summary>
    private class ApiEndpointInfo
    {
        public Type ApiType { get; set; } = null!;
        public MethodInfo Method { get; set; } = null!;
        public string HttpMethod { get; set; } = null!;
        public string Route { get; set; } = null!;
        public string RoutePattern { get; set; } = null!;
    }
}

