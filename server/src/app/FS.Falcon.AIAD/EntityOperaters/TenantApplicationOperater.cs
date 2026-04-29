using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// 租户申请实体操作器（全局实体）
/// </summary>
public class TenantApplicationOperater : DbEntityOperater<TenantApplication>
{
    public TenantApplicationOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<TenantApplication>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
    
    /// <summary>
    /// 获取待审核的申请列表
    /// </summary>
    public async Task<IEnumerable<TenantApplication>> GetPendingApplicationsAsync(CancellationToken cancellationToken = default)
    {
        return await QueryAsync("Status = 'Pending' ORDER BY CreatedAt DESC", null, cancellationToken);
    }
    
    /// <summary>
    /// 根据申请人账号ID获取申请列表
    /// </summary>
    public async Task<IEnumerable<TenantApplication>> GetByApplicantAccountIdAsync(int accountId, CancellationToken cancellationToken = default)
    {
        return await QueryAsync(
            "ApplicantAccountId = @AccountId ORDER BY CreatedAt DESC",
            new { AccountId = accountId },
            cancellationToken);
    }
}

