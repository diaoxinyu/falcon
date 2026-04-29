using FS.Falcon.Abstract.AI;
using FS.Falcon.Abstract.ConfigSchema;
using FS.Falcon.Abstract.MultiTenancy;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Volo.Abp.DependencyInjection;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Reflection;

namespace FS.Falcon.AIAD.Services.AI;

/// <summary>
/// 百度千帆AI服务实现
/// 支持：对话、文生图、图片编辑
/// </summary>
[ConfigItemAttribute("AI.BaiduQianfan.ApiKey", ConfigValueType.String, "百度千帆API Key", "百度千帆的API Key", true, null, 0, false, true,
    groupKey: "AI.BaiduQianfan",
    groupDisplayName: "百度千帆配置",
    groupIndex: 2,
    inGroupIndex: 0,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "BaiduQianfan")]
[ConfigItemAttribute("AI.BaiduQianfan.AppId", ConfigValueType.String, "百度千帆AppId", "千帆应用ID（可选）", false, null, 0, false, true,
    groupKey: "AI.BaiduQianfan",
    groupDisplayName: "百度千帆配置",
    groupIndex: 2,
    inGroupIndex: 1,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "BaiduQianfan")]

// 对话能力配置
[ConfigItemAttribute("AI.BaiduQianfan.Chat.Model", "对话模型", ConfigValueType.Enum,
    new[] { 
        "0:ERNIE-5.0-Thinking-Preview:ERNIE-5.0-Thinking-Preview",
        "1:DeepSeek-V3.2-Think:DeepSeek-V3.2-Think",
        "2:ERNIE-4.5-21B-A3B-Thinking:ERNIE-4.5-21B-A3B-Thinking",
        "3:ERNIE-4.5-Turbo-128K-Preview:ERNIE-4.5-Turbo-128K-Preview",
        "4:ERNIE-X1-Turbo-32K-Preview:ERNIE-X1-Turbo-32K-Preview",
        "5:ERNIE-X1.1-Preview:ERNIE-X1.1-Preview",
        "6:DeepSeek-V3.2:DeepSeek-V3.2",
        "7:Kimi-K2-Instruct:Kimi-K2-Instruct",
        "8:Meta-Llama-3-8B:Meta-Llama-3-8B",
        "9:GPT-OSS-120B:GPT-OSS-120B"
    },
    "ERNIE-5.0-Thinking-Preview",
    "对话能力使用的模型",
    false,
    true,
    groupKey: "AI.BaiduQianfan",
    groupDisplayName: "百度千帆配置",
    groupIndex: 2,
    inGroupIndex: 3,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "BaiduQianfan")]

// 文生图能力配置
[ConfigItemAttribute("AI.BaiduQianfan.TextToImage.Model", "文生图模型", ConfigValueType.Enum,
    new[] { 
        "0:MuseSteamer-Air-Image:MuseSteamer-Air-Image",
        "1:ERNIE-iRAG:ERNIE-iRAG",
        "2:Qwen-Image:Qwen-Image",
        "3:FLUX.1-schnell:FLUX.1-schnell"
    },
    "MuseSteamer-Air-Image",
    "文生图能力使用的模型",
    false,
    true,
    groupKey: "AI.BaiduQianfan",
    groupDisplayName: "百度千帆配置",
    groupIndex: 2,
    inGroupIndex: 4,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "BaiduQianfan")]

// 图片编辑能力配置
[ConfigItemAttribute("AI.BaiduQianfan.ImageEdit.Model", "图片编辑模型", ConfigValueType.Enum,
    new[] { 
        "0:ERNIE-iRAG-Edit:ERNIE-iRAG-Edit",
        "1:Qwen-Image-Edit:Qwen-Image-Edit"
    },
    "ERNIE-iRAG-Edit",
    "图片编辑能力使用的模型",
    false,
    true,
    groupKey: "AI.BaiduQianfan",
    groupDisplayName: "百度千帆配置",
    groupIndex: 2,
    inGroupIndex: 5,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "BaiduQianfan")]

// 视频生成能力配置
[ConfigItemAttribute("AI.BaiduQianfan.TextToVideo.Model", "视频生成模型", ConfigValueType.Enum,
    new[] { 
        "0:musesteamer-2.0-turbo-i2v:musesteamer-2.0-turbo-i2v (图生视频)",
        "1:musesteamer-2.0-turbo-i2v-audio:musesteamer-2.0-turbo-i2v-audio (图生视频-有声)",
        "2:musesteamer-2.0-pro-i2v:musesteamer-2.0-pro-i2v (图生视频-专业)",
        "3:musesteamer-2.0-lite-i2v:musesteamer-2.0-lite-i2v (图生视频-轻量)",
        "4:musesteamer-2.0-turbo-i2v-effect:musesteamer-2.0-turbo-i2v-effect (视频特效)"
    },
    "musesteamer-2.0-turbo-i2v",
    "视频生成能力使用的模型",
    false,
    true,
    groupKey: "AI.BaiduQianfan",
    groupDisplayName: "百度千帆配置",
    groupIndex: 2,
    inGroupIndex: 6,
    ConditionalGroupKey = "AI.ServiceType",
    ConditionalGroupValues = "BaiduQianfan")]
public class BaiduQianfanAIService : IAIService, INeedConfig, ISingletonDependency
{
    public string AIServiceType => "BaiduQianfan";
    
    private readonly IConfigManager _configManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<BaiduQianfanAIService> _logger;
    private readonly HttpClient _httpClient;
    
    // 移除永久缓存，改为每次从 ConfigManager 读取（支持配置热重载）
    private ChatClient? _chatClient;
    private string? _currentModel;
    private string? _cachedApiKey; // 用于检测 API Key 是否变更
    
    /// <summary>
    /// 检查是否支持指定功能
    /// 百度千帆支持所有四个功能
    /// </summary>
    public bool SupportsCapability(AICapability capability)
    {
        return capability switch
        {
            AICapability.Chat => true,
            AICapability.TextToImage => true,
            AICapability.ImageEdit => true,
            AICapability.TextToVideo => true,
            _ => false
        };
    }
    
    public BaiduQianfanAIService(
        IConfigManager configManager,
        ICurrentTenant currentTenant,
        ILogger<BaiduQianfanAIService> logger)
    {
        _configManager = configManager;
        _currentTenant = currentTenant;
        _logger = logger;
        // 设置 HttpClient 超时为 5 分钟（文生图等操作可能需要较长时间）
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5)
        };
    }
    
    /// <summary>
    /// 获取配置（每次从 ConfigManager 重新读取，支持配置热重载）
    /// ConfigManager 已经有自己的缓存机制，性能影响不大
    /// </summary>
    private async Task<BaiduQianfanConfig> GetConfigAsync()
    {
        var apiKey = await _configManager.GetValueAsync<string>("AI.BaiduQianfan.ApiKey");
        var appId = await _configManager.GetValueAsync<string>("AI.BaiduQianfan.AppId");
        
        // 各能力的模型配置
        var chatModel = await _configManager.GetValueAsync<string>("AI.BaiduQianfan.Chat.Model") ?? "ERNIE-5.0-Thinking-Preview";
        var textToImageModel = await _configManager.GetValueAsync<string>("AI.BaiduQianfan.TextToImage.Model") ?? "MuseSteamer-Air-Image";
        var imageEditModel = await _configManager.GetValueAsync<string>("AI.BaiduQianfan.ImageEdit.Model") ?? "ERNIE-iRAG-Edit";
        // 文生视频模型：根据文档，当前查询任务列表接口支持的模型为 musesteamer-2.0-* 系列
        // 这里默认使用 musesteamer-2.0-turbo-i2v，如果配置中未显式指定
        var textToVideoModel = await _configManager.GetValueAsync<string>("AI.BaiduQianfan.TextToVideo.Model") ?? "musesteamer-2.0-turbo-i2v";
        
        var defaultTemperature = await _configManager.GetValueAsync<double?>("AI.DefaultTemperature") ?? 0.7;
        var defaultMaxTokens = await _configManager.GetValueAsync<int?>("AI.DefaultMaxTokens") ?? 2000;
        
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new InvalidOperationException("百度千帆配置不完整，请检查配置项：AI.BaiduQianfan.ApiKey");
        }
        
        return new BaiduQianfanConfig
        {
            ApiKey = apiKey,
            AppId = appId,
            ChatModel = chatModel,
            TextToImageModel = textToImageModel,
            ImageEditModel = imageEditModel,
            TextToVideoModel = textToVideoModel,
            DefaultTemperature = defaultTemperature,
            DefaultMaxTokens = defaultMaxTokens
        };
    }
    
    /// <summary>
    /// 格式化 API Key（添加 bce-v3/ALTAK- 前缀，如果还没有的话）
    /// </summary>
    private string FormatApiKey(string apiKey)
    {
        if (string.IsNullOrEmpty(apiKey))
        {
            return apiKey;
        }
        
        // 如果已经包含 bce-v3/ALTAK- 前缀，直接返回
        if (apiKey.StartsWith("bce-v3/ALTAK-", StringComparison.OrdinalIgnoreCase))
        {
            return apiKey;
        }
        
        // 否则添加前缀
        return $"bce-v3/ALTAK-{apiKey}";
    }
    
    /// <summary>
    /// 将模型名称转换为百度千帆 V2 API 要求的格式（小写，单词间用连字符）
    /// </summary>
    private string FormatModelName(string modelName)
    {
        if (string.IsNullOrEmpty(modelName))
        {
            return modelName;
        }
        
        // 将模型名称转换为小写，并替换下划线和空格为连字符
        return modelName.ToLowerInvariant()
            .Replace("_", "-")
            .Replace(" ", "-");
    }
    
    /// <summary>
    /// 获取或创建 OpenAI ChatClient
    /// 如果 API Key 或模型改变，重新创建客户端以支持配置热重载
    /// </summary>
    private async Task<ChatClient> GetChatClientAsync(string model)
    {
        var config = await GetConfigAsync();
        var formattedApiKey = FormatApiKey(config.ApiKey);
        
        // 如果 API Key 或模型改变，或客户端未创建，重新创建
        if (_chatClient == null || _currentModel != model || _cachedApiKey != formattedApiKey)
        {
            // 格式化模型名称（转换为小写）
            var formattedModel = FormatModelName(model);
            
            // 创建自定义 HttpClient，设置 5 分钟超时（文生图等操作可能需要较长时间）
            var httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(5)
            };
            
            // 配置 OpenAI SDK 使用百度千帆的端点
            OpenAIClientOptions options = new OpenAIClientOptions
            {
                Endpoint = new Uri("https://qianfan.baidubce.com/v2/"),
                Transport = new HttpClientPipelineTransport(httpClient)
            };
            
            // 创建 ChatClient，使用格式化后的 ApiKey 作为 credential
            _chatClient = new ChatClient(
                model: formattedModel,
                credential: new ApiKeyCredential(formattedApiKey),
                options: options
            );
            
            _currentModel = model;
            _cachedApiKey = formattedApiKey;
            
            _logger.LogInformation("成功创建百度千帆 OpenAI ChatClient，原始模型: {OriginalModel}, 格式化模型: {FormattedModel}", model, formattedModel);
        }
        
        return _chatClient;
    }
    
    
    public async Task<AIResponse> ChatAsync(
        List<AIMessage> messages, 
        AIOptions? options = null, 
        CancellationToken cancellationToken = default)
    {
        if (!SupportsCapability(AICapability.Chat))
        {
            throw new NotSupportedException("百度千帆AI服务不支持对话功能");
        }
        
        var config = await GetConfigAsync();
        var model = options?.Model ?? config.ChatModel;
        var temperature = options?.Temperature ?? config.DefaultTemperature;
        var maxTokens = options?.MaxTokens ?? config.DefaultMaxTokens;

        try
        {
            // 首次请求
            var response = await CompleteChatOnceAsync(model, messages, temperature, maxTokens);
            if (!string.IsNullOrWhiteSpace(response.Content))
            {
                return response;
            }

            // 某些“Thinking/Think”模型在 OpenAI 兼容层可能返回空 content（但响应本身不为空）。
            // 这里做一次模型兜底重试，降低前端“AI 未返回有效内容”的概率。
            var fallbackModel = GetChatFallbackModel(model);
            if (!string.IsNullOrWhiteSpace(fallbackModel) && !fallbackModel.Equals(model, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning(
                    "百度千帆 ChatAsync 返回空 content，尝试 fallback 模型重试: model={Model} -> fallbackModel={FallbackModel}",
                    model,
                    fallbackModel);

                var fallbackResponse = await CompleteChatOnceAsync(fallbackModel, messages, temperature, maxTokens);
                if (!string.IsNullOrWhiteSpace(fallbackResponse.Content))
                {
                    return fallbackResponse;
                }
            }

            throw new InvalidOperationException($"百度千帆模型返回空内容，请尝试切换对话模型（当前：{model}）");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "调用百度千帆 ChatAsync 时发生异常");
            throw;
        }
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
        
        // 使用 OpenAI SDK 流式接口
        try
        {
            if (onChunk == null)
            {
                // 无回调时不进行流式枚举，直接走非流式即可
                await ChatAsync(messages, options, cancellationToken);
                return;
            }

            var chatClient = await GetChatClientAsync(model);
            
            // 将 AIMessage 列表转换为 ChatMessage 列表
            var chatMessages = messages.Select<AIMessage, ChatMessage>(m => 
            {
                return m.Role.ToLower() switch
                {
                    "system" => new SystemChatMessage(m.Content),
                    "assistant" => new AssistantChatMessage(m.Content),
                    "user" => new UserChatMessage(m.Content),
                    _ => new UserChatMessage(m.Content) // 默认为用户消息
                };
            }).ToList();
            
            if (chatMessages.Count == 0)
            {
                throw new ArgumentException("消息列表不能为空");
            }
            
            // 创建 ChatCompletionOptions 以传递 temperature 和 maxTokens
            var chatOptions = new ChatCompletionOptions
            {
                Temperature = (float?)temperature,
                MaxOutputTokenCount = maxTokens
            };
            
            // 调用流式接口
            CollectionResult<StreamingChatCompletionUpdate> completionUpdates = 
                chatClient.CompleteChatStreaming(chatMessages, chatOptions);

            var anyChunk = false;
            foreach (StreamingChatCompletionUpdate completionUpdate in completionUpdates)
            {
                if (completionUpdate.ContentUpdate == null || completionUpdate.ContentUpdate.Count == 0)
                {
                    continue;
                }

                // 注意：部分服务端可能一次返回多个 content part
                foreach (var part in completionUpdate.ContentUpdate)
                {
                    var text = part?.Text;
                    if (string.IsNullOrEmpty(text))
                    {
                        continue;
                    }

                    anyChunk = true;
                    await onChunk(text);
                }
            }

            // 如果整个流式过程中没有任何 chunk，自动回退为一次性输出（避免前端看到空流）
            if (!anyChunk)
            {
                _logger.LogWarning("百度千帆 ChatStreamAsync 未返回任何 chunk，自动回退到 ChatAsync：model={Model}", model);
                var fallback = await ChatAsync(messages, options, cancellationToken);
                if (!string.IsNullOrWhiteSpace(fallback.Content))
                {
                    await onChunk(fallback.Content);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "调用百度千帆流式API时发生异常");
            throw;
        }
    }

    private async Task<AIResponse> CompleteChatOnceAsync(
        string model,
        List<AIMessage> messages,
        double? temperature,
        int? maxTokens)
    {
        var chatClient = await GetChatClientAsync(model);

        // 将 AIMessage 列表转换为 ChatMessage 列表
        var chatMessages = messages.Select<AIMessage, ChatMessage>(m =>
        {
            return m.Role.ToLower() switch
            {
                "system" => new SystemChatMessage(m.Content),
                "assistant" => new AssistantChatMessage(m.Content),
                "user" => new UserChatMessage(m.Content),
                _ => new UserChatMessage(m.Content)
            };
        }).ToList();

        if (chatMessages.Count == 0)
        {
            throw new ArgumentException("消息列表不能为空");
        }

        var chatOptions = new ChatCompletionOptions
        {
            Temperature = (float?)temperature,
            MaxOutputTokenCount = maxTokens
        };

        ChatCompletion completion = chatClient.CompleteChat(chatMessages, chatOptions);
        if (completion == null)
        {
            throw new Exception("百度千帆API返回空响应（completion 为 null）");
        }

        var content = ExtractText(completion.Content)?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(content))
        {
            var partTypes = completion.Content == null
                ? "(null)"
                : string.Join(", ", completion.Content.Select(p => p?.GetType().Name ?? "null"));

            _logger.LogWarning(
                "百度千帆 ChatCompletion content 为空: model={Model}, partCount={PartCount}, partTypes={PartTypes}",
                model,
                completion.Content?.Count ?? 0,
                partTypes);
        }

        return new AIResponse
        {
            Content = content,
            TokensUsed = completion.Usage != null
                ? (completion.Usage.InputTokenCount + completion.Usage.OutputTokenCount)
                : null,
            Model = model,
            ResponseTime = DateTime.UtcNow
        };
    }

    private static string ExtractText(IReadOnlyList<ChatMessageContentPart>? parts)
    {
        if (parts == null || parts.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(capacity: 1024);
        foreach (var part in parts)
        {
            if (part == null)
            {
                continue;
            }

            // 标准文本内容
            if (!string.IsNullOrWhiteSpace(part.Text))
            {
                sb.Append(part.Text);
                continue;
            }

            // 兼容：部分 provider 可能通过其他字段返回内容（避免 SDK 映射差异导致空字符串）
            var fallbackText = TryGetStringLikeProperty(part, "content", "reasoning", "message", "value", "output");
            if (!string.IsNullOrWhiteSpace(fallbackText))
            {
                sb.Append(fallbackText);
            }
        }

        return sb.ToString();
    }

    private static string? TryGetStringLikeProperty(object obj, params string[] propertyNames)
    {
        var t = obj.GetType();
        foreach (var name in propertyNames)
        {
            var prop = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop == null)
            {
                continue;
            }

            if (prop.PropertyType == typeof(string))
            {
                var val = prop.GetValue(obj) as string;
                if (!string.IsNullOrWhiteSpace(val))
                {
                    return val;
                }
            }
        }

        return null;
    }

    private static string? GetChatFallbackModel(string model)
    {
        if (string.IsNullOrWhiteSpace(model))
        {
            return null;
        }

        // DeepSeek Think -> non-Think
        if (model.Contains("DeepSeek", StringComparison.OrdinalIgnoreCase) &&
            model.Contains("Think", StringComparison.OrdinalIgnoreCase))
        {
            return "DeepSeek-V3.2";
        }

        // ERNIE Thinking -> Turbo（更偏输出）
        if (model.Contains("ERNIE", StringComparison.OrdinalIgnoreCase) &&
            model.Contains("Thinking", StringComparison.OrdinalIgnoreCase))
        {
            return "ERNIE-4.5-Turbo-128K-Preview";
        }

        return null;
    }
    
    /// <summary>
    /// 文生图实现 - 使用直接 HTTP 请求调用百度千帆 API
    /// </summary>
    public async Task<AIImageResponse> TextToImageAsync(
        string prompt,
        AIImageOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (!SupportsCapability(AICapability.TextToImage))
        {
            throw new NotSupportedException("百度千帆AI服务不支持文生图功能");
        }
        
        var config = await GetConfigAsync();
        var originalModel = options?.Model ?? config.TextToImageModel;
        
        // 格式化模型名称（转换为小写，替换下划线和空格为连字符）
        var formattedModel = FormatModelName(originalModel);
        
        // 根据模型构建端点 URL（从 curl 示例看，端点可能包含模型名称的一部分）
        // 例如：musesteamer-air-image -> /v2/musesteamer/images/generations
        var endpoint = GetTextToImageEndpoint(formattedModel);
        var url = $"https://qianfan.baidubce.com{endpoint}";
        
        // 解析图片尺寸
        int width = options?.Width ?? 1024;
        int height = options?.Height ?? 1024;
        string sizeStr = $"{width}x{height}";
        
        // 构建请求体
        var requestBody = new
        {
            model = formattedModel,
            prompt = prompt,
            size = sizeStr,
            n = options?.Count ?? 1,
            prompt_extend = true // 默认启用提示词扩展
        };
        
        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = content
        };
        
        // 格式化 API Key 并作为 Bearer token
        var formattedApiKey = FormatApiKey(config.ApiKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", formattedApiKey);
        
        // 如果配置了 AppId，添加到请求头
        if (!string.IsNullOrEmpty(config.AppId))
        {
            request.Headers.Add("appid", config.AppId);
        }
        
        _logger.LogInformation("调用百度千帆文生图API，模型: {Model}, 尺寸: {Size}, URL: {Url}", 
            originalModel, sizeStr, url);
        
        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var baiduResponse = JsonSerializer.Deserialize<BaiduImageResponse>(responseJson);
            
            if (baiduResponse == null || baiduResponse.Data == null || !baiduResponse.Data.Any())
            {
                throw new Exception($"百度千帆文生图API返回空响应: {responseJson}");
            }
            
            var imageResult = baiduResponse.Data.First();
            
            return new AIImageResponse
            {
                ImageUrl = imageResult.Url ?? string.Empty,
                ImageData = imageResult.B64Json,
                Model = originalModel, // 返回原始模型名称
                Width = width,
                Height = height,
                ResponseTime = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "调用百度千帆文生图API时发生异常，模型: {Model}", originalModel);
            throw;
        }
    }
    
    /// <summary>
    /// 根据模型名称获取文生图 API 端点
    /// </summary>
    private string GetTextToImageEndpoint(string formattedModel)
    {
        // 根据模型名称确定端点路径
        // 从 curl 示例看：musesteamer-air-image -> /v2/musesteamer/images/generations
        if (formattedModel.StartsWith("musesteamer"))
        {
            return "/v2/musesteamer/images/generations";
        }
        // 其他模型可能需要不同的端点，可以根据实际情况添加
        // 默认使用统一的端点（如果百度提供的话）
        return "/v2/images/generations";
    }
    
    /// <summary>
    /// 图片编辑实现 - 根据百度千帆 API 文档实现
    /// </summary>
    public async Task<AIImageResponse> EditImageAsync(
        string imageData,
        string prompt,
        AIImageEditOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (!SupportsCapability(AICapability.ImageEdit))
        {
            throw new NotSupportedException("百度千帆AI服务不支持图片编辑功能");
        }
        
        var config = await GetConfigAsync();
        var originalModel = options?.Model ?? config.ImageEditModel;
        
        // 格式化模型名称（转换为小写，替换下划线和空格为连字符）
        var formattedModel = FormatModelName(originalModel);
        
        // 根据 curl 示例，API 端点为 /v2/images/edits
        var url = "https://qianfan.baidubce.com/v2/images/edits";
        
        // 根据 curl 示例构建请求体
        var requestBody = new Dictionary<string, object>
        {
            ["model"] = formattedModel,
            ["prompt"] = prompt,
            ["feature"] = options?.Feature ?? "variation",  // 默认使用 variation
            ["n"] = options?.Count ?? 1,
            ["guidance"] = options?.Guidance ?? 4,  // 默认值为 4
            ["prompt_extend"] = options?.PromptExtend ?? true  // 默认启用提示词扩展
        };
        
        // 图片数据作为 base64 编码字符串传递（根据 API 要求）
        requestBody["image"] = imageData;
        
        // 添加可选参数
        if (options?.Mask != null)
        {
            requestBody["mask"] = options.Mask;
        }
        
        if (options?.Width != null && options?.Height != null)
        {
            requestBody["size"] = $"{options.Width}x{options.Height}";
        }
        
        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = content
        };
        
        // 格式化 API Key 并作为 Bearer token
        var formattedApiKey = FormatApiKey(config.ApiKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", formattedApiKey);
        
        // 如果配置了 AppId，添加到请求头
        if (!string.IsNullOrEmpty(config.AppId))
        {
            request.Headers.Add("appid", config.AppId);
        }
        
        _logger.LogInformation("调用百度千帆图片编辑API，模型: {OriginalModel} ({FormattedModel}), 提示词: {Prompt}", 
            originalModel, formattedModel, prompt);
        
        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var baiduResponse = JsonSerializer.Deserialize<BaiduImageResponse>(responseJson);
            
            if (baiduResponse == null || baiduResponse.Data == null || !baiduResponse.Data.Any())
            {
                throw new Exception($"百度千帆图片编辑API返回空响应: {responseJson}");
            }
            
            var imageResult = baiduResponse.Data.First();
            
            return new AIImageResponse
            {
                ImageUrl = imageResult.Url ?? string.Empty,
                ImageData = imageResult.B64Json,
                Model = originalModel, // 返回原始模型名称
                Width = options?.Width ?? 1024,
                Height = options?.Height ?? 1024,
                ResponseTime = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "调用百度千帆图片编辑API时发生异常，模型: {Model}", originalModel);
            throw;
        }
    }
    
    /// <summary>
    /// 文生视频 - 根据文本和图片生成视频
    /// </summary>
    public async Task<AIVideoResponse> TextToVideoAsync(
        string prompt,
        string imageUrl,
        AIVideoOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (!SupportsCapability(AICapability.TextToVideo))
        {
            throw new NotSupportedException("百度千帆AI服务不支持文生视频功能");
        }
        
        var config = await GetConfigAsync();
        var model = options?.Model ?? config.TextToVideoModel;
        
        var url = "https://qianfan.baidubce.com/video/generations";
        
        // 构建请求体（根据文档）
        var content = new List<object>();
        
        // 添加文本内容（可选）
        if (!string.IsNullOrEmpty(prompt))
        {
            content.Add(new
            {
                type = "text",
                text = prompt
            });
        }
        
        // 添加图片内容（必填）
        content.Add(new
        {
            type = "image_url",
            image_url = new
            {
                url = imageUrl
            }
        });
        
        var requestBody = new Dictionary<string, object>
        {
            { "model", model },
            { "content", content },
            { "duration", options?.Duration ?? 5 },
            { "watermark", options?.Watermark ?? false }
        };
        
        // 添加模型特定参数（如果有）
        if (options?.ModelParameters != null && options.ModelParameters.Count > 0)
        {
            requestBody["model_parameters"] = options.ModelParameters;
        }
        
        var json = JsonSerializer.Serialize(requestBody);
        var httpContent = new StringContent(json, Encoding.UTF8, "application/json");
        
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = httpContent
        };
        
        // 格式化 API Key 并作为 Bearer token
        var formattedApiKey = FormatApiKey(config.ApiKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", formattedApiKey);
        
        if (!string.IsNullOrEmpty(config.AppId))
        {
            request.Headers.Add("appid", config.AppId);
        }
        
        _logger.LogInformation("调用百度千帆文生视频API，模型: {Model}, URL: {Url}", model, url);
        
        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("百度千帆文生视频API调用失败，状态码: {StatusCode}, 响应: {Response}", 
                    response.StatusCode, responseJson);
                throw new Exception($"百度千帆文生视频API调用失败: {response.StatusCode} - {responseJson}");
            }
            
            _logger.LogInformation("百度千帆文生视频API响应: {Response}", responseJson);
            
            var baiduResponse = JsonSerializer.Deserialize<BaiduVideoResponse>(responseJson);
            
            if (baiduResponse == null)
            {
                throw new Exception($"百度千帆文生视频API返回空响应: {responseJson}");
            }
            
            // 百度千帆API返回格式可能是：
            // 1. 直接返回视频URL: {"data": {"video_url": "...", "task_id": "..."}}
            // 2. 返回任务ID（异步任务）: {"id": "...", "task_id": "..."}
            
            string? videoUrl = null;
            string? taskId = null;
            
            // 检查是否有data字段（直接返回视频URL的情况）
            if (baiduResponse.Data != null)
            {
                videoUrl = baiduResponse.Data.VideoUrl;
                taskId = baiduResponse.Data.TaskId;
            }
            
            // 如果没有video_url，检查是否有task_id（异步任务的情况）
            if (string.IsNullOrEmpty(videoUrl))
            {
                taskId = baiduResponse.TaskId ?? baiduResponse.Data?.TaskId;
                
                if (!string.IsNullOrEmpty(taskId))
                {
                    // 这是异步任务，需要轮询获取结果
                    // 根据文档，需要调用查询任务状态的API
                    _logger.LogInformation("百度千帆文生视频API返回task_id，等待15秒后开始轮询任务状态: {TaskId}", taskId);
                    
                    // 等待15秒后再开始轮询，避免任务还未开始处理就查询，同时降低API调用频率
                    await Task.Delay(TimeSpan.FromSeconds(15), cancellationToken);
                    
                    _logger.LogInformation("开始轮询视频生成任务状态: {TaskId}", taskId);
                    
                    // 轮询获取视频URL（最多等待10分钟，每15秒查询一次）
                    videoUrl = await PollVideoTaskAsync(taskId, config, cancellationToken);
                    
                    if (string.IsNullOrEmpty(videoUrl))
                    {
                        throw new Exception($"视频生成任务超时或失败，任务ID: {taskId}");
                    }
                }
                else
                {
                    throw new Exception($"百度千帆文生视频API返回无效响应: {responseJson}");
                }
            }
            
            return new AIVideoResponse
            {
                VideoUrl = videoUrl,
                Model = model,
                TaskId = taskId,
                Duration = options?.Duration ?? 5,
                ResponseTime = DateTime.UtcNow
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "调用百度千帆文生视频API时发生HTTP异常，模型: {Model}", model);
            throw new Exception($"调用百度千帆文生视频API失败: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "调用百度千帆文生视频API时发生异常，模型: {Model}", model);
            throw;
        }
    }
    
    /// <summary>
    /// 根据错误码获取友好的错误信息
    /// </summary>
    private string? GetErrorCodeMessage(int errorCode)
    {
        return errorCode switch
        {
            107 => "并发或QPS超出限制，请适当控制请求频率，避免失败。如需提升配额，请在控制台购买TPM/RPM配额。",
            // 可以根据需要添加更多错误码映射
            _ => null
        };
    }
    
    /// <summary>
    /// 轮询视频生成任务状态，直到获取视频URL
    /// 根据文档：GET /video/generations/list?filter.task_ids={task_id}
    /// </summary>
    private async Task<string?> PollVideoTaskAsync(
        string taskId, 
        BaiduQianfanConfig config, 
        CancellationToken cancellationToken)
    {
        // 降低轮询频率，避免触发QPS限制
        // 每15秒查询一次，最多尝试40次（10分钟）
        var maxAttempts = 40; 
        var delaySeconds = 15;
        
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            
            try
            {
                // 根据文档，使用 GET /video/generations/list?filter.task_ids={task_id} 查询任务状态
                // 注意：文档说明"多个ID间通过 & 连接"，对于单个ID，使用 filter.task_ids={task_id}
                // 同时注意：使用 filter.task_ids 时，不能同时使用 page_num 和 page_size
                // 文档说明：时间过滤参数是可选的，使用 filter.task_ids 时可以不传时间参数
                var queryParams = new List<string>
                {
                    $"filter.task_ids={Uri.EscapeDataString(taskId)}"
                };
                
                var queryString = string.Join("&", queryParams);
                var queryUrl = $"https://qianfan.baidubce.com/video/generations/list?{queryString}";
                
                _logger.LogDebug("查询任务状态URL: {Url}", queryUrl);
                
                var request = new HttpRequestMessage(HttpMethod.Get, queryUrl);
                
                // 格式化 API Key 并作为 Bearer token
                var formattedApiKey = FormatApiKey(config.ApiKey);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", formattedApiKey);
                
                if (!string.IsNullOrEmpty(config.AppId))
                {
                    request.Headers.Add("appid", config.AppId);
                }
                
                _logger.LogInformation("查询视频生成任务状态，任务ID: {TaskId}, 尝试次数: {Attempt}, URL: {Url}", 
                    taskId, attempt + 1, queryUrl);
                
                var response = await _httpClient.SendAsync(request, cancellationToken);
                var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
                
                _logger.LogInformation("查询任务状态响应，状态码: {StatusCode}, 响应: {Response}", 
                    response.StatusCode, responseJson);
                
                if (response.IsSuccessStatusCode)
                {
                    
                    var taskListResponse = JsonSerializer.Deserialize<BaiduVideoTaskListResponse>(responseJson);
                    
                    if (taskListResponse?.Items != null && taskListResponse.Items.Count > 0)
                    {
                        var task = taskListResponse.Items.FirstOrDefault(t => t.TaskId == taskId);
                        
                        if (task != null)
                        {
                            _logger.LogDebug("找到任务，任务ID: {TaskId}, 状态: {Status}, 模型: {Model}", 
                                taskId, task.Status, task.Model);
                            
                            // 检查任务状态
                            if (task.Status == "Success")
                            {
                                // 任务成功，获取视频URL
                                var videoUrl = task.Content?.VideoUrl;
                                if (!string.IsNullOrEmpty(videoUrl))
                                {
                                    _logger.LogInformation("视频生成任务完成，任务ID: {TaskId}, 视频URL: {VideoUrl}", taskId, videoUrl);
                                    return videoUrl;
                                }
                                else
                                {
                                    _logger.LogWarning("任务状态为Success但video_url为空，任务ID: {TaskId}, 响应: {Response}", 
                                        taskId, responseJson);
                                }
                            }
                            else if (task.Status == "Failure" || task.Status == "Terminated")
                            {
                                // 任务失败或已取消
                                string errorMsg = "未知错误";
                                
                                // 记录完整的任务信息用于调试
                                _logger.LogWarning("视频生成任务失败，任务ID: {TaskId}, 状态: {Status}, 模型: {Model}, 完整响应: {Response}", 
                                    taskId, task.Status, task.Model, responseJson);
                                
                                // 优先从 task_result 中提取错误信息（根据实际API响应格式）
                                if (task.TaskResult != null)
                                {
                                    var taskResult = task.TaskResult;
                                    
                                    // 构建错误信息，优先使用 detail，然后是 error_msg，最后是 error_code
                                    var errorParts = new List<string>();
                                    
                                    if (!string.IsNullOrEmpty(taskResult.Detail))
                                    {
                                        errorParts.Add(taskResult.Detail);
                                    }
                                    
                                    if (!string.IsNullOrEmpty(taskResult.ErrorMsg))
                                    {
                                        errorParts.Add(taskResult.ErrorMsg);
                                    }
                                    
                                    if (taskResult.ErrorCode.HasValue)
                                    {
                                        // 根据错误码提供更友好的错误信息
                                        var errorCodeMsg = GetErrorCodeMessage(taskResult.ErrorCode.Value);
                                        if (!string.IsNullOrEmpty(errorCodeMsg))
                                        {
                                            errorParts.Add($"错误码 {taskResult.ErrorCode.Value}: {errorCodeMsg}");
                                        }
                                        else
                                        {
                                            errorParts.Add($"错误码: {taskResult.ErrorCode.Value}");
                                        }
                                    }
                                    
                                    if (errorParts.Count > 0)
                                    {
                                        errorMsg = string.Join("; ", errorParts);
                                    }
                                    else
                                    {
                                        errorMsg = "任务执行失败";
                                    }
                                    
                                    _logger.LogDebug("从task_result提取错误信息: ErrorCode={ErrorCode}, ErrorMsg={ErrorMsg}, Detail={Detail}", 
                                        taskResult.ErrorCode, taskResult.ErrorMsg, taskResult.Detail);
                                }
                                // 如果没有 task_result，尝试从 error 字段提取（兼容旧格式）
                                else if (task.Error.HasValue)
                                {
                                    try
                                    {
                                        var jsonElement = task.Error.Value;
                                        
                                        // 记录原始错误对象
                                        _logger.LogDebug("错误对象类型: {ValueKind}, 内容: {ErrorJson}", 
                                            jsonElement.ValueKind, jsonElement.ToString());
                                        
                                        // 尝试提取错误信息
                                        if (jsonElement.ValueKind == JsonValueKind.Object)
                                        {
                                            // 尝试从常见字段提取错误信息
                                            if (jsonElement.TryGetProperty("message", out var messageProp))
                                            {
                                                errorMsg = messageProp.GetString() ?? "未知错误";
                                            }
                                            else if (jsonElement.TryGetProperty("error", out var errorProp))
                                            {
                                                errorMsg = errorProp.GetString() ?? "未知错误";
                                            }
                                            else if (jsonElement.TryGetProperty("code", out var codeProp))
                                            {
                                                var code = codeProp.GetString();
                                                if (jsonElement.TryGetProperty("msg", out var msgProp))
                                                {
                                                    errorMsg = $"{code}: {msgProp.GetString() ?? "未知错误"}";
                                                }
                                                else
                                                {
                                                    errorMsg = code ?? "未知错误";
                                                }
                                            }
                                            else
                                            {
                                                // 如果找不到特定字段，输出整个对象
                                                errorMsg = jsonElement.ToString();
                                            }
                                        }
                                        else if (jsonElement.ValueKind == JsonValueKind.String)
                                        {
                                            errorMsg = jsonElement.GetString() ?? "未知错误";
                                        }
                                        else
                                        {
                                            errorMsg = jsonElement.ToString();
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogWarning(ex, "解析错误信息失败，使用原始错误对象");
                                        errorMsg = task.Error.Value.ToString();
                                    }
                                }
                                
                                _logger.LogError("视频生成任务失败，任务ID: {TaskId}, 状态: {Status}, 错误: {Error}, 完整响应: {Response}", 
                                    taskId, task.Status, errorMsg, responseJson);
                                throw new Exception($"视频生成任务失败，状态: {task.Status}。错误信息: {errorMsg}");
                            }
                            else
                            {
                                // 任务还在处理中（Created, Queued, Running）
                                _logger.LogDebug("视频生成任务处理中，任务ID: {TaskId}, 状态: {Status}", taskId, task.Status);
                            }
                        }
                        else
                        {
                            _logger.LogWarning("未找到任务ID: {TaskId}，响应: {Response}", taskId, responseJson);
                        }
                    }
                    else
                    {
                        _logger.LogWarning("任务列表为空，任务ID: {TaskId}，响应: {Response}", taskId, responseJson);
                    }
                }
                else
                {
                    _logger.LogWarning("查询视频生成任务状态失败，状态码: {StatusCode}, 响应: {Response}", 
                        response.StatusCode, responseJson);
                }
            }
            catch (Exception ex)
            {
                // 如果是任务失败异常，直接抛出
                if (ex.Message.Contains("视频生成任务失败"))
                {
                    throw;
                }
                _logger.LogWarning(ex, "查询视频生成任务状态时发生异常，任务ID: {TaskId}", taskId);
            }
            
            // 等待指定时间后重试
            if (attempt < maxAttempts - 1)
            {
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken);
            }
        }
        
        _logger.LogError("视频生成任务轮询超时，任务ID: {TaskId}", taskId);
        throw new Exception($"视频生成任务超时，任务ID: {taskId}。请稍后通过任务列表查询结果。");
    }
    
    private class BaiduQianfanConfig
    {
        public string ApiKey { get; set; } = string.Empty;
        public string? AppId { get; set; } // 可选
        
        // 各能力的模型配置
        public string ChatModel { get; set; } = "ERNIE-5.0-Thinking-Preview";
        public string TextToImageModel { get; set; } = "MuseSteamer-Air-Image";
        public string ImageEditModel { get; set; } = "ERNIE-iRAG-Edit";
        public string TextToVideoModel { get; set; } = "musesteamer-2.0-turbo-i2v";
        
        public double DefaultTemperature { get; set; } = 0.7;
        public int DefaultMaxTokens { get; set; } = 2000;
    }
    
    // 图片相关的响应类
    private class BaiduImageResponse
    {
        [JsonPropertyName("data")]
        public List<BaiduImageData>? Data { get; set; }
    }
    
    private class BaiduImageData
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }
        
        [JsonPropertyName("b64_json")]
        public string? B64Json { get; set; }
    }
    
    // 视频相关的响应类
    // 百度千帆API可能返回两种格式：
    // 1. 直接返回视频URL: {"data": {"video_url": "...", "task_id": "..."}}
    // 2. 返回任务ID（异步任务）: {"id": "...", "task_id": "..."}
    private class BaiduVideoResponse
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }
        
        [JsonPropertyName("data")]
        public BaiduVideoData? Data { get; set; }
        
        [JsonPropertyName("task_id")]
        public string? TaskId { get; set; }
    }
    
    private class BaiduVideoData
    {
        [JsonPropertyName("video_url")]
        public string? VideoUrl { get; set; }
        
        [JsonPropertyName("task_id")]
        public string? TaskId { get; set; }
    }
    
    // 视频任务列表响应类（用于查询任务状态）
    private class BaiduVideoTaskListResponse
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }
        
        [JsonPropertyName("total")]
        public int Total { get; set; }
        
        [JsonPropertyName("items")]
        public List<BaiduVideoTaskItem>? Items { get; set; }
    }
    
    private class BaiduVideoTaskItem
    {
        [JsonPropertyName("task_id")]
        public string? TaskId { get; set; }
        
        [JsonPropertyName("model")]
        public string? Model { get; set; }
        
        [JsonPropertyName("status")]
        public string? Status { get; set; } // Created, Queued, Running, Success, Failure, Terminated
        
        [JsonPropertyName("error")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public JsonElement? Error { get; set; }
        
        [JsonPropertyName("task_result")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public BaiduVideoTaskResult? TaskResult { get; set; }
        
        [JsonPropertyName("created_at")]
        public long? CreatedAt { get; set; }
        
        [JsonPropertyName("updated_at")]
        public long? UpdatedAt { get; set; }
        
        [JsonPropertyName("content")]
        public BaiduVideoTaskContent? Content { get; set; }
        
        [JsonPropertyName("height")]
        public string? Height { get; set; }
        
        [JsonPropertyName("width")]
        public string? Width { get; set; }
    }
    
    private class BaiduVideoTaskResult
    {
        [JsonPropertyName("created_at")]
        public long? CreatedAt { get; set; }
        
        [JsonPropertyName("updated_at")]
        public long? UpdatedAt { get; set; }
        
        [JsonPropertyName("error_code")]
        public int? ErrorCode { get; set; }
        
        [JsonPropertyName("error_msg")]
        public string? ErrorMsg { get; set; }
        
        [JsonPropertyName("detail")]
        public string? Detail { get; set; }
        
        [JsonPropertyName("model")]
        public string? Model { get; set; }
    }
    
    
    private class BaiduVideoTaskContent
    {
        [JsonPropertyName("video_url")]
        public string? VideoUrl { get; set; }
        
        [JsonPropertyName("duration")]
        public int? Duration { get; set; }
    }
}
