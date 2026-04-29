using FS.Falcon.Abstract.AI;
using FS.Falcon.Abstract.Auth;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.Services;
using FS.Falcon.AIAD.Services.AI;
using FS.Falcon.AIAD.Services.Storage;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 文生视频 API
/// </summary>
[ApiRoute("/ai/text-to-video")]
public class TextToVideoApi : IWebApi
{
    private readonly AIManager _aiManager;
    private readonly IDbEntityOperater<AIConversation> _conversationOperater;
    private readonly IDbEntityOperater<AIConversationMessage> _messageOperater;
    private readonly ICurrentUser _currentUser;
    private readonly StorageManager _storageManager;
    private readonly ILogger<TextToVideoApi> _logger;
    
    public TextToVideoApi(
        AIManager aiManager,
        IDbEntityOperater<AIConversation> conversationOperater,
        IDbEntityOperater<AIConversationMessage> messageOperater,
        ICurrentUser currentUser,
        StorageManager storageManager,
        ILogger<TextToVideoApi> logger)
    {
        _aiManager = aiManager;
        _conversationOperater = conversationOperater;
        _messageOperater = messageOperater;
        _currentUser = currentUser;
        _storageManager = storageManager;
        _logger = logger;
    }
    
    /// <summary>
    /// POST /api/ai/text-to-video - 文生视频
    /// </summary>
    [HttpPost("")]
    public async Task<object> TextToVideo([FromBody] TextToVideoRequest request)
    {
        // 从配置创建AI服务实例
        var aiService = await _aiManager.CreateFromConfigAsync();
        
        var options = new AIVideoOptions
        {
            Model = request.Model,
            Duration = request.Duration,
            Watermark = request.Watermark,
            ModelParameters = request.ModelParameters
        };
        
        var response = await aiService.TextToVideoAsync(
            request.Prompt ?? string.Empty,
            request.ImageUrl,
            options);
        
        // 将视频上传到七牛云（如果提供了conversationId需要保存）
        string? qiniuVideoUrl = null;
        if (request.ConversationId.HasValue && _currentUser.IsSet)
        {
            qiniuVideoUrl = await UploadVideoToQiniuAsync(response);
        }
        
        // 如果提供了 conversationId，保存消息到数据库
        if (request.ConversationId.HasValue && _currentUser.IsSet)
        {
            try
            {
                // 保存用户消息
                var userMessage = new AIConversationMessage
                {
                    ConversationId = request.ConversationId.Value,
                    Role = "user",
                    Content = $"生成视频: {request.Prompt}",
                    CreatedAt = DateTime.UtcNow
                };
                await _messageOperater.InsertAsync(userMessage);
                
                // 保存助手消息
                var assistantMessage = new AIConversationMessage
                {
                    ConversationId = request.ConversationId.Value,
                    Role = "assistant",
                    Content = $"已生成视频",
                    CreatedAt = DateTime.UtcNow
                };
                await _messageOperater.InsertAsync(assistantMessage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "保存对话消息失败");
            }
        }
        
        return new
        {
            videoUrl = qiniuVideoUrl ?? response.VideoUrl,
            originalVideoUrl = response.VideoUrl,
            model = response.Model,
            duration = response.Duration,
            taskId = response.TaskId
        };
    }
    
    /// <summary>
    /// 将视频上传到七牛云
    /// </summary>
    private async Task<string?> UploadVideoToQiniuAsync(AIVideoResponse response)
    {
        try
        {
            if (string.IsNullOrEmpty(response.VideoUrl))
            {
                return null;
            }
            
            // 下载视频
            using var httpClient = new HttpClient();
            var videoData = await httpClient.GetByteArrayAsync(response.VideoUrl);
            
            // 上传到七牛云
            var storageService = await _storageManager.CreateFromConfigAsync();
            var fileName = $"ai-video-{DateTime.UtcNow:yyyyMMddHHmmss}.mp4";
            var qiniuVideoUrl = await storageService.UploadAsync(videoData, fileName, "video/mp4");
            
            _logger.LogInformation("视频已上传到七牛云: {Url}", qiniuVideoUrl);
            return qiniuVideoUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "上传视频到七牛云失败");
            return null;
        }
    }
}

/// <summary>
/// 文生视频请求
/// </summary>
public class TextToVideoRequest
{
    public string? Prompt { get; set; }
    public string ImageUrl { get; set; } = string.Empty; // 必填
    public string? Model { get; set; }
    public int? Duration { get; set; } = 5;
    public bool? Watermark { get; set; } = false;
    public Dictionary<string, object>? ModelParameters { get; set; }
    public int? ConversationId { get; set; }
}
