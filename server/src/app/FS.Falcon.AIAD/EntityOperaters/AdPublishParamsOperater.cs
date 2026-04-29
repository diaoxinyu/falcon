using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// 广告发布参数实体操作器
/// </summary>
public class AdPublishParamsOperater : DbEntityOperater<AdPublishParams>
{
    public AdPublishParamsOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<AdPublishParams>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
    
    /// <summary>
    /// 根据发布记录ID查询所有参数
    /// </summary>
    public async Task<List<AdPublishParams>> GetByPublishRecordIdAsync(int publishRecordId, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync(
            "PublishRecordId = @PublishRecordId", 
            new { PublishRecordId = publishRecordId }, 
            cancellationToken);
        return result.ToList();
    }
    
    /// <summary>
    /// 根据发布记录ID和参数键查询参数
    /// </summary>
    public async Task<AdPublishParams?> GetByPublishRecordIdAndKeyAsync(
        int publishRecordId, 
        string paramKey, 
        CancellationToken cancellationToken = default)
    {
        return await QueryFirstOrDefaultAsync(
            "PublishRecordId = @PublishRecordId AND ParamKey = @ParamKey", 
            new { PublishRecordId = publishRecordId, ParamKey = paramKey }, 
            cancellationToken);
    }
    
    /// <summary>
    /// 删除发布记录的所有参数
    /// </summary>
    public async Task DeleteByPublishRecordIdAsync(int publishRecordId, CancellationToken cancellationToken = default)
    {
        // 先查询出所有需要删除的记录
        var paramsToDelete = await GetByPublishRecordIdAsync(publishRecordId, cancellationToken);
        
        // 逐个删除（支持多租户过滤）
        foreach (var param in paramsToDelete)
        {
            await DeleteAsync(param.Id, cancellationToken);
        }
    }
}

