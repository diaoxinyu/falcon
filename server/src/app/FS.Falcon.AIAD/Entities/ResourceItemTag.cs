using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 资源项和标签的关联表（多对多关系）
/// </summary>
[Table("ResourceItemTags")]
public class ResourceItemTag : IDbEntity
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("ResourceItemId")]
    [Required]
    public int ResourceItemId { get; set; } // 资源项ID
    
    [Column("TagId")]
    [Required]
    public int TagId { get; set; } // 标签ID
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

