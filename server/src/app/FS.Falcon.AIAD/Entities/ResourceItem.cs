using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 资源项实体（支持图片和文本记录）
/// </summary>
[Table("ResourceItems")]
public class ResourceItem : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }
    
    [Column("TenantId")]
    public Guid? TenantId { get; set; } // 多租户支持
    
    [Column("ResourceType")]
    [Required]
    public string ResourceType { get; set; } = "Image"; // Image, Text, Video
    
    [Column("Title")]
    [Required]
    public string Title { get; set; } = string.Empty; // 资源标题
    
    [Column("Description")]
    public string? Description { get; set; } // 资源描述
    
    // 图片资源字段
    [Column("ImageUrl")]
    public string? ImageUrl { get; set; } // 图片URL或路径
    
    [Column("ImageThumbnailUrl")]
    public string? ImageThumbnailUrl { get; set; } // 缩略图URL
    
    [Column("ImageWidth")]
    public int? ImageWidth { get; set; } // 图片宽度
    
    [Column("ImageHeight")]
    public int? ImageHeight { get; set; } // 图片高度
    
    [Column("ImageSize")]
    public long? ImageSize { get; set; } // 图片大小（字节）
    
    [Column("ImageFormat")]
    public string? ImageFormat { get; set; } // 图片格式：jpg, png, gif等
    
    // 文本资源字段
    [Column("TextContent")]
    public string? TextContent { get; set; } // 文本内容
    
    [Column("TextFormat")]
    public string? TextFormat { get; set; } // 文本格式：plain, markdown, html等
    
    // 视频资源字段
    [Column("VideoUrl")]
    public string? VideoUrl { get; set; } // 视频URL或路径
    
    [Column("VideoThumbnailUrl")]
    public string? VideoThumbnailUrl { get; set; } // 视频缩略图URL
    
    [Column("VideoDuration")]
    public int? VideoDuration { get; set; } // 视频时长（秒）
    
    [Column("VideoFormat")]
    public string? VideoFormat { get; set; } // 视频格式：mp4, webm等
    
    [Column("VideoSize")]
    public long? VideoSize { get; set; } // 视频大小（字节）
    
    [Column("VideoWidth")]
    public int? VideoWidth { get; set; } // 视频宽度
    
    [Column("VideoHeight")]
    public int? VideoHeight { get; set; } // 视频高度
    
    [Column("Status")]
    [Required]
    public string Status { get; set; } = "Active"; // Active, Archived, Deleted
    
    [Column("CreatedBy")]
    public int? CreatedBy { get; set; } // 创建人账号ID
    
    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

