using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 监测链接设置配置
/// </summary>
public class TrackUrlSettingConfig
{
    /// <summary>
    /// 监测链接类型，区分使用监测链接组或者自定义链接
    /// 允许值：CUSTOM 自定义链接（默认值）、GROUP_ID 监测链接组
    /// </summary>
    [JsonPropertyName("track_url_type")]
    public string? TrackUrlType { get; set; } = "CUSTOM";
    
    /// <summary>
    /// 监测链接组id
    /// </summary>
    [JsonPropertyName("track_url_group_id")]
    public long? TrackUrlGroupId { get; set; }
    
    /// <summary>
    /// 展示（监测链接）
    /// </summary>
    [JsonPropertyName("track_url")]
    public List<string>? TrackUrl { get; set; }
    
    /// <summary>
    /// 点击（监测链接），只允许传入1个
    /// </summary>
    [JsonPropertyName("action_track_url")]
    public List<string>? ActionTrackUrl { get; set; }
    
    /// <summary>
    /// 激活检测链接，只允许传入1个
    /// </summary>
    [JsonPropertyName("active_track_url")]
    public List<string>? ActiveTrackUrl { get; set; }
    
    /// <summary>
    /// 视频有效播放（监测链接），只允许传入1个
    /// </summary>
    [JsonPropertyName("video_play_effective_track_url")]
    public List<string>? VideoPlayEffectiveTrackUrl { get; set; }
    
    /// <summary>
    /// 视频播完（监测链接），只允许传入1个
    /// </summary>
    [JsonPropertyName("video_play_done_track_url")]
    public List<string>? VideoPlayDoneTrackUrl { get; set; }
    
    /// <summary>
    /// 视频开始播放（监测链接），只允许传入1个
    /// </summary>
    [JsonPropertyName("video_play_first_track_url")]
    public List<string>? VideoPlayFirstTrackUrl { get; set; }
    
    /// <summary>
    /// 数据发送方式，允许值：SERVER_SEND 服务器端上传（默认值）, CLIENT_SEND 客户端上传
    /// </summary>
    [JsonPropertyName("send_type")]
    public string? SendType { get; set; } = "SERVER_SEND";
}

