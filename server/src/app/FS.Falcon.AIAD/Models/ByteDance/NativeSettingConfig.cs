using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 推广产品为抖音号时的配置
/// </summary>
public class NativeSettingConfig
{
    /// <summary>
    /// 抖音号id，可通过【获取抖音号授权关系】接口获取
    /// </summary>
    [JsonPropertyName("aweme_id")]
    public string? AwemeId { get; set; }
}

