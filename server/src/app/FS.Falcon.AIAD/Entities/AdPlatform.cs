using FS.Falcon.Abstract.Db;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告平台实体（平台配置信息）
/// </summary>
[Table("AdPlatforms")]
public class AdPlatform : IDbEntity
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("PlatformType")]
    [Required]
    public string PlatformType { get; set; } = string.Empty; // ByteDanceAds等
    
    [Column("PlatformName")]
    [Required]
    public string PlatformName { get; set; } = string.Empty; // 平台显示名称
    
    [Column("Description")]
    public string? Description { get; set; }
    
    [Column("IsEnabled")]
    public bool IsEnabled { get; set; } = true; // 是否启用该平台
    
    [Column("ConfigJson")]
    public string? ConfigJson { get; set; } // 平台特定配置（JSON格式）
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

