using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 配置值实体（支持多租户）
/// </summary>
[Table("ConfigValues")]
public class ConfigValue : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    [Column("Id")]
    public int Id { get; set; }
    
    [Required]
    [Column("MetadataId")]
    public int MetadataId { get; set; } // 关联的配置元数据ID
    
    [Required]
    [Column("Key")]
    public string Key { get; set; } = string.Empty; // 配置项键（冗余字段，便于查询）
    
    [Column("ValueJson")]
    public string? ValueJson { get; set; } // 配置值（JSON格式）
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 租户ID（null表示全局配置）
    
    [Required]
    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}
















