using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Abstract.ConfigSchema;

/// <summary>
/// 配置管理器接口
/// 提供配置元数据和配置值的数据库持久化功能
/// </summary>
public interface IConfigManager:ISingletonDependency
{
    

    
    /// <summary>
    /// 获取所有配置元数据
    /// </summary>
    Task<List<ConfigMeta>?> GetAllMetadataAsync(CancellationToken cancellationToken = default);
    
    
    /// <summary>
    /// 设置配置值
    /// </summary>
    Task SetValueAsync(string key, object? value, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// 获取配置值
    /// </summary>
    Task<T?> GetValueAsync<T>(string key, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// 获取配置值（返回对象）
    /// </summary>
    Task<object?> GetValueAsync(string key,  CancellationToken cancellationToken = default);
    
    /// <summary>
    /// 删除配置值
    /// </summary>
    Task DeleteValueAsync(string key,  CancellationToken cancellationToken = default);
    
    /// <summary>
    /// 获取配置值（系统内部调用，跳过权限检查）
    /// 用于系统内部场景，如OAuth回调等公开接口
    /// </summary>
    Task<T?> GetValueWithoutPermissionCheckAsync<T>(string key, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// 获取配置值（系统内部调用，跳过权限检查）
    /// </summary>
    Task<object?> GetValueWithoutPermissionCheckAsync(string key, CancellationToken cancellationToken = default);
   
}