using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// 用户实体操作器（User 是全局实体，不受租户隔离限制）
/// </summary>
public class UserOperater : DbEntityOperater<User>
{
    public UserOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<User>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
    
    /// <summary>
    /// 根据账号ID和租户ID查找用户（全局查询）
    /// </summary>
    public async Task<User?> GetByAccountIdAndTenantIdAsync(int accountId, Guid? tenantId, CancellationToken cancellationToken = default)
    {
        if (tenantId.HasValue)
        {
            return await QueryFirstOrDefaultAsync(
                "AccountId = @AccountId AND TenantId = @TenantId",
                new { AccountId = accountId, TenantId = tenantId },
                cancellationToken);
        }
        else
        {
            return await QueryFirstOrDefaultAsync(
                "AccountId = @AccountId AND TenantId IS NULL",
                new { AccountId = accountId },
                cancellationToken);
        }
    }
    
    /// <summary>
    /// 根据账号ID查询所有关联的用户（全局查询，不受租户限制）
    /// </summary>
    public async Task<IEnumerable<User>> GetByAccountIdAsync(int accountId, CancellationToken cancellationToken = default)
    {
        return await QueryAsync(
            "AccountId = @AccountId AND Status = 'Active'",
            new { AccountId = accountId },
            cancellationToken);
    }
}

