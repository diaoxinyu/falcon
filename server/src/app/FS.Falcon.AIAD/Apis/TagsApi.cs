using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.EntityOperaters;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 标签 API
/// </summary>
[ApiRoute("/tags")]
public class TagsApi : IWebApi
{
    private readonly IDbEntityOperater<Tag> _tagOperater;
    private readonly ILogger<TagsApi> _logger;
    
    public TagsApi(
        IDbEntityOperater<Tag> tagOperater,
        ILogger<TagsApi> logger)
    {
        _tagOperater = tagOperater;
        _logger = logger;
    }
    
    /// <summary>
    /// GET /api/tags - 获取所有标签（树形结构）
    /// </summary>
    [HttpGet("")]
    public async Task<object> GetTags([FromQuery] bool? tree = null)
    {
        var allTags = await _tagOperater.QueryAsync("Status = @Status ORDER BY Level ASC, DisplayOrder ASC", 
            new { Status = "Active" });
        
        if (tree == true)
        {
            // 返回树形结构
            return BuildTagTree(allTags.ToList());
        }
        else
        {
            // 返回扁平列表
            return allTags.Select(t => new
            {
                id = t.Id,
                parentId = t.ParentId,
                name = t.Name,
                description = t.Description,
                color = t.Color,
                icon = t.Icon,
                displayOrder = t.DisplayOrder,
                path = t.Path,
                level = t.Level,
                attributes = t.Attributes,
                status = t.Status,
                createdAt = t.CreatedAt,
                updatedAt = t.UpdatedAt
            }).ToList();
        }
    }
    
    /// <summary>
    /// GET /api/tags/roots - 获取所有根节点标签
    /// </summary>
    [HttpGet("roots")]
    public async Task<object> GetRootTags()
    {
        var rootTags = await _tagOperater.QueryAsync("ParentId IS NULL AND Status = @Status ORDER BY DisplayOrder ASC, CreatedAt ASC", 
            new { Status = "Active" });
        return rootTags.Select(t => new
        {
            id = t.Id,
            name = t.Name,
            description = t.Description,
            color = t.Color,
            icon = t.Icon,
            displayOrder = t.DisplayOrder,
            path = t.Path,
            level = t.Level,
            attributes = t.Attributes,
            createdAt = t.CreatedAt
        }).ToList();
    }
    
    /// <summary>
    /// GET /api/tags/{id} - 获取单个标签
    /// </summary>
    [HttpGet("{id}")]
    public async Task<object> GetTag([FromRoute] int id)
    {
        var tag = await _tagOperater.GetByIdAsync(id);
        if (tag == null)
        {
            throw new InvalidOperationException($"标签 ID {id} 不存在");
        }
        
        return new
        {
            id = tag.Id,
            parentId = tag.ParentId,
            name = tag.Name,
            description = tag.Description,
            color = tag.Color,
            icon = tag.Icon,
            displayOrder = tag.DisplayOrder,
            path = tag.Path,
            level = tag.Level,
            attributes = tag.Attributes,
            status = tag.Status,
            createdAt = tag.CreatedAt,
            updatedAt = tag.UpdatedAt
        };
    }
    
    /// <summary>
    /// GET /api/tags/{id}/children - 获取标签的子标签列表
    /// </summary>
    [HttpGet("{id}/children")]
    public async Task<object> GetTagChildren([FromRoute] int id)
    {
        var children = await _tagOperater.QueryAsync("ParentId = @ParentId AND Status = @Status ORDER BY DisplayOrder ASC, CreatedAt ASC", 
            new { ParentId = id, Status = "Active" });
        return children.Select(t => new
        {
            id = t.Id,
            name = t.Name,
            description = t.Description,
            color = t.Color,
            icon = t.Icon,
            displayOrder = t.DisplayOrder,
            path = t.Path,
            level = t.Level,
            attributes = t.Attributes,
            createdAt = t.CreatedAt
        }).ToList();
    }
    
    /// <summary>
    /// GET /api/tags/{id}/descendants - 获取标签的所有后代标签（包括子标签的子标签）
    /// </summary>
    [HttpGet("{id}/descendants")]
    public async Task<object> GetTagDescendants([FromRoute] int id)
    {
        var tag = await _tagOperater.GetByIdAsync(id);
        if (tag == null)
        {
            throw new InvalidOperationException($"标签 ID {id} 不存在");
        }
        
        // 使用 Path 前缀查询所有后代
        var searchPath = tag.Path + "/%";
        var descendants = await _tagOperater.QueryAsync("Path LIKE @SearchPath AND Status = @Status ORDER BY Level ASC, DisplayOrder ASC", 
            new { SearchPath = searchPath, Status = "Active" });
        return descendants.Select(t => new
        {
            id = t.Id,
            parentId = t.ParentId,
            name = t.Name,
            description = t.Description,
            color = t.Color,
            icon = t.Icon,
            displayOrder = t.DisplayOrder,
            path = t.Path,
            level = t.Level,
            attributes = t.Attributes,
            createdAt = t.CreatedAt
        }).ToList();
    }
    
    /// <summary>
    /// POST /api/tags - 创建标签
    /// </summary>
    [HttpPost("")]
    public async Task<object> CreateTag([FromBody] CreateTagRequest request)
    {
        var tag = new Tag
        {
            ParentId = request.ParentId,
            Name = request.Name ?? string.Empty,
            Description = request.Description,
            Color = request.Color,
            Icon = request.Icon,
            DisplayOrder = request.DisplayOrder ?? 0,
            Attributes = request.Attributes,
            Status = request.Status ?? "Active",
            CreatedAt = DateTime.UtcNow
        };
        
        // 计算 Level
        if (tag.ParentId.HasValue)
        {
            var parent = await _tagOperater.GetByIdAsync(tag.ParentId.Value);
            if (parent == null)
            {
                throw new InvalidOperationException($"父标签 ID {tag.ParentId.Value} 不存在");
            }
            tag.Level = parent.Level + 1;
            // 从父标签继承 TenantId，确保子标签与父标签属于同一租户
            tag.TenantId = parent.TenantId;
        }
        else
        {
            tag.Level = 0;
            // 根标签的 TenantId 会在 InsertAsync 中根据当前租户上下文自动设置
        }
        
        // 临时设置 Path，插入后会更新
        tag.Path = string.Empty;
        
        var id = await _tagOperater.InsertAsync(tag);
        
        // 更新 Path
        if (id > 0)
        {
            tag.Id = id;
            if (tag.ParentId.HasValue)
            {
                var parent = await _tagOperater.GetByIdAsync(tag.ParentId.Value);
                if (parent != null)
                {
                    tag.Path = $"{parent.Path}/{id}";
                }
                else
                {
                    tag.Path = $"/{id}";
                }
            }
            else
            {
                tag.Path = $"/{id}";
            }
            await _tagOperater.UpdateAsync(tag);
        }
        
        return new { id, message = "标签创建成功" };
    }
    
    /// <summary>
    /// PUT /api/tags/{id} - 更新标签
    /// </summary>
    [HttpPut("{id}")]
    public async Task<object> UpdateTag([FromRoute] int id, [FromBody] UpdateTagRequest request)
    {
        var tag = await _tagOperater.GetByIdAsync(id);
        if (tag == null)
        {
            throw new InvalidOperationException($"标签 ID {id} 不存在");
        }
        
        var oldParentId = tag.ParentId;
        
        if (request.Name != null) tag.Name = request.Name;
        if (request.Description != null) tag.Description = request.Description;
        if (request.Color != null) tag.Color = request.Color;
        if (request.Icon != null) tag.Icon = request.Icon;
        if (request.DisplayOrder.HasValue) tag.DisplayOrder = request.DisplayOrder.Value;
        if (request.ParentId.HasValue) tag.ParentId = request.ParentId;
        if (request.Attributes != null) tag.Attributes = request.Attributes;
        if (request.Status != null) tag.Status = request.Status;
        
        // 如果 ParentId 改变，需要重新计算 Path 和 Level
        if (request.ParentId.HasValue && oldParentId != request.ParentId)
        {
            var parent = await _tagOperater.GetByIdAsync(request.ParentId.Value);
            if (parent == null)
            {
                throw new InvalidOperationException($"父标签 ID {request.ParentId.Value} 不存在");
            }
            tag.Level = parent.Level + 1;
            tag.Path = $"{parent.Path}/{id}";
            
            // 更新所有子标签的 Path 和 Level
            await UpdateChildrenPathAsync(id, tag.Path, tag.Level);
        }
        else if (request.ParentId.HasValue == false && oldParentId.HasValue)
        {
            // 从有父节点变为根节点
            tag.Level = 0;
            tag.Path = $"/{id}";
            
            // 更新所有子标签的 Path 和 Level
            await UpdateChildrenPathAsync(id, tag.Path, tag.Level);
        }
        
        tag.UpdatedAt = DateTime.UtcNow;
        
        await _tagOperater.UpdateAsync(tag);
        
        return new { message = "标签更新成功" };
    }
    
    /// <summary>
    /// 递归更新所有子标签的 Path 和 Level
    /// </summary>
    private async Task UpdateChildrenPathAsync(int parentId, string parentPath, int parentLevel)
    {
        var children = await _tagOperater.QueryAsync("ParentId = @ParentId", 
            new { ParentId = parentId });
        
        foreach (var child in children)
        {
            child.Path = $"{parentPath}/{child.Id}";
            child.Level = parentLevel + 1;
            
            await _tagOperater.UpdateAsync(child);
            
            // 递归更新子标签的子标签
            await UpdateChildrenPathAsync(child.Id, child.Path, child.Level);
        }
    }
    
    /// <summary>
    /// DELETE /api/tags/{id} - 删除标签
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<object> DeleteTag([FromRoute] int id)
    {
        var tag = await _tagOperater.GetByIdAsync(id);
        if (tag == null)
        {
            throw new InvalidOperationException($"标签 ID {id} 不存在");
        }
        
        // 删除标签（数据库会自动级联删除子标签和关联关系）
        await _tagOperater.DeleteAsync(id);
        
        return new { message = "标签删除成功" };
    }
    
    /// <summary>
    /// 构建标签树形结构
    /// </summary>
    private List<object> BuildTagTree(List<Tag> allTags)
    {
        var tagDict = allTags.ToDictionary(t => t.Id);
        var rootTags = allTags.Where(t => t.ParentId == null).OrderBy(t => t.DisplayOrder).ToList();
        
        return rootTags.Select(t => BuildTagTreeNode(t, tagDict)).ToList();
    }
    
    /// <summary>
    /// 递归构建标签树节点
    /// </summary>
    private object BuildTagTreeNode(Tag tag, Dictionary<int, Tag> tagDict)
    {
        var children = tagDict.Values
            .Where(t => t.ParentId == tag.Id)
            .OrderBy(t => t.DisplayOrder)
            .Select(t => BuildTagTreeNode(t, tagDict))
            .ToList();
        
        return new
        {
            id = tag.Id,
            parentId = tag.ParentId,
            name = tag.Name,
            description = tag.Description,
            color = tag.Color,
            icon = tag.Icon,
            displayOrder = tag.DisplayOrder,
            path = tag.Path,
            level = tag.Level,
            attributes = tag.Attributes,
            status = tag.Status,
            createdAt = tag.CreatedAt,
            updatedAt = tag.UpdatedAt,
            children = children
        };
    }
}

/// <summary>
/// 创建标签请求
/// </summary>
public class CreateTagRequest
{
    public int? ParentId { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Color { get; set; }
    public string? Icon { get; set; }
    public int? DisplayOrder { get; set; }
    public string? Attributes { get; set; } // 扩展属性（JSON 键值对文本）
    public string? Status { get; set; }
}

/// <summary>
/// 更新标签请求
/// </summary>
public class UpdateTagRequest
{
    public int? ParentId { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Color { get; set; }
    public string? Icon { get; set; }
    public int? DisplayOrder { get; set; }
    public string? Attributes { get; set; } // 扩展属性（JSON 键值对文本）
    public string? Status { get; set; }
}

