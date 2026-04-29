namespace FS.Falcon.Abstract.Db;

/// <summary>
/// 数据库配置选项
/// 用于管理应用的实体操作器配置
/// </summary>
public class DatabaseOptions
{
    /// <summary>
    /// 数据库类型
    /// </summary>
    public DatabaseType DatabaseType { get; set; } = DatabaseType.Sqlite;

    /// <summary>
    /// 连接字符串
    /// </summary>
    public string ConnectionString { get; set; } = "Data Source=app.db";

    /// <summary>
    /// 验证配置是否有效
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            throw new InvalidOperationException("数据库连接字符串不能为空");
        }
    }
}

