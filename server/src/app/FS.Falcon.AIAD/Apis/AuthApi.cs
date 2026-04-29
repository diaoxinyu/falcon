using FS.Falcon.Abstract.Auth;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Auth;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 认证 API
/// </summary>
[ApiRoute("/auth")]
[PublicApi("/api/auth/login", "/api/auth/register", "/api/auth/captcha", "/api/auth/check-captcha")]  // 登录、注册、验证码相关接口是公开的
public class AuthApi : IWebApi
{
    private readonly IJwtService _jwtService;
    private readonly IUserService _userService;
    private readonly ILoginAttemptService _loginAttemptService;
    private readonly ICaptchaService _captchaService;
    private readonly IDbEntityOperater<Account> _accountOperater;
    private readonly IDbEntityOperater<Tenant> _tenantOperater;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<AuthApi> _logger;
    
    public AuthApi(
        IJwtService jwtService,
        IUserService userService,
        ILoginAttemptService loginAttemptService,
        ICaptchaService captchaService,
        IDbEntityOperater<Account> accountOperater,
        IDbEntityOperater<Tenant> tenantOperater,
        ICurrentUser currentUser,
        ILogger<AuthApi> logger)
    {
        _jwtService = jwtService;
        _userService = userService;
        _loginAttemptService = loginAttemptService;
        _captchaService = captchaService;
        _accountOperater = accountOperater;
        _tenantOperater = tenantOperater;
        _currentUser = currentUser;
        _logger = logger;
    }
    
    /// <summary>
    /// POST /api/auth/login - 用户登录（新的分步登录流程）
    /// </summary>
    [HttpPost("login")]
    public async Task<object> Login([FromBody] LoginRequest request)
    {
        // 规范化邮箱（转小写并去除空格）
        var normalizedEmail = NormalizeEmail(request.Email);
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            throw new ArgumentException("邮箱不能为空");
        }
        
        // 1. 检查是否需要验证码
        var requiresCaptcha = await _loginAttemptService.RequiresCaptchaAsync(normalizedEmail);
        
        if (requiresCaptcha)
        {
            // 验证验证码
            if (string.IsNullOrEmpty(request.CaptchaId) || string.IsNullOrEmpty(request.CaptchaCode))
            {
                throw new UnauthorizedAccessException("需要验证码");
            }
            
            var captchaValid = await _captchaService.ValidateCaptchaAsync(
                request.CaptchaId, 
                request.CaptchaCode);
            
            if (!captchaValid)
            {
                await _loginAttemptService.RecordFailedAttemptAsync(normalizedEmail);
                throw new UnauthorizedAccessException("验证码错误");
            }
        }
        
        // 1.5. 先检查账号是否存在和是否启用（在验证密码之前）
        var account = await _accountOperater.QueryFirstOrDefaultAsync("Email = @Email", new { Email = normalizedEmail });
        if (account != null && !account.IsActive)
        {
            // 账号被停用，记录失败次数但不增加验证码要求（因为这是账号状态问题，不是密码错误）
            await _loginAttemptService.RecordFailedAttemptAsync(normalizedEmail);
            throw new UnauthorizedAccessException("账号已被停用，请联系管理员");
        }
        
        // 2. 验证邮箱和密码（仅验证Account，不涉及租户）
        var accountId = await _userService.ValidateAccountAsync(normalizedEmail, request.Password);
        
        if (!accountId.HasValue)
        {
            // 登录失败，记录失败次数
            await _loginAttemptService.RecordFailedAttemptAsync(normalizedEmail);
            
            // 检查是否需要验证码
            var nowRequiresCaptcha = await _loginAttemptService.RequiresCaptchaAsync(normalizedEmail);
            
            throw new UnauthorizedAccessException(
                nowRequiresCaptcha ? "用户名或密码错误，需要验证码" : "用户名或密码错误");
        }
        
        // 3. 查询该账号关联的所有租户
        var tenants = await _userService.GetTenantsByAccountIdAsync(accountId.Value);
        
        // 4. 根据租户数量决定返回结果
        if (tenants.Count == 0)
        {
            // 没有绑定租户，但仍然生成JWT token，允许用户申请租户
            return await CompleteLoginWithoutTenantAsync(accountId.Value, normalizedEmail);
        }
        else if (tenants.Count == 1 && !request.TenantId.HasValue)
        {
            // 只有一个租户，且未指定租户ID，自动选择该租户完成登录
            var tenant = tenants[0];
            return await CompleteLoginAsync(accountId.Value, tenant.TenantId, normalizedEmail);
        }
        else if (request.TenantId.HasValue)
        {
            // 指定了租户ID，验证该租户是否绑定，然后完成登录
            var tenant = tenants.FirstOrDefault(t => 
                (t.TenantId == null && request.TenantId == null) || 
                (t.TenantId.HasValue && request.TenantId.HasValue && t.TenantId.Value == request.TenantId.Value));
            
            if (tenant == null)
            {
                throw new UnauthorizedAccessException("该账号未绑定指定的租户");
            }
            
            return await CompleteLoginAsync(accountId.Value, request.TenantId, normalizedEmail);
        }
        else
        {
            // 多个租户，返回租户列表供前端选择
            return new
            {
                requiresTenantSelection = true,
                accountId = accountId.Value,
                email = normalizedEmail,
                tenants = tenants.Select(t => new
                {
                    tenantId = t.TenantId,
                    tenantName = t.TenantName,
                    isTenantAdmin = t.IsTenantAdmin,
                    status = t.Status
                }).ToArray()
            };
        }
    }
    
    /// <summary>
    /// 完成登录（生成JWT并返回）- 没有租户的情况
    /// </summary>
    private async Task<object> CompleteLoginWithoutTenantAsync(int accountId, string email)
    {
        // 获取用户信息（基于 Account，没有 User 记录）
        var userInfo = await _userService.GetUserInfoAsync(accountId, null);
        
        if (userInfo == null)
        {
            throw new UnauthorizedAccessException("用户信息获取失败");
        }
        
        // 清除登录失败记录
        await _loginAttemptService.ClearFailedAttemptsAsync(email);
        
        // 生成JWT（没有租户，TenantId 为 null）
        var claims = new UserClaims
        {
            UserId = userInfo.UserId.ToString(),
            AccountId = userInfo.AccountId.ToString(),
            Email = userInfo.Email,
            TenantId = null, // 没有租户
            IsPlatformAdmin = userInfo.IsPlatformAdmin,
            IsTenantAdmin = false // 没有租户，所以不是租户管理员
        };
        
        var token = _jwtService.GenerateToken(claims);
        
        await _jwtService.InvalidateUserTokensAsync(accountId.ToString());
        await _jwtService.SetTokenValidAsync(accountId.ToString(), token);
        
        return new
        {
            token = token,
            requiresTenantSelection = true,
            accountId = accountId,
            email = email,
            tenants = Array.Empty<object>(),
            user = new
            {
                id = userInfo.UserId,
                accountId = userInfo.AccountId,
                email = userInfo.Email,
                nickname = userInfo.Nickname,
                avatar = userInfo.Avatar,
                tenantId = (Guid?)null,
                tenantName = (string?)null,
                isPlatformAdmin = userInfo.IsPlatformAdmin,
                isTenantAdmin = false
            }
        };
    }
    
    /// <summary>
    /// 完成登录（生成JWT并返回）
    /// </summary>
    private async Task<object> CompleteLoginAsync(int accountId, Guid? tenantId, string email)
    {
        // 获取用户信息（Account + User关联信息）
        var userInfo = await _userService.GetUserInfoAsync(accountId, tenantId);
        
        if (userInfo == null)
        {
            throw new UnauthorizedAccessException("用户信息获取失败");
        }
        
        // 更新最后登录时间
        await _userService.UpdateLastLoginAsync(accountId, tenantId);
        
        // 清除登录失败记录
        await _loginAttemptService.ClearFailedAttemptsAsync(email);
        
        // 生成JWT
        var claims = new UserClaims
        {
            UserId = userInfo.UserId.ToString(),
            AccountId = userInfo.AccountId.ToString(),
            Email = userInfo.Email,
            TenantId = userInfo.TenantId,
            IsPlatformAdmin = userInfo.IsPlatformAdmin,
            IsTenantAdmin = userInfo.IsTenantAdmin
        };
        
        // 使该用户之前的 token 失效（踢掉之前的登录）
        await _jwtService.InvalidateUserTokensAsync(accountId.ToString());
        
        // 生成新 token
        var token = _jwtService.GenerateToken(claims);
        
        // 将新 token 存入缓存
        await _jwtService.SetTokenValidAsync(accountId.ToString(), token);
        
        // 获取租户名称
        string? tenantName = null;
        if (userInfo.TenantId.HasValue)
        {
            var tenant = await _tenantOperater.GetByIdAsync(userInfo.TenantId.Value);
            tenantName = tenant?.Name;
        }
        else
        {
            // 如果没有租户，可能是宿主租户
            tenantName = "宿主租户";
        }
        
        return new
        {
            token = token,
            user = new
            {
                id = userInfo.UserId,
                accountId = userInfo.AccountId,
                email = userInfo.Email,
                nickname = userInfo.Nickname,
                avatar = userInfo.Avatar,
                tenantId = userInfo.TenantId,
                tenantName = tenantName,
                isPlatformAdmin = userInfo.IsPlatformAdmin,
                isTenantAdmin = userInfo.IsTenantAdmin
            }
        };
    }
    
    /// <summary>
    /// GET /api/auth/captcha - 获取验证码
    /// </summary>
    [HttpGet("captcha")]
    public async Task<object> GetCaptcha()
    {
        var result = await _captchaService.GenerateCaptchaAsync();
        return new
        {
            captchaId = result.CaptchaId,
            imageBase64 = result.ImageBase64
        };
    }
    
    /// <summary>
    /// GET /api/auth/check-captcha?email=xxx - 检查是否需要验证码
    /// </summary>
    [HttpGet("check-captcha")]
    public async Task<object> CheckCaptcha([FromQuery] string email)
    {
        var normalizedEmail = NormalizeEmail(email);
        var requiresCaptcha = await _loginAttemptService.RequiresCaptchaAsync(normalizedEmail);
        return new
        {
            requiresCaptcha = requiresCaptcha
        };
    }
    
    /// <summary>
    /// GET /api/auth/me - 获取当前用户信息
    /// </summary>
    [HttpGet("me")]
    public async Task<object> GetCurrentUser()
    {
        // 从JWT中获取当前登录用户的AccountId
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var accountId = _currentUser.AccountId.Value;
        
        // 对于获取当前用户信息，传递 null 作为 tenantId
        // 这样会返回基于 Account 的用户信息，或者第一个关联的租户信息
        // 如果需要特定租户的信息，可以从 JWT token 中解析（但这里简化处理）
        var userInfo = await _userService.GetUserInfoAsync(accountId, null);
        
        if (userInfo == null)
        {
            throw new UnauthorizedAccessException("用户信息获取失败");
        }
        
        // 获取租户名称
        string? tenantName = null;
        if (userInfo.TenantId.HasValue)
        {
            var tenant = await _tenantOperater.GetByIdAsync(userInfo.TenantId.Value);
            tenantName = tenant?.Name;
        }
        else
        {
            // 如果没有租户，可能是宿主租户
            tenantName = "宿主租户";
        }
        
        return new
        {
            id = userInfo.UserId,
            accountId = userInfo.AccountId,
            email = userInfo.Email,
            nickname = userInfo.Nickname,
            avatar = userInfo.Avatar,
            tenantId = userInfo.TenantId,
            tenantName = tenantName,
            isPlatformAdmin = userInfo.IsPlatformAdmin,
            isTenantAdmin = userInfo.IsTenantAdmin
        };
    }
    
    /// <summary>
    /// POST /api/auth/register - 用户注册
    /// </summary>
    [HttpPost("register")]
    public async Task<object> Register([FromBody] RegisterRequest request)
    {
        // 规范化邮箱（转小写并去除空格）
        var normalizedEmail = NormalizeEmail(request.Email);
        
        // 1. 验证邮箱格式
        if (string.IsNullOrWhiteSpace(normalizedEmail) || !IsValidEmail(normalizedEmail))
        {
            throw new ArgumentException("邮箱格式不正确");
        }
        
        // 2. 验证密码长度
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            throw new ArgumentException("密码长度至少为6位");
        }
        
        // 3. 检查邮箱是否已存在（使用规范化后的邮箱查询）
        var existingAccount = await _accountOperater.QueryFirstOrDefaultAsync(
            "Email = @Email", 
            new { Email = normalizedEmail });
        
        if (existingAccount != null)
        {
            throw new InvalidOperationException("该邮箱已被注册");
        }
        
        // 4. 生成密码哈希
        var passwordHash = PasswordHelper.HashPassword(request.Password);
        
        // 5. 创建账号（存储规范化后的邮箱，保证数据库中的邮箱格式一致）
        var account = new Account
        {
            Email = normalizedEmail, // 存储规范化后的邮箱
            PasswordHash = passwordHash,
            Nickname = request.Username, // 使用用户名作为昵称
            CreatedAt = DateTime.UtcNow
        };
        
        await _accountOperater.InsertAsync(account);
        
        _logger.LogInformation("新用户注册成功: Email={Email}, AccountId={AccountId}", normalizedEmail, account.Id);
        
        return new
        {
            message = "注册成功",
            accountId = account.Id,
            email = account.Email
        };
    }
    
    /// <summary>
    /// 规范化邮箱（转小写并去除首尾空格）
    /// </summary>
    private string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }
        
        return email.Trim().ToLowerInvariant();
    }
    
    /// <summary>
    /// 验证邮箱格式
    /// </summary>
    private bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }
        
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email; // 确保没有额外的空格等
        }
        catch
        {
            return false;
        }
    }
    
    /// <summary>
    /// PUT /api/auth/profile - 更新个人信息
    /// </summary>
    [HttpPut("profile")]
    public async Task<object> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        // 从JWT中获取当前登录用户的AccountId
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var accountId = _currentUser.AccountId.Value;
        
        // 获取账号信息
        var account = await _accountOperater.GetByIdAsync(accountId);
        if (account == null)
        {
            throw new UnauthorizedAccessException("账号不存在");
        }
        
        // 更新昵称（如果提供）
        if (request.Nickname != null)
        {
            account.Nickname = request.Nickname;
        }
        
        // 更新头像（如果提供）
        if (request.Avatar != null)
        {
            account.Avatar = request.Avatar;
        }
        
        account.UpdatedAt = DateTime.UtcNow;
        
        await _accountOperater.UpdateAsync(account);
        
        _logger.LogInformation("用户更新个人信息: AccountId={AccountId}", accountId);
        
        // 获取更新后的用户信息
        var userInfo = await _userService.GetUserInfoAsync(accountId, null);
        
        return new
        {
            message = "个人信息更新成功",
            user = new
            {
                id = userInfo?.UserId ?? 0,
                accountId = account.Id,
                email = account.Email,
                nickname = account.Nickname,
                avatar = account.Avatar,
                tenantId = userInfo?.TenantId,
                isPlatformAdmin = account.IsPlatformAdmin,
                isTenantAdmin = userInfo?.IsTenantAdmin ?? false
            }
        };
    }
    
    /// <summary>
    /// PUT /api/auth/password - 修改密码
    /// </summary>
    [HttpPut("password")]
    public async Task<object> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        // 从JWT中获取当前登录用户的AccountId
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var accountId = _currentUser.AccountId.Value;
        
        // 验证新密码长度
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
        {
            throw new ArgumentException("新密码长度至少为6位");
        }
        
        // 获取账号信息
        var account = await _accountOperater.GetByIdAsync(accountId);
        if (account == null)
        {
            throw new UnauthorizedAccessException("账号不存在");
        }
        
        // 验证当前密码
        if (!PasswordHelper.VerifyPassword(request.CurrentPassword, account.PasswordHash))
        {
            throw new UnauthorizedAccessException("当前密码错误");
        }
        
        // 生成新密码哈希
        var newPasswordHash = PasswordHelper.HashPassword(request.NewPassword);
        
        // 更新密码
        account.PasswordHash = newPasswordHash;
        account.UpdatedAt = DateTime.UtcNow;
        
        await _accountOperater.UpdateAsync(account);
        
        _logger.LogInformation("用户修改密码: AccountId={AccountId}", accountId);
        
        return new
        {
            message = "密码修改成功"
        };
    }
    
    /// <summary>
    /// GET /api/admin/accounts - 获取所有账号列表（管理员）
    /// </summary>
    [HttpGet("/admin/accounts")]
    public async Task<object> GetAccounts(
        [FromQuery] string? email = null,
        [FromQuery] bool? isPlatformAdmin = null,
        [FromQuery] bool? isActive = null)
    {
        // 检查是否是平台管理员
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var currentAccount = await _accountOperater.GetByIdAsync(_currentUser.AccountId.Value);
        if (currentAccount == null || !currentAccount.IsPlatformAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        // 构建查询条件
        var conditions = new List<string> { "1=1" };
        var parameters = new Dictionary<string, object>();
        
        if (!string.IsNullOrWhiteSpace(email))
        {
            conditions.Add("Email LIKE @Email");
            parameters["Email"] = $"%{email.Trim()}%";
        }
        
        if (isPlatformAdmin.HasValue)
        {
            conditions.Add("IsPlatformAdmin = @IsPlatformAdmin");
            parameters["IsPlatformAdmin"] = isPlatformAdmin.Value ? 1 : 0;
        }
        
        if (isActive.HasValue)
        {
            conditions.Add("IsActive = @IsActive");
            parameters["IsActive"] = isActive.Value ? 1 : 0;
        }
        
        var whereClause = string.Join(" AND ", conditions);
        var query = $"{whereClause} ORDER BY CreatedAt DESC";
        
        // 获取账号列表
        var accounts = await _accountOperater.QueryAsync(query, parameters.Count > 0 ? parameters : null);
        
        var result = accounts.Select(a => new
        {
            id = a.Id,
            email = a.Email,
            nickname = a.Nickname,
            avatar = a.Avatar,
            isPlatformAdmin = a.IsPlatformAdmin,
            isActive = a.IsActive,
            createdAt = a.CreatedAt,
            updatedAt = a.UpdatedAt
        }).ToArray();
        
        return result;
    }
    
    /// <summary>
    /// PUT /api/admin/accounts/{id} - 更新账号信息（管理员）
    /// </summary>
    [HttpPut("/admin/accounts/{id}")]
    public async Task<object> UpdateAccount(int id, [FromBody] UpdateAccountRequest request)
    {
        // 检查是否是平台管理员
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var currentAccount = await _accountOperater.GetByIdAsync(_currentUser.AccountId.Value);
        if (currentAccount == null || !currentAccount.IsPlatformAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        // 获取账号
        var account = await _accountOperater.GetByIdAsync(id);
        if (account == null)
        {
            throw new ArgumentException("账号不存在");
        }
        
        // 更新账号信息
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var normalizedEmail = NormalizeEmail(request.Email);
            if (!IsValidEmail(normalizedEmail))
            {
                throw new ArgumentException("邮箱格式不正确");
            }
            
            // 检查新邮箱是否已被其他账号使用
            var existingAccount = await _accountOperater.QueryFirstOrDefaultAsync(
                "Email = @Email AND Id != @Id",
                new { Email = normalizedEmail, Id = id });
            
            if (existingAccount != null)
            {
                throw new InvalidOperationException("该邮箱已被其他账号使用");
            }
            
            account.Email = normalizedEmail;
        }
        
        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            if (request.Password.Length < 6)
            {
                throw new ArgumentException("密码长度至少为6位");
            }
            account.PasswordHash = PasswordHelper.HashPassword(request.Password);
        }
        
        if (request.Nickname != null)
        {
            account.Nickname = request.Nickname;
        }
        
        if (request.Avatar != null)
        {
            account.Avatar = request.Avatar;
        }
        
        if (request.IsPlatformAdmin.HasValue)
        {
            // 防止管理员取消自己的管理员权限
            if (id == _currentUser.AccountId.Value && !request.IsPlatformAdmin.Value)
            {
                throw new InvalidOperationException("不能取消自己的平台管理员权限");
            }
            account.IsPlatformAdmin = request.IsPlatformAdmin.Value;
        }
        
        if (request.IsActive.HasValue)
        {
            // 防止管理员停用自己的账号
            if (id == _currentUser.AccountId.Value && !request.IsActive.Value)
            {
                throw new InvalidOperationException("不能停用自己的账号");
            }
            account.IsActive = request.IsActive.Value;
        }
        
        account.UpdatedAt = DateTime.UtcNow;
        await _accountOperater.UpdateAsync(account);
        
        _logger.LogInformation("管理员更新账号信息: AccountId={Id}, UpdatedBy={UpdatedBy}", 
            id, _currentUser.AccountId.Value);
        
        return new
        {
            message = "账号信息更新成功",
            id = account.Id,
            email = account.Email,
            nickname = account.Nickname,
            avatar = account.Avatar,
            isPlatformAdmin = account.IsPlatformAdmin,
            isActive = account.IsActive,
            createdAt = account.CreatedAt,
            updatedAt = account.UpdatedAt
        };
    }
    
    /// <summary>
    /// POST /api/admin/accounts - 创建账号（管理员）
    /// </summary>
    [HttpPost("/admin/accounts")]
    public async Task<object> CreateAccount([FromBody] CreateAccountRequest request)
    {
        // 检查是否是平台管理员
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var currentAccount = await _accountOperater.GetByIdAsync(_currentUser.AccountId.Value);
        if (currentAccount == null || !currentAccount.IsPlatformAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        // 规范化邮箱
        var normalizedEmail = NormalizeEmail(request.Email);
        
        // 验证邮箱格式
        if (string.IsNullOrWhiteSpace(normalizedEmail) || !IsValidEmail(normalizedEmail))
        {
            throw new ArgumentException("邮箱格式不正确");
        }
        
        // 验证密码长度
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            throw new ArgumentException("密码长度至少为6位");
        }
        
        // 检查邮箱是否已存在
        var existingAccount = await _accountOperater.QueryFirstOrDefaultAsync(
            "Email = @Email",
            new { Email = normalizedEmail });
        
        if (existingAccount != null)
        {
            throw new InvalidOperationException("该邮箱已被注册");
        }
        
        // 生成密码哈希
        var passwordHash = PasswordHelper.HashPassword(request.Password);
        
        // 创建账号
        var account = new Account
        {
            Email = normalizedEmail,
            PasswordHash = passwordHash,
            Nickname = request.Nickname,
            Avatar = request.Avatar,
            IsPlatformAdmin = request.IsPlatformAdmin ?? false,
            IsActive = request.IsActive ?? true,
            CreatedAt = DateTime.UtcNow
        };
        
        await _accountOperater.InsertAsync(account);
        
        _logger.LogInformation("管理员创建账号: Email={Email}, AccountId={AccountId}, CreatedBy={CreatedBy}",
            normalizedEmail, account.Id, _currentUser.AccountId.Value);
        
        return new
        {
            message = "账号创建成功",
            id = account.Id,
            email = account.Email,
            nickname = account.Nickname,
            avatar = account.Avatar,
            isPlatformAdmin = account.IsPlatformAdmin,
            isActive = account.IsActive,
            createdAt = account.CreatedAt
        };
    }
    
    /// <summary>
    /// DELETE /api/admin/accounts/{id} - 删除账号（管理员）
    /// </summary>
    [HttpDelete("/admin/accounts/{id}")]
    public async Task<object> DeleteAccount(int id)
    {
        // 检查是否是平台管理员
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var currentAccount = await _accountOperater.GetByIdAsync(_currentUser.AccountId.Value);
        if (currentAccount == null || !currentAccount.IsPlatformAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        // 防止删除自己的账号
        if (id == _currentUser.AccountId.Value)
        {
            throw new InvalidOperationException("不能删除自己的账号");
        }
        
        // 获取账号
        var account = await _accountOperater.GetByIdAsync(id);
        if (account == null)
        {
            throw new ArgumentException("账号不存在");
        }
        
        // 删除账号
        await _accountOperater.DeleteAsync(id);
        
        _logger.LogInformation("管理员删除账号: AccountId={Id}, Email={Email}, DeletedBy={DeletedBy}",
            id, account.Email, _currentUser.AccountId.Value);
        
        return new
        {
            message = "账号删除成功"
        };
    }
}

/// <summary>
/// 登录请求
/// </summary>
public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public Guid? TenantId { get; set; } // 可选的租户ID（多租户时使用）
    public string? CaptchaId { get; set; }
    public string? CaptchaCode { get; set; }
}

/// <summary>
/// 注册请求
/// </summary>
public class RegisterRequest
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// 更新个人信息请求
/// </summary>
public class UpdateProfileRequest
{
    public string? Nickname { get; set; }
    public string? Avatar { get; set; }
}

/// <summary>
/// 修改密码请求
/// </summary>
public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

/// <summary>
/// 创建账号请求（管理员）
/// </summary>
public class CreateAccountRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Nickname { get; set; }
    public string? Avatar { get; set; }
    public bool? IsPlatformAdmin { get; set; }
    public bool? IsActive { get; set; }
}

/// <summary>
/// 更新账号请求（管理员）
/// </summary>
public class UpdateAccountRequest
{
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? Nickname { get; set; }
    public string? Avatar { get; set; }
    public bool? IsPlatformAdmin { get; set; }
    public bool? IsActive { get; set; }
}

