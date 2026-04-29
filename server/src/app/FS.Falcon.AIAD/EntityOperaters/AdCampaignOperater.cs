using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// 广告系列实体操作器
/// </summary>
public class AdCampaignOperater : DbEntityOperater<AdCampaign>
{
    public AdCampaignOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<AdCampaign>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
    
    /// <summary>
    /// 根据广告账户ID查询系列
    /// </summary>
    public async Task<List<AdCampaign>> GetByAdAccountIdAsync(int adAccountId, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("AdAccountId = @AdAccountId", new { AdAccountId = adAccountId }, cancellationToken);
        return result.ToList();
    }
    
    /// <summary>
    /// 根据状态查询系列
    /// </summary>
    public async Task<List<AdCampaign>> GetByStatusAsync(string status, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("Status = @Status", new { Status = status }, cancellationToken);
        return result.ToList();
    }
}

