using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.EntityOperaters;
using FS.Falcon.AIAD.Services.Storage;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 资源项 API
/// </summary>
[ApiRoute("/resources")]
public class ResourcesApi : IWebApi
{
    private readonly IDbEntityOperater<ResourceItem> _resourceItemOperater;
    private readonly IDbEntityOperater<ResourceItemTag> _resourceItemTagOperater;
    private readonly IDbEntityOperater<Tag> _tagOperater;
    private readonly StorageManager _storageManager;
    private readonly ILogger<ResourcesApi> _logger;
    private readonly HttpClient _httpClient;
    
    public ResourcesApi(
        IDbEntityOperater<ResourceItem> resourceItemOperater,
        IDbEntityOperater<ResourceItemTag> resourceItemTagOperater,
        IDbEntityOperater<Tag> tagOperater,
        StorageManager storageManager,
        ILogger<ResourcesApi> logger)
    {
        _resourceItemOperater = resourceItemOperater;
        _resourceItemTagOperater = resourceItemTagOperater;
        _tagOperater = tagOperater;
        _storageManager = storageManager;
        _logger = logger;
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5)
        };
    }
    
    /// <summary>
    /// GET /api/resources - 获取资源项列表
    /// </summary>
    [HttpGet("")]
    public async Task<object> GetResources([FromQuery] string? resourceType = null, [FromQuery] string? status = null)
    {
        var conditions = new List<string>();
        var parameters = new Dictionary<string, object>();
        
        if (!string.IsNullOrEmpty(resourceType))
        {
            conditions.Add("ResourceType = @ResourceType");
            parameters["ResourceType"] = resourceType;
        }
        
        if (!string.IsNullOrEmpty(status))
        {
            conditions.Add("Status = @Status");
            parameters["Status"] = status;
        }
        
        var whereClause = conditions.Count > 0 
            ? string.Join(" AND ", conditions) + " ORDER BY CreatedAt DESC"
            : "1=1 ORDER BY CreatedAt DESC";
        
        var resources = await _resourceItemOperater.QueryAsync(whereClause, parameters);
        
            // 获取每个资源项的标签
            var result = new List<object>();
            foreach (var resource in resources)
            {
                var relations = await _resourceItemTagOperater.QueryAsync("ResourceItemId = @ResourceItemId", 
                    new { ResourceItemId = resource.Id });
                var tagIds = relations.Select(r => r.TagId).ToList();
            var tags = new List<object>();
            
            foreach (var tagId in tagIds)
            {
                var tag = await _tagOperater.GetByIdAsync(tagId);
                if (tag != null)
                {
                    tags.Add(new
                    {
                        id = tag.Id,
                        name = tag.Name,
                        color = tag.Color,
                        icon = tag.Icon
                    });
                }
            }
            
            result.Add(new
            {
                id = resource.Id,
                resourceType = resource.ResourceType,
                title = resource.Title,
                description = resource.Description,
                imageUrl = resource.ImageUrl,
                imageThumbnailUrl = resource.ImageThumbnailUrl,
                imageWidth = resource.ImageWidth,
                imageHeight = resource.ImageHeight,
                imageSize = resource.ImageSize,
                imageFormat = resource.ImageFormat,
                textContent = resource.TextContent,
                textFormat = resource.TextFormat,
                videoUrl = resource.VideoUrl,
                videoThumbnailUrl = resource.VideoThumbnailUrl,
                videoDuration = resource.VideoDuration,
                videoFormat = resource.VideoFormat,
                videoSize = resource.VideoSize,
                videoWidth = resource.VideoWidth,
                videoHeight = resource.VideoHeight,
                status = resource.Status,
                createdBy = resource.CreatedBy,
                createdAt = resource.CreatedAt,
                updatedAt = resource.UpdatedAt,
                tags = tags
            });
        }
        
        return result;
    }
    
    /// <summary>
    /// GET /api/resources/{id} - 获取单个资源项
    /// </summary>
    [HttpGet("{id}")]
    public async Task<object> GetResource([FromRoute] int id)
    {
        var resource = await _resourceItemOperater.GetByIdAsync(id);
        if (resource == null)
        {
            throw new InvalidOperationException($"资源项 ID {id} 不存在");
        }
        
        var relations = await _resourceItemTagOperater.QueryAsync("ResourceItemId = @ResourceItemId", 
            new { ResourceItemId = id });
        var tagIds = relations.Select(r => r.TagId).ToList();
        var tags = new List<object>();
        
        foreach (var tagId in tagIds)
        {
            var tag = await _tagOperater.GetByIdAsync(tagId);
            if (tag != null)
            {
                tags.Add(new
                {
                    id = tag.Id,
                    name = tag.Name,
                    color = tag.Color,
                    icon = tag.Icon
                });
            }
        }
        
        return new
        {
            id = resource.Id,
            resourceType = resource.ResourceType,
            title = resource.Title,
            description = resource.Description,
            imageUrl = resource.ImageUrl,
            imageThumbnailUrl = resource.ImageThumbnailUrl,
            imageWidth = resource.ImageWidth,
            imageHeight = resource.ImageHeight,
            imageSize = resource.ImageSize,
            imageFormat = resource.ImageFormat,
            textContent = resource.TextContent,
            textFormat = resource.TextFormat,
            videoUrl = resource.VideoUrl,
            videoThumbnailUrl = resource.VideoThumbnailUrl,
            videoDuration = resource.VideoDuration,
            videoFormat = resource.VideoFormat,
            videoSize = resource.VideoSize,
            videoWidth = resource.VideoWidth,
            videoHeight = resource.VideoHeight,
            status = resource.Status,
            createdBy = resource.CreatedBy,
            createdAt = resource.CreatedAt,
            updatedAt = resource.UpdatedAt,
            tags = tags
        };
    }
    
    /// <summary>
    /// POST /api/resources - 创建资源项
    /// </summary>
    [HttpPost("")]
    public async Task<object> CreateResource([FromBody] CreateResourceRequest request)
    {
        var resource = new ResourceItem
        {
            ResourceType = request.ResourceType ?? "Image",
            Title = request.Title ?? string.Empty,
            Description = request.Description,
            ImageUrl = request.ImageUrl,
            ImageThumbnailUrl = request.ImageThumbnailUrl,
            ImageWidth = request.ImageWidth,
            ImageHeight = request.ImageHeight,
            ImageSize = request.ImageSize,
            ImageFormat = request.ImageFormat,
            TextContent = request.TextContent,
            TextFormat = request.TextFormat,
            VideoUrl = request.VideoUrl,
            VideoThumbnailUrl = request.VideoThumbnailUrl,
            VideoDuration = request.VideoDuration,
            VideoFormat = request.VideoFormat,
            VideoSize = request.VideoSize,
            VideoWidth = request.VideoWidth,
            VideoHeight = request.VideoHeight,
            Status = request.Status ?? "Active",
            CreatedBy = request.CreatedBy,
            CreatedAt = DateTime.UtcNow
        };
        
        var id = await _resourceItemOperater.InsertAsync(resource);
        
        // 添加标签关联
        if (request.TagIds != null && request.TagIds.Count > 0)
        {
            foreach (var tagId in request.TagIds)
            {
                // 检查是否已存在
                var existing = await _resourceItemTagOperater.QueryFirstOrDefaultAsync(
                    "ResourceItemId = @ResourceItemId AND TagId = @TagId", 
                    new { ResourceItemId = id, TagId = tagId });
                
                if (existing == null)
                {
                    var relation = new ResourceItemTag
                    {
                        ResourceItemId = id,
                        TagId = tagId,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _resourceItemTagOperater.InsertAsync(relation);
                }
            }
        }
        
        return new { id, message = "资源项创建成功" };
    }
    
    /// <summary>
    /// PUT /api/resources/{id} - 更新资源项
    /// </summary>
    [HttpPut("{id}")]
    public async Task<object> UpdateResource([FromRoute] int id, [FromBody] UpdateResourceRequest request)
    {
        var resource = await _resourceItemOperater.GetByIdAsync(id);
        if (resource == null)
        {
            throw new InvalidOperationException($"资源项 ID {id} 不存在");
        }
        
        if (request.Title != null) resource.Title = request.Title;
        if (request.Description != null) resource.Description = request.Description;
        if (request.ImageUrl != null) resource.ImageUrl = request.ImageUrl;
        if (request.ImageThumbnailUrl != null) resource.ImageThumbnailUrl = request.ImageThumbnailUrl;
        if (request.ImageWidth.HasValue) resource.ImageWidth = request.ImageWidth;
        if (request.ImageHeight.HasValue) resource.ImageHeight = request.ImageHeight;
        if (request.ImageSize.HasValue) resource.ImageSize = request.ImageSize;
        if (request.ImageFormat != null) resource.ImageFormat = request.ImageFormat;
        if (request.TextContent != null) resource.TextContent = request.TextContent;
        if (request.TextFormat != null) resource.TextFormat = request.TextFormat;
        if (request.VideoUrl != null) resource.VideoUrl = request.VideoUrl;
        if (request.VideoThumbnailUrl != null) resource.VideoThumbnailUrl = request.VideoThumbnailUrl;
        if (request.VideoDuration.HasValue) resource.VideoDuration = request.VideoDuration;
        if (request.VideoFormat != null) resource.VideoFormat = request.VideoFormat;
        if (request.VideoSize.HasValue) resource.VideoSize = request.VideoSize;
        if (request.VideoWidth.HasValue) resource.VideoWidth = request.VideoWidth;
        if (request.VideoHeight.HasValue) resource.VideoHeight = request.VideoHeight;
        if (request.Status != null) resource.Status = request.Status;
        
        resource.UpdatedAt = DateTime.UtcNow;
        
        await _resourceItemOperater.UpdateAsync(resource);
        
        // 更新标签关联
        if (request.TagIds != null)
        {
            // 删除所有旧标签
            var oldRelations = await _resourceItemTagOperater.QueryAsync("ResourceItemId = @ResourceItemId", 
                new { ResourceItemId = id });
            foreach (var relation in oldRelations)
            {
                await _resourceItemTagOperater.DeleteAsync(relation.Id);
            }
            
            // 添加新标签
            foreach (var tagId in request.TagIds)
            {
                var relation = new ResourceItemTag
                {
                    ResourceItemId = id,
                    TagId = tagId,
                    CreatedAt = DateTime.UtcNow
                };
                await _resourceItemTagOperater.InsertAsync(relation);
            }
        }
        
        return new { message = "资源项更新成功" };
    }
    
    /// <summary>
    /// DELETE /api/resources/{id} - 删除资源项
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<object> DeleteResource([FromRoute] int id)
    {
        var resource = await _resourceItemOperater.GetByIdAsync(id);
        if (resource == null)
        {
            throw new InvalidOperationException($"资源项 ID {id} 不存在");
        }
        
        // 删除所有标签关联
        var relations = await _resourceItemTagOperater.QueryAsync("ResourceItemId = @ResourceItemId", 
            new { ResourceItemId = id });
        foreach (var relation in relations)
        {
            await _resourceItemTagOperater.DeleteAsync(relation.Id);
        }
        
        // 删除资源项
        await _resourceItemOperater.DeleteAsync(id);
        
        return new { message = "资源项删除成功" };
    }
    
    /// <summary>
    /// POST /api/resources/{id}/tags - 为资源项添加标签
    /// </summary>
    [HttpPost("{id}/tags")]
    public async Task<object> AddTagToResource([FromRoute] int id, [FromBody] AddTagRequest request)
    {
        // 检查是否已存在
        var existing = await _resourceItemTagOperater.QueryFirstOrDefaultAsync(
            "ResourceItemId = @ResourceItemId AND TagId = @TagId", 
            new { ResourceItemId = id, TagId = request.TagId });
        
        if (existing != null)
        {
            return new { success = false, message = "标签已存在" };
        }
        
        var relation = new ResourceItemTag
        {
            ResourceItemId = id,
            TagId = request.TagId,
            CreatedAt = DateTime.UtcNow
        };
        
        var result = await _resourceItemTagOperater.InsertAsync(relation);
        return new { success = result > 0, message = result > 0 ? "标签添加成功" : "标签添加失败" };
    }
    
    /// <summary>
    /// DELETE /api/resources/{id}/tags/{tagId} - 移除资源项的标签
    /// </summary>
    [HttpDelete("{id}/tags/{tagId}")]
    public async Task<object> RemoveTagFromResource([FromRoute] int id, [FromRoute] int tagId)
    {
        var relation = await _resourceItemTagOperater.QueryFirstOrDefaultAsync(
            "ResourceItemId = @ResourceItemId AND TagId = @TagId", 
            new { ResourceItemId = id, TagId = tagId });
        
        if (relation == null)
        {
            return new { success = false, message = "标签不存在" };
        }
        
        var result = await _resourceItemTagOperater.DeleteAsync(relation.Id);
        return new { success = result > 0, message = result > 0 ? "标签移除成功" : "标签移除失败" };
    }
    
    /// <summary>
    /// GET /api/resources/by-tag/{tagId} - 根据标签获取资源项列表
    /// </summary>
    [HttpGet("by-tag/{tagId}")]
    public async Task<object> GetResourcesByTag([FromRoute] int tagId)
    {
        var relations = await _resourceItemTagOperater.QueryAsync("TagId = @TagId", 
            new { TagId = tagId });
        var resourceItemIds = relations.Select(r => r.ResourceItemId).ToList();
        var resources = new List<object>();
        
        foreach (var resourceItemId in resourceItemIds)
        {
            var resource = await _resourceItemOperater.GetByIdAsync(resourceItemId);
            if (resource != null)
            {
                resources.Add(new
                {
                    id = resource.Id,
                    resourceType = resource.ResourceType,
                    title = resource.Title,
                    description = resource.Description,
                    status = resource.Status,
                    imageUrl = resource.ImageUrl,
                    imageThumbnailUrl = resource.ImageThumbnailUrl,
                    videoUrl = resource.VideoUrl,
                    videoThumbnailUrl = resource.VideoThumbnailUrl,
                    createdAt = resource.CreatedAt
                });
            }
        }
        
        return resources;
    }
    
    /// <summary>
    /// POST /api/resources/upload-image - 上传图片
    /// </summary>
    [HttpPost("upload-image")]
    public async Task<object> UploadImage([FromBody] UploadImageRequest request)
    {
        if (request == null || string.IsNullOrEmpty(request.FileData))
        {
            throw new ArgumentException("文件数据不能为空");
        }
        
        // 验证文件类型
        var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp", "image/jpg" };
        var contentType = request.ContentType ?? "image/jpeg";
        if (!allowedTypes.Contains(contentType.ToLower()))
        {
            throw new ArgumentException($"不支持的文件类型: {contentType}。支持的类型: {string.Join(", ", allowedTypes)}");
        }
        
        // 从配置创建存储服务实例
        var storageService = await _storageManager.CreateFromConfigAsync();
        
        // 解析 base64 数据
        byte[] fileData;
        try
        {
            // 移除 data:image/png;base64, 前缀（如果存在）
            var base64Data = request.FileData;
            if (base64Data.Contains(","))
            {
                base64Data = base64Data.Substring(base64Data.IndexOf(",") + 1);
            }
            fileData = Convert.FromBase64String(base64Data);
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"无效的文件数据格式: {ex.Message}");
        }
        
        // 验证文件大小（最大10MB）
        const long maxSize = 10 * 1024 * 1024;
        if (fileData.Length > maxSize)
        {
            throw new ArgumentException($"文件大小不能超过 {maxSize / 1024 / 1024}MB");
        }
        
        // 生成文件名
        var extension = contentType.Split('/').LastOrDefault() ?? "jpg";
        var fileName = request.FileName ?? $"image_{DateTime.UtcNow:yyyyMMddHHmmss}.{extension}";
        
        // 上传文件
        string imageUrl;
        imageUrl = await storageService.UploadAsync(fileData, fileName, contentType);
        
        // 获取图片尺寸（可选，可以使用 ImageSharp 等库）
        int? width = null;
        int? height = null;
        
        return new
        {
            url = imageUrl,
            size = fileData.Length,
            format = extension,
            width = width,
            height = height
        };
    }
    
    /// <summary>
    /// GET /api/resources/upload-token - 获取上传凭证（用于前端直传）
    /// </summary>
    [HttpGet("upload-token")]
    public async Task<object> GetUploadToken([FromQuery] string? fileName = null, [FromQuery] string? contentType = null)
    {
        // 从配置创建存储服务实例
        var storageService = await _storageManager.CreateFromConfigAsync();
        
        var defaultFileName = fileName ?? $"image_{DateTime.UtcNow:yyyyMMddHHmmss}.jpg";
        var presignedInfo = await storageService.GetPresignedUrlAsync(defaultFileName, contentType);
        
        return new
        {
            uploadUrl = presignedInfo.UploadUrl,
            formData = presignedInfo.FormData,
            expiration = presignedInfo.Expiration
        };
    }
    
    /// <summary>
    /// GET /api/resources/proxy-image - 代理下载外部图片并返回base64数据（用于避免CORS问题）
    /// </summary>
    [HttpGet("proxy-image")]
    public async Task<object> ProxyImage([FromQuery] string url)
    {
        if (string.IsNullOrEmpty(url))
        {
            throw new ArgumentException("图片URL不能为空");
        }
        
        try
        {
            // 验证URL格式
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                throw new ArgumentException("无效的图片URL格式");
            }
            
            // 只允许HTTP和HTTPS协议
            if (uri.Scheme != "http" && uri.Scheme != "https")
            {
                throw new ArgumentException("只支持HTTP和HTTPS协议的URL");
            }
            
            _logger.LogInformation("代理下载图片: {Url}", url);
            
            // 下载图片
            var response = await _httpClient.GetAsync(uri);
            response.EnsureSuccessStatusCode();
            
            // 读取图片数据
            var imageData = await response.Content.ReadAsByteArrayAsync();
            
            // 验证文件大小（最大10MB）
            const long maxSize = 10 * 1024 * 1024;
            if (imageData.Length > maxSize)
            {
                throw new ArgumentException($"图片大小不能超过 {maxSize / 1024 / 1024}MB");
            }
            
            // 转换为base64
            var base64Data = Convert.ToBase64String(imageData);
            
            // 获取Content-Type
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
            
            return new
            {
                imageData = base64Data,
                contentType = contentType,
                size = imageData.Length
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "下载图片失败: {Url}", url);
            throw new InvalidOperationException($"下载图片失败: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "代理图片时发生错误: {Url}", url);
            throw;
        }
    }
    
    /// <summary>
    /// POST /api/resources/upload-video - 上传视频
    /// </summary>
    [HttpPost("upload-video")]
    public async Task<object> UploadVideo([FromBody] UploadVideoRequest request)
    {
        if (request == null || string.IsNullOrEmpty(request.FileData))
        {
            throw new ArgumentException("文件数据不能为空");
        }
        
        // 验证文件类型
        var allowedTypes = new[] { "video/mp4", "video/webm", "video/quicktime", "video/x-msvideo" };
        var contentType = request.ContentType ?? "video/mp4";
        if (!allowedTypes.Contains(contentType.ToLower()))
        {
            throw new ArgumentException($"不支持的文件类型: {contentType}。支持的类型: {string.Join(", ", allowedTypes)}");
        }
        
        // 从配置创建存储服务实例
        var storageService = await _storageManager.CreateFromConfigAsync();
        
        // 解析 base64 数据
        byte[] fileData;
        try
        {
            var base64Data = request.FileData;
            if (base64Data.Contains(","))
            {
                base64Data = base64Data.Substring(base64Data.IndexOf(",") + 1);
            }
            fileData = Convert.FromBase64String(base64Data);
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"无效的文件数据格式: {ex.Message}");
        }
        
        // 验证文件大小（最大100MB，视频文件通常较大）
        const long maxSize = 100 * 1024 * 1024;
        if (fileData.Length > maxSize)
        {
            throw new ArgumentException($"文件大小不能超过 {maxSize / 1024 / 1024}MB");
        }
        
        // 生成文件名
        var extension = contentType.Split('/').LastOrDefault() ?? "mp4";
        if (extension == "quicktime") extension = "mov";
        if (extension == "x-msvideo") extension = "avi";
        var fileName = request.FileName ?? $"video_{DateTime.UtcNow:yyyyMMddHHmmss}.{extension}";
        
        // 上传文件
        string videoUrl = await storageService.UploadAsync(fileData, fileName, contentType);
        
        return new
        {
            url = videoUrl,
            size = fileData.Length,
            format = extension
        };
    }
}

/// <summary>
/// 创建资源项请求
/// </summary>
public class CreateResourceRequest
{
    public string? ResourceType { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageThumbnailUrl { get; set; }
    public int? ImageWidth { get; set; }
    public int? ImageHeight { get; set; }
    public long? ImageSize { get; set; }
    public string? ImageFormat { get; set; }
    public string? TextContent { get; set; }
    public string? TextFormat { get; set; }
    public string? VideoUrl { get; set; }
    public string? VideoThumbnailUrl { get; set; }
    public int? VideoDuration { get; set; }
    public string? VideoFormat { get; set; }
    public long? VideoSize { get; set; }
    public int? VideoWidth { get; set; }
    public int? VideoHeight { get; set; }
    public string? Status { get; set; }
    public int? CreatedBy { get; set; }
    public List<int>? TagIds { get; set; }
}

/// <summary>
/// 更新资源项请求
/// </summary>
public class UpdateResourceRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageThumbnailUrl { get; set; }
    public int? ImageWidth { get; set; }
    public int? ImageHeight { get; set; }
    public long? ImageSize { get; set; }
    public string? ImageFormat { get; set; }
    public string? TextContent { get; set; }
    public string? TextFormat { get; set; }
    public string? VideoUrl { get; set; }
    public string? VideoThumbnailUrl { get; set; }
    public int? VideoDuration { get; set; }
    public string? VideoFormat { get; set; }
    public long? VideoSize { get; set; }
    public int? VideoWidth { get; set; }
    public int? VideoHeight { get; set; }
    public string? Status { get; set; }
    public List<int>? TagIds { get; set; }
}

/// <summary>
/// 添加标签请求
/// </summary>
public class AddTagRequest
{
    public int TagId { get; set; }
}

/// <summary>
/// 上传图片请求
/// </summary>
public class UploadImageRequest
{
    /// <summary>
    /// 文件数据（base64 编码）
    /// </summary>
    public string FileData { get; set; } = string.Empty;
    
    /// <summary>
    /// 文件名（可选）
    /// </summary>
    public string? FileName { get; set; }
    
    /// <summary>
    /// 文件类型（MIME类型，如：image/jpeg）
    /// </summary>
    public string? ContentType { get; set; }
}

/// <summary>
/// 上传视频请求
/// </summary>
public class UploadVideoRequest
{
    /// <summary>
    /// 文件数据（base64 编码）
    /// </summary>
    public string FileData { get; set; } = string.Empty;
    
    /// <summary>
    /// 文件名（可选）
    /// </summary>
    public string? FileName { get; set; }
    
    /// <summary>
    /// 文件类型（MIME类型，如：video/mp4）
    /// </summary>
    public string? ContentType { get; set; }
}
