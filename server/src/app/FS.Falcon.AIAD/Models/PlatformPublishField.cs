namespace FS.Falcon.AIAD.Models;

/// <summary>
/// 平台发布字段配置
/// </summary>
public class PlatformPublishField
{
    /// <summary>
    /// 字段键（参数名）
    /// </summary>
    public string Key { get; set; } = string.Empty;
    
    /// <summary>
    /// 字段标签（显示名称）
    /// </summary>
    public string Label { get; set; } = string.Empty;
    
    /// <summary>
    /// 字段描述
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// 字段类型（text, number, select, checkbox, date, array, object）
    /// </summary>
    public string Type { get; set; } = "text";
    
    /// <summary>
    /// 是否必填
    /// </summary>
    public bool Required { get; set; }
    
    /// <summary>
    /// 默认值
    /// </summary>
    public object? DefaultValue { get; set; }
    
    /// <summary>
    /// 占位符
    /// </summary>
    public string? Placeholder { get; set; }
    
    /// <summary>
    /// 最小值（用于number类型）
    /// </summary>
    public double? Min { get; set; }
    
    /// <summary>
    /// 最大值（用于number类型）
    /// </summary>
    public double? Max { get; set; }
    
    /// <summary>
    /// 最小长度（用于text/array类型）
    /// </summary>
    public int? MinLength { get; set; }
    
    /// <summary>
    /// 最大长度（用于text/array类型）
    /// </summary>
    public int? MaxLength { get; set; }
    
    /// <summary>
    /// 最小元素数量（用于array类型）
    /// </summary>
    public int? MinItems { get; set; }
    
    /// <summary>
    /// 最大元素数量（用于array类型）
    /// </summary>
    public int? MaxItems { get; set; }
    
    /// <summary>
    /// 选项列表（用于select类型）
    /// </summary>
    public List<FieldOption>? Options { get; set; }
    
    /// <summary>
    /// 子字段（用于object/array类型）
    /// </summary>
    public List<PlatformPublishField>? Fields { get; set; }
    
    /// <summary>
    /// 条件显示：依赖的字段键
    /// </summary>
    public string? DependsOn { get; set; }
    
    /// <summary>
    /// 条件显示：依赖字段的值（当依赖字段等于此值时显示）
    /// </summary>
    public string? DependsOnValue { get; set; }
    
    /// <summary>
    /// 分组名称
    /// </summary>
    public string? Group { get; set; }
    
    /// <summary>
    /// 显示顺序
    /// </summary>
    public int Order { get; set; }
}

/// <summary>
/// 字段选项
/// </summary>
public class FieldOption
{
    public string Value { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

