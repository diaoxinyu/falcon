using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.Core.Domain;

/// <summary>
/// 默认实体操作器实现
/// 为没有自定义操作器的实体提供默认的 CRUD 操作
/// </summary>
public class DefaultDbEntityOperater<T> : DbEntityOperater<T> where T : IDbEntity
{
    public DefaultDbEntityOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<T>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
}

