using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 成功案例实体
/// </summary>
[Table("CaseStudies")]
public class CaseStudy : IDbEntity
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("Title")]
    [Required]
    public string Title { get; set; } = string.Empty;
    
    [Column("Company")]
    [Required]
    public string Company { get; set; } = string.Empty;
    
    [Column("Industry")]
    [Required]
    public string Industry { get; set; } = string.Empty;
    
    [Column("Challenge")]
    [Required]
    public string Challenge { get; set; } = string.Empty;
    
    [Column("Solution")]
    [Required]
    public string Solution { get; set; } = string.Empty;
    
    [Column("Results")]
    [Required]
    public string Results { get; set; } = string.Empty;
    
    [Column("Logo")]
    public string? Logo { get; set; }
    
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

