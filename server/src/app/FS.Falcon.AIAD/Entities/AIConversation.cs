using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// AI对话会话实体（一个会话包含多条消息）
/// </summary>
[Table("AIConversations")]
public class AIConversation : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    [Column("CreatedBy")]
    public int? CreatedBy { get; set; } // 创建人账号ID
    
    [Column("Title")]
    public string? Title { get; set; } // 会话标题（自动生成或用户自定义）
    
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Active"; // Active, Archived, Deleted
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
    
    [Column("LastMessageAt")]
    public DateTime? LastMessageAt { get; set; } // 最后一条消息时间
}

