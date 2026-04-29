using FS.Falcon.Abstract.AI;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.EntityOperaters;
using FS.Falcon.AIAD.Services.AI;
using Microsoft.Extensions.Logging;
using System;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 图片编辑API
/// </summary>
[ApiRoute("/ai/image-edit")]
public class ImageEditApi : IWebApi
{
    private readonly AIManager _aiManager;
    private readonly IDbEntityOperater<AIConversation> _conversationOperater;
    private readonly IDbEntityOperater<AIConversationMessage> _messageOperater;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<ImageEditApi> _logger;
    
    public ImageEditApi(
        AIManager aiManager,
        IDbEntityOperater<AIConversation> conversationOperater,
        IDbEntityOperater<AIConversationMessage> messageOperater,
        ICurrentUser currentUser,
        ILogger<ImageEditApi> logger)
    {
        _aiManager = aiManager;
        _conversationOperater = conversationOperater;
        _messageOperater = messageOperater;
        _currentUser = currentUser;
        _logger = logger;
    }
    
    /// <summary>
    /// POST /api/ai/image-edit - 图片编辑
    /// </summary>
    [HttpPost("")]
    public async Task<object> EditImage([FromBody] ImageEditRequest request)
    {
        // 从配置创建AI服务实例
        var aiService = await _aiManager.CreateFromConfigAsync();
        
        var options = new AIImageEditOptions
        {
            Model = request.Model,
            Count = request.Count ?? 1,
            Width = request.Width,
            Height = request.Height,
            Mask = request.Mask,
            Feature = request.Feature,
            Guidance = request.Guidance,
            PromptExtend = request.PromptExtend ?? true
        };
        
        var response = await aiService.EditImageAsync(request.ImageData, request.Prompt, options);
        
        // 如果提供了 conversationId，保存消息到数据库
        if (request.ConversationId.HasValue && _currentUser.IsSet)
        {
            try
            {
                var conversation = await _conversationOperater.GetByIdAsync(request.ConversationId.Value);
                if (conversation != null && conversation.CreatedBy == _currentUser.AccountId)
                {
                    // 保存用户消息（图片编辑请求）
                    await _messageOperater.InsertAsync(new AIConversationMessage
                    {
                        ConversationId = request.ConversationId.Value,
                        Role = "user",
                        Content = request.Prompt,
                        MessageType = "ImageEdit",
                        ImageUrl = request.ImageUrl // 保存原始图片URL
                    });
                    
                    // 保存AI回复（编辑后的图片）
                    await _messageOperater.InsertAsync(new AIConversationMessage
                    {
                        ConversationId = request.ConversationId.Value,
                        Role = "assistant",
                        Content = "已根据您的描述编辑图片",
                        MessageType = "ImageEdit",
                        ImageUrl = response.ImageUrl,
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
                        conversation.Title = $"图片编辑: {title}";
                    }
                    
                    await _conversationOperater.UpdateAsync(conversation);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "保存图片编辑对话消息失败，但继续返回响应");
            }
        }
        
        return new
        {
            imageUrl = response.ImageUrl,
            imageData = response.ImageData,
            model = response.Model,
            width = response.Width,
            height = response.Height,
            responseTime = response.ResponseTime
        };
    }
}

/// <summary>
/// 图片编辑请求
/// </summary>
public class ImageEditRequest
{
    /// <summary>
    /// 原始图片数据（Base64编码）
    /// </summary>
    public string ImageData { get; set; } = string.Empty;
    
    /// <summary>
    /// 原始图片URL（可选，用于显示）
    /// </summary>
    public string? ImageUrl { get; set; }
    
    /// <summary>
    /// 编辑提示词
    /// </summary>
    public string Prompt { get; set; } = string.Empty;
    
    /// <summary>
    /// 模型名称（可选，使用配置的默认模型）
    /// </summary>
    public string? Model { get; set; }
    
    /// <summary>
    /// 生成数量
    /// </summary>
    public int? Count { get; set; }
    
    /// <summary>
    /// 图片宽度
    /// </summary>
    public int? Width { get; set; }
    
    /// <summary>
    /// 图片高度
    /// </summary>
    public int? Height { get; set; }
    
    /// <summary>
    /// 遮罩（可选）
    /// </summary>
    public string? Mask { get; set; }
    
    /// <summary>
    /// 功能类型（如：variation）
    /// </summary>
    public string? Feature { get; set; }
    
    /// <summary>
    /// 引导强度
    /// </summary>
    public double? Guidance { get; set; }
    
    /// <summary>
    /// 是否扩展提示词
    /// </summary>
    public bool? PromptExtend { get; set; }
    
    /// <summary>
    /// 对话会话ID（如果提供，会自动保存消息）
    /// </summary>
    public int? ConversationId { get; set; }
}
