using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 巨量引擎项目配置（对应创建项目接口的所有参数）
/// 参考文档：https://open.oceanengine.com/labels/7/docs/1740868093375503
/// </summary>
public class ByteDanceProjectConfig
{
    // ========== 基础参数 ==========
    
    /// <summary>
    /// 项目状态，允许值: ENABLE 开启（默认值）, DISABLE 关闭
    /// </summary>
    [JsonPropertyName("operation")]
    public string? Operation { get; set; } = "ENABLE";
    
    /// <summary>
    /// 投放模式，允许值：MANUAL 手动投放(默认值）、PROCEDURAL 自动投放
    /// </summary>
    [JsonPropertyName("delivery_mode")]
    public string? DeliveryMode { get; set; } = "MANUAL";
    
    /// <summary>
    /// 推广目的，允许值：APP, LINK, MICRO_GAME, SHOP, QUICK_APP, NATIVE_ACTION, DPA
    /// </summary>
    [Required]
    [JsonPropertyName("landing_type")]
    public string LandingType { get; set; } = string.Empty;
    
    /// <summary>
    /// 子目标，当 landing_type = APP 有效且必填
    /// 允许值：DOWNLOAD 应用下载、LAUNCH 应用调起、RESERVE 预约下载
    /// </summary>
    [JsonPropertyName("app_promotion_type")]
    public string? AppPromotionType { get; set; }
    
    /// <summary>
    /// 营销场景，允许值：VIDEO_AND_IMAGE 短视频/图片，LIVE 直播
    /// </summary>
    [Required]
    [JsonPropertyName("marketing_goal")]
    public string MarketingGoal { get; set; } = string.Empty;
    
    /// <summary>
    /// 广告类型，允许值：ALL 通投广告, SEARCH 搜索广告
    /// </summary>
    [Required]
    [JsonPropertyName("ad_type")]
    public string AdType { get; set; } = string.Empty;
    
    /// <summary>
    /// 投放类型，不传默认为 NORMAL 常规投放
    /// 允许值：NORMAL 常规投放（默认值）, DURATION 极速智投, UBX_INTELLIGENT 智能托管
    /// </summary>
    [JsonPropertyName("delivery_type")]
    public string? DeliveryType { get; set; } = "NORMAL";
    
    /// <summary>
    /// 预算组ID
    /// </summary>
    [JsonPropertyName("budget_group_id")]
    public long? BudgetGroupId { get; set; }
    
    /// <summary>
    /// 是否开启AIGC动态创意，枚举值：ON 开启, OFF 关闭
    /// </summary>
    [JsonPropertyName("aigc_dynamic_creative_switch")]
    public string? AigcDynamicCreativeSwitch { get; set; }
    
    /// <summary>
    /// 星广联投任务ID
    /// </summary>
    [JsonPropertyName("star_task_id")]
    public long? StarTaskId { get; set; }
    
    /// <summary>
    /// 星广联投自动优选素材开关，枚举值：ON 开启, OFF 关闭
    /// </summary>
    [JsonPropertyName("star_auto_material_addition_switch")]
    public string? StarAutoMaterialAdditionSwitch { get; set; }
    
    /// <summary>
    /// 星广联投全自动化开关，枚举值：ON 开启, OFF 关闭
    /// </summary>
    [JsonPropertyName("star_auto_delivery_switch")]
    public string? StarAutoDeliverySwitch { get; set; }
    
    /// <summary>
    /// RTA重定向（仅适用于联合出价项目）
    /// </summary>
    [JsonPropertyName("rta_id")]
    public long? RtaId { get; set; }
    
    // ========== 搜索快投 ==========
    
    /// <summary>
    /// 出价系数，取值范围 [1.00,2.00]
    /// </summary>
    [JsonPropertyName("search_bid_ratio")]
    public float? SearchBidRatio { get; set; }
    
    /// <summary>
    /// 定向拓展，允许值：ON 开启（默认值），OFF 关闭
    /// </summary>
    [JsonPropertyName("audience_extend")]
    public string? AudienceExtend { get; set; } = "ON";
    
    // ========== 搜索关键词 ==========
    
    /// <summary>
    /// 待添加搜索关键词列表
    /// </summary>
    [JsonPropertyName("keywords")]
    public List<KeywordConfig>? Keywords { get; set; }
    
    // ========== 搜索蓝海流量投放 ==========
    
    /// <summary>
    /// 搜索蓝海流量投放相关参数
    /// </summary>
    [JsonPropertyName("blue_flow_package")]
    public BlueFlowPackageConfig? BlueFlowPackage { get; set; }
    
    // ========== 商品 ==========
    
    /// <summary>
    /// 关联产品投放相关参数
    /// </summary>
    [JsonPropertyName("related_product")]
    public RelatedProductConfig? RelatedProduct { get; set; }
    
    // ========== 推广产品与投放载体 ==========
    
    /// <summary>
    /// 下载链接，landing_type=APP 子目标为 DOWNLOAD 或者 LAUNCH 时有效且必填
    /// </summary>
    [JsonPropertyName("download_url")]
    public string? DownloadUrl { get; set; }
    
    /// <summary>
    /// 应用名称
    /// </summary>
    [JsonPropertyName("app_name")]
    public string? AppName { get; set; }
    
    /// <summary>
    /// 下载类型
    /// </summary>
    [JsonPropertyName("download_type")]
    public string? DownloadType { get; set; }
    
    /// <summary>
    /// 优先从应用商店下载（下载模式）
    /// </summary>
    [JsonPropertyName("download_mode")]
    public string? DownloadMode { get; set; }
    
    /// <summary>
    /// 快应用资产id
    /// </summary>
    [JsonPropertyName("quick_app_id")]
    public long? QuickAppId { get; set; }
    
    /// <summary>
    /// 调起方式，允许值：DIRECT_OPEN 直接调起（默认值）、EXTERNAL_OPEN 落地页调起
    /// </summary>
    [JsonPropertyName("launch_type")]
    public string? LaunchType { get; set; }
    
    /// <summary>
    /// 投放内容，当landing_type = NATIVE_ACTION && marketing_goal=短视频/图文时有效
    /// </summary>
    [JsonPropertyName("promotion_type")]
    public string? PromotionType { get; set; }
    
    /// <summary>
    /// 直达链接类型，允许值: NONE 不启用, DPA 商品库所含链接, CUSTOM 自定义链接
    /// </summary>
    [JsonPropertyName("open_url_type")]
    public string? OpenUrlType { get; set; }
    
    /// <summary>
    /// 直达链接检测参数
    /// </summary>
    [JsonPropertyName("open_url_params")]
    public string? OpenUrlParams { get; set; }
    
    /// <summary>
    /// 直达链接字段选择，当open_url_type为 DPA 必填
    /// </summary>
    [JsonPropertyName("open_url_field")]
    public string? OpenUrlField { get; set; }
    
    /// <summary>
    /// Deeplink直达链接
    /// </summary>
    [JsonPropertyName("open_url")]
    public string? OpenUrl { get; set; }
    
    /// <summary>
    /// ulink直达链接备用链接类型，枚举值：UNIVERSAL_LINK（默认值）、APPLINK
    /// </summary>
    [JsonPropertyName("ulink_url_type")]
    public string? UlinkUrlType { get; set; }
    
    /// <summary>
    /// ulink直达链接备用链接
    /// </summary>
    [JsonPropertyName("ulink_url")]
    public string? UlinkUrl { get; set; }
    
    /// <summary>
    /// 预约下载链接，landing_type = APP 且子目标为 RESERVE 时有效且必填
    /// </summary>
    [JsonPropertyName("subscribe_url")]
    public string? SubscribeUrl { get; set; }
    
    /// <summary>
    /// 资产类型，landing_type = LINK 或 SHOP 或 NATIVE_ACTION 时有效
    /// </summary>
    [JsonPropertyName("asset_type")]
    public string? AssetType { get; set; }
    
    /// <summary>
    /// 多投放载体，允许值：ORANGE_AND_AWEME 优选投放橙子落地页和抖音主页
    /// </summary>
    [JsonPropertyName("multi_asset_type")]
    public string? MultiAssetType { get; set; }
    
    /// <summary>
    /// 小程序类型，仅当landing_type = MICRO_GAME 时有效且必填
    /// </summary>
    [JsonPropertyName("micro_promotion_type")]
    public string? MicroPromotionType { get; set; }
    
    /// <summary>
    /// DPA广告类型，当landing_type为dpa时有效且必填
    /// 允许值: DPA_LINK 落地页、DPA_APP 应用下载
    /// </summary>
    [JsonPropertyName("dpa_adtype")]
    public string? DpaAdtype { get; set; }
    
    /// <summary>
    /// 微信、字节小程序/小游戏资产id
    /// </summary>
    [JsonPropertyName("micro_app_instance_id")]
    public long? MicroAppInstanceId { get; set; }
    
    /// <summary>
    /// 推广产品为抖音号时，需要填写抖音号信息
    /// </summary>
    [JsonPropertyName("native_setting")]
    public NativeSettingConfig? NativeSetting { get; set; }
    
    // ========== 优化目标 ==========
    
    /// <summary>
    /// 优化目标
    /// </summary>
    [JsonPropertyName("optimize_goal")]
    public OptimizeGoalConfig? OptimizeGoal { get; set; }
    
    // ========== 投放版位 ==========
    
    /// <summary>
    /// 广告版位
    /// </summary>
    [JsonPropertyName("delivery_range")]
    public DeliveryRangeConfig? DeliveryRange { get; set; }
    
    // ========== 用户定向 ==========
    
    /// <summary>
    /// 定向设置
    /// </summary>
    [JsonPropertyName("audience")]
    public AudienceConfig? Audience { get; set; }
    
    // ========== 排期、预算、出价 ==========
    
    /// <summary>
    /// 投放设置
    /// </summary>
    [JsonPropertyName("delivery_setting")]
    public DeliverySettingConfig? DeliverySetting { get; set; }
    
    // ========== 监测链接 ==========
    
    /// <summary>
    /// 监测链接设置
    /// </summary>
    [JsonPropertyName("track_url_setting")]
    public TrackUrlSettingConfig? TrackUrlSetting { get; set; }
}

