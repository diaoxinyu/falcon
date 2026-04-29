using System;

namespace FS.Falcon.Abstract.ConfigSchema;

/// <summary>
/// 配置项特性，用于描述配置项的信息和类型
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property, AllowMultiple = true)]
public class ConfigItemAttribute : Attribute
{
    public int InGroupIndex { get; set; }
    public int GroupIndex { get; set; }
    public string? GroupKey { get; set; }
    public string? GroupDisplayName { get; set; }

    public string Key { get; set; }

    /// <summary>
    /// 配置项标题（用于 UI 显示）
    /// </summary>
    public string? Title { get; set; }
    
    /// <summary>
    /// 配置项描述（用于 UI 提示）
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
    /// 数组元素类型（仅用于 Array 类型）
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
    /// 是否为租户配置（true=租户配置，false=平台配置）
    /// 默认为 false（平台配置）
    /// </summary>
    public bool IsTenantConfig { get; set; }

    /// <summary>
    /// 条件显示：该分组依赖于哪个配置项的键（当该配置项的值匹配时，才显示此分组）
    /// 例如：如果设置为 "Storage.Type"，则当 Storage.Type 的值匹配 ConditionalGroupValues 时，才显示该分组
    /// </summary>
    public string? ConditionalGroupKey { get; set; }

    /// <summary>
    /// 条件显示：当依赖配置项的值在这个列表中时，才显示该分组（支持多个值，用逗号分隔）
    /// 例如："Qiniu,Aliyun" 表示当依赖配置项的值是 "Qiniu" 或 "Aliyun" 时，才显示该分组
    /// </summary>
    public string? ConditionalGroupValues { get; set; }


    #region 基础构造函数


    /// <summary>
    /// 使用 Key 初始化，Title 默认为 Key，数据类型为 String
    /// </summary>
    /// <param name="key">配置项键</param>
    public ConfigItemAttribute(string key)
    {
        Key = key;
        Title = key;
        ValueType = ConfigValueType.String;
        Required = true;
        IsTenantConfig = false; // 默认为平台配置
    }

    /// <summary>
    /// 使用 Key 和 Title 初始化，数据类型为 String
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="title">配置项标题</param>
    public ConfigItemAttribute(string key, string title)
    {
        Key = key;
        Title = title;
        ValueType = ConfigValueType.String;
        Required = true;
        IsTenantConfig = false; // 默认为平台配置
    }

    /// <summary>
    /// 使用 Key、Title 和 Description 初始化，数据类型为 String
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="title">配置项标题</param>
    /// <param name="description">配置项描述</param>
    public ConfigItemAttribute(string key, string title, string description)
    {
        Key = key;
        Title = title;
        Description = description;
        ValueType = ConfigValueType.String;
        Required = true;
        IsTenantConfig = false; // 默认为平台配置
    }

    #endregion

    #region 类型特定构造函数

    /// <summary>
    /// 通用类型构造函数（支持 IsArray）
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="valueType">值类型</param>
    /// <param name="title">配置项标题（如果为 null，则使用 key）</param>
    /// <param name="description">配置项描述</param>
    /// <param name="required">是否必填，默认 true</param>
    /// <param name="defaultValue">默认值</param>
    /// <param name="order">显示顺序</param>
    /// <param name="isArray">是否为数组类型，默认 false</param>
    /// <param name="isTenantConfig">是否为租户配置，默认 false</param>
    /// <param name="groupKey">分组键</param>
    /// <param name="groupDisplayName">分组显示名称</param>
    /// <param name="groupIndex">分组索引（用于排序）</param>
    /// <param name="inGroupIndex">组内索引（用于排序）</param>
    public ConfigItemAttribute(
        string key,
        ConfigValueType valueType,
        string? title = null,
        string? description = null,
        bool required = true,
        object? defaultValue = null,
        int order = 0,
        bool isArray = false,
        bool isTenantConfig = false,
        string? groupKey = null,
        string? groupDisplayName = null,
        int groupIndex = 0,
        int inGroupIndex = 0)
    {
        Key = key;
        ValueType = valueType;
        Title = title ?? key;
        Description = description;
        Required = required;
        DefaultValue = defaultValue;
        Order = order;
        IsArray = isArray;
        IsTenantConfig = isTenantConfig;
        GroupKey = groupKey;
        GroupDisplayName = groupDisplayName;
        GroupIndex = groupIndex;
        InGroupIndex = inGroupIndex;
    }

    /// <summary>
    /// 数字类型构造函数（带范围约束）
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="title">配置项标题</param>
    /// <param name="valueType">值类型（应为 ConfigValueType.Number）</param>
    /// <param name="minimum">最小值（使用 double.MinValue 表示无限制）</param>
    /// <param name="maximum">最大值（使用 double.MaxValue 表示无限制）</param>
    /// <param name="defaultValue">默认值</param>
    /// <param name="description">配置项描述</param>
    /// <param name="required">是否必填，默认 true</param>
    /// <param name="isTenantConfig">是否为租户配置，默认 false</param>
    /// <param name="groupKey">分组键</param>
    /// <param name="groupDisplayName">分组显示名称</param>
    /// <param name="groupIndex">分组索引（用于排序）</param>
    /// <param name="inGroupIndex">组内索引（用于排序）</param>
    public ConfigItemAttribute(
        string key,
        string title,
        ConfigValueType valueType,
        double minimum,
        double maximum,
        object? defaultValue = null,
        string? description = null,
        bool required = true,
        bool isTenantConfig = false,
        string? groupKey = null,
        string? groupDisplayName = null,
        int groupIndex = 0,
        int inGroupIndex = 0)
    {
        Key = key;
        Title = title;
        Description = description;
        Required = required;
        DefaultValue = defaultValue;
        ValueType = valueType;
        IsTenantConfig = isTenantConfig;
        GroupKey = groupKey;
        GroupDisplayName = groupDisplayName;
        GroupIndex = groupIndex;
        InGroupIndex = inGroupIndex;
        // 只有当不是默认值时才设置
        if (minimum != double.MinValue)
            Minimum = minimum;
        if (maximum != double.MaxValue)
            Maximum = maximum;
    }
    
    /// <summary>
    /// 数字类型构造函数（带范围约束和 IsArray）
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="title">配置项标题</param>
    /// <param name="valueType">值类型（应为 ConfigValueType.Number）</param>
    /// <param name="minimum">最小值（使用 double.MinValue 表示无限制）</param>
    /// <param name="maximum">最大值（使用 double.MaxValue 表示无限制）</param>
    /// <param name="isArray">是否为数组类型</param>
    /// <param name="defaultValue">默认值</param>
    /// <param name="description">配置项描述</param>
    /// <param name="required">是否必填，默认 true</param>
    /// <param name="isTenantConfig">是否为租户配置，默认 false</param>
    /// <param name="groupKey">分组键</param>
    /// <param name="groupDisplayName">分组显示名称</param>
    /// <param name="groupIndex">分组索引（用于排序）</param>
    /// <param name="inGroupIndex">组内索引（用于排序）</param>
    public ConfigItemAttribute(
        string key,
        string title,
        ConfigValueType valueType,
        double minimum,
        double maximum,
        bool isArray,
        object? defaultValue = null,
        string? description = null,
        bool required = true,
        bool isTenantConfig = false,
        string? groupKey = null,
        string? groupDisplayName = null,
        int groupIndex = 0,
        int inGroupIndex = 0)
    {
        Key = key;
        Title = title;
        Description = description;
        Required = required;
        DefaultValue = defaultValue;
        ValueType = valueType;
        IsArray = isArray;
        IsTenantConfig = isTenantConfig;
        GroupKey = groupKey;
        GroupDisplayName = groupDisplayName;
        GroupIndex = groupIndex;
        InGroupIndex = inGroupIndex;
        // 只有当不是默认值时才设置
        if (minimum != double.MinValue)
            Minimum = minimum;
        if (maximum != double.MaxValue)
            Maximum = maximum;
    }

    /// <summary>
    /// 枚举类型构造函数（使用字符串数组表示枚举项，格式：["index:value:displayName", ...]）
    /// 例如：["0:Debug:调试", "1:Info:信息"] 或 ["0:Debug", "1:Info"]（displayName 可选）
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="title">配置项标题</param>
    /// <param name="valueType">值类型（应为 ConfigValueType.Enum）</param>
    /// <param name="enumItems">枚举项字符串数组，格式：["index:value:displayName", ...]</param>
    /// <param name="defaultValue">默认值（枚举项的 Value）</param>
    /// <param name="description">配置项描述</param>
    /// <param name="required">是否必填，默认 true</param>
    /// <param name="isTenantConfig">是否为租户配置，默认 false</param>
    /// <param name="groupKey">分组键</param>
    /// <param name="groupDisplayName">分组显示名称</param>
    /// <param name="groupIndex">分组索引（用于排序）</param>
    /// <param name="inGroupIndex">组内索引（用于排序）</param>
    public ConfigItemAttribute(
        string key,
        string title,
        ConfigValueType valueType,
        string[] enumItems,
        object? defaultValue = null,
        string? description = null,
        bool required = true,
        bool isTenantConfig = false,
        string? groupKey = null,
        string? groupDisplayName = null,
        int groupIndex = 0,
        int inGroupIndex = 0)
    {
        Key = key;
        Title = title;
        Description = description;
        Required = required;
        DefaultValue = defaultValue;
        ValueType = valueType;
        IsTenantConfig = isTenantConfig;
        GroupKey = groupKey;
        GroupDisplayName = groupDisplayName;
        GroupIndex = groupIndex;
        InGroupIndex = inGroupIndex;
        
        // 将字符串数组解析为 EnumItem 数组
        if (enumItems != null && enumItems.Length > 0)
        {
            var items = new EnumItem[enumItems.Length];
            for (int i = 0; i < enumItems.Length; i++)
            {
                var parts = enumItems[i].Split(':');
                if (parts.Length >= 2)
                {
                    var index = int.Parse(parts[0]);
                    var value = parts[1];
                    var displayName = parts.Length >= 3 ? parts[2] : value;
                    items[i] = EnumItem.Create(index, value, displayName);
                }
            }
            Enum = items;
        }
    }

    /// <summary>
    /// 字符串类型构造函数（带长度约束）
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="title">配置项标题</param>
    /// <param name="valueType">值类型（应为 ConfigValueType.String）</param>
    /// <param name="minLength">最小长度（使用 0 表示无限制）</param>
    /// <param name="maxLength">最大长度（使用 int.MaxValue 表示无限制）</param>
    /// <param name="defaultValue">默认值</param>
    /// <param name="description">配置项描述</param>
    /// <param name="required">是否必填，默认 true</param>
    /// <param name="isTenantConfig">是否为租户配置，默认 false</param>
    /// <param name="groupKey">分组键</param>
    /// <param name="groupDisplayName">分组显示名称</param>
    /// <param name="groupIndex">分组索引（用于排序）</param>
    /// <param name="inGroupIndex">组内索引（用于排序）</param>
    public ConfigItemAttribute(
        string key,
        string title,
        ConfigValueType valueType,
        int minLength,
        int maxLength,
        object? defaultValue = null,
        string? description = null,
        bool required = true,
        bool isTenantConfig = false,
        string? groupKey = null,
        string? groupDisplayName = null,
        int groupIndex = 0,
        int inGroupIndex = 0)
    {
        Key = key;
        Title = title;
        Description = description;
        Required = required;
        DefaultValue = defaultValue;
        ValueType = valueType;
        IsTenantConfig = isTenantConfig;
        GroupKey = groupKey;
        GroupDisplayName = groupDisplayName;
        GroupIndex = groupIndex;
        InGroupIndex = inGroupIndex;
        // 只有当不是默认值时才设置
        if (minLength > 0)
            MinLength = minLength;
        if (maxLength < int.MaxValue)
            MaxLength = maxLength;
    }
    
    /// <summary>
    /// 字符串类型构造函数（带长度约束和 IsArray）
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="title">配置项标题</param>
    /// <param name="valueType">值类型（应为 ConfigValueType.String）</param>
    /// <param name="minLength">最小长度（使用 0 表示无限制）</param>
    /// <param name="maxLength">最大长度（使用 int.MaxValue 表示无限制）</param>
    /// <param name="isArray">是否为数组类型</param>
    /// <param name="defaultValue">默认值</param>
    /// <param name="description">配置项描述</param>
    /// <param name="required">是否必填，默认 true</param>
    /// <param name="isTenantConfig">是否为租户配置，默认 false</param>
    /// <param name="groupKey">分组键</param>
    /// <param name="groupDisplayName">分组显示名称</param>
    /// <param name="groupIndex">分组索引（用于排序）</param>
    /// <param name="inGroupIndex">组内索引（用于排序）</param>
    public ConfigItemAttribute(
        string key,
        string title,
        ConfigValueType valueType,
        int minLength,
        int maxLength,
        bool isArray,
        object? defaultValue = null,
        string? description = null,
        bool required = true,
        bool isTenantConfig = false,
        string? groupKey = null,
        string? groupDisplayName = null,
        int groupIndex = 0,
        int inGroupIndex = 0)
    {
        Key = key;
        Title = title;
        Description = description;
        Required = required;
        DefaultValue = defaultValue;
        ValueType = valueType;
        IsArray = isArray;
        IsTenantConfig = isTenantConfig;
        GroupKey = groupKey;
        GroupDisplayName = groupDisplayName;
        GroupIndex = groupIndex;
        InGroupIndex = inGroupIndex;
        // 只有当不是默认值时才设置
        if (minLength > 0)
            MinLength = minLength;
        if (maxLength < int.MaxValue)
            MaxLength = maxLength;
    }

    /// <summary>
    /// 布尔类型构造函数
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="title">配置项标题</param>
    /// <param name="valueType">值类型（应为 ConfigValueType.Boolean）</param>
    /// <param name="defaultValue">默认值</param>
    /// <param name="description">配置项描述</param>
    /// <param name="required">是否必填，默认 true</param>
    /// <param name="isTenantConfig">是否为租户配置，默认 false</param>
    /// <param name="groupKey">分组键</param>
    /// <param name="groupDisplayName">分组显示名称</param>
    /// <param name="groupIndex">分组索引（用于排序）</param>
    /// <param name="inGroupIndex">组内索引（用于排序）</param>
    public ConfigItemAttribute(
        string key,
        string title,
        ConfigValueType valueType,
        bool defaultValue,
        string? description = null,
        bool required = true,
        bool isTenantConfig = false,
        string? groupKey = null,
        string? groupDisplayName = null,
        int groupIndex = 0,
        int inGroupIndex = 0)
    {
        Key = key;
        Title = title;
        Description = description;
        Required = required;
        DefaultValue = defaultValue;
        ValueType = valueType;
        IsTenantConfig = isTenantConfig;
        GroupKey = groupKey;
        GroupDisplayName = groupDisplayName;
        GroupIndex = groupIndex;
        InGroupIndex = inGroupIndex;
    }
    
    /// <summary>
    /// 布尔类型构造函数（支持 IsArray）
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="title">配置项标题</param>
    /// <param name="valueType">值类型（应为 ConfigValueType.Boolean）</param>
    /// <param name="defaultValue">默认值</param>
    /// <param name="isArray">是否为数组类型</param>
    /// <param name="description">配置项描述</param>
    /// <param name="required">是否必填，默认 true</param>
    /// <param name="isTenantConfig">是否为租户配置，默认 false</param>
    /// <param name="groupKey">分组键</param>
    /// <param name="groupDisplayName">分组显示名称</param>
    /// <param name="groupIndex">分组索引（用于排序）</param>
    /// <param name="inGroupIndex">组内索引（用于排序）</param>
    public ConfigItemAttribute(
        string key,
        string title,
        ConfigValueType valueType,
        bool defaultValue,
        bool isArray,
        string? description = null,
        bool required = true,
        bool isTenantConfig = false,
        string? groupKey = null,
        string? groupDisplayName = null,
        int groupIndex = 0,
        int inGroupIndex = 0)
    {
        Key = key;
        Title = title;
        Description = description;
        Required = required;
        DefaultValue = defaultValue;
        ValueType = valueType;
        IsArray = isArray;
        IsTenantConfig = isTenantConfig;
        GroupKey = groupKey;
        GroupDisplayName = groupDisplayName;
        GroupIndex = groupIndex;
        InGroupIndex = inGroupIndex;
    }
    
    /// <summary>
    /// 枚举类型构造函数（支持 IsArray）
    /// </summary>
    /// <param name="key">配置项键</param>
    /// <param name="title">配置项标题</param>
    /// <param name="valueType">值类型（应为 ConfigValueType.Enum）</param>
    /// <param name="enumItems">枚举项字符串数组，格式：["index:value:displayName", ...]</param>
    /// <param name="isArray">是否为数组类型</param>
    /// <param name="defaultValue">默认值（枚举项的 Value）</param>
    /// <param name="description">配置项描述</param>
    /// <param name="required">是否必填，默认 true</param>
    /// <param name="isTenantConfig">是否为租户配置，默认 false</param>
    /// <param name="groupKey">分组键</param>
    /// <param name="groupDisplayName">分组显示名称</param>
    /// <param name="groupIndex">分组索引（用于排序）</param>
    /// <param name="inGroupIndex">组内索引（用于排序）</param>
    public ConfigItemAttribute(
        string key,
        string title,
        ConfigValueType valueType,
        string[] enumItems,
        bool isArray,
        object? defaultValue = null,
        string? description = null,
        bool required = true,
        bool isTenantConfig = false,
        string? groupKey = null,
        string? groupDisplayName = null,
        int groupIndex = 0,
        int inGroupIndex = 0)
    {
        Key = key;
        Title = title;
        Description = description;
        Required = required;
        DefaultValue = defaultValue;
        ValueType = valueType;
        IsArray = isArray;
        IsTenantConfig = isTenantConfig;
        GroupKey = groupKey;
        GroupDisplayName = groupDisplayName;
        GroupIndex = groupIndex;
        InGroupIndex = inGroupIndex;
        
        // 将字符串数组解析为 EnumItem 数组
        if (enumItems != null && enumItems.Length > 0)
        {
            var items = new EnumItem[enumItems.Length];
            for (int i = 0; i < enumItems.Length; i++)
            {
                var parts = enumItems[i].Split(':');
                if (parts.Length >= 2)
                {
                    var index = int.Parse(parts[0]);
                    var value = parts[1];
                    var displayName = parts.Length >= 3 ? parts[2] : value;
                    items[i] = EnumItem.Create(index, value, displayName);
                }
            }
            Enum = items;
        }
    }

    #endregion

}

