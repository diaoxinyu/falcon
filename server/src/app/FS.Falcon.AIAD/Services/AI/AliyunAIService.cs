using FS.Falcon.Abstract.AI;
using FS.Falcon.Abstract.ConfigSchema;
using FS.Falcon.Abstract.MultiTenancy;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.AIAD.Services.AI;

/// <summary>
/// 阿里云AI服务实现
/// 支持：对话、文生图、图片编辑
/// </summary>
[ConfigItemAttribute("AI.Aliyun.AccessKeyId", ConfigValueType.String, "阿里云AccessKeyId", "阿里云的AccessKeyId", true, null, 0, false, true,
    groupKey: "AI.Aliyun",
    groupDisplayName: "阿里云配置",
    groupIndex: 2,
    inGroupIndex: 0,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "Aliyun")]
[ConfigItemAttribute("AI.Aliyun.AccessKeySecret", ConfigValueType.String, "阿里云AccessKeySecret", "阿里云的AccessKeySecret", true, null, 0, false, true,
    groupKey: "AI.Aliyun",
    groupDisplayName: "阿里云配置",
    groupIndex: 2,
    inGroupIndex: 1,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "Aliyun")]
[ConfigItemAttribute("AI.Aliyun.Endpoint", ConfigValueType.String, "阿里云Endpoint", "阿里云服务端点", false, "dashscope.aliyuncs.com", 0, false, true,
    groupKey: "AI.Aliyun",
    groupDisplayName: "阿里云配置",
    groupIndex: 2,
    inGroupIndex: 2,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "Aliyun")]

// 对话能力配置
[ConfigItemAttribute("AI.Aliyun.Chat.Model", ConfigValueType.String, "对话模型", "对话能力使用的模型（如：qwen-turbo、qwen-plus）", false, "qwen-turbo", 0, false, true,
    groupKey: "AI.Aliyun",
    groupDisplayName: "阿里云配置",
    groupIndex: 2,
    inGroupIndex: 3,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "Aliyun")]

// 文生图能力配置
[ConfigItemAttribute("AI.Aliyun.TextToImage.Model", ConfigValueType.String, "文生图模型", "文生图能力使用的模型（如：wanx-v1）", false, "wanx-v1", 0, false, true,
    groupKey: "AI.Aliyun",
    groupDisplayName: "阿里云配置",
    groupIndex: 2,
    inGroupIndex: 4,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "Aliyun")]

// 图片编辑能力配置
[ConfigItemAttribute("AI.Aliyun.ImageEdit.Model", ConfigValueType.String, "图片编辑模型", "图片编辑能力使用的模型（如：wanx-v1）", false, "wanx-v1", 0, false, true,
    groupKey: "AI.Aliyun",
    groupDisplayName: "阿里云配置",
    groupIndex: 2,
    inGroupIndex: 5,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "Aliyun")]
public class AliyunAIService : IAIService, INeedConfig, ISingletonDependency
{
    public string AIServiceType => "Aliyun";
    
    private readonly IConfigManager _configManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<AliyunAIService> _logger;
    private readonly HttpClient _httpClient;
    
    private AliyunConfig? _config;
    
    /// <summary>
    /// 检查是否支持指定功能
    /// 阿里云目前不支持视频生成功能
    /// </summary>
    public bool SupportsCapability(AICapability capability)
    {
        return capability switch
        {
            AICapability.Chat => true,
            AICapability.TextToImage => true,
            AICapability.ImageEdit => true,
            AICapability.TextToVideo => false, // 阿里云暂不支持视频生成
            _ => false
        };
    }
    
    public AliyunAIService(
        IConfigManager configManager,
        ICurrentTenant currentTenant,
        ILogger<AliyunAIService> logger)
    {
        _configManager = configManager;
        _currentTenant = currentTenant;
        _logger = logger;
        _httpClient = new HttpClient();
    }
    
    private async Task<AliyunConfig> GetConfigAsync()
    {
        if (_config != null)
        {
            return _config;
        }
        
        var accessKeyId = await _configManager.GetValueAsync<string>("AI.Aliyun.AccessKeyId");
        var accessKeySecret = await _configManager.GetValueAsync<string>("AI.Aliyun.AccessKeySecret");
        var endpoint = await _configManager.GetValueAsync<string>("AI.Aliyun.Endpoint") ?? "dashscope.aliyuncs.com";
        
        // 各能力的模型配置
        var chatModel = await _configManager.GetValueAsync<string>("AI.Aliyun.Chat.Model") ?? "qwen-turbo";
        var textToImageModel = await _configManager.GetValueAsync<string>("AI.Aliyun.TextToImage.Model") ?? "wanx-v1";
        var imageEditModel = await _configManager.GetValueAsync<string>("AI.Aliyun.ImageEdit.Model") ?? "wanx-v1";
        
        var defaultTemperature = await _configManager.GetValueAsync<double?>("AI.DefaultTemperature") ?? 0.7;
        var defaultMaxTokens = await _configManager.GetValueAsync<int?>("AI.DefaultMaxTokens") ?? 2000;
        
        if (string.IsNullOrEmpty(accessKeyId) || string.IsNullOrEmpty(accessKeySecret))
        {
            throw new InvalidOperationException("阿里云配置不完整，请检查配置项：AI.Aliyun.AccessKeyId, AccessKeySecret");
        }
        
        _config = new AliyunConfig
        {
            AccessKeyId = accessKeyId,
            AccessKeySecret = accessKeySecret,
            Endpoint = endpoint,
            ChatModel = chatModel,
            TextToImageModel = textToImageModel,
            ImageEditModel = imageEditModel,
            DefaultTemperature = defaultTemperature,
            DefaultMaxTokens = defaultMaxTokens
        };
        
        return _config;
    }
    
    public async Task<AIResponse> ChatAsync(
        List<AIMessage> messages, 
        AIOptions? options = null, 
        CancellationToken cancellationToken = default)
    {
        if (!SupportsCapability(AICapability.Chat))
        {
            throw new NotSupportedException("阿里云AI服务不支持对话功能");
        }
        
        var config = await GetConfigAsync();
        
        var model = options?.Model ?? config.ChatModel;
        var temperature = options?.Temperature ?? config.DefaultTemperature;
        var maxTokens = options?.MaxTokens ?? config.DefaultMaxTokens;
        
        var url = $"https://{config.Endpoint}/api/v1/services/aigc/text-generation/generation";
        
        var requestBody = new
        {
            model = model,
            input = new
            {
                messages = messages.Select(m => new
                {
                    role = m.Role,
                    content = m.Content
                })
            },
            parameters = new
            {
                temperature = temperature,
                max_tokens = maxTokens
            }
        };
        
        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        // 添加认证头（阿里云使用Bearer Token认证）
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {config.AccessKeySecret}");
        _httpClient.DefaultRequestHeaders.Add("X-DashScope-SSE", "disable");
        
        var response = await _httpClient.PostAsync(url, content, cancellationToken);
        response.EnsureSuccessStatusCode();
        
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var aliyunResponse = JsonSerializer.Deserialize<AliyunChatResponse>(responseJson);
        
        if (aliyunResponse == null || aliyunResponse.Output == null || aliyunResponse.Output.Choices == null || !aliyunResponse.Output.Choices.Any())
        {
            throw new Exception($"阿里云API调用失败: {responseJson}");
        }
        
        var choice = aliyunResponse.Output.Choices.First();
        
        return new AIResponse
        {
            Content = choice.Message?.Content ?? "",
            TokensUsed = aliyunResponse.Usage?.TotalTokens,
            Model = model,
            ResponseTime = DateTime.UtcNow
        };
    }
    
    public async Task ChatStreamAsync(
        List<AIMessage> messages, 
        AIOptions? options = null,
        Func<string, Task>? onChunk = null,
        CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync();
        
        var model = options?.Model ?? config.ChatModel;
        var temperature = options?.Temperature ?? config.DefaultTemperature;
        var maxTokens = options?.MaxTokens ?? config.DefaultMaxTokens;
        
        var url = $"https://{config.Endpoint}/api/v1/services/aigc/text-generation/generation";
        
        var requestBody = new
        {
            model = model,
            input = new
            {
                messages = messages.Select(m => new
                {
                    role = m.Role,
                    content = m.Content
                })
            },
            parameters = new
            {
                temperature = temperature,
                max_tokens = maxTokens,
                incremental_output = true
            }
        };
        
        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {config.AccessKeySecret}");
        _httpClient.DefaultRequestHeaders.Add("X-DashScope-SSE", "enable");
        
        var response = await _httpClient.PostAsync(url, content, cancellationToken);
        response.EnsureSuccessStatusCode();
        
        // 读取流式响应
        using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(responseStream, Encoding.UTF8);
        
        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
                
            // 阿里云流式响应格式：data: {"output":{"choices":[...]}}
            if (line.StartsWith("data: "))
            {
                var dataJson = line.Substring(6);
                
                if (dataJson.Trim() == "[DONE]")
                    break;
                    
                try
                {
                    var streamResponse = JsonSerializer.Deserialize<AliyunStreamResponse>(dataJson);
                    if (streamResponse?.Output?.Choices != null && streamResponse.Output.Choices.Any())
                    {
                        var choice = streamResponse.Output.Choices.First();
                        if (choice.Message?.Content != null && onChunk != null)
                        {
                            await onChunk(choice.Message.Content);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "解析流式响应失败: {DataJson}", dataJson);
                }
            }
        }
    }
    
    /// <summary>
    /// 文生图实现
    /// </summary>
    public async Task<AIImageResponse> TextToImageAsync(
        string prompt,
        AIImageOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (!SupportsCapability(AICapability.TextToImage))
        {
            throw new NotSupportedException("阿里云AI服务不支持文生图功能");
        }
        
        var config = await GetConfigAsync();
        var model = options?.Model ?? config.TextToImageModel;
        
        var url = $"https://{config.Endpoint}/api/v1/services/aigc/image-generation/generation";
        
        var requestBody = new
        {
            model = model,
            input = new
            {
                prompt = prompt
            },
            parameters = new
            {
                size = options?.Width != null && options?.Height != null 
                    ? $"{options.Width}*{options.Height}" 
                    : "1024*1024",
                n = options?.Count ?? 1,
                style = options?.Style ?? "<auto>"
            }
        };
        
        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {config.AccessKeySecret}");
        
        var response = await _httpClient.PostAsync(url, content, cancellationToken);
        response.EnsureSuccessStatusCode();
        
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var aliyunResponse = JsonSerializer.Deserialize<AliyunImageResponse>(responseJson);
        
        if (aliyunResponse == null || aliyunResponse.Output == null || !aliyunResponse.Output.Results.Any())
        {
            throw new Exception($"阿里云文生图API调用失败: {responseJson}");
        }
        
        var result = aliyunResponse.Output.Results.First();
        
        return new AIImageResponse
        {
            ImageUrl = result.Url ?? string.Empty,
            ImageData = result.ImageData,
            Model = model,
            Width = options?.Width ?? 1024,
            Height = options?.Height ?? 1024,
            ResponseTime = DateTime.UtcNow
        };
    }
    
    /// <summary>
    /// 图片编辑实现
    /// </summary>
    public async Task<AIImageResponse> EditImageAsync(
        string imageData,
        string prompt,
        AIImageEditOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (!SupportsCapability(AICapability.ImageEdit))
        {
            throw new NotSupportedException("阿里云AI服务不支持图片编辑功能");
        }
        
        var config = await GetConfigAsync();
        var model = options?.Model ?? config.ImageEditModel;
        
        var url = $"https://{config.Endpoint}/api/v1/services/aigc/image-generation/image-synthesis";
        
        var requestBody = new
        {
            model = model,
            input = new
            {
                image = imageData,
                prompt = prompt,
                mask = options?.Mask
            },
            parameters = new
            {
                size = options?.Width != null && options?.Height != null 
                    ? $"{options.Width}*{options.Height}" 
                    : "1024*1024",
                n = options?.Count ?? 1
            }
        };
        
        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {config.AccessKeySecret}");
        
        var response = await _httpClient.PostAsync(url, content, cancellationToken);
        response.EnsureSuccessStatusCode();
        
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var aliyunResponse = JsonSerializer.Deserialize<AliyunImageResponse>(responseJson);
        
        if (aliyunResponse == null || aliyunResponse.Output == null || !aliyunResponse.Output.Results.Any())
        {
            throw new Exception($"阿里云图片编辑API调用失败: {responseJson}");
        }
        
        var result = aliyunResponse.Output.Results.First();
        
        return new AIImageResponse
        {
            ImageUrl = result.Url ?? string.Empty,
            ImageData = result.ImageData,
            Model = model,
            Width = options?.Width ?? 1024,
            Height = options?.Height ?? 1024,
            ResponseTime = DateTime.UtcNow
        };
    }
    
    /// <summary>
    /// 文生视频 - 阿里云暂不支持此功能
    /// </summary>
    public async Task<AIVideoResponse> TextToVideoAsync(
        string prompt,
        string imageUrl,
        AIVideoOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("阿里云AI服务暂不支持文生视频功能");
    }
    
    private class AliyunConfig
    {
        public string AccessKeyId { get; set; } = string.Empty;
        public string AccessKeySecret { get; set; } = string.Empty;
        public string Endpoint { get; set; } = "dashscope.aliyuncs.com";
        
        // 各能力的模型配置
        public string ChatModel { get; set; } = "qwen-turbo";
        public string TextToImageModel { get; set; } = "wanx-v1";
        public string ImageEditModel { get; set; } = "wanx-v1";
        
        public double DefaultTemperature { get; set; } = 0.7;
        public int DefaultMaxTokens { get; set; } = 2000;
    }
    
    private class AliyunChatResponse
    {
        [JsonPropertyName("output")]
        public AliyunOutput? Output { get; set; }
        
        [JsonPropertyName("usage")]
        public AliyunUsage? Usage { get; set; }
    }
    
    private class AliyunOutput
    {
        [JsonPropertyName("choices")]
        public List<AliyunChoice>? Choices { get; set; }
    }
    
    private class AliyunChoice
    {
        [JsonPropertyName("message")]
        public AliyunMessage? Message { get; set; }
    }
    
    private class AliyunMessage
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }
    
    private class AliyunUsage
    {
        [JsonPropertyName("total_tokens")]
        public int? TotalTokens { get; set; }
    }
    
    private class AliyunStreamResponse
    {
        [JsonPropertyName("output")]
        public AliyunOutput? Output { get; set; }
    }
    
    // 图片响应相关的私有类
    private class AliyunImageResponse
    {
        [JsonPropertyName("output")]
        public AliyunImageOutput? Output { get; set; }
    }
    
    private class AliyunImageOutput
    {
        [JsonPropertyName("results")]
        public List<AliyunImageResult> Results { get; set; } = new();
    }
    
    private class AliyunImageResult
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }
        
        [JsonPropertyName("image_data")]
        public string? ImageData { get; set; }
    }
}

