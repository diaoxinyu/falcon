namespace FS.Falcon.Abstract.ConfigSchema;

/// <summary>
/// 配置元数据，用于承载配置项或配置类的元数据信息
/// </summary>
public class ConfigMeta
{
    public int InGroupIndex { get; set; }
    public int GroupIndex { get; set; }
    public string? GroupKey { get; set; }
    public string? GroupDisplayName { get; set; }

    public string Key { get; set; }

    /// <summary>
    /// 标题/名称（用于 UI 显示）
    /// </summary>
    public string? Title { get; set; }
    
    /// <summary>
    /// 描述（用于 UI 提示）
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// 是否必填
    /// </summary>
    public bool Required { get; set; }
    
    /// <summary>
    /// 默认值
    /// </summary>
    public object? DefaultValue { get; set; }

    
    /// <summary>
    /// 显示顺序
    /// </summary>
    public int Order { get; set; }
    
    /// <summary>
    /// 值类型（如果不指定，将从属性类型自动推断）
    /// </summary>
    public ConfigValueType? ValueType { get; set; }
    
    /// <summary>
    /// 是否为数组类型
    /// </summary>
    public bool IsArray { get; set; }
    
    /// <summary>
    /// 最小值（用于数字类型）
    /// </summary>
    public double? Minimum { get; set; }
    
    /// <summary>
    /// 最大值（用于数字类型）
    /// </summary>
    public double? Maximum { get; set; }
    
    /// <summary>
    /// 枚举项数组（仅用于 Enum 类型）
    /// </summary>
    public EnumItem[]? Enum { get; set; }
    
    /// <summary>
    /// 字符串最小长度（仅用于 String 类型）
    /// </summary>
    public int? MinLength { get; set; }
    
    /// <summary>
    /// 字符串最大长度（仅用于 String 类型）
    /// </summary>
    public int? MaxLength { get; set; }
    
    /// <summary>
    /// 数组最小元素数量（仅用于 Array 类型）
    /// </summary>
    public int? MinItems { get; set; }
    
    /// <summary>
    /// 数组最大元素数量（仅用于 Array 类型）
    /// </summary>
    public int? MaxItems { get; set; }
    
    /// <summary>
    /// 是否为租户配置（true=租户配置，false=平台配置）
    /// 默认为 false（平台配置）
    /// </summary>
    public bool IsTenantConfig { get; set; }

    /// <summary>
    /// 条件显示：该分组依赖于哪个配置项的键（当该配置项的值匹配时，才显示此分组）
    /// </summary>
    public string? ConditionalGroupKey { get; set; }

    /// <summary>
    /// 条件显示：当依赖配置项的值在这个列表中时，才显示该分组（支持多个值，用逗号分隔）
    /// </summary>
    public string? ConditionalGroupValues { get; set; }
    
    /// <summary>
    /// 默认构造函数
    /// </summary>
    public ConfigMeta()
    {
    }
    
    /// <summary>
    /// 基于 ConfigItemAttribute 构造 ConfigMeta
    /// </summary>
    /// <param name="attribute">配置项特性</param>
    public ConfigMeta(ConfigItemAttribute attribute)
    {
        if (attribute == null)
            throw new ArgumentNullException(nameof(attribute));
        
        Key = attribute.Key;
        Title = attribute.Title;
        Description = attribute.Description;
        Required = attribute.Required;
        DefaultValue = attribute.DefaultValue;

        Order = attribute.Order;
        ValueType = attribute.ValueType;
        IsArray = attribute.IsArray;
        Minimum = attribute.Minimum;
        Maximum = attribute.Maximum;
        Enum = attribute.Enum;
        MinLength = attribute.MinLength;
        MaxLength = attribute.MaxLength;
        IsTenantConfig = attribute.IsTenantConfig;
        InGroupIndex = attribute.InGroupIndex;
        GroupIndex = attribute.GroupIndex;
        GroupKey = attribute.GroupKey;
        GroupDisplayName = attribute.GroupDisplayName;
        ConditionalGroupKey = attribute.ConditionalGroupKey;
        ConditionalGroupValues = attribute.ConditionalGroupValues;
    }
    
    /// <summary>
    /// 从 ConfigItemAttribute 创建 ConfigMeta 实例
    /// </summary>
    /// <param name="attribute">配置项特性，可以为 null</param>
    /// <returns>ConfigMeta 实例，如果 attribute 为 null 则返回 null</returns>
    public static ConfigMeta? FromAttribute(ConfigItemAttribute? attribute)
    {
        return attribute == null ? null : new ConfigMeta(attribute);
    }
}

