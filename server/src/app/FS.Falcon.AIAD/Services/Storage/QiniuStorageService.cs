using FS.Falcon.Abstract.ConfigSchema;
using FS.Falcon.Abstract.Storage;
using FS.Falcon.Abstract.MultiTenancy;
using Microsoft.Extensions.Logging;
using Qiniu.Http;
using Qiniu.Storage;
using Qiniu.Util;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.AIAD.Services.Storage;

/// <summary>
/// 七牛云存储服务实现
/// 在此类上标记七牛云所需的配置项
/// </summary>
[ConfigItemAttribute("Storage.Qiniu.AccessKey", ConfigValueType.String, "七牛云 AccessKey", "七牛云的 AccessKey", false, null, 0, false, true,
    groupKey: "Storage.Qiniu",
    groupDisplayName: "七牛云配置",
    groupIndex: 2,
    inGroupIndex: 0,
    ConditionalGroupKey = "Storage.Type",
    ConditionalGroupValues = "Qiniu")]
[ConfigItemAttribute("Storage.Qiniu.SecretKey", ConfigValueType.String, "七牛云 SecretKey", "七牛云的 SecretKey", false, null, 0, false, true,
    groupKey: "Storage.Qiniu",
    groupDisplayName: "七牛云配置",
    groupIndex: 2,
    inGroupIndex: 1,
    ConditionalGroupKey = "Storage.Type",
    ConditionalGroupValues = "Qiniu")]
[ConfigItemAttribute("Storage.Qiniu.Bucket", ConfigValueType.String, "七牛云存储空间名称", "七牛云的存储空间（Bucket）名称", false, null, 0, false, true,
    groupKey: "Storage.Qiniu",
    groupDisplayName: "七牛云配置",
    groupIndex: 2,
    inGroupIndex: 2,
    ConditionalGroupKey = "Storage.Type",
    ConditionalGroupValues = "Qiniu")]
[ConfigItemAttribute("Storage.Qiniu.Domain", ConfigValueType.String, "七牛云访问域名", "七牛云的CDN域名或自定义域名（如：https://cdn.example.com）", false, null, 0, false, true,
    groupKey: "Storage.Qiniu",
    groupDisplayName: "七牛云配置",
    groupIndex: 2,
    inGroupIndex: 3,
    ConditionalGroupKey = "Storage.Type",
    ConditionalGroupValues = "Qiniu")]
[ConfigItemAttribute(
    "Storage.Qiniu.Zone",
    "七牛云区域",
    ConfigValueType.Enum,
    new[] { "0:z0:华东", "1:z1:华北", "2:z2:华南", "3:na0:北美", "4:as0:东南亚" },
    "z0",
    "七牛云的存储区域",
    false,
    true,
    groupKey: "Storage.Qiniu",
    groupDisplayName: "七牛云配置",
    groupIndex: 2,
    inGroupIndex: 4,
    ConditionalGroupKey = "Storage.Type",
    ConditionalGroupValues = "Qiniu")]
public class QiniuStorageService : IStorageService, INeedConfig, ISingletonDependency
{
    public string StorageType => "Qiniu";
    
    private readonly IConfigManager _configManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<QiniuStorageService> _logger;
    
    // 移除永久缓存，改为每次从 ConfigManager 读取（支持配置热重载）
    // Mac 对象会在每次需要时重新创建
    
    public QiniuStorageService(
        IConfigManager configManager,
        ICurrentTenant currentTenant,
        ILogger<QiniuStorageService> logger)
    {
        _configManager = configManager;
        _currentTenant = currentTenant;
        _logger = logger;
    }
    
    /// <summary>
    /// 获取配置（每次从 ConfigManager 重新读取，支持配置热重载）
    /// ConfigManager 已经有自己的缓存机制，性能影响不大
    /// </summary>
    private async Task<QiniuConfig> GetConfigAsync()
    {
        var accessKey = await _configManager.GetValueAsync<string>("Storage.Qiniu.AccessKey");
        var secretKey = await _configManager.GetValueAsync<string>("Storage.Qiniu.SecretKey");
        var bucket = await _configManager.GetValueAsync<string>("Storage.Qiniu.Bucket");
        var domain = await _configManager.GetValueAsync<string>("Storage.Qiniu.Domain");
        var zone = await _configManager.GetValueAsync<string>("Storage.Qiniu.Zone") ?? "z0";
        // PathPrefix 不是必需配置，直接使用默认值，避免配置系统检查
        var pathPrefix = "resources/";
        
        // 校验必需的配置项：AccessKey, SecretKey, Bucket, Domain
        if (string.IsNullOrEmpty(accessKey) || string.IsNullOrEmpty(secretKey) || 
            string.IsNullOrEmpty(bucket) || string.IsNullOrEmpty(domain))
        {
            throw new InvalidOperationException("七牛云配置不完整，请检查配置项：Storage.Qiniu.AccessKey, SecretKey, Bucket, Domain");
        }
        
        // 验证域名格式（应该包含协议）
        if (!domain.StartsWith("http://") && !domain.StartsWith("https://"))
        {
            throw new InvalidOperationException("七牛云域名格式不正确，应该包含协议（如：https://cdn.example.com）");
        }
        
        return new QiniuConfig
        {
            AccessKey = accessKey,
            SecretKey = secretKey,
            Bucket = bucket,
            Domain = domain.TrimEnd('/'),
            Zone = zone,
            PathPrefix = pathPrefix.TrimEnd('/') + "/"
        };
    }
    
    /// <summary>
    /// 获取 Mac 对象（每次重新创建，以支持配置热重载）
    /// </summary>
    private async Task<Mac> GetMacAsync()
    {
        var config = await GetConfigAsync();
        return new Mac(config.AccessKey, config.SecretKey);
    }
    
    private string GetUploadPath(string fileName)
    {
        var tenantId = _currentTenant.TenantId;
        var tenantPrefix = tenantId.HasValue ? $"tenant_{tenantId}/" : "";
        var timestamp = DateTime.UtcNow.ToString("yyyy/MM/dd");
        var guid = Guid.NewGuid().ToString("N").Substring(0, 8);
        var extension = Path.GetExtension(fileName);
        var name = Path.GetFileNameWithoutExtension(fileName);
        
        return $"{tenantPrefix}{timestamp}/{name}_{guid}{extension}";
    }
    
    public async Task<string> UploadAsync(Stream stream, string fileName, string? contentType = null, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync();
        var mac = await GetMacAsync(); // 每次重新创建 Mac 对象
        var uploadPath = GetUploadPath(fileName);
        var fullPath = config.PathPrefix + uploadPath;
        
        // 读取流数据
        byte[] data;
        using (var memoryStream = new MemoryStream())
        {
            await stream.CopyToAsync(memoryStream, cancellationToken);
            data = memoryStream.ToArray();
        }
        
        // 如果没有提供 contentType，根据文件扩展名推断
        if (string.IsNullOrEmpty(contentType))
        {
            contentType = GetMimeTypeFromFileName(fileName);
        }
        
        // 配置上传策略
        // 根据七牛云文档：如果设置了 SaveKey，Scope 应该只包含 bucket 名称
        var putPolicy = new PutPolicy
        {
            Scope = config.Bucket,  // 只设置 bucket 名称
            SaveKey = fullPath       // 通过 SaveKey 指定保存路径
        };
        putPolicy.SetExpires(3600);
        
        var uploadToken = Auth.CreateUploadToken(mac, putPolicy.ToJsonString());
        
        // 执行上传
        var qiniuConfig = new Config
        {
            Zone = GetZone(config.Zone)
        };
        var uploadManager = new UploadManager(qiniuConfig);
        var putExtra = new PutExtra();
        
        // ✅ 设置 MIME 类型（关键修复）
        if (!string.IsNullOrEmpty(contentType))
        {
            putExtra.MimeType = contentType;
        }
        
        var result = uploadManager.UploadData(data, fullPath, uploadToken, putExtra);
        
        if (result.Code != (int)HttpCode.OK)
        {
            _logger.LogError("七牛云上传失败: {Error}", result.Text);
            throw new Exception($"文件上传失败: {result.Text}");
        }
        
        // 上传后通过 BucketManager 设置 MIME 类型（确保正确设置）
        // 即使 PutExtra.MimeType 设置了，也通过 ChangeMime 确保生效
        if (!string.IsNullOrEmpty(contentType))
        {
            try
            {
                var bucketManager = new BucketManager(mac, qiniuConfig);
                var changeMimeResult = bucketManager.ChangeMime(config.Bucket, fullPath, contentType);
                if (changeMimeResult.Code == (int)HttpCode.OK)
                {
                    _logger.LogInformation("文件 MIME 类型设置成功: {MimeType}", contentType);
                }
                else
                {
                    _logger.LogWarning("设置文件 MIME 类型失败: {Error}", changeMimeResult.Text);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("设置文件 MIME 类型时发生异常: {Error}", ex.Message);
            }
        }
        
        // 返回访问URL - 对路径进行URL编码以支持中文和特殊字符
        var encodedPath = Uri.EscapeUriString(fullPath);
        var url = $"{config.Domain.TrimEnd('/')}/{encodedPath.TrimStart('/')}";
        _logger.LogInformation("文件上传成功: {Url}, MIME: {MimeType}", url, contentType ?? "unknown");
        return url;
    }
    
    public async Task<string> UploadAsync(byte[] data, string fileName, string? contentType = null, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream(data);
        return await UploadAsync(stream, fileName, contentType);
    }
    
    public async Task<bool> DeleteAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync();
        var mac = await GetMacAsync(); // 每次重新创建 Mac 对象
        
        // 从URL中提取文件路径
        var filePath = ExtractFilePath(fileUrl, config.Domain);
        if (string.IsNullOrEmpty(filePath))
        {
            return false;
        }
        
        var qiniuConfig = new Config
        {
            Zone = GetZone(config.Zone)
        };
        var bucketManager = new BucketManager(mac, qiniuConfig);
        
        var result = bucketManager.Delete(config.Bucket, filePath);
        
        if (result.Code != (int)HttpCode.OK)
        {
            _logger.LogWarning("删除文件失败: {Error}", result.Text);
            return false;
        }
        
        return true;
    }
    
    public Task<bool> ExistsAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        // 七牛云可以通过HEAD请求检查文件是否存在
        // 这里简化处理，返回true
        return Task.FromResult(true);
    }
    
    public Task<string> GetTempUrlAsync(string fileUrl, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        // 七牛云可以通过私有空间签名URL实现
        // 这里直接返回原URL（公开空间）
        return Task.FromResult(fileUrl);
    }
    
    public async Task<PresignedUrlInfo> GetPresignedUrlAsync(string fileName, string? contentType = null, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync();
        var mac = await GetMacAsync(); // 每次重新创建 Mac 对象
        var uploadPath = GetUploadPath(fileName);
        var fullPath = config.PathPrefix + uploadPath;
        
        // 配置上传策略
        // 根据七牛云文档：如果设置了 SaveKey，Scope 应该只包含 bucket 名称
        var putPolicy = new PutPolicy
        {
            Scope = config.Bucket,  // 只设置 bucket 名称
            SaveKey = fullPath       // 通过 SaveKey 指定保存路径
        };
        putPolicy.SetExpires((int)(expiration?.TotalSeconds ?? 3600));
        
        if (!string.IsNullOrEmpty(contentType))
        {
            putPolicy.MimeLimit = contentType;
        }
        
        var uploadToken = Auth.CreateUploadToken(mac, putPolicy.ToJsonString());
        
        var formData = new Dictionary<string, string>
        {
            ["token"] = uploadToken,
            ["key"] = fullPath
        };
        
        return new PresignedUrlInfo
        {
            UploadUrl = GetUploadUrl(config.Zone),
            FormData = formData,
            Expiration = DateTime.UtcNow.Add(expiration ?? TimeSpan.FromHours(1))
        };
    }
    
    private string ExtractFilePath(string fileUrl, string domain)
    {
        if (fileUrl.StartsWith(domain))
        {
            return fileUrl.Substring(domain.Length).TrimStart('/');
        }
        return fileUrl;
    }
    
    private string GetUploadUrl(string zone)
    {
        return zone switch
        {
            "z0" => "https://up.qiniup.com",
            "z1" => "https://up-z1.qiniup.com",
            "z2" => "https://up-z2.qiniup.com",
            "na0" => "https://up-na0.qiniup.com",
            "as0" => "https://up-as0.qiniup.com",
            _ => "https://up.qiniup.com"
        };
    }
    
    private Zone GetZone(string zoneName)
    {
        return zoneName switch
        {
            "z0" => Zone.ZONE_CN_East,
            "z1" => Zone.ZONE_CN_North,
            "z2" => Zone.ZONE_CN_South,
            "na0" => Zone.ZONE_US_North,
            "as0" => Zone.ZONE_AS_Singapore,
            _ => Zone.ZONE_CN_East
        };
    }
    
    private class QiniuConfig
    {
        public string AccessKey { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public string Bucket { get; set; } = string.Empty;
        public string Domain { get; set; } = string.Empty;
        public string Zone { get; set; } = "z0";
        public string PathPrefix { get; set; } = "resources/";
    }
    
    /// <summary>
    /// 根据文件扩展名推断 MIME 类型
    /// </summary>
    private string GetMimeTypeFromFileName(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLower();
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".svg" => "image/svg+xml",
            ".ico" => "image/x-icon",
            ".tiff" or ".tif" => "image/tiff",
            _ => "application/octet-stream"
        };
    }
}

