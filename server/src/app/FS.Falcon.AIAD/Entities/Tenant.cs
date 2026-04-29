using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 租户实体（全局实体）
/// </summary>
[Table("Tenants")]
public class Tenant : IDbEntity
{
    [Key]
    [Column("Id")]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Column("Name")]
    [Required]
    public string Name { get; set; } = string.Empty; // 租户名称（公司名称）
    
    [Column("Description")]
    public string? Description { get; set; } // 租户描述
    
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Active"; // Active, Inactive, Suspended
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

