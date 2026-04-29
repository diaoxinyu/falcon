using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 邮件订阅实体
/// </summary>
[Table("NewsletterSubscribers")]
public class NewsletterSubscriber : IDbEntity
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("Email")]
    [Required]
    public string Email { get; set; } = string.Empty;
    
    [Column("Name")]
    public string? Name { get; set; }
    
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Active"; // Active, Unsubscribed
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UnsubscribedAt")]
    public DateTime? UnsubscribedAt { get; set; }
}

