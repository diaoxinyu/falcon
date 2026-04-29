using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 演示请求实体
/// </summary>
[Table("DemoRequests")]
public class DemoRequest : IDbEntity
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("Name")]
    [Required]
    public string Name { get; set; } = string.Empty;
    
    [Column("Email")]
    [Required]
    public string Email { get; set; } = string.Empty;
    
    [Column("Phone")]
    [Required]
    public string Phone { get; set; } = string.Empty;
    
    [Column("Company")]
    [Required]
    public string Company { get; set; } = string.Empty;
    
    [Column("Requirements")]
    public string? Requirements { get; set; }
    
    [Column("PreferredDate")]
    public DateTime? PreferredDate { get; set; }
    
    [Column("PreferredTime")]
    public string? PreferredTime { get; set; }
    
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Pending"; // Pending, Scheduled, Completed, Cancelled
    
    [Column("ScheduledAt")]
    public DateTime? ScheduledAt { get; set; }
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

