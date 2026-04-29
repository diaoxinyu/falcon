using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// 广告发布记录实体操作器
/// </summary>
public class AdPublishRecordOperater : DbEntityOperater<AdPublishRecord>
{
    public AdPublishRecordOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<AdPublishRecord>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
    
    /// <summary>
    /// 根据对象类型和ID查询发布记录
    /// </summary>
    public async Task<List<AdPublishRecord>> GetByItemAsync(string itemType, int itemId, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync(
            "ItemType = @ItemType AND ItemId = @ItemId", 
            new { ItemType = itemType, ItemId = itemId }, 
            cancellationToken);
        return result.ToList();
    }
    
    /// <summary>
    /// 根据对象类型、ID和平台类型查询发布记录
    /// </summary>
    public async Task<AdPublishRecord?> GetByItemAndPlatformAsync(
        string itemType, 
        int itemId, 
        string platformType, 
        CancellationToken cancellationToken = default)
    {
        return await QueryFirstOrDefaultAsync(
            "ItemType = @ItemType AND ItemId = @ItemId AND PlatformType = @PlatformType", 
            new { ItemType = itemType, ItemId = itemId, PlatformType = platformType }, 
            cancellationToken);
    }
    
    /// <summary>
    /// 根据广告账户ID查询发布记录
    /// </summary>
    public async Task<List<AdPublishRecord>> GetByAdAccountIdAsync(int adAccountId, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("AdAccountId = @AdAccountId", new { AdAccountId = adAccountId }, cancellationToken);
        return result.ToList();
    }
    
    /// <summary>
    /// 根据状态查询发布记录
    /// </summary>
    public async Task<List<AdPublishRecord>> GetByStatusAsync(string status, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("Status = @Status", new { Status = status }, cancellationToken);
        return result.ToList();
    }
}

