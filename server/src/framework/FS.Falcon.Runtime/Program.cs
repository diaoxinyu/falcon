using FS.Falcon.Runtime;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Volo.Abp;
using Volo.Abp.IO;
using Volo.Abp.Modularity.PlugIns;

Log.Logger = new LoggerConfiguration()
#if DEBUG
           .MinimumLevel.Debug()
#else
            .MinimumLevel.Information()
#endif
           .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
           .Enrich.FromLogContext()
           .WriteTo.Async(c => c.File("Logs/ManagerApp/logs.txt"))
           .WriteTo.Async(c => c.Console())
           .CreateLogger();
try
{
    // 统一工作目录为应用基目录，避免相对路径（如 app.db / Logs / plugin）随着启动目录变化而指向不同位置
    Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);

    var builder = Host.CreateApplicationBuilder(args);
  
    builder.Logging.ClearProviders().AddSerilog();

    builder.ConfigureContainer(builder.Services.AddAutofacServiceProviderFactory());
    builder.Services.AddHostedService<FalconRuntimeHostedService>();


    string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plugin");
    DirectoryHelper.CreateIfNotExists(path);
    await builder.Services.AddApplicationAsync<FalconRuntimeModule>(options =>
    {
        options.PlugInSources.AddFolder(path, SearchOption.TopDirectoryOnly);
    });

    var host = builder.Build();
    await host.InitializeAsync();
    await host.RunAsync();
    return 0;

}
catch (Exception ex)
{
    if (ex is HostAbortedException)
    {
        throw;
    }

    Log.Fatal(ex, "Host terminated unexpectedly!");
    return 1;
}
finally
{
    Log.CloseAndFlush();
}
