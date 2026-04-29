using FS.Falcon.Abstract.Db;
using Microsoft.Extensions.Logging;
using System.Data;

namespace FS.Falcon.Core.Db;

/// <summary>
/// 数据库服务工厂实现
/// 完全由外部传入连接字符串，不读取配置
/// </summary>
public class DatabaseServiceFactory : IDatabaseServiceFactory
{
    private readonly ILoggerFactory _loggerFactory;

    public DatabaseServiceFactory(ILoggerFactory loggerFactory)
    {
        _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
    }

    /// <summary>
    /// 根据数据库类型和连接字符串创建数据库服务
    /// </summary>
    /// <param name="databaseType">数据库类型</param>
    /// <param name="connectionString">连接字符串（由外部提供）</param>
    /// <returns>数据库服务实例</returns>
    public IDatabaseService Create(DatabaseType databaseType, string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("连接字符串不能为空", nameof(connectionString));

        var logger = _loggerFactory.CreateLogger<DatabaseService>();
        Func<IDbConnection> connectionFactory = () => CreateConnection(databaseType, connectionString);
        
        return new DatabaseService(connectionFactory, databaseType, logger);
    }

    /// <summary>
    /// 根据名称创建数据库服务（此方法需要外部传入连接配置）
    /// 注意：此实现不读取配置，需要外部传入连接字符串提供器
    /// </summary>
    /// <param name="databaseName">数据库配置名称</param>
    /// <returns>数据库服务实例</returns>
    /// <exception cref="NotSupportedException">此方法需要外部提供连接字符串获取器</exception>
    public IDatabaseService Create(string databaseName)
    {
        // 不自动读取配置，而是抛出异常提示外部提供连接字符串
        throw new NotSupportedException(
            $"使用 Create(string databaseName) 方法需要外部提供连接字符串获取器。请使用 Create(DatabaseType databaseType, string connectionString) 方法，并传入连接字符串。");
    }

    /// <summary>
    /// 创建数据库连接
    /// </summary>
    private IDbConnection CreateConnection(DatabaseType databaseType, string connectionString)
    {
        return databaseType switch
        {
            DatabaseType.Sqlite => new Microsoft.Data.Sqlite.SqliteConnection(connectionString),
            DatabaseType.SqlServer => new Microsoft.Data.SqlClient.SqlConnection(connectionString),
            DatabaseType.MySql => new MySql.Data.MySqlClient.MySqlConnection(connectionString),
            DatabaseType.PostgreSql => new Npgsql.NpgsqlConnection(connectionString),
            DatabaseType.Oracle => new Oracle.ManagedDataAccess.Client.OracleConnection(connectionString),
            _ => throw new NotSupportedException($"不支持的数据库类型: {databaseType}")
        };
    }
}

