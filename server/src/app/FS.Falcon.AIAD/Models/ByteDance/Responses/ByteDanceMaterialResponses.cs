using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance.Responses;

/// <summary>
/// 图片上传响应
/// 参考文档：https://open.oceanengine.com/labels/7/docs/1696710600176640
/// </summary>
public class ByteDanceImageUploadResponse
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }
    
    [JsonPropertyName("size")]
    public long? Size { get; set; }
    
    [JsonPropertyName("width")]
    public int? Width { get; set; }
    
    [JsonPropertyName("height")]
    public int? Height { get; set; }
    
    [JsonPropertyName("url")]
    public string? Url { get; set; }
    
    [JsonPropertyName("format")]
    public string? Format { get; set; }
    
    [JsonPropertyName("signature")]
    public string? Signature { get; set; }
    
    [JsonPropertyName("material_id")]
    public long? MaterialId { get; set; }
}

