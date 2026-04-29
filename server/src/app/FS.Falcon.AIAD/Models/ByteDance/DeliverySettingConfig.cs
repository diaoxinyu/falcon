using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 投放设置配置（排期、预算、出价）
/// </summary>
public class DeliverySettingConfig
{
    /// <summary>
    /// 投放时间类型，允许值：
    /// SCHEDULE_FROM_NOW 从今天起长期投放
    /// SCHEDULE_START_END 设置开始和结束日期
    /// SCHEDULE_7_DAYS 7日稳投
    /// </summary>
    [JsonPropertyName("schedule_type")]
    public string? ScheduleType { get; set; }
    
    /// <summary>
    /// 投放起始时间，当schedule_type = SCHEDULE_START_END 时必填
    /// 格式：2017-01-01 精确到天
    /// </summary>
    [JsonPropertyName("start_time")]
    public string? StartTime { get; set; }
    
    /// <summary>
    /// 投放结束时间，当schedule_type = SCHEDULE_START_END 时必填
    /// 格式：2017-01-01 精确到天
    /// </summary>
    [JsonPropertyName("end_time")]
    public string? EndTime { get; set; }
    
    /// <summary>
    /// 投放时段，默认全时段投放
    /// 格式是48*7位字符串，且都是0或1
    /// </summary>
    [JsonPropertyName("schedule_time")]
    public string? ScheduleTime { get; set; }
    
    /// <summary>
    /// 直播每日投放时长，单位：小时，限制范围：[0.5,24]
    /// </summary>
    [JsonPropertyName("live_duration")]
    public float? LiveDuration { get; set; }
    
    /// <summary>
    /// 过滤夜间投放，仅当landing_type = LINK 销售线索且delivery_mode = PROCEDURAL 自动投放时支持传入
    /// 枚举值：ON 过滤开启, OFF 过滤不开启
    /// </summary>
    [JsonPropertyName("filter_night_switch")]
    public string? FilterNightSwitch { get; set; }
    
    /// <summary>
    /// 深度优化方式
    /// </summary>
    [JsonPropertyName("deep_bid_type")]
    public string? DeepBidType { get; set; }
    
    /// <summary>
    /// 竞价策略，允许值：CUSTOM 稳定成本, NO_BID 最大转化投放, UPPER_CONTROL 最优成本
    /// </summary>
    [JsonPropertyName("bid_type")]
    public string? BidType { get; set; }
    
    /// <summary>
    /// 项目成本稳投，允许值：ON 开启, OFF 不开启
    /// </summary>
    [JsonPropertyName("project_custom")]
    public string? ProjectCustom { get; set; }
    
    /// <summary>
    /// 点击出价/展示出价，取值范围：0.2-999
    /// </summary>
    [JsonPropertyName("bid")]
    public float? Bid { get; set; }
    
    /// <summary>
    /// 项目预算类型，允许值：
    /// BUDGET_MODE_INFINITE 不限
    /// BUDGET_MODE_DAY 日预算
    /// BUDGET_MODE_TOTAL 总预算
    /// </summary>
    [JsonPropertyName("budget_mode")]
    public string? BudgetMode { get; set; }
    
    /// <summary>
    /// 项目预算，单位为元
    /// </summary>
    [JsonPropertyName("budget")]
    public decimal? Budget { get; set; }
    
    /// <summary>
    /// 付费方式，允许值：
    /// PRICING_CPM 按展示付费
    /// PRICING_CPC 按点击付费
    /// PRICING_OCPM 目标转化出价-按展示付费（默认值）
    /// PRICING_OCPC 目标转化出价-按点击付费
    /// </summary>
    [JsonPropertyName("pricing")]
    public string? Pricing { get; set; }
    
    /// <summary>
    /// 目标转化出价/预期成本，取值范围：0.01-10000元
    /// </summary>
    [JsonPropertyName("cpa_bid")]
    public float? CpaBid { get; set; }
    
    /// <summary>
    /// 深度优化出价，deep_bid_type = DEEP_BID_MIN 时必填。取值范围：0.1~10000元
    /// </summary>
    [JsonPropertyName("deep_cpabid")]
    public float? DeepCpabid { get; set; }
    
    /// <summary>
    /// ROI系数
    /// </summary>
    [JsonPropertyName("roi_goal")]
    public float? RoiGoal { get; set; }
    
    /// <summary>
    /// 首日roi系数，范围(0,5]，精度：保留小数点后四位
    /// </summary>
    [JsonPropertyName("first_roi_goal")]
    public double? FirstRoiGoal { get; set; }
    
    /// <summary>
    /// 7日ROI系数，范围[0.01,5]
    /// </summary>
    [JsonPropertyName("seven_roi_goal")]
    public float? SevenRoiGoal { get; set; }
    
    /// <summary>
    /// 电商平台多ROI系数
    /// </summary>
    [JsonPropertyName("shop_multi_roi_goals")]
    public List<ShopMultiRoiGoalConfig>? ShopMultiRoiGoals { get; set; }
    
    /// <summary>
    /// 支持预算择优分配，允许值：ON 开启，OFF 不开启（默认值）
    /// </summary>
    [JsonPropertyName("budget_optimize_switch")]
    public string? BudgetOptimizeSwitch { get; set; }
    
    /// <summary>
    /// 续投，仅当delivery_type = DURATION 搜索广告极速智投时必填
    /// 允许值：OFF 关闭（默认值），ON 开启
    /// </summary>
    [JsonPropertyName("search_continue_delivery")]
    public string? SearchContinueDelivery { get; set; }
}

/// <summary>
/// 电商平台多ROI系数配置
/// </summary>
public class ShopMultiRoiGoalConfig
{
    /// <summary>
    /// ROI系数，范围(0.01,100]，精度：最多保留小数点后四位
    /// </summary>
    [JsonPropertyName("roi_goal")]
    public float? RoiGoal { get; set; }
    
    /// <summary>
    /// ROI系数所属平台，允许值：PDD 拼多多, TB 淘宝, JD 京东, OTHER 其他
    /// </summary>
    [JsonPropertyName("shop_platform")]
    public string? ShopPlatform { get; set; }
}

