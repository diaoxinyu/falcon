using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// 标签实体操作器（支持多根树形结构）
/// </summary>
public class TagOperater : DbEntityOperater<Tag>
{
    public TagOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<Tag>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
    
    /// <summary>
    /// 获取所有根节点标签（ParentId 为 null）
    /// </summary>
    public async Task<List<Tag>> GetRootTagsAsync(CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("ParentId IS NULL AND Status = @Status ORDER BY DisplayOrder ASC, CreatedAt ASC", 
            new { Status = "Active" }, cancellationToken);
        return result.ToList();
    }
    
    /// <summary>
    /// 根据父标签ID获取子标签列表
    /// </summary>
    public async Task<List<Tag>> GetChildrenAsync(int parentId, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("ParentId = @ParentId AND Status = @Status ORDER BY DisplayOrder ASC, CreatedAt ASC", 
            new { ParentId = parentId, Status = "Active" }, cancellationToken);
        return result.ToList();
    }
    
    /// <summary>
    /// 根据路径前缀获取所有子标签（包括子标签的子标签）
    /// </summary>
    public async Task<List<Tag>> GetDescendantsAsync(string pathPrefix, CancellationToken cancellationToken = default)
    {
        // Path 格式为 /1/2/3，使用 LIKE 查询所有以该路径开头的标签
        var searchPath = pathPrefix + "/%";
        var result = await QueryAsync("Path LIKE @SearchPath AND Status = @Status ORDER BY Level ASC, DisplayOrder ASC", 
            new { SearchPath = searchPath, Status = "Active" }, cancellationToken);
        return result.ToList();
    }
    
    /// <summary>
    /// 根据层级获取标签
    /// </summary>
    public async Task<List<Tag>> GetByLevelAsync(int level, CancellationToken cancellationToken = default)
    {
        var result = await QueryAsync("Level = @Level AND Status = @Status ORDER BY DisplayOrder ASC", 
            new { Level = level, Status = "Active" }, cancellationToken);
        return result.ToList();
    }
    
    /// <summary>
    /// 创建标签并自动计算 Path 和 Level
    /// </summary>
    public override async Task<int> InsertAsync(Tag entity, CancellationToken cancellationToken = default)
    {
        // 先计算 Level（Path 需要插入后才知道 ID）
        if (entity.ParentId.HasValue)
        {
            var parent = await GetByIdAsync(entity.ParentId.Value, cancellationToken);
            if (parent == null)
            {
                throw new InvalidOperationException($"父标签 ID {entity.ParentId.Value} 不存在");
            }
            entity.Level = parent.Level + 1;
            // 从父标签继承 TenantId，确保子标签与父标签属于同一租户
            if (!entity.TenantId.HasValue || entity.TenantId.Value == Guid.Empty)
            {
                entity.TenantId = parent.TenantId;
            }
        }
        else
        {
            entity.Level = 0;
            // 根标签的 TenantId 会在基类的 InsertAsync 中根据当前租户上下文自动设置
        }
        
        // 临时设置 Path，插入后会更新
        entity.Path = string.Empty;
        
        // 调用基类插入，获取受影响的行数
        var affectedRows = await base.InsertAsync(entity, cancellationToken);
        
        // 如果插入成功，获取真正的插入ID
        if (affectedRows > 0)
        {
            // 获取插入后的真正 ID（SQLite 使用 last_insert_rowid()）
            var id = await _databaseService.ExecuteScalarAsync<long>("SELECT last_insert_rowid()", null, cancellationToken);
            entity.Id = (int)id;
            
            // 如果插入成功，更新 Path（因为需要包含自己的ID）
            if (entity.ParentId.HasValue)
            {
                var parent = await GetByIdAsync(entity.ParentId.Value, cancellationToken);
                if (parent != null)
                {
                    entity.Path = $"{parent.Path}/{entity.Id}";
                }
                else
                {
                    entity.Path = $"/{entity.Id}";
                }
            }
            else
            {
                entity.Path = $"/{entity.Id}";
            }
            
            await base.UpdateAsync(entity, cancellationToken);
            
            return entity.Id;
        }
        
        return 0;
    }
    
    /// <summary>
    /// 更新标签（如果 ParentId 改变，需要重新计算 Path 和 Level，并更新所有子标签）
    /// </summary>
    public override async Task<int> UpdateAsync(Tag entity, CancellationToken cancellationToken = default)
    {
        // 获取旧数据以检查 ParentId 是否改变
        var oldTag = await GetByIdAsync(entity.Id, cancellationToken);
        if (oldTag == null)
        {
            throw new InvalidOperationException($"标签 ID {entity.Id} 不存在");
        }
        
        bool parentChanged = oldTag.ParentId != entity.ParentId;
        
        // 计算新的 Level 和 Path
        if (entity.ParentId.HasValue)
        {
            var parent = await GetByIdAsync(entity.ParentId.Value, cancellationToken);
            if (parent == null)
            {
                throw new InvalidOperationException($"父标签 ID {entity.ParentId.Value} 不存在");
            }
            entity.Level = parent.Level + 1;
            entity.Path = $"{parent.Path}/{entity.Id}";
        }
        else
        {
            entity.Level = 0;
            entity.Path = $"/{entity.Id}";
        }
        
        // 如果 ParentId 改变，需要更新所有子标签的 Path
        if (parentChanged)
        {
            // 先更新当前标签
            var result = await base.UpdateAsync(entity, cancellationToken);
            
            // 更新所有子标签的 Path 和 Level
            await UpdateChildrenPathAsync(entity.Id, entity.Path, entity.Level, cancellationToken);
            
            return result;
        }
        else
        {
            return await base.UpdateAsync(entity, cancellationToken);
        }
    }
    
    /// <summary>
    /// 删除标签（级联删除子标签）
    /// </summary>
    public override async Task<int> DeleteAsync(object key, CancellationToken cancellationToken = default)
    {
        // 由于数据库设置了 ON DELETE CASCADE，子标签会自动删除
        // 但我们需要先删除所有关联的资源项标签关联
        // 这应该在业务层处理，或者通过数据库外键约束处理
        
        return await base.DeleteAsync(key, cancellationToken);
    }
    
    /// <summary>
    /// 递归更新所有子标签的 Path 和 Level
    /// </summary>
    private async Task UpdateChildrenPathAsync(int parentId, string parentPath, int parentLevel, CancellationToken cancellationToken = default)
    {
        var children = await GetChildrenAsync(parentId, cancellationToken);
        
        foreach (var child in children)
        {
            child.Path = $"{parentPath}/{child.Id}";
            child.Level = parentLevel + 1;
            
            await base.UpdateAsync(child, cancellationToken);
            
            // 递归更新子标签的子标签
            await UpdateChildrenPathAsync(child.Id, child.Path, child.Level, cancellationToken);
        }
    }
}

