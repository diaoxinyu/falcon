using FS.Falcon.Abstract.AI;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.EntityOperaters;
using FS.Falcon.AIAD.Services.AI;
using FS.Falcon.AIAD.Services.Storage;
using Microsoft.Extensions.Logging;
using System.Net.Http;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 文生图API
/// </summary>
[ApiRoute("/ai/text-to-image")]
public class TextToImageApi : IWebApi
{
    private readonly AIManager _aiManager;
    private readonly IDbEntityOperater<AIConversation> _conversationOperater;
    private readonly IDbEntityOperater<AIConversationMessage> _messageOperater;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<TextToImageApi> _logger;
    private readonly StorageManager _storageManager;
    private readonly HttpClient _httpClient;
    
    public TextToImageApi(
        AIManager aiManager,
        IDbEntityOperater<AIConversation> conversationOperater,
        IDbEntityOperater<AIConversationMessage> messageOperater,
        ICurrentUser currentUser,
        ILogger<TextToImageApi> logger,
        StorageManager storageManager)
    {
        _aiManager = aiManager;
        _conversationOperater = conversationOperater;
        _messageOperater = messageOperater;
        _currentUser = currentUser;
        _logger = logger;
        _storageManager = storageManager;
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5)
        };
    }
    
    /// <summary>
    /// 将AI平台返回的图片上传到七牛云
    /// </summary>
    private async Task<string?> UploadImageToQiniuAsync(AIImageResponse response)
    {
        if (string.IsNullOrEmpty(response.ImageUrl) && string.IsNullOrEmpty(response.ImageData))
        {
            return null;
        }
        
        try
        {
            byte[] imageData;
            string contentType = "image/png";
            
            // 如果已经有base64数据，直接使用
            if (!string.IsNullOrEmpty(response.ImageData))
            {
                // 移除 data:image/png;base64, 前缀（如果存在）
                var base64Data = response.ImageData;
                if (base64Data.Contains(","))
                {
                    var parts = base64Data.Split(',');
                    if (parts.Length > 1)
                    {
                        // 提取content type
                        var mimePart = parts[0];
                        if (mimePart.Contains("image/"))
                        {
                            contentType = mimePart.Replace("data:", "").Replace(";base64", "").Trim();
                        }
                        base64Data = parts[1];
                    }
                }
                imageData = Convert.FromBase64String(base64Data);
            }
            // 否则从URL下载图片
            else if (!string.IsNullOrEmpty(response.ImageUrl))
            {
                _logger.LogInformation("下载AI平台图片: {Url}", response.ImageUrl);
                
                // 验证URL格式
                if (!Uri.TryCreate(response.ImageUrl, UriKind.Absolute, out var uri))
                {
                    throw new ArgumentException("无效的图片URL格式");
                }
                
                // 只允许HTTP和HTTPS协议
                if (uri.Scheme != "http" && uri.Scheme != "https")
                {
                    throw new ArgumentException("只支持HTTP和HTTPS协议的URL");
                }
                
                // 下载图片
                var httpResponse = await _httpClient.GetAsync(uri);
                httpResponse.EnsureSuccessStatusCode();
                
                // 读取图片数据
                imageData = await httpResponse.Content.ReadAsByteArrayAsync();
                
                // 获取Content-Type
                contentType = httpResponse.Content.Headers.ContentType?.MediaType ?? "image/png";
            }
            else
            {
                return null;
            }
            
            // 验证文件大小（最大10MB）
            const long maxSize = 10 * 1024 * 1024;
            if (imageData.Length > maxSize)
            {
                throw new ArgumentException($"图片大小不能超过 {maxSize / 1024 / 1024}MB");
            }
            
            // 生成文件名
            var extension = contentType.Split('/').LastOrDefault() ?? "png";
            var fileName = $"ai-generated-{DateTime.UtcNow:yyyyMMddHHmmss}.{extension}";
            
            // 从配置创建存储服务实例并上传到七牛云
            var storageService = await _storageManager.CreateFromConfigAsync();
            var qiniuImageUrl = await storageService.UploadAsync(imageData, fileName, contentType);
            
            _logger.LogInformation("图片已上传到七牛云: {Url}", qiniuImageUrl);
            return qiniuImageUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "上传图片到七牛云失败");
            return null;
        }
    }
    
    /// <summary>
    /// POST /api/ai/text-to-image - 文生图（使用完整对话上下文）
    /// </summary>
    [HttpPost("")]
    public async Task<object> TextToImage([FromBody] TextToImageRequest request)
    {
        var aiService = await _aiManager.CreateFromConfigAsync();
        
        var options = new AIImageOptions
        {
            Width = request.Width,
            Height = request.Height,
            Count = request.Count,
            Model = request.Model,
            Style = request.Style,
            Quality = request.Quality
        };
        
        // 若有 conversationId，加载对话历史并拼入提示词，使文生图使用完整对话上下文
        var promptForAi = request.Prompt;
        if (request.ConversationId.HasValue && _currentUser.IsSet)
        {
            try
            {
                var conversation = await _conversationOperater.GetByIdAsync(request.ConversationId.Value);
                if (conversation != null && conversation.CreatedBy == _currentUser.AccountId)
                {
                    var historyMessages = await _messageOperater.QueryAsync(
                        "ConversationId = @ConversationId AND MessageType = 'Text' ORDER BY CreatedAt ASC",
                        new Dictionary<string, object> { ["ConversationId"] = request.ConversationId.Value });
                    if (historyMessages != null && historyMessages.Any())
                    {
                        var contextLines = historyMessages
                            .Select(m => (m.Role == "user" ? "用户" : "助手") + ": " + (m.Content ?? "").Trim())
                            .Where(s => s.Length > 0);
                        if (contextLines.Any())
                        {
                            var context = string.Join("\n", contextLines);
                            promptForAi = "对话上下文：\n" + context + "\n\n本次文生图描述：" + request.Prompt;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "加载对话上下文失败，仅使用当前描述");
            }
        }
        
        var response = await aiService.TextToImageAsync(promptForAi, options);
        
        // 将图片上传到七牛云（如果提供了conversationId需要保存）
        string? qiniuImageUrl = null;
        if (request.ConversationId.HasValue && _currentUser.IsSet)
        {
            qiniuImageUrl = await UploadImageToQiniuAsync(response);
        }
        
        // 如果提供了 conversationId，保存消息到数据库
        if (request.ConversationId.HasValue && _currentUser.IsSet)
        {
            try
            {
                var conversation = await _conversationOperater.GetByIdAsync(request.ConversationId.Value);
                if (conversation != null && conversation.CreatedBy == _currentUser.AccountId)
                {
                    // 保存用户消息（文生图请求）
                    await _messageOperater.InsertAsync(new AIConversationMessage
                    {
                        ConversationId = request.ConversationId.Value,
                        Role = "user",
                        Content = request.Prompt,
                        MessageType = "TextToImage"
                    });
                    
                    // 保存AI回复（生成的图片）- 使用七牛云的链接，如果上传失败则使用原始URL
                    await _messageOperater.InsertAsync(new AIConversationMessage
                    {
                        ConversationId = request.ConversationId.Value,
                        Role = "assistant",
                        Content = "已根据您的描述生成图片",
                        MessageType = "TextToImage",
                        ImageUrl = qiniuImageUrl ?? response.ImageUrl, // 优先使用七牛云链接
                        Model = response.Model
                    });
                    
                    // 更新会话时间
                    conversation.LastMessageAt = DateTime.UtcNow;
                    conversation.UpdatedAt = DateTime.UtcNow;
                    
                    // 如果标题还是"新对话"，自动生成标题
                    if (string.IsNullOrEmpty(conversation.Title) || conversation.Title == "新对话")
                    {
                        var title = request.Prompt.Length > 30 
                            ? request.Prompt.Substring(0, 30) + "..." 
                            : request.Prompt;
                        conversation.Title = $"文生图: {title}";
                    }
                    
                    await _conversationOperater.UpdateAsync(conversation);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "保存文生图对话消息失败，但继续返回响应");
            }
        }
        
        // 返回响应：如果已上传到七牛云，返回七牛云的URL；否则返回原始URL
        return new
        {
            imageUrl = qiniuImageUrl ?? response.ImageUrl,
            imageData = response.ImageData,
            model = response.Model,
            width = response.Width,
            height = response.Height,
            responseTime = response.ResponseTime
        };
    }
}

/// <summary>
/// 文生图请求
/// </summary>
public class TextToImageRequest
{
    /// <summary>
    /// 文本提示词
    /// </summary>
    public string Prompt { get; set; } = string.Empty;
    
    /// <summary>
    /// 图片宽度
    /// </summary>
    public int? Width { get; set; }
    
    /// <summary>
    /// 图片高度
    /// </summary>
    public int? Height { get; set; }
    
    /// <summary>
    /// 生成数量
    /// </summary>
    public int? Count { get; set; }
    
    /// <summary>
    /// 模型名称（可选，使用配置的默认模型）
    /// </summary>
    public string? Model { get; set; }
    
    /// <summary>
    /// 风格
    /// </summary>
    public string? Style { get; set; }
    
    /// <summary>
    /// 质量
    /// </summary>
    public string? Quality { get; set; }
    
    /// <summary>
    /// 对话会话ID（如果提供，会自动保存消息）
    /// </summary>
    public int? ConversationId { get; set; }
}
