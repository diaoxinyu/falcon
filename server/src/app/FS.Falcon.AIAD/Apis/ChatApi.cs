using System.Text.Json.Serialization;
using FS.Falcon.Abstract.AI;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.EntityOperaters;
using FS.Falcon.AIAD.Services.AI;
using Microsoft.Extensions.Logging;
using EmbedIO;
using System.Text;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// AI对话API
/// </summary>
[ApiRoute("/chat")]
public class ChatApi : IWebApi
{
    private readonly AIManager _aiManager;
    private readonly IDbEntityOperater<AIConversation> _conversationOperater;
    private readonly IDbEntityOperater<AIConversationMessage> _messageOperater;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<ChatApi> _logger;
    
    public ChatApi(
        AIManager aiManager,
        IDbEntityOperater<AIConversation> conversationOperater,
        IDbEntityOperater<AIConversationMessage> messageOperater,
        ICurrentUser currentUser,
        ILogger<ChatApi> logger)
    {
        _aiManager = aiManager;
        _conversationOperater = conversationOperater;
        _messageOperater = messageOperater;
        _currentUser = currentUser;
        _logger = logger;
    }
    
    /// <summary>
    /// POST /api/chat - 发送AI对话消息（每次提交无论返回与否都先记录用户消息）
    /// </summary>
    [HttpPost("")]
    public async Task<object> Chat([FromBody] ChatRequest request)
    {
        var messages = request.Messages ?? new List<AIMessage>();
        if (!string.IsNullOrEmpty(request.Message))
        {
            messages.Add(new AIMessage
            {
                Role = "user",
                Content = request.Message
            });
        }
        
        var lastUserMessage = messages.LastOrDefault(m => m.Role == "user");
        
        // 每次提交都先记录用户消息（无论后续 AI 是否成功返回）；标题仅从第一次对话交互提取
        if (request.ConversationId.HasValue && _currentUser.IsSet && lastUserMessage != null)
        {
            try
            {
                var conversation = await _conversationOperater.GetByIdAsync(request.ConversationId.Value);
                if (conversation != null && conversation.CreatedBy == _currentUser.AccountId)
                {
                    var existingMessages = await _messageOperater.QueryAsync(
                        "ConversationId = @ConversationId",
                        new Dictionary<string, object> { ["ConversationId"] = request.ConversationId.Value });
                    var isFirstInteraction = existingMessages == null || !existingMessages.Any();

                    await _messageOperater.InsertAsync(new AIConversationMessage
                    {
                        ConversationId = request.ConversationId.Value,
                        Role = "user",
                        Content = lastUserMessage.Content,
                        MessageType = "Text"
                    });
                    conversation.LastMessageAt = DateTime.UtcNow;
                    conversation.UpdatedAt = DateTime.UtcNow;
                    if (isFirstInteraction)
                    {
                        var content = lastUserMessage.Content ?? "";
                        conversation.Title = content.Length > 30 ? content.Substring(0, 30) + "..." : content;
                    }
                    await _conversationOperater.UpdateAsync(conversation);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "保存用户消息失败，继续调用AI");
            }
        }
        
        var aiService = await _aiManager.CreateFromConfigAsync();
        var options = new AIOptions
        {
            Temperature = request.Temperature,
            MaxTokens = request.MaxTokens,
            Model = request.Model
        };
        
        var response = await aiService.ChatAsync(messages, options);
        
        // 保存 AI 回复
        if (request.ConversationId.HasValue && _currentUser.IsSet)
        {
            try
            {
                var conversation = await _conversationOperater.GetByIdAsync(request.ConversationId.Value);
                if (conversation != null && conversation.CreatedBy == _currentUser.AccountId)
                {
                    await _messageOperater.InsertAsync(new AIConversationMessage
                    {
                        ConversationId = request.ConversationId.Value,
                        Role = "assistant",
                        Content = response.Content,
                        MessageType = "Text",
                        Model = response.Model,
                        TokensUsed = response.TokensUsed
                    });
                    conversation.LastMessageAt = DateTime.UtcNow;
                    conversation.UpdatedAt = DateTime.UtcNow;
                    await _conversationOperater.UpdateAsync(conversation);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "保存AI回复失败，但继续返回AI响应");
            }
        }
        
        return new
        {
            content = response.Content,
            tokensUsed = response.TokensUsed,
            model = response.Model,
            serviceType = aiService.AIServiceType,
            responseTime = response.ResponseTime
        };
    }
    
    /// <summary>
    /// POST /api/chat/stream - 流式发送AI对话消息（SSE）
    /// </summary>
    [HttpPost("stream")]
    public async Task ChatStream(EmbedIO.IHttpContext context, [FromBody] ChatRequest request)
    {
        if (!_currentUser.IsSet)
        {
            context.Response.StatusCode = 401;
            await context.SendStringAsync("{\"error\":\"未授权\"}", "application/json", Encoding.UTF8);
            return;
        }

        // 设置SSE响应头
        context.Response.ContentType = "text/event-stream";
        context.Response.Headers.Add("Cache-Control", "no-cache");
        context.Response.Headers.Add("Connection", "keep-alive");
        // 避免反向代理缓冲 SSE（例如 Nginx）
        context.Response.Headers.Add("X-Accel-Buffering", "no");
        
        try
        {
            var messages = request.Messages ?? new List<AIMessage>();
            if (!string.IsNullOrEmpty(request.Message))
            {
                messages.Add(new AIMessage
                {
                    Role = "user",
                    Content = request.Message
                });
            }
            
            var lastUserMessage = messages.LastOrDefault(m => m.Role == "user");
            _logger.LogInformation("ChatStream: ConversationId={ConversationId}, MessagesCount={Count}, HasUserMessage={HasUser}, LastUserMessageContent={Content}",
                request.ConversationId, messages.Count, lastUserMessage != null, lastUserMessage?.Content ?? "null");
            
            var options = new AIOptions
            {
                Temperature = request.Temperature,
                MaxTokens = request.MaxTokens,
                Model = request.Model
            };
            
            if (lastUserMessage != null && !request.ConversationId.HasValue)
            {
                _logger.LogWarning("ChatStream: 请求体未包含 conversationId 或反序列化失败，本次对话不会保存到历史");
            }
            
            // 每次提交都先记录用户消息（无论流式是否成功返回）；标题仅从第一次对话交互提取
            if (request.ConversationId.HasValue && lastUserMessage != null)
            {
                _logger.LogInformation("准备保存用户消息: ConversationId={ConversationId}, UserMessage={Message}", 
                    request.ConversationId.Value, lastUserMessage.Content ?? "null");
                    
                try
                {
                    var conversation = await _conversationOperater.GetByIdAsync(request.ConversationId.Value);
                    if (conversation != null && conversation.CreatedBy == _currentUser.AccountId)
                    {
                        var existingMessages = await _messageOperater.QueryAsync(
                            "ConversationId = @ConversationId",
                            new Dictionary<string, object> { ["ConversationId"] = request.ConversationId.Value });
                        var isFirstInteraction = existingMessages == null || !existingMessages.Any();

                        _logger.LogInformation("找到对话: ConversationId={ConversationId}, IsFirstInteraction={IsFirst}, ExistingMessagesCount={Count}", 
                            request.ConversationId.Value, isFirstInteraction, existingMessages?.Count() ?? 0);

                        var message = new AIConversationMessage
                        {
                            ConversationId = request.ConversationId.Value,
                            Role = "user",
                            Content = lastUserMessage.Content,
                            MessageType = "Text"
                        };
                        
                        var messageId = await _messageOperater.InsertAsync(message);
                        _logger.LogInformation("用户消息已保存: MessageId={MessageId}, Content={Content}", 
                            messageId, lastUserMessage.Content ?? "null");
                            
                        conversation.LastMessageAt = DateTime.UtcNow;
                        conversation.UpdatedAt = DateTime.UtcNow;
                        if (isFirstInteraction)
                        {
                            var content = lastUserMessage.Content ?? "";
                            conversation.Title = content.Length > 30 ? content.Substring(0, 30) + "..." : content;
                            _logger.LogInformation("更新对话标题: ConversationId={ConversationId}, NewTitle={Title}", 
                                request.ConversationId.Value, conversation.Title);
                        }
                        await _conversationOperater.UpdateAsync(conversation);
                        _logger.LogInformation("对话已更新: ConversationId={ConversationId}", request.ConversationId.Value);
                    }
                    else
                    {
                        _logger.LogWarning("无法找到对话或权限验证失败: ConversationId={ConversationId}, ConversationExists={Exists}, CreatedBy={CreatedBy}, CurrentUser={CurrentUser}", 
                            request.ConversationId.Value, conversation != null, conversation?.CreatedBy, _currentUser.AccountId);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "保存用户消息失败，继续流式对话");
                }
            }
            else
            {
                _logger.LogWarning("未保存用户消息: HasConversationId={HasConvId}, HasUserMessage={HasMessage}", 
                    request.ConversationId.HasValue, lastUserMessage != null);
            }
            
            var aiService = await _aiManager.CreateFromConfigAsync();
            string fullResponse = string.Empty;
            
            await aiService.ChatStreamAsync(messages, options, async (chunk) =>
            {
                fullResponse += chunk;
                var data = System.Text.Json.JsonSerializer.Serialize(new { content = chunk });
                var sseData = $"data: {data}\n\n";
                var bytes = Encoding.UTF8.GetBytes(sseData);
                await context.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                await context.Response.OutputStream.FlushAsync();
            });
            
            var doneBytes = Encoding.UTF8.GetBytes("data: [DONE]\n\n");
            await context.Response.OutputStream.WriteAsync(doneBytes, 0, doneBytes.Length);
            await context.Response.OutputStream.FlushAsync();
            
            // 保存 AI 回复（流式结束后）
            if (request.ConversationId.HasValue && !string.IsNullOrEmpty(fullResponse))
            {
                _logger.LogInformation("准备保存AI回复: ConversationId={ConversationId}, ResponseLength={Length}", 
                    request.ConversationId.Value, fullResponse.Length);
                    
                try
                {
                    var conversation = await _conversationOperater.GetByIdAsync(request.ConversationId.Value);
                    if (conversation != null && conversation.CreatedBy == _currentUser.AccountId)
                    {
                        var aiMessage = new AIConversationMessage
                        {
                            ConversationId = request.ConversationId.Value,
                            Role = "assistant",
                            Content = fullResponse,
                            MessageType = "Text",
                            Model = options.Model
                        };
                        
                        var aiMessageId = await _messageOperater.InsertAsync(aiMessage);
                        _logger.LogInformation("AI回复已保存: MessageId={MessageId}, ContentLength={Length}", 
                            aiMessageId, fullResponse.Length);
                            
                        conversation.LastMessageAt = DateTime.UtcNow;
                        conversation.UpdatedAt = DateTime.UtcNow;
                        await _conversationOperater.UpdateAsync(conversation);
                        _logger.LogInformation("对话已更新（AI回复）: ConversationId={ConversationId}", request.ConversationId.Value);
                    }
                    else
                    {
                        _logger.LogWarning("无法找到对话或权限验证失败（AI回复）: ConversationId={ConversationId}, ConversationExists={Exists}, CreatedBy={CreatedBy}, CurrentUser={CurrentUser}", 
                            request.ConversationId.Value, conversation != null, conversation?.CreatedBy, _currentUser.AccountId);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "保存流式AI回复失败");
                }
            }
            else
            {
                _logger.LogWarning("未保存AI回复: HasConversationId={HasConvId}, HasResponse={HasResponse}, ResponseLength={Length}", 
                    request.ConversationId.HasValue, !string.IsNullOrEmpty(fullResponse), fullResponse?.Length ?? 0);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "流式对话处理失败");

            try
            {
                var errorData = System.Text.Json.JsonSerializer.Serialize(new { error = ex.Message });
                var errorBytes = Encoding.UTF8.GetBytes($"data: {errorData}\n\n");
                await context.Response.OutputStream.WriteAsync(errorBytes, 0, errorBytes.Length);
                await context.Response.OutputStream.FlushAsync();

                var doneBytes = Encoding.UTF8.GetBytes("data: [DONE]\n\n");
                await context.Response.OutputStream.WriteAsync(doneBytes, 0, doneBytes.Length);
                await context.Response.OutputStream.FlushAsync();
            }
            catch (Exception writeEx)
            {
                _logger.LogWarning(writeEx, "写入流式错误响应失败（客户端可能已断开）");
            }
        }
    }
}

/// <summary>
/// 对话请求
/// </summary>
public class ChatRequest
{
    /// <summary>
    /// 单条消息（如果提供，会添加到messages列表）
    /// </summary>
    public string? Message { get; set; }
    
    /// <summary>
    /// 消息列表（支持多轮对话）
    /// </summary>
    public List<AIMessage>? Messages { get; set; }
    
    /// <summary>
    /// 温度参数（0-1）
    /// </summary>
    public double? Temperature { get; set; }
    
    /// <summary>
    /// 最大Token数
    /// </summary>
    public int? MaxTokens { get; set; }
    
    /// <summary>
    /// 模型名称（可选，使用配置的默认模型）
    /// </summary>
    public string? Model { get; set; }
    
    /// <summary>
    /// 对话会话ID（如果提供，会自动保存消息）
    /// </summary>
    [JsonPropertyName("conversationId")]
    public int? ConversationId { get; set; }
}


