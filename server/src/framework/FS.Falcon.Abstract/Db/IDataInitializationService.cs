namespace FS.Falcon.Abstract.Db;

/// <summary>
/// 数据初始化服务接口
/// 在数据库脚本执行完成后调用，用于初始化基础数据（如管理员账号等）
/// </summary>
public interface IDataInitializationService
{
    /// <summary>
    /// 初始化数据
    /// 在数据库脚本执行完成后调用，每个插件可以实现自己的初始化逻辑
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    Task InitializeAsync(CancellationToken cancellationToken = default);
}

