using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;

namespace FS.Falcon.AIAD.Entities;

/// <summary>
/// 广告归因 AI 优化建议记录（多租户支持）
/// 每次基于归因数据生成的 AI 优化建议都会落库，供广告详情页展示与追溯
/// </summary>
[Table("AdAttributionAiSuggestions")]
public class AdAttributionAiSuggestion : IDbEntity, ITenant
{
    [Key]
    [AutoIncrement]
    public int Id { get; set; }

    [Column("TenantId")]
    public Guid? TenantId { get; set; }

    [Column("AdId")]
    [Required]
    public int AdId { get; set; }

    [Column("StartDate")]
    public DateTime? StartDate { get; set; }

    [Column("EndDate")]
    public DateTime? EndDate { get; set; }

    [Column("AttributionTotalRows")]
    public int? AttributionTotalRows { get; set; }

    [Column("AttributionSummaryJson")]
    public string? AttributionSummaryJson { get; set; }

    [Column("Prompt")]
    public string? Prompt { get; set; }

    [Column("SuggestionText")]
    [Required]
    public string SuggestionText { get; set; } = string.Empty;

    [Column("Model")]
    public string? Model { get; set; }

    [Column("TokensUsed")]
    public int? TokensUsed { get; set; }

    [Column("ResponseTimeMs")]
    public int? ResponseTimeMs { get; set; }

    [Column("CreatedBy")]
    public int? CreatedBy { get; set; }

    [Column("CreatedAt")]
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("UpdatedAt")]
    public DateTime? UpdatedAt { get; set; }
}

