using Dapper;
using FS.Falcon.Abstract.Auth;
using FS.Falcon.Abstract.Db;
using FS.Falcon.AIAD.Services;
using FS.Falcon.Core;
using FS.Falcon.Core.Db;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Modularity;

namespace FS.Falcon.AIAD
{
    /// <summary>
    /// AIAD 业务插件模块
    /// 包含所有业务 API 和中间件实现
    /// </summary>
    [DependsOn(typeof(FalconCoreModule))]
    public class FalconAIADModule:AbpModule
    {
        private static bool _guidTypeHandlerRegistered = false;
        private static readonly object _lockObject = new object();

        public override void ConfigureServices(ServiceConfigurationContext context)
        {
            // 配置数据库选项（用于管理应用的实体操作器）
            context.Services.Configure<DatabaseOptions>(options =>
            {
                options.DatabaseType = DatabaseType.Sqlite;

                // 说明：如果使用相对路径（app.db），不同启动目录会连到不同数据库文件，容易出现“导入了但查询不到”的假象。
                // 这里固定为“应用基目录”下的 app.db，并允许通过环境变量覆盖。
                //
                // - FALCON_DB_PATH: 直接指定 db 文件路径（推荐）
                // - FALCON_CONNECTION_STRING: 直接指定完整连接字符串（高级用法）
                var connectionStringOverride = Environment.GetEnvironmentVariable("FALCON_CONNECTION_STRING");
                if (!string.IsNullOrWhiteSpace(connectionStringOverride))
                {
                    options.ConnectionString = connectionStringOverride.Trim();
                    return;
                }

                var dbPathOverride = Environment.GetEnvironmentVariable("FALCON_DB_PATH");
                var dbPath = string.IsNullOrWhiteSpace(dbPathOverride)
                    ? Path.Combine(AppContext.BaseDirectory, "app.db")
                    : dbPathOverride.Trim();

                // 确保目录存在（如果传的是相对路径，这里也会按当前工作目录展开；Program.cs 已统一工作目录为 BaseDirectory）
                var fullDbPath = Path.GetFullPath(dbPath);
                var dir = Path.GetDirectoryName(fullDbPath);
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                options.ConnectionString = $"Data Source={fullDbPath}";
            });
            
            // 注册数据初始化服务
            context.Services.AddTransient<IDataInitializationService, DataInitializationService>();
            
            // 注册存储服务实现（所有实现都是单例）
            context.Services.AddSingleton<Services.Storage.QiniuStorageService>();
            context.Services.AddSingleton<Services.Storage.StorageManager>();
            
            // 注册AI服务实现（所有实现都是单例）
            context.Services.AddSingleton<Services.AI.BaiduQianfanAIService>();
            context.Services.AddSingleton<Services.AI.AIManager>();
            
            // 注册HttpClient用于巨量引擎API调用
            context.Services.AddHttpClient("ByteDance", client =>
            {
                client.Timeout = TimeSpan.FromMinutes(2);
            });
            
            // 注册HttpClient用于Google Ads API调用
            context.Services.AddHttpClient("GoogleAds", client =>
            {
                client.Timeout = TimeSpan.FromMinutes(2);
            });
            
            // 注册广告平台服务实现（所有实现都是单例）
            context.Services.AddSingleton<Services.AdPlatform.ByteDanceAdsService>();
            context.Services.AddSingleton<Services.AdPlatform.GoogleAdsService>();
            context.Services.AddSingleton<Services.AdPlatform.AdPlatformManager>();
            
            // UserService 已实现 ITransientDependency，ABP 会自动注册，无需手动注册
        }

        public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
        {
            var serviceProvider = context.ServiceProvider;
            var logger = serviceProvider.GetRequiredService<ILogger<FalconAIADModule>>();

            // 打印实际使用的数据库路径，便于排查“查询不到数据其实是连错 app.db”的问题
            try
            {
                var dbOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
                logger.LogInformation("数据库配置: Type={DatabaseType}, ConnectionString={ConnectionString}", dbOptions.DatabaseType, dbOptions.ConnectionString);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "读取数据库配置失败");
            }
            
            // 注册 Dapper 类型处理器（针对 SQLite 的 GUID 处理）
            var databaseOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            if (databaseOptions.DatabaseType == DatabaseType.Sqlite)
            {
                // 使用静态标志确保只注册一次（线程安全）
                if (!_guidTypeHandlerRegistered)
                {
                    lock (_lockObject)
                    {
                        if (!_guidTypeHandlerRegistered)
                        {
                            SqlMapper.AddTypeHandler(new GuidTypeHandler());
                            _guidTypeHandlerRegistered = true;
                            logger.LogInformation("已注册 SQLite Guid 类型处理器");
                        }
                    }
                }
            }
            
            logger.LogInformation("开始执行数据库脚本...");
            
            try
            {
                var scriptService = serviceProvider.GetRequiredService<IDatabaseScriptService>();
                await scriptService.ExecuteAllScriptsAsync();
                logger.LogInformation("数据库脚本执行完成");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "数据库脚本执行失败");
                throw;
            }

            // 执行数据初始化（在脚本执行完成后）
            logger.LogInformation("开始执行数据初始化...");
            try
            {
                var initializationServices = serviceProvider.GetServices<IDataInitializationService>();
                foreach (var initService in initializationServices)
                {
                    await initService.InitializeAsync();
                }
                logger.LogInformation("数据初始化完成");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "数据初始化失败");
                throw;
            }
        }
    }
}
