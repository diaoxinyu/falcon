using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// 广告组实体操作器
/// </summary>
public class AdGroupOperater : DbEntityOperater<AdGroup>
{
    public AdGroupOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<AdGroup>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }

    public async Task<List<AdGroup>> GetByCampaignIdAsync(int campaignId, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("CampaignId = @CampaignId", new { CampaignId = campaignId }, cancellationToken);
        return result.ToList();
    }

    public async Task<List<AdGroup>> GetByStatusAsync(string status, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("Status = @Status", new { Status = status }, cancellationToken);
        return result.ToList();
    }
}

