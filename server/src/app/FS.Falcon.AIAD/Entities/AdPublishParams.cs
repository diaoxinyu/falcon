using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告发布参数扩展实体（多租户支持）
/// 用于存储广告发布到平台时的补充参数
/// </summary>
[Table("AdPublishParams")]
public class AdPublishParams : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; }
    
    /// <summary>
    /// 关联的发布记录ID（关联 AdPublishRecords.Id）
    /// </summary>
    [Column("PublishRecordId")]
    [Required]
    public int PublishRecordId { get; set; }
    
    /// <summary>
    /// 平台类型
    /// </summary>
    [Column("PlatformType")]
    [Required]
    public string PlatformType { get; set; } = string.Empty;
    
    /// <summary>
    /// 参数键
    /// </summary>
    [Column("ParamKey")]
    [Required]
    public string ParamKey { get; set; } = string.Empty;
    
    /// <summary>
    /// 参数值（JSON格式，支持复杂类型）
    /// </summary>
    [Column("ParamValue")]
    public string? ParamValue { get; set; }
    
    /// <summary>
    /// 参数类型（String, Number, Boolean, Enum, DateTime, Array, Object）
    /// </summary>
    [Column("ParamType")]
    [Required]
    public string ParamType { get; set; } = "String";
    
    /// <summary>
    /// 创建时间
    /// </summary>
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// 更新时间
    /// </summary>
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

