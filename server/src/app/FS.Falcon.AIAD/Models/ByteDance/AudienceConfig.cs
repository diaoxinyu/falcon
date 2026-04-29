using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 用户定向配置
/// </summary>
public class AudienceConfig
{
    /// <summary>
    /// 定向包ID
    /// </summary>
    [JsonPropertyName("audience_package_id")]
    public long? AudiencePackageId { get; set; }
    
    /// <summary>
    /// 地域类型允许值: BUSINESS_DISTRICT 商圈、REGION 行政区域、OVERSEA 海外区域、NONE 不限
    /// </summary>
    [JsonPropertyName("district")]
    public string? District { get; set; }
    
    /// <summary>
    /// 从地图添加(地图位置)，district为 "BUSINESS_DISTRICT" 时填写
    /// </summary>
    [JsonPropertyName("geolocation")]
    public List<GeolocationConfig>? Geolocation { get; set; }
    
    /// <summary>
    /// 行政区域版本号
    /// </summary>
    [JsonPropertyName("region_version")]
    public string? RegionVersion { get; set; }
    
    /// <summary>
    /// 地域定向省市或者区县列表
    /// </summary>
    [JsonPropertyName("city")]
    public List<long>? City { get; set; }
    
    /// <summary>
    /// 位置类型允许值：CURRENT 正在该地区的用户，HOME 居住在该地区的用户，TRAVEL 到该地区旅行的用户，ALL 该地区内的所有用户
    /// </summary>
    [JsonPropertyName("location_type")]
    public string? LocationType { get; set; }
    
    /// <summary>
    /// 性别，允许值：GENDER_FEMALE、GENDER_MALE、NONE
    /// </summary>
    [JsonPropertyName("gender")]
    public string? Gender { get; set; }
    
    /// <summary>
    /// 年龄
    /// </summary>
    [JsonPropertyName("age")]
    public List<string>? Age { get; set; }
    
    /// <summary>
    /// 定向人群包列表（自定义人群）
    /// </summary>
    [JsonPropertyName("retargeting_tags_include")]
    public List<long>? RetargetingTagsInclude { get; set; }
    
    /// <summary>
    /// 排除人群包列表（自定义人群）
    /// </summary>
    [JsonPropertyName("retargeting_tags_exclude")]
    public List<long>? RetargetingTagsExclude { get; set; }
    
    /// <summary>
    /// 行为兴趣允许值：UNLIMITED 不限、CUSTOM 自定义、RECOMMEND 系统推荐
    /// </summary>
    [JsonPropertyName("interest_action_mode")]
    public string? InterestActionMode { get; set; }
    
    /// <summary>
    /// 用户发生行为天数，interest_action_mode = CUSTOM 时有效
    /// </summary>
    [JsonPropertyName("action_days")]
    public int? ActionDays { get; set; }
    
    /// <summary>
    /// 行为类目词
    /// </summary>
    [JsonPropertyName("action_categories")]
    public List<long>? ActionCategories { get; set; }
    
    /// <summary>
    /// 行为关键词
    /// </summary>
    [JsonPropertyName("action_words")]
    public List<long>? ActionWords { get; set; }
    
    /// <summary>
    /// 兴趣类目词
    /// </summary>
    [JsonPropertyName("interest_categories")]
    public List<long>? InterestCategories { get; set; }
    
    /// <summary>
    /// 兴趣关键词
    /// </summary>
    [JsonPropertyName("interest_words")]
    public List<long>? InterestWords { get; set; }
    
    /// <summary>
    /// 投放平台列表，允许值：ANDROID、IOS、HARMONY
    /// </summary>
    [JsonPropertyName("platform")]
    public List<string>? Platform { get; set; }
    
    /// <summary>
    /// 最低安卓版本
    /// </summary>
    [JsonPropertyName("android_osv")]
    public string? AndroidOsv { get; set; }
    
    /// <summary>
    /// 最低IOS版本
    /// </summary>
    [JsonPropertyName("ios_osv")]
    public string? IosOsv { get; set; }
    
    /// <summary>
    /// 鸿蒙版本，允许值：5.0
    /// </summary>
    [JsonPropertyName("harmony_osv")]
    public string? HarmonyOsv { get; set; }
    
    /// <summary>
    /// 设备类型，允许值：MOBILE、PAD
    /// </summary>
    [JsonPropertyName("device_type")]
    public List<string>? DeviceType { get; set; }
    
    /// <summary>
    /// 网络类型，允许值：WIFI、2G、3G、4G、5G
    /// </summary>
    [JsonPropertyName("ac")]
    public List<string>? Ac { get; set; }
    
    /// <summary>
    /// 运营商，允许值: MOBILE, UNICOM, TELCOM
    /// </summary>
    [JsonPropertyName("carrier")]
    public List<string>? Carrier { get; set; }
    
    /// <summary>
    /// 运营商号段开关，允许值：ON 开启 / OFF 关闭
    /// </summary>
    [JsonPropertyName("carrier_region_optimize")]
    public string? CarrierRegionOptimize { get; set; }
    
    /// <summary>
    /// 过滤已安装，允许值：UNLIMITED 不限（默认值）、FILTER 过滤、TARGETING 定向
    /// </summary>
    [JsonPropertyName("hide_if_exists")]
    public string? HideIfExists { get; set; }
    
    /// <summary>
    /// 过滤已转化用户
    /// </summary>
    [JsonPropertyName("hide_if_converted")]
    public string? HideIfConverted { get; set; }
    
    /// <summary>
    /// 过滤时间范围
    /// </summary>
    [JsonPropertyName("converted_time_duration")]
    public string? ConvertedTimeDuration { get; set; }
    
    /// <summary>
    /// 自定义过滤事件
    /// </summary>
    [JsonPropertyName("filter_event")]
    public List<string>? FilterEvent { get; set; }
    
    /// <summary>
    /// 过滤高活跃用户，允许值：ON 过滤, OFF 不过滤（默认值）
    /// </summary>
    [JsonPropertyName("filter_aweme_abnormal_active")]
    public string? FilterAwemeAbnormalActive { get; set; }
    
    /// <summary>
    /// 过滤高关注数用户，允许值：1000、500、200
    /// </summary>
    [JsonPropertyName("filter_aweme_fans_count")]
    public int? FilterAwemeFansCount { get; set; }
    
    /// <summary>
    /// 过滤自己的粉丝，允许值：ON 过滤, OFF 不过滤（默认值）
    /// </summary>
    [JsonPropertyName("filter_own_aweme_fans")]
    public string? FilterOwnAwemeFans { get; set; }
    
    /// <summary>
    /// 手机品牌
    /// </summary>
    [JsonPropertyName("device_brand")]
    public List<string>? DeviceBrand { get; set; }
    
    /// <summary>
    /// 手机价格，传入价格区间
    /// </summary>
    [JsonPropertyName("launch_price")]
    public List<int>? LaunchPrice { get; set; }
    
    /// <summary>
    /// 可放开定向，允许值：AGE 年龄、REGION 地域、GENDER 性别、CUSTOM_AUDIENCE 自定人群-定向
    /// </summary>
    [JsonPropertyName("auto_extend_targets")]
    public List<string>? AutoExtendTargets { get; set; }
    
    // ========== DPA商品定向相关 ==========
    
    /// <summary>
    /// 地域匹配-商品所在城市开启时，仅将商品投放给位于该商品设置的可投城市的用户
    /// 允许值：OFF（默认值），ON
    /// </summary>
    [JsonPropertyName("dpa_city")]
    public string? DpaCity { get; set; }
    
    /// <summary>
    /// 地域匹配-适地性服务开启时，根据用户的地理位置信息，给用户投放位于其附近的产品
    /// 允许值：OFF，ON（默认值：OFF）
    /// </summary>
    [JsonPropertyName("dpa_lbs")]
    public string? DpaLbs { get; set; }
    
    /// <summary>
    /// RTA重定向开关，默认值：OFF，允许值：OFF，ON
    /// </summary>
    [JsonPropertyName("dpa_rta_switch")]
    public string? DpaRtaSwitch { get; set; }
    
    /// <summary>
    /// RTA策略ID
    /// </summary>
    [JsonPropertyName("rta_id")]
    public long? RtaId { get; set; }
    
    /// <summary>
    /// RTA推荐逻辑，ONLY 仅RTA推荐商品，MORE 基于RTA推荐更多商品
    /// </summary>
    [JsonPropertyName("dpa_rta_recommend_type")]
    public string? DpaRtaRecommendType { get; set; }
    
    /// <summary>
    /// 商品投放范围，分类列表
    /// </summary>
    [JsonPropertyName("dpa_categories")]
    public List<long>? DpaCategories { get; set; }
    
    /// <summary>
    /// 自定义筛选条件（商品投放条件）
    /// </summary>
    [JsonPropertyName("dpa_product_target")]
    public List<DpaProductTargetConfig>? DpaProductTarget { get; set; }
}

/// <summary>
/// 地图位置配置
/// </summary>
public class GeolocationConfig
{
    /// <summary>
    /// 半径，单位为m，允许值为：3000～30000，默认值为6000
    /// </summary>
    [JsonPropertyName("radius")]
    public int? Radius { get; set; }
    
    /// <summary>
    /// 地点名称
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }
    
    /// <summary>
    /// 经度
    /// </summary>
    [JsonPropertyName("long")]
    public float? Long { get; set; }
    
    /// <summary>
    /// 纬度
    /// </summary>
    [JsonPropertyName("lat")]
    public float? Lat { get; set; }
}

/// <summary>
/// DPA商品定向筛选条件
/// </summary>
public class DpaProductTargetConfig
{
    /// <summary>
    /// 筛选字段
    /// </summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }
    
    /// <summary>
    /// 定向规则，允许值：=、!=、>、<、notEmpty
    /// </summary>
    [JsonPropertyName("rule")]
    public string? Rule { get; set; }
    
    /// <summary>
    /// 字段类型，允许值：int、double、long、string
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    
    /// <summary>
    /// 规则值
    /// </summary>
    [JsonPropertyName("value")]
    public string? Value { get; set; }
}

