namespace FS.Falcon.Abstract.Db;

/// <summary>
/// 数据库脚本执行服务接口
/// </summary>
public interface IDatabaseScriptService
{
    /// <summary>
    /// 执行所有脚本
    /// 自动发现所有插件模块的 DbScript 目录，根据数据库类型选择对应目录，按编号排序执行
    /// </summary>
    Task ExecuteAllScriptsAsync(CancellationToken cancellationToken = default);
}

