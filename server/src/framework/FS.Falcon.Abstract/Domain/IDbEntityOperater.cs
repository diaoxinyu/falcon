namespace FS.Falcon.Abstract.Db;

public interface IDbEntityOperater
{ }
/// <summary>
/// 数据库实体操作接口
/// 提供通用的 CRUD 操作
/// </summary>
public interface IDbEntityOperater<T>: IDbEntityOperater where T : IDbEntity
{
    /// <summary>
    /// 初始化数据库表（如果不存在则创建）
    /// </summary>
    Task InitializeTableAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 检查表是否存在
    /// </summary>
    Task<bool> TableExistsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 插入实体
    /// </summary>
    Task<int> InsertAsync(T entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// 批量插入实体
    /// </summary>
    Task<int> InsertBatchAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);

    /// <summary>
    /// 更新实体
    /// </summary>
    Task<int> UpdateAsync(T entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// 根据主键删除实体
    /// </summary>
    Task<int> DeleteAsync(object key, CancellationToken cancellationToken = default);

    /// <summary>
    /// 根据主键查询实体
    /// </summary>
    Task<T?> GetByIdAsync(object key, CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询所有实体
    /// </summary>
    Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 根据条件查询实体
    /// </summary>
    Task<IEnumerable<T>> QueryAsync(string whereClause, object? parameters = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// 根据条件查询单个实体
    /// </summary>
    Task<T?> QueryFirstOrDefaultAsync(string whereClause, object? parameters = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// 执行自定义 SQL 查询
    /// </summary>
    Task<IEnumerable<T>> QueryBySqlAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default);
}

