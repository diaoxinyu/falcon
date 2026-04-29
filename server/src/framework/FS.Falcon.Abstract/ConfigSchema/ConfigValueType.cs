using System;

namespace FS.Falcon.Abstract.ConfigSchema;

/// <summary>
/// 配置值类型
/// </summary>
public enum ConfigValueType
{
    /// <summary>
    /// 字符串
    /// </summary>
    String,
    
    /// <summary>
    /// 数字（整数或小数）
    /// </summary>
    Number,
    
    /// <summary>
    /// 布尔值
    /// </summary>
    Boolean,
    
    /// <summary>
    /// 数组
    /// </summary>
    Array,

    /// <summary>
    /// 枚举值
    /// </summary>
    Enum,
    
    /// <summary>
    /// 日期时间
    /// </summary>
    DateTime,
    
   
}

