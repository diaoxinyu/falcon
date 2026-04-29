using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.EntityOperaters;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// AI对话历史API
/// </summary>
[ApiRoute("/ai/conversations")]
public class AIConversationApi : IWebApi
{
    private readonly IDbEntityOperater<AIConversation> _conversationOperater;
    private readonly IDbEntityOperater<AIConversationMessage> _messageOperater;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<AIConversationApi> _logger;
    
    public AIConversationApi(
        IDbEntityOperater<AIConversation> conversationOperater,
        IDbEntityOperater<AIConversationMessage> messageOperater,
        ICurrentUser currentUser,
        ILogger<AIConversationApi> logger)
    {
        _conversationOperater = conversationOperater;
        _messageOperater = messageOperater;
        _currentUser = currentUser;
        _logger = logger;
    }
    
    /// <summary>
    /// GET /api/ai/conversations - 获取对话会话列表
    /// </summary>
    [HttpGet("")]
    public async Task<object> GetConversations([FromQuery] string? status = null)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var conditions = new List<string> { "CreatedBy = @CreatedBy", "LastMessageAt IS NOT NULL" };
        var parameters = new Dictionary<string, object> { ["CreatedBy"] = _currentUser.AccountId };
        
        if (!string.IsNullOrEmpty(status))
        {
            conditions.Add("Status = @Status");
            parameters["Status"] = status;
        }
        
        // 只返回产生过至少一次交互的对话（历史对话），不含空白「新对话」
        var whereClause = $"{string.Join(" AND ", conditions)} ORDER BY LastMessageAt DESC, CreatedAt DESC";
        var conversations = await _conversationOperater.QueryAsync(whereClause, parameters);
        var convList = conversations.ToList();
        if (convList.Count == 0)
        {
            return Array.Empty<object>();
        }

        // 获取每个会话的最后一条消息内容作为预览（ChatGPT 风格：历史列表展示全文预览）
        var convIds = convList.Select(c => c.Id).ToList();
        var lastMessages = await _messageOperater.QueryBySqlAsync(
            "SELECT * FROM AIConversationMessages WHERE ConversationId IN @Ids ORDER BY ConversationId, CreatedAt DESC",
            new { Ids = convIds });
        var lastByConv = lastMessages
            .GroupBy(m => m.ConversationId)
            .ToDictionary(g => g.Key, g => g.First()); // 每组第一条即该会话最后一条（已按 CreatedAt DESC）
        const int previewMaxLen = 120; // 预览最大字符数，与 ChatGPT 类似

        return convList.Select(c => new
        {
            id = c.Id,
            title = c.Title,
            status = c.Status,
            createdAt = c.CreatedAt,
            updatedAt = c.UpdatedAt,
            lastMessageAt = c.LastMessageAt,
            preview = lastByConv.TryGetValue(c.Id, out var msg)
                ? (msg.Content.Length > previewMaxLen ? msg.Content.Substring(0, previewMaxLen) + "…" : msg.Content)
                : (string?)null
        });
    }
    
    /// <summary>
    /// GET /api/ai/conversations/{id} - 获取对话会话详情（包含消息）
    /// </summary>
    [HttpGet("{id}")]
    public async Task<object> GetConversation([FromRoute] int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var conversation = await _conversationOperater.GetByIdAsync(id);
        if (conversation == null || conversation.CreatedBy != _currentUser.AccountId)
        {
            throw new KeyNotFoundException("对话会话不存在");
        }
        
        // QueryAsync 方法期望接收 WHERE 子句（可以包含 ORDER BY），而不是完整的 SQL
        var messages = await _messageOperater.QueryAsync(
            "ConversationId = @ConversationId ORDER BY CreatedAt ASC",
            new Dictionary<string, object> { ["ConversationId"] = id }
        );
        
        return new
        {
            id = conversation.Id,
            title = conversation.Title,
            status = conversation.Status,
            createdAt = conversation.CreatedAt,
            updatedAt = conversation.UpdatedAt,
            lastMessageAt = conversation.LastMessageAt,
            messages = messages.Select(m => new
            {
                id = m.Id,
                role = m.Role,
                content = m.Content,
                model = m.Model,
                tokensUsed = m.TokensUsed,
                messageType = m.MessageType,
                imageUrl = m.ImageUrl,
                createdAt = m.CreatedAt
            })
        };
    }
    
    /// <summary>
    /// POST /api/ai/conversations - 创建新对话会话
    /// </summary>
    [HttpPost("")]
    public async Task<object> CreateConversation([FromBody] CreateConversationRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var conversation = new AIConversation
        {
            CreatedBy = _currentUser.AccountId,
            Title = request.Title ?? "新对话",
            Status = "Active"
        };
        
        var id = await _conversationOperater.InsertAsync(conversation);
        
        return new { id, message = "创建成功" };
    }
    
    /// <summary>
    /// PUT /api/ai/conversations/{id} - 更新对话会话（如修改标题）
    /// </summary>
    [HttpPut("{id}")]
    public async Task<object> UpdateConversation([FromRoute] int id, [FromBody] UpdateConversationRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var conversation = await _conversationOperater.GetByIdAsync(id);
        if (conversation == null || conversation.CreatedBy != _currentUser.AccountId)
        {
            throw new KeyNotFoundException("对话会话不存在");
        }
        
        if (request.Title != null) conversation.Title = request.Title;
        if (request.Status != null) conversation.Status = request.Status;
        conversation.UpdatedAt = DateTime.UtcNow;
        
        await _conversationOperater.UpdateAsync(conversation);
        
        return new { message = "更新成功" };
    }
    
    /// <summary>
    /// DELETE /api/ai/conversations/{id} - 删除对话会话
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<object> DeleteConversation([FromRoute] int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var conversation = await _conversationOperater.GetByIdAsync(id);
        if (conversation == null || conversation.CreatedBy != _currentUser.AccountId)
        {
            throw new KeyNotFoundException("对话会话不存在");
        }
        
        await _conversationOperater.DeleteAsync(id);
        
        return new { message = "删除成功" };
    }
    
    /// <summary>
    /// POST /api/ai/conversations/{id}/messages - 添加消息到对话
    /// </summary>
    [HttpPost("{id}/messages")]
    public async Task<object> AddMessage([FromRoute] int id, [FromBody] AddMessageRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var conversation = await _conversationOperater.GetByIdAsync(id);
        if (conversation == null || conversation.CreatedBy != _currentUser.AccountId)
        {
            throw new KeyNotFoundException("对话会话不存在");
        }
        
        var message = new AIConversationMessage
        {
            ConversationId = id,
            Role = request.Role,
            Content = request.Content,
            Model = request.Model,
            TokensUsed = request.TokensUsed
        };
        
        var messageId = await _messageOperater.InsertAsync(message);
        
        // 更新会话的最后消息时间
        conversation.LastMessageAt = DateTime.UtcNow;
        conversation.UpdatedAt = DateTime.UtcNow;
        
        // 如果第一条用户消息，自动生成标题
        if (string.IsNullOrEmpty(conversation.Title) || conversation.Title == "新对话")
        {
            if (request.Role == "user" && !string.IsNullOrEmpty(request.Content))
            {
                conversation.Title = request.Content.Length > 30 
                    ? request.Content.Substring(0, 30) + "..." 
                    : request.Content;
            }
        }
        
        await _conversationOperater.UpdateAsync(conversation);
        
        return new { id = messageId, message = "添加成功" };
    }
}

/// <summary>
/// 创建对话会话请求
/// </summary>
public class CreateConversationRequest
{
    public string? Title { get; set; }
}

/// <summary>
/// 更新对话会话请求
/// </summary>
public class UpdateConversationRequest
{
    public string? Title { get; set; }
    public string? Status { get; set; }
}

/// <summary>
/// 添加消息请求
/// </summary>
public class AddMessageRequest
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Model { get; set; }
    public int? TokensUsed { get; set; }
}

