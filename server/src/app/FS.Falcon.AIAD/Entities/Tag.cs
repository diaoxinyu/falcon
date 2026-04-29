using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 标签实体（多根树形结构）
/// </summary>
[Table("Tags")]
public class Tag : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    [Column("ParentId")]
    public int? ParentId { get; set; } // 父标签ID，null表示根节点（多根树）
    
    [Column("Name")]
    [Required]
    public string Name { get; set; } = string.Empty; // 标签名称
    
    [Column("Description")]
    public string? Description { get; set; } // 标签描述
    
    [Column("Color")]
    public string? Color { get; set; } // 标签颜色（用于UI显示，如 #FF5733）
    
    [Column("Icon")]
    public string? Icon { get; set; } // 标签图标（可选）
    
    [Column("DisplayOrder")]
    [Required]
    public int DisplayOrder { get; set; } = 0; // 显示顺序（同级标签排序）
    
    [Column("Path")]
    [Required]
    public string Path { get; set; } = string.Empty; // 路径（如：/1/2/3，用于快速查询子树）
    
    [Column("Level")]
    [Required]
    public int Level { get; set; } = 0; // 层级深度（0为根节点）
    
    [Column("Attributes")]
    public string? Attributes { get; set; } // 扩展属性（JSON 键值对文本，如 {"platform":"google","category":"banner"}）
    
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Active"; // Active, Archived
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

