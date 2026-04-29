using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 联系表单实体
/// </summary>
[Table("Contacts")]
public class Contact : IDbEntity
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
    public string? Phone { get; set; }
    
    [Column("Company")]
    public string? Company { get; set; }
    
    [Column("Subject")]
    [Required]
    public string Subject { get; set; } = string.Empty;
    
    [Column("Message")]
    [Required]
    public string Message { get; set; } = string.Empty;
    
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Pending"; // Pending, Replied, Archived
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

