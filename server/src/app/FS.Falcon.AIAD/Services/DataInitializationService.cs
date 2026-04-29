using FS.Falcon.Abstract.Db;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Auth;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Services;

/// <summary>
/// 数据初始化服务实现
/// 在数据库脚本执行完成后初始化基础数据
/// </summary>
public class DataInitializationService : IDataInitializationService
{
    private readonly IDbEntityOperater<Account> _accountOperater;
    private readonly ILogger<DataInitializationService> _logger;

    public DataInitializationService(
        IDbEntityOperater<Account> accountOperater,
        ILogger<DataInitializationService> logger)
    {
        _accountOperater = accountOperater;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("开始初始化数据...");

        try
        {
            // 初始化管理员账号
            await InitializeAdminAccountAsync(cancellationToken);
            
            _logger.LogInformation("数据初始化完成");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "数据初始化失败");
            throw;
        }
    }

    /// <summary>
    /// 初始化管理员账号
    /// </summary>
    private async Task InitializeAdminAccountAsync(CancellationToken cancellationToken)
    {
        const string adminEmail = "admin@flaystar.com";
        const string adminPassword = "123456!@#";
        const string adminUsername = "admin";

        // 规范化邮箱（转小写并去除空格）
        var normalizedEmail = adminEmail.Trim().ToLowerInvariant();

        // 检查管理员账号是否已存在
        var existingAccount = await _accountOperater.QueryFirstOrDefaultAsync(
            "Email = @Email",
            new { Email = normalizedEmail },
            cancellationToken);

        if (existingAccount != null)
        {
            _logger.LogInformation("管理员账号已存在，跳过初始化: {Email}", normalizedEmail);
            return;
        }

        // 生成密码哈希
        var passwordHash = PasswordHelper.HashPassword(adminPassword);

        // 创建管理员账号
        var adminAccount = new Account
        {
            Email = normalizedEmail,
            PasswordHash = passwordHash,
            Nickname = adminUsername,
            IsPlatformAdmin = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _accountOperater.InsertAsync(adminAccount, cancellationToken);

        _logger.LogInformation("管理员账号初始化成功: Email={Email}, Username={Username}", normalizedEmail, adminUsername);
    }
}

