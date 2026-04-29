using FS.Falcon.Abstract.AdPlatform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.AIAD.Services.AdPlatform;

/// <summary>
/// 广告平台服务管理器
/// 负责根据平台类型创建对应的广告平台服务实例
/// </summary>
public class AdPlatformManager : ISingletonDependency
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AdPlatformManager> _logger;
    
    // 广告平台服务类型注册表
    private static readonly Dictionary<string, Type> _platformServiceTypes = new();
    
    static AdPlatformManager()
    {
        // 静态注册所有广告平台服务实现
        RegisterPlatformService("ByteDanceAds", typeof(ByteDanceAdsService));
        RegisterPlatformService("GoogleAds", typeof(GoogleAdsService));
    }
    
    /// <summary>
    /// 注册广告平台服务实现
    /// </summary>
    public static void RegisterPlatformService(string platformType, Type serviceType)
    {
        if (!typeof(IAdPlatformService).IsAssignableFrom(serviceType))
        {
            throw new ArgumentException($"类型 {serviceType.Name} 必须实现 IAdPlatformService 接口");
        }
        _platformServiceTypes[platformType] = serviceType;
    }
    
    /// <summary>
    /// 获取所有已注册的广告平台类型
    /// </summary>
    public static IEnumerable<string> GetAvailablePlatformTypes()
    {
        return _platformServiceTypes.Keys;
    }
    
    public AdPlatformManager(
        IServiceProvider serviceProvider,
        ILogger<AdPlatformManager> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }
    
    /// <summary>
    /// 创建指定类型的广告平台服务实例
    /// </summary>
    public IAdPlatformService Create(string platformType)
    {
        if (!_platformServiceTypes.TryGetValue(platformType, out var serviceType))
        {
            throw new ArgumentException($"不支持的广告平台类型: {platformType}。可用类型: {string.Join(", ", _platformServiceTypes.Keys)}");
        }
        
        var service = (IAdPlatformService)_serviceProvider.GetRequiredService(serviceType);
        _logger.LogInformation("创建广告平台服务实例: {PlatformType}", platformType);
        
        return service;
    }
}

