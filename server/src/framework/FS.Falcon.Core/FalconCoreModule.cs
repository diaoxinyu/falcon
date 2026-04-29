using FS.Falcon.Abstract.Auth;
using FS.Falcon.Abstract.Cache;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.Core.Auth;
using FS.Falcon.Core.Cache;
using FS.Falcon.Core.Db;
using FS.Falcon.Core.Domain;
using FS.Falcon.Core.MultiTenancy;
using FS.Falcon.Core.Reflection;
using FS.Falcon.Core.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Reflection;
using Volo.Abp;
using Volo.Abp.Modularity;

namespace FS.Falcon.Core
{
    public class FalconCoreModule:AbpModule
    {
        public override void ConfigureServices(ServiceConfigurationContext context)
        {
            var moduleContainer = context.Services.GetSingletonInstance<IModuleContainer>();
            var classFinder = new ClassFinder(moduleContainer);

            //// 配置数据库选项（用于管理应用的实体操作器）
            //context.Services.Configure<DatabaseOptions>(options =>
            //{
            //    options.DatabaseType = DatabaseType.Sqlite;
            //    options.ConnectionString = "Data Source=app.db";
            //});
            // 注册数据库服务工厂（插件可以实现异构版本）
            //context.Services.AddSingleton<IDatabaseServiceFactory, DatabaseServiceFactory>();

            // 配置 JWT 选项
            context.Services.Configure<JwtOptions>(options =>
            {
                options.SecretKey = "YourSecretKeyShouldBeAtLeast32CharactersLong!"; // 应该从配置文件读取
                options.ExpirationHours = 2; // 改为 2 小时
            });
            
            // 配置认证选项（提供默认值）
            context.Services.Configure<AuthOptions>(options =>
            {
                // 默认公开路径（框架层通用）
                options.PublicPaths = new List<string>
                {
                    "/api/auth/login",
                    "/api/auth/register",
                    "/api/auth/captcha",
                    "/api/auth/check-captcha",
                    "/api/health",
                    "/api/public"
                };
                options.UsePrefixMatching = true;
            });
            
            // 自动发现并配置插件标记的公开路径
            var publicApiTypes = classFinder.FindAllTypeWithAttribute<IWebApi, PublicApiAttribute>();
            var publicPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            
            foreach (var apiType in publicApiTypes)
            {
                var attrs = apiType.GetCustomAttributes<PublicApiAttribute>();
                foreach (var attr in attrs)
                {
                    foreach (var path in attr.Paths)
                    {
                        // 确保路径以 /api 开头
                        var fullPath = path.StartsWith("/api/") ? path : $"/api{path.TrimStart('/')}";
                        publicPaths.Add(fullPath);
                    }
                }
            }
            
            // 将发现的公开路径添加到配置中
            if (publicPaths.Count > 0)
            {
                context.Services.PostConfigure<AuthOptions>(options =>
                {
                    foreach (var path in publicPaths)
                    {
                        if (!options.PublicPaths.Contains(path, StringComparer.OrdinalIgnoreCase))
                        {
                            options.PublicPaths.Add(path);
                        }
                    }
                });
            }
            
            // 手动注册 ClassFinder 实例（需要在注册实体操作器之前创建）
            // 注意：ClassFinder 已实现 ISingletonDependency，ABP 也会自动注册，但这里我们注册已创建的实例
            context.Services.AddSingleton(classFinder);
            
            // 注册实体操作器（包括自定义操作器和默认操作器）
            context.Services.RegisterDbEntityOperaters(classFinder);
            
            // 注册数据库脚本执行服务
            context.Services.AddSingleton<IDatabaseScriptService, DatabaseScriptService>();
            
            // 以下服务已通过依赖接口自动注册，无需手动注册：
            // - ICurrentTenant, CurrentTenant (已添加 ISingletonDependency)
            // - ICacheService, MemoryCacheService (已有 ISingletonDependency)
            // - ILoginAttemptService, LoginAttemptService (已有 ITransientDependency)
            // - ICaptchaService, CaptchaService (已有 ITransientDependency)
            // - IJwtService, JwtService (已有 ISingletonDependency)
            // - WebApiRegistry (已添加 ISingletonDependency)
            // - WebMiddlewareManager (已添加 ISingletonDependency)
            // - IFSWebServer, DefaultFSWebServer (接口已继承 ISingletonDependency)

            // 自动注册所有实现 IWebApi 的类
            var apiTypes = classFinder.FindAllType<IWebApi>(t => !t.IsAbstract && !t.IsInterface);
            foreach (var apiType in apiTypes)
            {
                context.Services.AddTransient(apiType);
            }

            // 自动注册所有实现 IWebMiddleware 的类
            var middlewareTypes = classFinder.FindAllType<IWebMiddleware>(t => !t.IsAbstract && !t.IsInterface);
            foreach (var middlewareType in middlewareTypes)
            {
                context.Services.AddTransient(middlewareType);
            }
        }

        public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
        {
            // 实体迁移已移除，现在只使用 SQL 脚本迁移方式
            // SQL 脚本迁移在插件模块中执行（如 FalconAIADModule）
        }

        /// <summary>
        /// 从操作器类型中获取实体类型
        /// </summary>
        private Type? GetEntityTypeFromOperater(Type operaterType)
        {
            var baseType = operaterType.BaseType;
            while (baseType != null && baseType != typeof(object))
            {
                if (baseType.IsGenericType && 
                    baseType.GetGenericTypeDefinition() == typeof(DbEntityOperater<>))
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
}
