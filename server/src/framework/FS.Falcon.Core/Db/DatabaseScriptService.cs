using FS.Falcon.Abstract.Db;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.IO;
using System.Text;
using Volo.Abp.Modularity;

namespace FS.Falcon.Core.Db;

/// <summary>
/// 数据库脚本执行服务
/// </summary>
public class DatabaseScriptService : IDatabaseScriptService
{
    private readonly IDatabaseService _databaseService;
    private readonly DatabaseType _databaseType;
    private readonly ILogger<DatabaseScriptService> _logger;
    private readonly IModuleContainer _moduleContainer;
    
    public DatabaseScriptService(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DatabaseScriptService> logger,
        IModuleContainer moduleContainer)
    {
        if (options?.Value == null)
            throw new ArgumentNullException(nameof(options));
            
        var databaseOptions = options.Value;
        _databaseType = databaseOptions.DatabaseType;
        _databaseService = databaseServiceFactory.Create(
            _databaseType, 
            databaseOptions.ConnectionString);
        _logger = logger;
        _moduleContainer = moduleContainer;
    }
    
    public async Task ExecuteAllScriptsAsync(CancellationToken cancellationToken = default)
    {
        // 确保脚本执行历史表存在
        await EnsureScriptHistoryTableAsync(cancellationToken);
        
        // 获取数据库类型对应的目录名
        var databaseTypeDir = GetDatabaseTypeDirectoryName(_databaseType);
        
        // 发现所有插件模块的 DbScript 目录
        var scriptDirectories = DiscoverScriptDirectories(databaseTypeDir);
        
        if (scriptDirectories.Count == 0)
        {
            _logger.LogWarning("未找到任何插件的 DbScript/{DatabaseType} 目录", databaseTypeDir);
            return;
        }
        
        _logger.LogInformation("找到 {Count} 个插件的脚本目录", scriptDirectories.Count);
        
        // 收集所有脚本文件（包含模块信息用于日志）
        var allScripts = new List<(string FilePath, string ModuleName, string ScriptName)>();
        
        foreach (var (scriptDir, moduleName) in scriptDirectories)
        {
            var scriptFiles = Directory.GetFiles(scriptDir, "*.sql");
            foreach (var scriptFile in scriptFiles)
            {
                var scriptName = Path.GetFileName(scriptFile);
                allScripts.Add((scriptFile, moduleName, scriptName));
            }
        }
        
        if (allScripts.Count == 0)
        {
            _logger.LogInformation("未找到任何 SQL 脚本文件");
            return;
        }
        
        // 按脚本名称排序（编号决定执行顺序）
        allScripts = allScripts.OrderBy(s => s.ScriptName).ToList();
        
        _logger.LogInformation("找到 {Count} 个脚本文件，开始执行...", allScripts.Count);
        
        // 执行所有脚本
        foreach (var (scriptFilePath, moduleName, scriptName) in allScripts)
        {
            // 使用模块名+脚本名作为唯一标识，避免不同模块的同名脚本冲突
            var scriptKey = $"{moduleName}::{scriptName}";
            
            // 检查脚本是否已执行
            if (await IsScriptExecutedAsync(scriptKey, cancellationToken))
            {
                _logger.LogDebug("脚本 [{Module}] {ScriptName} 已执行，跳过", moduleName, scriptName);
                continue;
            }
            
            try
            {
                _logger.LogInformation("开始执行脚本 [{Module}] {ScriptName}", moduleName, scriptName);
                
                var scriptContent = await File.ReadAllTextAsync(scriptFilePath, Encoding.UTF8, cancellationToken);
                
                // 执行脚本（支持多语句）
                await ExecuteScriptAsync(scriptContent, cancellationToken);
                
                // 记录执行历史
                await RecordScriptExecutionAsync(scriptKey, scriptContent, cancellationToken);
                
                _logger.LogInformation("脚本 [{Module}] {ScriptName} 执行成功", moduleName, scriptName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "执行脚本 [{Module}] {ScriptName} 失败", moduleName, scriptName);
                throw; // 脚本执行失败时阻止应用启动
            }
        }
    }
    
    /// <summary>
    /// 发现所有插件模块的 DbScript 目录
    /// </summary>
    private List<(string ScriptDirectory, string ModuleName)> DiscoverScriptDirectories(string databaseTypeDir)
    {
        var scriptDirectories = new List<(string, string)>();
        
        // 1. 查找应用根目录下的 DbScript（运行时环境）
        var appBasePath = AppDomain.CurrentDomain.BaseDirectory;
        var appScriptPath = Path.Combine(appBasePath, "DbScript", databaseTypeDir);
        if (Directory.Exists(appScriptPath))
        {
            scriptDirectories.Add((appScriptPath, "App"));
            _logger.LogDebug("发现应用脚本目录: {Path}", appScriptPath);
        }
        
        // 2. 查找所有插件模块的 DbScript 目录
        var modules = _moduleContainer.Modules;
        foreach (var module in modules)
        {
            try
            {
                var assembly = module.Type.Assembly;
                var assemblyLocation = assembly.Location;
                
                if (string.IsNullOrEmpty(assemblyLocation))
                    continue;
                
                var assemblyDir = Path.GetDirectoryName(assemblyLocation);
                if (string.IsNullOrEmpty(assemblyDir))
                    continue;
                
                // 查找插件项目目录下的 DbScript（开发环境）
                // 假设插件项目结构：src/app/PluginName/DbScript/{DatabaseType}/
                var pluginScriptPath = Path.Combine(assemblyDir, "DbScript", databaseTypeDir);
                if (Directory.Exists(pluginScriptPath))
                {
                    var moduleName = module.Type.Name.Replace("Module", "");
                    scriptDirectories.Add((pluginScriptPath, moduleName));
                    _logger.LogDebug("发现插件 [{Module}] 脚本目录: {Path}", moduleName, pluginScriptPath);
                    continue;
                }
                
                // 尝试查找源码目录（开发环境，从 bin/Debug 回溯到项目根目录）
                var currentDir = assemblyDir;
                for (int i = 0; i < 5; i++) // 最多向上查找 5 层
                {
                    var projectScriptPath = Path.Combine(currentDir, "DbScript", databaseTypeDir);
                    if (Directory.Exists(projectScriptPath))
                    {
                        var moduleName = module.Type.Name.Replace("Module", "");
                        scriptDirectories.Add((projectScriptPath, moduleName));
                        _logger.LogDebug("发现插件 [{Module}] 脚本目录（源码）: {Path}", moduleName, projectScriptPath);
                        break;
                    }
                    
                    var parentDir = Path.GetDirectoryName(currentDir);
                    if (string.IsNullOrEmpty(parentDir) || parentDir == currentDir)
                        break;
                    currentDir = parentDir;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "查找模块 {Module} 的脚本目录时出错", module.Type.Name);
            }
        }
        
        return scriptDirectories;
    }
    
    /// <summary>
    /// 获取数据库类型对应的目录名
    /// </summary>
    private string GetDatabaseTypeDirectoryName(DatabaseType databaseType)
    {
        return databaseType switch
        {
            DatabaseType.Sqlite => "Sqlite",
            DatabaseType.MySql => "MySql",
            DatabaseType.SqlServer => "SqlServer",
            DatabaseType.PostgreSql => "PostgreSql",
            DatabaseType.Oracle => "Oracle",
            _ => "Sqlite" // 默认
        };
    }
    
    private async Task ExecuteScriptAsync(string script, CancellationToken cancellationToken)
    {
        // 按分号分割 SQL 语句（简单处理，实际可能需要更复杂的 SQL 解析）
        // 注意：这里假设每个语句以分号结尾，并且注释行以 -- 开头
        var lines = script.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var statements = new List<string>();
        var currentStatement = new StringBuilder();
        
        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();
            
            // 跳过空行和注释行
            if (string.IsNullOrWhiteSpace(trimmedLine) || trimmedLine.StartsWith("--"))
            {
                continue;
            }
            
            currentStatement.AppendLine(trimmedLine);
            
            // 如果行以分号结尾，说明是一个完整的语句
            if (trimmedLine.EndsWith(";"))
            {
                var statement = currentStatement.ToString().Trim();
                if (!string.IsNullOrWhiteSpace(statement))
                {
                    statements.Add(statement);
                }
                currentStatement.Clear();
            }
        }
        
        // 处理最后一个语句（如果没有分号）
        if (currentStatement.Length > 0)
        {
            var statement = currentStatement.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(statement))
            {
                statements.Add(statement);
            }
        }
        
        foreach (var statement in statements)
        {
            if (!string.IsNullOrWhiteSpace(statement))
            {
                try
                {
                    await _databaseService.ExecuteAsync(statement, null, cancellationToken);
                }
                catch (Exception ex)
                {
                    // 容忍特定的 SQLite 错误（用于迁移脚本的场景）
                    // 例如：ALTER TABLE ADD COLUMN 时列已存在
                    var errorMessage = ex.Message ?? string.Empty;
                    
                    // SQLite 错误码：1 = SQLITE_ERROR，常见错误消息
                    if (_databaseType == DatabaseType.Sqlite && 
                        (errorMessage.Contains("duplicate column name", StringComparison.OrdinalIgnoreCase) ||
                         errorMessage.Contains("duplicate column", StringComparison.OrdinalIgnoreCase) ||
                         errorMessage.Contains("already exists", StringComparison.OrdinalIgnoreCase)))
                    {
                        _logger.LogWarning(ex, "SQL 语句执行时遇到可容忍的错误（列/对象已存在），跳过: {Statement}", 
                            statement.Substring(0, Math.Min(100, statement.Length)));
                        continue; // 跳过这个语句，继续执行下一个
                    }
                    
                    _logger.LogError(ex, "执行 SQL 语句失败: {Statement}", statement.Substring(0, Math.Min(100, statement.Length)));
                    throw;
                }
            }
        }
    }
    
    private async Task EnsureScriptHistoryTableAsync(CancellationToken cancellationToken)
    {
        var createTableSql = GetScriptHistoryTableSql();
        try
        {
            await _databaseService.ExecuteAsync(createTableSql, null, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "创建脚本历史表失败，可能已存在");
        }
    }
    
    private string GetScriptHistoryTableSql()
    {
        return _databaseType switch
        {
            DatabaseType.Sqlite => @"
                CREATE TABLE IF NOT EXISTS __ScriptHistory (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ScriptName TEXT NOT NULL UNIQUE,
                    ExecutedAt TEXT NOT NULL,
                    DatabaseType TEXT NOT NULL,
                    ScriptContent TEXT
                )",
            DatabaseType.MySql => @"
                CREATE TABLE IF NOT EXISTS __ScriptHistory (
                    Id INT AUTO_INCREMENT PRIMARY KEY,
                    ScriptName VARCHAR(255) NOT NULL UNIQUE,
                    ExecutedAt DATETIME NOT NULL,
                    DatabaseType VARCHAR(50) NOT NULL,
                    ScriptContent TEXT
                )",
            DatabaseType.SqlServer => @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = '__ScriptHistory')
                BEGIN
                    CREATE TABLE __ScriptHistory (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        ScriptName NVARCHAR(255) NOT NULL UNIQUE,
                        ExecutedAt DATETIME2 NOT NULL,
                        DatabaseType NVARCHAR(50) NOT NULL,
                        ScriptContent NVARCHAR(MAX)
                    )
                END",
            DatabaseType.PostgreSql => @"
                CREATE TABLE IF NOT EXISTS __ScriptHistory (
                    Id SERIAL PRIMARY KEY,
                    ScriptName VARCHAR(255) NOT NULL UNIQUE,
                    ExecutedAt TIMESTAMP NOT NULL,
                    DatabaseType VARCHAR(50) NOT NULL,
                    ScriptContent TEXT
                )",
            DatabaseType.Oracle => @"
                BEGIN
                    EXECUTE IMMEDIATE 'CREATE TABLE __ScriptHistory (
                        Id NUMBER GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                        ScriptName VARCHAR2(255) NOT NULL UNIQUE,
                        ExecutedAt TIMESTAMP NOT NULL,
                        DatabaseType VARCHAR2(50) NOT NULL,
                        ScriptContent CLOB
                    )';
                EXCEPTION
                    WHEN OTHERS THEN
                        IF SQLCODE = -955 THEN NULL;
                        ELSE RAISE;
                        END IF;
                END",
            _ => @"
                CREATE TABLE IF NOT EXISTS __ScriptHistory (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ScriptName TEXT NOT NULL UNIQUE,
                    ExecutedAt TEXT NOT NULL,
                    DatabaseType TEXT NOT NULL,
                    ScriptContent TEXT
                )"
        };
    }
    
    private async Task<bool> IsScriptExecutedAsync(string scriptKey, CancellationToken cancellationToken)
    {
        try
        {
            var sql = "SELECT COUNT(*) FROM __ScriptHistory WHERE ScriptName = @ScriptName";
            var count = await _databaseService.QueryFirstOrDefaultAsync<int>(
                sql, 
                new { ScriptName = scriptKey }, 
                cancellationToken);
            return count > 0;
        }
        catch
        {
            return false;
        }
    }
    
    private async Task RecordScriptExecutionAsync(
        string scriptKey, 
        string scriptContent, 
        CancellationToken cancellationToken)
    {
        try
        {
            var sql = @"
                INSERT INTO __ScriptHistory (ScriptName, ExecutedAt, DatabaseType, ScriptContent)
                VALUES (@ScriptName, @ExecutedAt, @DatabaseType, @ScriptContent)";
            
            await _databaseService.ExecuteAsync(
                sql,
                new
                {
                    ScriptName = scriptKey,
                    ExecutedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    DatabaseType = _databaseType.ToString(),
                    ScriptContent = scriptContent
                },
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "记录脚本执行历史失败");
        }
    }
}


