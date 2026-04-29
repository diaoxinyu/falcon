using FS.Falcon.Abstract.Db;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// 资源项标签关联实体操作器
/// </summary>
public class ResourceItemTagOperater : DbEntityOperater<ResourceItemTag>
{
    public ResourceItemTagOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<ResourceItemTag>> logger)
        : base(databaseServiceFactory, options, logger)
    {
    }
    
    /// <summary>
    /// 根据资源项ID获取所有关联的标签ID
    /// </summary>
    public async Task<List<int>> GetTagIdsByResourceItemIdAsync(int resourceItemId, CancellationToken cancellationToken = default)
    {
        var relations = await QueryAsync("ResourceItemId = @ResourceItemId", 
            new { ResourceItemId = resourceItemId }, cancellationToken);
        return relations.Select(r => r.TagId).ToList();
    }
    
    /// <summary>
    /// 根据标签ID获取所有关联的资源项ID
    /// </summary>
    public async Task<List<int>> GetResourceItemIdsByTagIdAsync(int tagId, CancellationToken cancellationToken = default)
    {
        var relations = await QueryAsync("TagId = @TagId", 
            new { TagId = tagId }, cancellationToken);
        return relations.Select(r => r.ResourceItemId).ToList();
    }
    
    /// <summary>
    /// 检查资源项和标签是否已关联
    /// </summary>
    public async Task<bool> ExistsAsync(int resourceItemId, int tagId, CancellationToken cancellationToken = default)
    {
        var relation = await QueryFirstOrDefaultAsync(
            "ResourceItemId = @ResourceItemId AND TagId = @TagId", 
            new { ResourceItemId = resourceItemId, TagId = tagId }, cancellationToken);
        return relation != null;
    }
    
    /// <summary>
    /// 为资源项添加标签（如果已存在则跳过）
    /// </summary>
    public async Task<bool> AddTagAsync(int resourceItemId, int tagId, CancellationToken cancellationToken = default)
    {
        // 检查是否已存在
        if (await ExistsAsync(resourceItemId, tagId, cancellationToken))
        {
            return false; // 已存在，不重复添加
        }
        
        var relation = new ResourceItemTag
        {
            ResourceItemId = resourceItemId,
            TagId = tagId,
            CreatedAt = DateTime.UtcNow
        };
        
        var id = await InsertAsync(relation, cancellationToken);
        return id > 0;
    }
    
    /// <summary>
    /// 移除资源项的标签关联
    /// </summary>
    public async Task<bool> RemoveTagAsync(int resourceItemId, int tagId, CancellationToken cancellationToken = default)
    {
        var relation = await QueryFirstOrDefaultAsync(
            "ResourceItemId = @ResourceItemId AND TagId = @TagId", 
            new { ResourceItemId = resourceItemId, TagId = tagId }, cancellationToken);
        
        if (relation == null)
        {
            return false; // 不存在
        }
        
        var result = await DeleteAsync(relation.Id, cancellationToken);
        return result > 0;
    }
    
    /// <summary>
    /// 批量设置资源项的标签（先删除所有旧标签，再添加新标签）
    /// </summary>
    public async Task<bool> SetTagsAsync(int resourceItemId, List<int> tagIds, CancellationToken cancellationToken = default)
    {
        // 删除所有旧标签
        var oldRelations = await QueryAsync("ResourceItemId = @ResourceItemId", 
            new { ResourceItemId = resourceItemId }, cancellationToken);
        
        foreach (var relation in oldRelations)
        {
            await DeleteAsync(relation.Id, cancellationToken);
        }
        
        // 添加新标签
        foreach (var tagId in tagIds)
        {
            await AddTagAsync(resourceItemId, tagId, cancellationToken);
        }
        
        return true;
    }
    
    /// <summary>
    /// 删除资源项的所有标签关联
    /// </summary>
    public async Task<int> RemoveAllTagsByResourceItemIdAsync(int resourceItemId, CancellationToken cancellationToken = default)
    {
        var relations = await QueryAsync("ResourceItemId = @ResourceItemId", 
            new { ResourceItemId = resourceItemId }, cancellationToken);
        
        int count = 0;
        foreach (var relation in relations)
        {
            var result = await DeleteAsync(relation.Id, cancellationToken);
            if (result > 0) count++;
        }
        
        return count;
    }
    
    /// <summary>
    /// 删除标签的所有资源项关联
    /// </summary>
    public async Task<int> RemoveAllResourceItemsByTagIdAsync(int tagId, CancellationToken cancellationToken = default)
    {
        var relations = await QueryAsync("TagId = @TagId", 
            new { TagId = tagId }, cancellationToken);
        
        int count = 0;
        foreach (var relation in relations)
        {
            var result = await DeleteAsync(relation.Id, cancellationToken);
            if (result > 0) count++;
        }
        
        return count;
    }
}

