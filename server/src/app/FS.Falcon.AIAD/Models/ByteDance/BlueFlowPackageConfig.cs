using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 搜索蓝海流量投放配置
/// </summary>
public class BlueFlowPackageConfig
{
    /// <summary>
    /// 蓝海流量设置，允许值：ON 启用、OFF 不启用
    /// </summary>
    [JsonPropertyName("blue_flow_package_setting")]
    public string? BlueFlowPackageSetting { get; set; }
    
    /// <summary>
    /// 蓝海流量包ID，可通过【查询蓝海流量包】查询
    /// 仅当blue_flow_package_setting = ON 启用蓝海流量投放时有效且必填
    /// </summary>
    [JsonPropertyName("blue_flow_package_id")]
    public long? BlueFlowPackageId { get; set; }
    
    /// <summary>
    /// 蓝海关键词
    /// 仅delivery_type = DURATION 极速智投场景下传入有效
    /// </summary>
    [JsonPropertyName("blue_flow_keyword_name")]
    public List<string>? BlueFlowKeywordName { get; set; }
}

