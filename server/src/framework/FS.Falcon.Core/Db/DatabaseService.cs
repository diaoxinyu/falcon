using Dapper;
using FS.Falcon.Abstract.Db;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Reflection;

namespace FS.Falcon.Core.Db;

/// <summary>
/// 数据库服务实现（基于 Dapper，线程安全）
/// 每次操作创建新连接，由连接池管理连接的复用
/// </summary>
public class DatabaseService : IDatabaseService, IDisposable
{
    private readonly Func<IDbConnection> _connectionFactory;
    private readonly DatabaseType _databaseType;
    private readonly ILogger<DatabaseService> _logger;
    private bool _disposed;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="connectionFactory">连接工厂方法，用于创建数据库连接</param>
    /// <param name="databaseType">数据库类型</param>
    /// <param name="logger">日志记录器</param>
    public DatabaseService(
        Func<IDbConnection> connectionFactory,
        DatabaseType databaseType,
        ILogger<DatabaseService> logger)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _databaseType = databaseType;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        
        using var connection = _connectionFactory();
        try
        {
            // Dapper 会自动打开连接
            var dynamicParameters = ConvertToDynamicParameters(parameters);
            var adaptedSql = AdaptSqlForDatabase(sql);

            var result = await connection.QueryAsync<T>(
                new CommandDefinition(
                    adaptedSql,
                    dynamicParameters,
                    cancellationToken: cancellationToken));

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询失败: {Sql}", sql);
            throw;
        }
    }

    public async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        
        using var connection = _connectionFactory();
        try
        {
            // Dapper 会自动打开连接
            var dynamicParameters = ConvertToDynamicParameters(parameters);
            var adaptedSql = AdaptSqlForDatabase(sql);

            var result = await connection.QueryFirstOrDefaultAsync<T>(
                new CommandDefinition(
                    adaptedSql,
                    dynamicParameters,
                    cancellationToken: cancellationToken));

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询失败: {Sql}", sql);
            throw;
        }
    }

    public async Task<int> ExecuteAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        
        using var connection = _connectionFactory();
        try
        {
            // Dapper 会自动打开连接
            var dynamicParameters = ConvertToDynamicParameters(parameters);
            var adaptedSql = AdaptSqlForDatabase(sql);

            var result = await connection.ExecuteAsync(
                new CommandDefinition(
                    adaptedSql,
                    dynamicParameters,
                    cancellationToken: cancellationToken));

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "执行 SQL 失败: {Sql}", sql);
            throw;
        }
    }

    public async Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        
        using var connection = _connectionFactory();
        try
        {
            // Dapper 会自动打开连接
            var dynamicParameters = ConvertToDynamicParameters(parameters);
            var adaptedSql = AdaptSqlForDatabase(sql);

            var result = await connection.ExecuteScalarAsync<T>(
                new CommandDefinition(
                    adaptedSql,
                    dynamicParameters,
                    cancellationToken: cancellationToken));

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "执行标量查询失败: {Sql}", sql);
            throw;
        }
    }

    private DynamicParameters? ConvertToDynamicParameters(object? parameters)
    {
        if (parameters == null)
            return null;

        if (parameters is DynamicParameters dynamicParams)
            return dynamicParams;

        var result = new DynamicParameters();

        // 如果是匿名对象或普通对象，反射获取属性
        var type = parameters.GetType();
        if (type.Namespace == null || !type.Namespace.StartsWith("System"))
        {
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in properties)
            {
                var value = prop.GetValue(parameters);
                result.Add(prop.Name, value);
            }
        }
        // 如果是字典
        else if (parameters is IDictionary<string, object?> dict)
        {
            foreach (var kvp in dict)
            {
                result.Add(kvp.Key, kvp.Value);
            }
        }
        else
        {
            result.AddDynamicParams(parameters);
        }

        return result;
    }

    /// <summary>
    /// 将 SQL 转换为特定数据库的方言
    /// </summary>
    private string AdaptSqlForDatabase(string sql)
    {
        return _databaseType switch
        {
            DatabaseType.Sqlite => sql,
            DatabaseType.SqlServer => sql,
            DatabaseType.MySql => sql, // MySQL 使用 @ 参数，与 Dapper 兼容
            DatabaseType.PostgreSql => sql, // PostgreSQL 支持 @ 参数
            DatabaseType.Oracle => AdaptSqlForOracle(sql),
            _ => sql
        };
    }

    private string AdaptSqlForOracle(string sql)
    {
        // Oracle 参数使用 : 而不是 @
        // 但现代 Oracle.ManagedDataAccess 也支持 @，所以可以不转换
        // 如果需要严格遵循 Oracle 语法，可以在这里转换
        return sql.Replace("@", ":");
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(DatabaseService));
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// SQLite Guid 类型处理器
/// 用于处理 SQLite 中存储为 TEXT 的 GUID 值
/// </summary>
public class GuidTypeHandler : SqlMapper.TypeHandler<Guid>
{
    public override void SetValue(IDbDataParameter parameter, Guid value)
    {
        parameter.Value = value.ToString();
    }

    public override Guid Parse(object value)
    {
        if (value == null || value == DBNull.Value)
            return Guid.Empty;

        if (value is Guid guid)
            return guid;

        if (value is string str)
        {
            if (Guid.TryParse(str, out var result))
                return result;
        }

        if (value is byte[] bytes && bytes.Length == 16)
        {
            return new Guid(bytes);
        }

        throw new ArgumentException($"无法将类型 {value.GetType()} 转换为 Guid");
    }
}

