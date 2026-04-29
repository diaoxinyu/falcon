using FS.Falcon.Abstract.Auth;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Auth;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.AIAD.Services;

/// <summary>
/// 用户服务实现
/// </summary>
public class UserService : IUserService, ITransientDependency
{
    private readonly IDbEntityOperater<Account> _accountOperater;
    private readonly IDbEntityOperater<User> _userOperater;
    private readonly IDbEntityOperater<Tenant> _tenantOperater;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<UserService> _logger;
    
    public UserService(
        IDbEntityOperater<Account> accountOperater,
        IDbEntityOperater<User> userOperater,
        IDbEntityOperater<Tenant> tenantOperater,
        ICurrentTenant currentTenant,
        ILogger<UserService> logger)
    {
        _accountOperater = accountOperater;
        _userOperater = userOperater;
        _tenantOperater = tenantOperater;
        _currentTenant = currentTenant;
        _logger = logger;
    }
    
    /// <summary>
    /// 验证账号密码（仅验证账号，不涉及租户）
    /// </summary>
    public async Task<int?> ValidateAccountAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        // 规范化邮箱（转小写并去除空格）
        // 因为注册时已经规范化并存储，所以登录时也需要规范化后查询
        var normalizedEmail = string.IsNullOrWhiteSpace(email) ? string.Empty : email.Trim().ToLowerInvariant();
        
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            _logger.LogWarning("登录失败：邮箱为空");
            return null;
        }
        
        // 1. 查找账号（Account 是全局的，不区分租户）
        // 使用规范化后的邮箱进行精确匹配（因为数据库中存储的也是规范化后的邮箱）
        var account = await _accountOperater.QueryFirstOrDefaultAsync("Email = @Email", new { Email = normalizedEmail }, cancellationToken);
        if (account == null)
        {
            _logger.LogWarning("登录失败：账号不存在，Email: {Email}", normalizedEmail);
            return null;
        }
        
        // 1.1. 检查账号是否启用
        if (!account.IsActive)
        {
            _logger.LogWarning("登录失败：账号已停用，AccountId: {AccountId}, Email: {Email}", account.Id, normalizedEmail);
            return null;
        }
        
        // 2. 检查密码哈希格式
        if (string.IsNullOrWhiteSpace(account.PasswordHash))
        {
            _logger.LogError("账号密码哈希为空，AccountId: {AccountId}, Email: {Email}", account.Id, normalizedEmail);
            return null;
        }
        
        // 检查是否是BCrypt格式（应该以 $2a$ 或 $2b$ 开头）
        bool isBcryptFormat = account.PasswordHash.StartsWith("$2a$") || account.PasswordHash.StartsWith("$2b$");
        if (!isBcryptFormat)
        {
            _logger.LogError("账号密码哈希格式不正确（不是BCrypt格式），AccountId: {AccountId}, Email: {Email}, HashPrefix: {HashPrefix}", 
                account.Id, normalizedEmail, account.PasswordHash.Length > 10 ? account.PasswordHash.Substring(0, 10) : account.PasswordHash);
            return null;
        }
        
        // 3. 验证密码
        bool passwordValid = false;
        try
        {
            // 确保密码不为空
            if (string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("登录失败：密码为空，AccountId: {AccountId}, Email: {Email}", account.Id, normalizedEmail);
                return null;
            }
            
            passwordValid = PasswordHelper.VerifyPassword(password, account.PasswordHash);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "密码验证时发生异常，AccountId: {AccountId}, Email: {Email}", account.Id, normalizedEmail);
            return null;
        }
        
        if (!passwordValid)
        {
            _logger.LogWarning("登录失败：密码错误，AccountId: {AccountId}, Email: {Email}", account.Id, normalizedEmail);
            return null;
        }
        
        return account.Id;
    }
    
    /// <summary>
    /// 根据账号ID查询所有关联的租户信息
    /// </summary>
    public async Task<List<TenantInfo>> GetTenantsByAccountIdAsync(int accountId, CancellationToken cancellationToken = default)
    {
        // 查询该账号关联的所有用户（全局查询，不受租户隔离限制）
        var users = await _userOperater.QueryAsync(
            "AccountId = @AccountId AND Status = 'Active'",
            new { AccountId = accountId },
            cancellationToken);
        
        var result = new List<TenantInfo>();
        
        foreach (var user in users)
        {
            if (!user.TenantId.HasValue)
            {
                // 宿主租户
                result.Add(new TenantInfo
                {
                    TenantId = null,
                    TenantName = "宿主租户",
                    IsTenantAdmin = user.IsTenantAdmin,
                    Status = user.Status
                });
            }
            else
            {
                // 查询租户信息
                var tenant = await _tenantOperater.GetByIdAsync(user.TenantId.Value, cancellationToken);
                if (tenant != null && tenant.Status == "Active")
                {
                    result.Add(new TenantInfo
                    {
                        TenantId = tenant.Id,
                        TenantName = tenant.Name,
                        IsTenantAdmin = user.IsTenantAdmin,
                        Status = user.Status
                    });
                }
            }
        }
        
        return result;
    }
    
    public async Task<UserInfo?> GetUserInfoAsync(int accountId, Guid? tenantId, CancellationToken cancellationToken = default)
    {
        var account = await _accountOperater.GetByIdAsync(accountId);
        if (account == null)
            return null;
        
        User? user;
        if (tenantId.HasValue)
        {
            user = await _userOperater.QueryFirstOrDefaultAsync(
                "AccountId = @AccountId AND TenantId = @TenantId",
                new { AccountId = accountId, TenantId = tenantId },
                cancellationToken);
        }
        else
        {
            user = await _userOperater.QueryFirstOrDefaultAsync(
                "AccountId = @AccountId AND TenantId IS NULL",
                new { AccountId = accountId },
                cancellationToken);
        }
        
        // 如果没有找到 User 记录，返回基于 Account 的信息（用于没有关联租户的情况）
        if (user == null)
        {
            return new UserInfo
            {
                UserId = 0, // 表示还没有 User 记录
                AccountId = account.Id,
                Email = account.Email,
                Nickname = account.Nickname,
                Avatar = account.Avatar,
                TenantId = null, // 没有租户
                IsPlatformAdmin = account.IsPlatformAdmin,
                IsTenantAdmin = false, // 没有租户，所以不是租户管理员
                Status = "Active" // 账号已激活但未关联租户
            };
        }
        
        return new UserInfo
        {
            UserId = user.Id,
            AccountId = account.Id,
            Email = account.Email,
            Nickname = account.Nickname,
            Avatar = account.Avatar,
            TenantId = user.TenantId,
            IsPlatformAdmin = account.IsPlatformAdmin,
            IsTenantAdmin = user.IsTenantAdmin,
            Status = user.Status
        };
    }
    
    /// <summary>
    /// 更新最后登录时间
    /// </summary>
    public async Task UpdateLastLoginAsync(int accountId, Guid? tenantId, CancellationToken cancellationToken = default)
    {
        User? user;
        if (tenantId.HasValue)
        {
            user = await _userOperater.QueryFirstOrDefaultAsync(
                "AccountId = @AccountId AND TenantId = @TenantId",
                new { AccountId = accountId, TenantId = tenantId },
                cancellationToken);
        }
        else
        {
            user = await _userOperater.QueryFirstOrDefaultAsync(
                "AccountId = @AccountId AND TenantId IS NULL",
                new { AccountId = accountId },
                cancellationToken);
        }
        
        if (user != null)
        {
            user.LastLoginAt = DateTime.UtcNow;
            await _userOperater.UpdateAsync(user, cancellationToken);
        }
    }
}

