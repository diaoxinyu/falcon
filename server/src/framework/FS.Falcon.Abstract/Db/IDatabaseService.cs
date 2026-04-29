namespace FS.Falcon.Abstract.Db;

/// <summary>
/// 数据库访问服务接口
/// 插件通过此接口进行数据库操作，具体实现由主程序提供
/// 支持通过 SQL 语句进行查询、执行等操作
/// </summary>
public interface IDatabaseService
{
    /// <summary>
    /// 执行查询，返回多个结果
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="sql">SQL 查询语句</param>
    /// <param name="parameters">查询参数（匿名对象或字典）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>查询结果集合</returns>
    Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// 执行查询，返回第一个结果，如果没有结果则返回默认值
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="sql">SQL 查询语句</param>
    /// <param name="parameters">查询参数（匿名对象或字典）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>查询结果，如果没有结果则返回默认值</returns>
    Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// 执行 SQL 语句（INSERT、UPDATE、DELETE 等）
    /// </summary>
    /// <param name="sql">SQL 语句</param>
    /// <param name="parameters">参数（匿名对象或字典）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>受影响的行数</returns>
    Task<int> ExecuteAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// 执行 SQL 语句并返回标量值
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="sql">SQL 语句</param>
    /// <param name="parameters">参数（匿名对象或字典）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>标量值</returns>
    Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default);
}

