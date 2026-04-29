using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// 资源项实体操作器
/// </summary>
public class ResourceItemOperater : DbEntityOperater<ResourceItem>
{
    public ResourceItemOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<ResourceItem>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
    
    /// <summary>
    /// 根据资源类型查询资源项
    /// </summary>
    public async Task<List<ResourceItem>> GetByResourceTypeAsync(string resourceType, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("ResourceType = @ResourceType", new { ResourceType = resourceType }, cancellationToken);
        return result.ToList();
    }
    
    /// <summary>
    /// 根据状态查询资源项
    /// </summary>
    public async Task<List<ResourceItem>> GetByStatusAsync(string status, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("Status = @Status", new { Status = status }, cancellationToken);
        return result.ToList();
    }
}

