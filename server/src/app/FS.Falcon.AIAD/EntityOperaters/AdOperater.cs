using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// 广告实体操作器
/// </summary>
public class AdOperater : DbEntityOperater<Ad>
{
    public AdOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<Ad>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
    
    /// <summary>
    /// 根据广告组ID查询广告
    /// </summary>
    public async Task<List<Ad>> GetByAdGroupIdAsync(int adGroupId, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("AdGroupId = @AdGroupId", new { AdGroupId = adGroupId }, cancellationToken);
        return result.ToList();
    }
    
    /// <summary>
    /// 根据状态查询广告
    /// </summary>
    public async Task<List<Ad>> GetByStatusAsync(string status, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("Status = @Status", new { Status = status }, cancellationToken);
        return result.ToList();
    }
}

