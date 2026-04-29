using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// AI对话消息实体
/// </summary>
[Table("AIConversationMessages")]
public class AIConversationMessage : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    [Column("ConversationId")]
    [Required]
    public int ConversationId { get; set; } // 所属会话ID
    
    [Column("Role")]
    [Required]
    public string Role { get; set; } = string.Empty; // user, assistant, system
    
    [Column("Content")]
    [Required]
    public string Content { get; set; } = string.Empty; // 消息内容
    
    [Column("MessageType")]
    public string MessageType { get; set; } = "Text"; // Text, TextToImage, ImageEdit
    
    [Column("ImageUrl")]
    public string? ImageUrl { get; set; } // 图片URL（用于文生图等）
    
    [Column("Model")]
    public string? Model { get; set; } // 使用的AI模型
    
    [Column("TokensUsed")]
    public int? TokensUsed { get; set; } // 消耗的Token数
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

