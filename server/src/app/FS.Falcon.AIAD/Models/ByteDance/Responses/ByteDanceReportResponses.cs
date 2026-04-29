using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance.Responses;

/// <summary>
/// 报告响应
/// </summary>
public class ByteDanceReportResponse
{
    [JsonPropertyName("list")]
    public List<ByteDanceReportData>? List { get; set; }
}

/// <summary>
/// 报告数据
/// </summary>
public class ByteDanceReportData
{
    [JsonPropertyName("date")]
    public DateTime? Date { get; set; }
    
    [JsonPropertyName("show")]
    public long? Impressions { get; set; }
    
    [JsonPropertyName("click")]
    public long? Clicks { get; set; }
    
    [JsonPropertyName("cost")]
    public decimal? Cost { get; set; }
    
    [JsonPropertyName("convert")]
    public long? Conversions { get; set; }
    
    [JsonPropertyName("convert_value")]
    public decimal? ConversionValue { get; set; }
    
    [JsonPropertyName("ctr")]
    public decimal? Ctr { get; set; }
    
    [JsonPropertyName("cpc")]
    public decimal? Cpc { get; set; }
    
    [JsonPropertyName("cpa")]
    public decimal? Cpa { get; set; }
    
    [JsonPropertyName("roi")]
    public decimal? Roi { get; set; }
    
    [JsonPropertyName("convert_rate")]
    public decimal? ConvertRate { get; set; }
}

