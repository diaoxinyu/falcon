using FS.Falcon.Abstract.Db;
using FS.Falcon.Core.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace FS.Falcon.Core.Domain;

/// <summary>
/// 数据库实体操作器注册扩展方法
/// </summary>
public static class ServiceCollectionDbEntityOperaterExtensions
{
    /// <summary>
    /// 自动注册所有 DbEntityOperater&lt;T&gt; 的实现类
    /// 并为没有自定义操作器的实体自动注册默认操作器
    /// </summary>
    public static IServiceCollection RegisterDbEntityOperaters(
        this IServiceCollection services,
        ClassFinder? classFinder = null)
    {
        // 如果没有提供 ClassFinder，抛出异常提示
        if (classFinder == null)
        {
            throw new ArgumentNullException(nameof(classFinder),
                "ClassFinder 不能为 null。请在调用 RegisterDbEntityOperaters 时传入 ClassFinder 实例。");
        }

        // 第一步：注册所有已存在的自定义实体操作器
        var customOperaterTypes = classFinder.FindAllType<IDbEntityOperater>(t => 
            !t.IsAbstract && 
            t.IsClass &&
            !IsDefaultOperater(t));

        var registeredEntityTypes = new HashSet<Type>();

        foreach (var operaterType in customOperaterTypes)
        {
            var entityType = GetGenericArgumentFromBaseType(operaterType, typeof(DbEntityOperater<>));
            if (entityType == null)
                continue;

            var interfaceType = typeof(IDbEntityOperater<>).MakeGenericType(entityType);
            services.AddTransient(interfaceType, operaterType);
            registeredEntityTypes.Add(entityType);
        }

        // 第二步：查找所有实体类型，为没有操作器的实体注册默认操作器
        var entityTypes = classFinder.FindAllType<IDbEntity>(t => 
            t.IsClass && 
            !t.IsAbstract &&
            !t.IsGenericType);

        foreach (var entityType in entityTypes)
        {
            // 跳过已经注册的实体类型
            if (registeredEntityTypes.Contains(entityType))
                continue;

            // 为实体注册默认操作器
            RegisterDefaultOperater(services, entityType);
        }

        return services;
    }

    /// <summary>
    /// 为指定实体类型注册默认操作器
    /// 完全使用依赖注入，让 DI 容器自动解析所有构造函数参数
    /// </summary>
    private static void RegisterDefaultOperater(IServiceCollection services, Type entityType)
    {
        var interfaceType = typeof(IDbEntityOperater<>).MakeGenericType(entityType);
        var defaultOperaterType = typeof(DefaultDbEntityOperater<>).MakeGenericType(entityType);

        // 直接注册类型，让 DI 容器自动处理构造函数依赖注入
        // DI 容器会自动解析：
        // - IDatabaseServiceFactory
        // - IOptions<DatabaseOptions>
        // - ILogger<DbEntityOperater<T>>
        // - ICurrentTenant (可选参数)
        services.AddTransient(interfaceType, defaultOperaterType);
    }

    /// <summary>
    /// 判断是否是默认操作器类型
    /// </summary>
    private static bool IsDefaultOperater(Type type)
    {
        return type.IsGenericType && 
               type.GetGenericTypeDefinition() == typeof(DefaultDbEntityOperater<>);
    }

    /// <summary>
    /// 从基类中获取泛型参数
    /// </summary>
    private static Type? GetGenericArgumentFromBaseType(Type type, Type genericBaseType)
    {
        var baseType = type.BaseType;
        while (baseType != null && baseType != typeof(object))
        {
            if (baseType.IsGenericType && 
                baseType.GetGenericTypeDefinition() == genericBaseType)
            {
                var genericArgs = baseType.GetGenericArguments();
                if (genericArgs.Length > 0)
                {
                    return genericArgs[0];
                }
            }
            baseType = baseType.BaseType;
        }
        return null;
    }
}
