using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Abstract.Db;

/// <summary>
/// 数据库服务工厂接口
/// 用于根据数据库类型创建对应的数据库服务实例
/// </summary>
public interface IDatabaseServiceFactory:ISingletonDependency
{
    /// <summary>
    /// 根据数据库类型创建数据库服务
    /// </summary>
    /// <param name="databaseType">数据库类型</param>
    /// <param name="connectionString">连接字符串</param>
    /// <returns>数据库服务实例</returns>
    IDatabaseService Create(DatabaseType databaseType, string connectionString);
    
    /// <summary>
    /// 根据名称创建数据库服务（从配置中获取连接字符串）
    /// </summary>
    /// <param name="databaseName">数据库配置名称</param>
    /// <returns>数据库服务实例</returns>
    IDatabaseService Create(string databaseName);
}

