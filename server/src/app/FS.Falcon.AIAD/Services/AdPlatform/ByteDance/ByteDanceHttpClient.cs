using FS.Falcon.Abstract.AdPlatform;
using FS.Falcon.AIAD.Models.ByteDance;
using FS.Falcon.AIAD.Models.ByteDance.Responses;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Services.AdPlatform.ByteDance;

/// <summary>
/// 巨量引擎HTTP客户端封装
/// </summary>
public class ByteDanceHttpClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ByteDanceHttpClient> _logger;
    private readonly ByteDanceConfig _config;
    
    public ByteDanceHttpClient(
        HttpClient httpClient,
        ILogger<ByteDanceHttpClient> logger,
        ByteDanceConfig config)
    {
        _httpClient = httpClient;
        _logger = logger;
        _config = config;
    }
    
    /// <summary>
    /// 创建HTTP请求
    /// </summary>
    public async Task<HttpRequestMessage> CreateRequestAsync(
        HttpMethod method,
        string endpoint,
        AdPlatformAuth auth,
        object? body = null)
    {
        var url = $"{_config.ApiBaseUrl.TrimEnd('/')}/{endpoint.TrimStart('/')}";
        
        var request = new HttpRequestMessage(method, url);
        
        // 添加 Access-Token 请求头
        AddAccessTokenHeader(request, auth);
        
        // 对于 POST 请求，即使 body 为空，也需要设置 Content-Type
        if (method == HttpMethod.Post)
        {
            if (body != null)
            {
                var json = JsonSerializer.Serialize(body, new JsonSerializerOptions
                {
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                });
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }
            else
            {
                request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            }
        }
        else if (body != null)
        {
            // GET 请求的 body（巨量引擎API要求GET请求也通过body传递参数）
            var json = JsonSerializer.Serialize(body, new JsonSerializerOptions
            {
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        }
        
        return request;
    }
    
    /// <summary>
    /// 执行HTTP请求
    /// </summary>
    public async Task<T> ExecuteRequestAsync<T>(
        HttpRequestMessage request,
        CancellationToken cancellationToken,
        bool isOAuthResponse = false)
    {
        try
        {
            var apiType = isOAuthResponse ? "OAuth接口" : "API";
            _logger.LogInformation("巨量引擎{ApiType}请求: {Method} {Url}", apiType, request.Method, request.RequestUri);
            
            // 如果有请求体，记录它（但不消耗流）
            if (request.Content != null)
            {
                var contentBytes = await request.Content.ReadAsByteArrayAsync(cancellationToken);
                var requestBody = Encoding.UTF8.GetString(contentBytes);
                _logger.LogInformation("请求体: {RequestBody}", requestBody);
                // 重新创建 Content
                request.Content = new ByteArrayContent(contentBytes);
                request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
            }
            
            // 记录 Access-Token
            LogAccessTokenIfPresent(request);
            
            // 发送请求
            var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            
            _logger.LogInformation("巨量引擎{ApiType}响应，状态码: {StatusCode}, 响应长度: {Length}", 
                apiType, response.StatusCode, responseContent.Length);
            
            // 检查HTTP状态码
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("巨量引擎{ApiType}请求失败，状态码: {StatusCode}, URL: {Url}, 响应: {Response}",
                    apiType, response.StatusCode, request.RequestUri, responseContent);
                throw new HttpRequestException($"巨量引擎{apiType}请求失败: {response.StatusCode}");
            }
            
            // 根据响应类型反序列化
            if (isOAuthResponse)
            {
                var result = JsonSerializer.Deserialize<T>(responseContent);
                if (result == null)
                {
                    throw new Exception("OAuth接口响应解析失败：响应为空");
                }
                return result;
            }
            else
            {
                var result = JsonSerializer.Deserialize<ByteDanceApiResponse<T>>(responseContent);
                
                if (result?.Code != 0)
                {
                    _logger.LogError("========== 巨量引擎API返回错误 ==========");
                    _logger.LogError("Code: {Code}, Message: {Message}", result?.Code ?? -1, result?.Message ?? "未知错误");
                    _logger.LogError("完整响应: {Response}", responseContent);
                    _logger.LogError("请求URL: {Url}", request.RequestUri);
                    _logger.LogError("请求方法: {Method}", request.Method);
                    
                    // 记录请求体（如果存在）
                    if (request.Content != null)
                    {
                        try
                        {
                            var requestBodyBytes = await request.Content.ReadAsByteArrayAsync(cancellationToken);
                            var requestBody = Encoding.UTF8.GetString(requestBodyBytes);
                            _logger.LogError("请求体: {RequestBody}", requestBody);
                            // 重新创建 Content 以便后续使用
                            request.Content = new ByteArrayContent(requestBodyBytes);
                            request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "无法读取请求体用于日志记录");
                        }
                    }
                    
                    // 记录 Access-Token 信息
                    LogAccessTokenIfPresent(request);
                    
                    throw new Exception($"巨量引擎API返回错误: Code={result?.Code ?? -1}, Message={result?.Message ?? "未知错误"}");
                }
                
                return result.Data!;
            }
        }
        catch (Exception ex)
        {
            var apiType = isOAuthResponse ? "OAuth接口" : "API";
            _logger.LogError(ex, "调用巨量引擎{ApiType}时发生异常，URL: {Url}", apiType, request.RequestUri);
            throw;
        }
    }
    
    /// <summary>
    /// 执行OAuth接口请求
    /// </summary>
    public async Task<T> ExecuteOAuthRequestAsync<T>(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        return await ExecuteRequestAsync<T>(request, cancellationToken, isOAuthResponse: true);
    }
    
    /// <summary>
    /// 添加 Access-Token 请求头
    /// </summary>
    private void AddAccessTokenHeader(HttpRequestMessage request, AdPlatformAuth auth)
    {
        if (!string.IsNullOrEmpty(auth.AccessToken))
        {
            request.Headers.Add("Access-Token", auth.AccessToken);
        }
    }
    
    /// <summary>
    /// 记录 Access-Token（统一方法）
    /// </summary>
    private void LogAccessTokenIfPresent(HttpRequestMessage request)
    {
        if (request.Headers.Contains("Access-Token"))
        {
            var token = request.Headers.GetValues("Access-Token").FirstOrDefault();
            if (!string.IsNullOrEmpty(token))
            {
                var tokenPrefix = token.Length > 10 ? token.Substring(0, 10) : token;
                _logger.LogInformation("Access-Token: {TokenPrefix}...", tokenPrefix);
            }
            else
            {
                _logger.LogInformation("Access-Token: null");
            }
        }
    }
}

/// <summary>
/// 巨量引擎配置
/// </summary>
public class ByteDanceConfig
{
    public string AppId { get; set; } = string.Empty;
    public string AppSecret { get; set; } = string.Empty;
    public string ApiBaseUrl { get; set; } = ByteDanceConstants.ApiBaseUrl;
}

