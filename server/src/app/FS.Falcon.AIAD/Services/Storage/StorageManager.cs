using FS.Falcon.Abstract.ConfigSchema;
using FS.Falcon.Abstract.Storage;
using FS.Falcon.Abstract.MultiTenancy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.AIAD.Services.Storage;

/// <summary>
/// 存储管理器
/// 标记存储类型选择配置，负责根据配置创建对应的存储服务实例
/// </summary>
[ConfigItemAttribute(
    "Storage.Type",
    "存储服务类型",
    ConfigValueType.Enum,
    new[] { "0:Qiniu:七牛云" },
    "Qiniu",
    "选择使用的存储服务类型",
    true,
    true,
    groupKey: "Storage",
    groupDisplayName: "存储配置",
    groupIndex: 1,
    inGroupIndex: 0)]
public class StorageManager : INeedConfig, ISingletonDependency
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfigManager _configManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<StorageManager> _logger;
    
    // 存储服务类型注册表（Key: 存储类型名称, Value: 服务类型）
    private static readonly Dictionary<string, Type> _storageServiceTypes = new();
    
    static StorageManager()
    {
        // 静态注册所有存储服务实现
        RegisterStorageService("Qiniu", typeof(QiniuStorageService));
        // 未来可以添加更多：
        // RegisterStorageService("AliyunOSS", typeof(AliyunOSSStorageService));
        // RegisterStorageService("TencentCOS", typeof(TencentCOSStorageService));
        // RegisterStorageService("LocalFile", typeof(LocalFileStorageService));
    }
    
    /// <summary>
    /// 注册存储服务实现
    /// </summary>
    public static void RegisterStorageService(string storageType, Type serviceType)
    {
        if (!typeof(IStorageService).IsAssignableFrom(serviceType))
        {
            throw new ArgumentException($"类型 {serviceType.Name} 必须实现 IStorageService 接口");
        }
        _storageServiceTypes[storageType] = serviceType;
    }
    
    /// <summary>
    /// 获取所有已注册的存储服务类型
    /// </summary>
    public static IEnumerable<string> GetAvailableStorageTypes()
    {
        return _storageServiceTypes.Keys;
    }
    
    public StorageManager(
        IServiceProvider serviceProvider,
        IConfigManager configManager,
        ICurrentTenant currentTenant,
        ILogger<StorageManager> logger)
    {
        _serviceProvider = serviceProvider;
        _configManager = configManager;
        _currentTenant = currentTenant;
        _logger = logger;
    }
    
    /// <summary>
    /// 根据配置创建当前配置的存储服务实例
    /// </summary>
    public async Task<IStorageService> CreateFromConfigAsync(CancellationToken cancellationToken = default)
    {
        var storageType = await _configManager.GetValueAsync<string>("Storage.Type");
        
        if (string.IsNullOrEmpty(storageType))
        {
            throw new InvalidOperationException("存储服务类型未配置，请先设置 Storage.Type 配置项");
        }
        
        if (!_storageServiceTypes.TryGetValue(storageType, out var serviceType))
        {
            throw new InvalidOperationException($"不支持的存储服务类型: {storageType}。可用类型: {string.Join(", ", _storageServiceTypes.Keys)}");
        }
        
        var service = (IStorageService)_serviceProvider.GetRequiredService(serviceType);
        _logger.LogInformation("创建存储服务实例: {StorageType}", storageType);
        
        return service;
    }
    
    /// <summary>
    /// 创建指定类型的存储服务实例
    /// </summary>
    public IStorageService CreateAsync(string storageType)
    {
        if (!_storageServiceTypes.TryGetValue(storageType, out var serviceType))
        {
            throw new ArgumentException($"不支持的存储服务类型: {storageType}");
        }
        
        return (IStorageService)_serviceProvider.GetRequiredService(serviceType);
    }
}

