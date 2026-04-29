namespace FS.Falcon.Abstract.Db;

/// <summary>
/// 表名特性
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class TableAttribute : Attribute
{
    public string Name { get; }

    public TableAttribute(string name)
    {
        Name = name;
    }
}

/// <summary>
/// 主键特性
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class KeyAttribute : Attribute
{
}

/// <summary>
/// 自增特性
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class AutoIncrementAttribute : Attribute
{
}

/// <summary>
/// 列名特性
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class ColumnAttribute : Attribute
{
    public string Name { get; }

    public ColumnAttribute(string name)
    {
        Name = name;
    }
}

/// <summary>
/// 忽略特性（不映射到数据库）
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class IgnoreAttribute : Attribute
{
}

/// <summary>
/// 必填特性
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class RequiredAttribute : Attribute
{
}

/// <summary>
/// 实体版本特性 - 用于数据库迁移
/// 当实体结构发生变化时，增加版本号以触发迁移
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class EntityVersionAttribute : Attribute
{
    /// <summary>
    /// 实体版本号（递增）
    /// </summary>
    public int Version { get; }

    public EntityVersionAttribute(int version)
    {
        if (version < 1)
            throw new ArgumentException("版本号必须大于等于 1", nameof(version));
        Version = version;
    }
}

