using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 客户评价实体
/// </summary>
[Table("Testimonials")]
public class Testimonial : IDbEntity
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("Author")]
    [Required]
    public string Author { get; set; } = string.Empty;
    
    [Column("Company")]
    [Required]
    public string Company { get; set; } = string.Empty;
    
    [Column("Position")]
    public string? Position { get; set; }
    
    [Column("Content")]
    [Required]
    public string Content { get; set; } = string.Empty;
    
    [Column("Rating")]
    [Required]
    public int Rating { get; set; } = 5; // 1-5
    
    [Column("Avatar")]
    public string? Avatar { get; set; }
    
    [Column("IsPublished")]
    [Required]
    public bool IsPublished { get; set; } = true;
    
    [Column("DisplayOrder")]
    [Required]
    public int DisplayOrder { get; set; } = 0;
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

