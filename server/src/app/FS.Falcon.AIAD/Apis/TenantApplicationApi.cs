using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Auth;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 租户申请 API
/// </summary>
[ApiRoute("/tenant-applications")]
public class TenantApplicationApi : IWebApi
{
    private readonly IDbEntityOperater<TenantApplication> _applicationOperater;
    private readonly IDbEntityOperater<Tenant> _tenantOperater;
    private readonly IDbEntityOperater<User> _userOperater;
    private readonly IDbEntityOperater<Account> _accountOperater;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<TenantApplicationApi> _logger;
    
    public TenantApplicationApi(
        IDbEntityOperater<TenantApplication> applicationOperater,
        IDbEntityOperater<Tenant> tenantOperater,
        IDbEntityOperater<User> userOperater,
        IDbEntityOperater<Account> accountOperater,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        ILogger<TenantApplicationApi> logger)
    {
        _applicationOperater = applicationOperater;
        _tenantOperater = tenantOperater;
        _userOperater = userOperater;
        _accountOperater = accountOperater;
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _logger = logger;
    }
    
    /// <summary>
    /// POST /api/tenant-applications - 创建租户申请（新租户或绑定现有租户）
    /// </summary>
    [HttpPost("")]
    public async Task<object> CreateApplication([FromBody] CreateTenantApplicationRequest request)
    {
        // 从JWT中获取当前登录用户的AccountId（确保安全性）
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var accountId = _currentUser.AccountId.Value;
        
        // 验证账号是否存在
        var account = await _accountOperater.GetByIdAsync(accountId);
        if (account == null)
        {
            throw new UnauthorizedAccessException("账号不存在");
        }
        
        // 如果申请绑定现有租户，验证租户是否存在
        if (request.ApplicationType == "Bind" && request.TenantId.HasValue)
        {
            var tenant = await _tenantOperater.GetByIdAsync(request.TenantId.Value);
            if (tenant == null)
            {
                throw new ArgumentException("指定的租户不存在");
            }
            
            // 检查是否已经绑定该租户
            var existingUser = await _userOperater.QueryFirstOrDefaultAsync(
                "AccountId = @AccountId AND TenantId = @TenantId",
                new { AccountId = accountId, TenantId = request.TenantId });
            
            if (existingUser != null)
            {
                throw new InvalidOperationException("该账号已经绑定到该租户");
            }
        }
        
        var application = new TenantApplication
        {
            ApplicantAccountId = accountId, // 使用JWT中的AccountId，而不是请求体中的
            TenantId = request.TenantId,
            ApplicationType = request.ApplicationType,
            CompanyName = request.CompanyName,
            CompanyDescription = request.CompanyDescription,
            ContactPerson = request.ContactPerson,
            ContactPhone = request.ContactPhone,
            ContactEmail = request.ContactEmail,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        
        await _applicationOperater.InsertAsync(application);
        
        _logger.LogInformation("收到租户申请: AccountId={AccountId}, Type={Type}, TenantId={TenantId}", 
            accountId, request.ApplicationType, request.TenantId);
        
        return new
        {
            message = "申请提交成功",
            applicationId = application.Id
        };
    }
    
    /// <summary>
    /// GET /api/admin/tenant-applications - 获取所有申请列表（管理员，支持状态过滤）
    /// </summary>
    [HttpGet("/admin/tenant-applications")]
    public async Task<object> GetAllApplications([FromQuery] string? status = null)
    {
        // 构建查询条件
        string whereClause = "1=1";
        object? parameters = null;
        
        if (!string.IsNullOrEmpty(status))
        {
            whereClause = "Status = @Status";
            parameters = new { Status = status };
        }
        
        var applications = await _applicationOperater.QueryAsync(
            $"{whereClause} ORDER BY CreatedAt DESC",
            parameters);
        
        var result = new List<object>();
        foreach (var app in applications)
        {
            var account = await _accountOperater.GetByIdAsync(app.ApplicantAccountId);
            Tenant? tenant = null;
            if (app.TenantId.HasValue)
            {
                tenant = await _tenantOperater.GetByIdAsync(app.TenantId.Value);
            }
            
            result.Add(new
            {
                id = app.Id,
                applicantAccountId = app.ApplicantAccountId,
                applicantEmail = account?.Email ?? "未知",
                tenantId = app.TenantId,
                tenantName = tenant?.Name,
                applicationType = app.ApplicationType,
                companyName = app.CompanyName,
                companyDescription = app.CompanyDescription,
                contactPerson = app.ContactPerson,
                contactPhone = app.ContactPhone,
                contactEmail = app.ContactEmail,
                status = app.Status,
                rejectedReason = app.RejectedReason,
                reviewedBy = app.ReviewedBy,
                reviewedAt = app.ReviewedAt,
                createdAt = app.CreatedAt
            });
        }
        
        return result;
    }
    
    /// <summary>
    /// GET /api/admin/tenant-applications/pending - 获取待审核申请列表（管理员）
    /// </summary>
    [HttpGet("/admin/tenant-applications/pending")]
    public async Task<object> GetPendingApplications()
    {
        var applications = await _applicationOperater.QueryAsync(
            "Status = 'Pending' ORDER BY CreatedAt DESC",
            null);
        
        var result = new List<object>();
        foreach (var app in applications)
        {
            var account = await _accountOperater.GetByIdAsync(app.ApplicantAccountId);
            
            result.Add(new
            {
                id = app.Id,
                applicantAccountId = app.ApplicantAccountId,
                applicantEmail = account?.Email ?? "未知",
                tenantId = app.TenantId,
                applicationType = app.ApplicationType,
                companyName = app.CompanyName,
                companyDescription = app.CompanyDescription,
                contactPerson = app.ContactPerson,
                contactPhone = app.ContactPhone,
                contactEmail = app.ContactEmail,
                status = app.Status,
                createdAt = app.CreatedAt
            });
        }
        
        return result;
    }
    
    /// <summary>
    /// POST /api/admin/tenant-applications/{id}/approve - 审核通过申请（管理员）
    /// </summary>
    [HttpPost("/admin/tenant-applications/{id}/approve")]
    public async Task<object> ApproveApplication(int id, [FromBody] ApproveApplicationRequest? request = null)
    {
        var application = await _applicationOperater.GetByIdAsync(id);
        if (application == null)
        {
            throw new ArgumentException("申请不存在");
        }
        
        if (application.Status != "Pending")
        {
            throw new InvalidOperationException($"申请状态为 {application.Status}，无法审批");
        }
        
        // 获取审批人账号ID（从请求中获取，如果未提供则设为null）
        int? reviewerAccountId = request?.ReviewerAccountId;
        
        // 审批通过后的处理
        if (application.ApplicationType == "New")
        {
            // 创建新租户
            var newTenant = new Tenant
            {
                Id = Guid.NewGuid(),
                Name = application.CompanyName ?? "新租户",
                Description = application.CompanyDescription,
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            };
            
            await _tenantOperater.InsertAsync(newTenant);
            
            // 创建用户关联（申请账号自动成为租户管理员）
            var user = new User
            {
                AccountId = application.ApplicantAccountId,
                TenantId = newTenant.Id,
                IsTenantAdmin = true,
                Status = "Active",
                JoinedAt = DateTime.UtcNow
            };
            
            await _userOperater.InsertAsync(user);
            
            // 更新申请状态
            application.Status = "Approved";
            application.ReviewedBy = reviewerAccountId;
            application.ReviewedAt = DateTime.UtcNow;
            await _applicationOperater.UpdateAsync(application);
            
            _logger.LogInformation("租户申请已批准：ApplicationId={Id}, TenantId={TenantId}, AccountId={AccountId}", 
                id, newTenant.Id, application.ApplicantAccountId);
            
            // TODO: 发送邮件通知
            
            return new
            {
                message = "申请已批准，新租户已创建",
                tenantId = newTenant.Id,
                tenantName = newTenant.Name
            };
        }
        else if (application.ApplicationType == "Bind" && application.TenantId.HasValue)
        {
            // 绑定现有租户
            var tenant = await _tenantOperater.GetByIdAsync(application.TenantId.Value);
            if (tenant == null)
            {
                throw new ArgumentException("租户不存在");
            }
            
            // 创建用户关联
            var user = new User
            {
                AccountId = application.ApplicantAccountId,
                TenantId = application.TenantId.Value,
                IsTenantAdmin = false, // 绑定申请默认不是管理员
                Status = "Active",
                JoinedAt = DateTime.UtcNow
            };
            
            await _userOperater.InsertAsync(user);
            
            // 更新申请状态
            application.Status = "Approved";
            application.ReviewedBy = reviewerAccountId;
            application.ReviewedAt = DateTime.UtcNow;
            await _applicationOperater.UpdateAsync(application);
            
            _logger.LogInformation("租户绑定申请已批准：ApplicationId={Id}, TenantId={TenantId}, AccountId={AccountId}", 
                id, application.TenantId.Value, application.ApplicantAccountId);
            
            // TODO: 发送邮件通知
            
            return new
            {
                message = "绑定申请已批准",
                tenantId = application.TenantId.Value,
                tenantName = tenant.Name
            };
        }
        else
        {
            throw new InvalidOperationException("申请类型无效");
        }
    }
    
    /// <summary>
    /// POST /api/admin/tenant-applications/{id}/reject - 拒绝申请（管理员）
    /// </summary>
    [HttpPost("/admin/tenant-applications/{id}/reject")]
    public async Task<object> RejectApplication(int id, [FromBody] RejectApplicationRequest request)
    {
        var application = await _applicationOperater.GetByIdAsync(id);
        if (application == null)
        {
            throw new ArgumentException("申请不存在");
        }
        
        if (application.Status != "Pending")
        {
            throw new InvalidOperationException($"申请状态为 {application.Status}，无法拒绝");
        }
        
        // 获取审批人账号ID（从请求中获取）
        int? reviewerAccountId = request.ReviewerAccountId;
        
        // 更新申请状态
        application.Status = "Rejected";
        application.RejectedReason = request.Reason;
        application.ReviewedBy = reviewerAccountId;
        application.ReviewedAt = DateTime.UtcNow;
        await _applicationOperater.UpdateAsync(application);
        
        _logger.LogInformation("租户申请已拒绝：ApplicationId={Id}, Reason={Reason}", id, request.Reason);
        
        // TODO: 发送邮件通知
        
        return new
        {
            message = "申请已拒绝"
        };
    }
    
    /// <summary>
    /// GET /api/tenant-applications/available-tenants - 获取可申请的租户列表
    /// </summary>
    [HttpGet("available-tenants")]
    public async Task<object> GetAvailableTenants()
    {
        var tenants = await _tenantOperater.QueryAsync("Status = 'Active'", null);
        
        return tenants.Select(t => new
        {
            tenantId = t.Id,
            tenantName = t.Name,
            description = t.Description
        }).ToArray();
    }
    
    /// <summary>
    /// GET /api/tenant-applications/my - 获取当前用户的申请列表
    /// </summary>
    [HttpGet("my")]
    public async Task<object> GetMyApplications()
    {
        // 从JWT中获取当前登录用户的AccountId
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var accountId = _currentUser.AccountId.Value;
        
        // 查询该账号的所有申请
        var applications = await _applicationOperater.QueryAsync(
            "ApplicantAccountId = @AccountId ORDER BY CreatedAt DESC",
            new { AccountId = accountId });
        
        var result = new List<object>();
        foreach (var app in applications)
        {
            var account = await _accountOperater.GetByIdAsync(app.ApplicantAccountId);
            Tenant? tenant = null;
            if (app.TenantId.HasValue)
            {
                tenant = await _tenantOperater.GetByIdAsync(app.TenantId.Value);
            }
            
            result.Add(new
            {
                id = app.Id,
                applicantAccountId = app.ApplicantAccountId,
                applicantEmail = account?.Email ?? "未知",
                tenantId = app.TenantId,
                tenantName = tenant?.Name,
                applicationType = app.ApplicationType,
                companyName = app.CompanyName,
                companyDescription = app.CompanyDescription,
                contactPerson = app.ContactPerson,
                contactPhone = app.ContactPhone,
                contactEmail = app.ContactEmail,
                status = app.Status,
                rejectedReason = app.RejectedReason,
                reviewedBy = app.ReviewedBy,
                reviewedAt = app.ReviewedAt,
                createdAt = app.CreatedAt
            });
        }
        
        return result;
    }
    
    /// <summary>
    /// GET /api/admin/tenants - 获取所有租户列表（管理员）
    /// </summary>
    [HttpGet("/admin/tenants")]
    public async Task<object> GetTenants()
    {
        // 检查是否是平台管理员
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var account = await _accountOperater.GetByIdAsync(_currentUser.AccountId.Value);
        if (account == null || !account.IsPlatformAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        // 获取所有租户，按创建时间倒序排列
        var tenants = await _tenantOperater.QueryAsync(
            "1=1 ORDER BY CreatedAt DESC",
            null);
        
        var result = tenants.Select(t => new
        {
            id = t.Id.ToString(),
            name = t.Name,
            description = t.Description,
            status = t.Status,
            createdAt = t.CreatedAt,
            updatedAt = t.UpdatedAt
        }).ToArray();
        
        return result;
    }
    
    /// <summary>
    /// PUT /api/admin/tenants/{id} - 更新租户信息（管理员）
    /// </summary>
    [HttpPut("/admin/tenants/{id}")]
    public async Task<object> UpdateTenant(string id, [FromBody] UpdateTenantRequest request)
    {
        // 检查是否是平台管理员
        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        var account = await _accountOperater.GetByIdAsync(_currentUser.AccountId.Value);
        if (account == null || !account.IsPlatformAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        // 解析租户ID
        if (!Guid.TryParse(id, out var tenantId))
        {
            throw new ArgumentException("无效的租户ID格式");
        }
        
        // 获取租户
        var tenant = await _tenantOperater.GetByIdAsync(tenantId);
        if (tenant == null)
        {
            throw new ArgumentException("租户不存在");
        }
        
        // 更新租户信息
        if (request.Name != null)
        {
            tenant.Name = request.Name;
        }
        
        if (request.Description != null)
        {
            tenant.Description = request.Description;
        }
        
        if (request.Status != null)
        {
            // 验证状态值
            var validStatuses = new[] { "Active", "Inactive", "Suspended" };
            if (!validStatuses.Contains(request.Status))
            {
                throw new ArgumentException($"无效的状态值，允许的值：{string.Join(", ", validStatuses)}");
            }
            tenant.Status = request.Status;
        }
        
        tenant.UpdatedAt = DateTime.UtcNow;
        await _tenantOperater.UpdateAsync(tenant);
        
        _logger.LogInformation("管理员更新租户信息: TenantId={Id}, AccountId={AccountId}", 
            tenantId, _currentUser.AccountId.Value);
        
        return new
        {
            message = "租户信息更新成功",
            id = tenant.Id.ToString(),
            name = tenant.Name,
            description = tenant.Description,
            status = tenant.Status,
            createdAt = tenant.CreatedAt,
            updatedAt = tenant.UpdatedAt
        };
    }
    
    /// <summary>
    /// GET /api/tenant-admin/tenant-applications - 获取当前租户的申请列表（租户管理员）
    /// </summary>
    [HttpGet("/tenant-admin/tenant-applications")]
    public async Task<object> GetTenantApplications(
        [FromQuery] string? status = null,
        [FromQuery] string? email = null,
        [FromQuery] string? nickname = null)
    {
        // 检查是否是租户管理员
        if (!_currentUser.AccountId.HasValue || !_currentTenant.TenantId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        if (!_currentUser.IsTenantAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        var tenantId = _currentTenant.TenantId.Value;
        
        // 构建查询条件
        var whereClause = "TenantId = @TenantId";
        object? parameters;
        
        if (!string.IsNullOrEmpty(status))
        {
            whereClause += " AND Status = @Status";
            parameters = new { TenantId = tenantId, Status = status };
        }
        else
        {
            parameters = new { TenantId = tenantId };
        }
        
        var applications = await _applicationOperater.QueryAsync(
            $"{whereClause} ORDER BY CreatedAt DESC",
            parameters);
        
        var result = new List<object>();
        foreach (var app in applications)
        {
            var account = await _accountOperater.GetByIdAsync(app.ApplicantAccountId);
            
            // 如果提供了搜索条件，进行过滤
            if (!string.IsNullOrEmpty(email) && !account?.Email?.Contains(email, StringComparison.OrdinalIgnoreCase) == true)
            {
                continue;
            }
            if (!string.IsNullOrEmpty(nickname) && !account?.Nickname?.Contains(nickname, StringComparison.OrdinalIgnoreCase) == true)
            {
                continue;
            }
            
            result.Add(new
            {
                id = app.Id,
                applicantAccountId = app.ApplicantAccountId,
                applicantEmail = account?.Email ?? "未知",
                applicantNickname = account?.Nickname,
                tenantId = app.TenantId,
                applicationType = app.ApplicationType,
                companyName = app.CompanyName,
                companyDescription = app.CompanyDescription,
                contactPerson = app.ContactPerson,
                contactPhone = app.ContactPhone,
                contactEmail = app.ContactEmail,
                status = app.Status,
                rejectedReason = app.RejectedReason,
                reviewedBy = app.ReviewedBy,
                reviewedAt = app.ReviewedAt,
                createdAt = app.CreatedAt
            });
        }
        
        return result;
    }
    
    /// <summary>
    /// POST /api/tenant-admin/tenant-applications/{id}/approve - 审批通过申请（租户管理员）
    /// </summary>
    [HttpPost("/tenant-admin/tenant-applications/{id}/approve")]
    public async Task<object> ApproveTenantApplication(int id, [FromBody] ApproveApplicationRequest? request = null)
    {
        // 检查是否是租户管理员
        if (!_currentUser.AccountId.HasValue || !_currentTenant.TenantId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        if (!_currentUser.IsTenantAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        var tenantId = _currentTenant.TenantId.Value;
        
        var application = await _applicationOperater.GetByIdAsync(id);
        if (application == null)
        {
            throw new ArgumentException("申请不存在");
        }
        
        // 验证申请是否属于当前租户
        if (application.TenantId != tenantId)
        {
            throw new UnauthorizedAccessException("您没有权限审批此申请");
        }
        
        if (application.Status != "Pending")
        {
            throw new InvalidOperationException($"申请状态为 {application.Status}，无法审批");
        }
        
        if (application.ApplicationType != "Bind")
        {
            throw new InvalidOperationException("只能审批绑定申请");
        }
        
        // 检查是否已经绑定
        var existingUser = await _userOperater.QueryFirstOrDefaultAsync(
            "AccountId = @AccountId AND TenantId = @TenantId",
            new { AccountId = application.ApplicantAccountId, TenantId = tenantId });
        
        if (existingUser != null)
        {
            throw new InvalidOperationException("该账号已经绑定到该租户");
        }
        
        // 创建用户关联
        var user = new User
        {
            AccountId = application.ApplicantAccountId,
            TenantId = tenantId,
            IsTenantAdmin = false,
            Status = "Active",
            JoinedAt = DateTime.UtcNow
        };
        
        await _userOperater.InsertAsync(user);
        
        // 更新申请状态
        application.Status = "Approved";
        application.ReviewedBy = _currentUser.AccountId.Value;
        application.ReviewedAt = DateTime.UtcNow;
        await _applicationOperater.UpdateAsync(application);
        
        _logger.LogInformation("租户管理员批准绑定申请：ApplicationId={Id}, TenantId={TenantId}, AccountId={AccountId}", 
            id, tenantId, application.ApplicantAccountId);
        
        return new
        {
            message = "申请已批准"
        };
    }
    
    /// <summary>
    /// POST /api/tenant-admin/tenant-applications/{id}/reject - 拒绝申请（租户管理员）
    /// </summary>
    [HttpPost("/tenant-admin/tenant-applications/{id}/reject")]
    public async Task<object> RejectTenantApplication(int id, [FromBody] RejectApplicationRequest request)
    {
        // 检查是否是租户管理员
        if (!_currentUser.AccountId.HasValue || !_currentTenant.TenantId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        if (!_currentUser.IsTenantAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        var tenantId = _currentTenant.TenantId.Value;
        
        var application = await _applicationOperater.GetByIdAsync(id);
        if (application == null)
        {
            throw new ArgumentException("申请不存在");
        }
        
        // 验证申请是否属于当前租户
        if (application.TenantId != tenantId)
        {
            throw new UnauthorizedAccessException("您没有权限拒绝此申请");
        }
        
        if (application.Status != "Pending")
        {
            throw new InvalidOperationException($"申请状态为 {application.Status}，无法拒绝");
        }
        
        // 更新申请状态
        application.Status = "Rejected";
        application.RejectedReason = request.Reason;
        application.ReviewedBy = _currentUser.AccountId.Value;
        application.ReviewedAt = DateTime.UtcNow;
        await _applicationOperater.UpdateAsync(application);
        
        _logger.LogInformation("租户管理员拒绝绑定申请：ApplicationId={Id}, Reason={Reason}", id, request.Reason);
        
        return new
        {
            message = "申请已拒绝"
        };
    }
    
    /// <summary>
    /// GET /api/tenant-admin/users - 获取当前租户的用户列表（租户管理员）
    /// </summary>
    [HttpGet("/tenant-admin/users")]
    public async Task<object> GetTenantUsers(
        [FromQuery] string? email = null,
        [FromQuery] string? nickname = null)
    {
        // 检查是否是租户管理员
        if (!_currentUser.AccountId.HasValue || !_currentTenant.TenantId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        if (!_currentUser.IsTenantAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        var tenantId = _currentTenant.TenantId.Value;
        
        // 查询租户下的所有用户
        var users = await _userOperater.QueryAsync(
            "TenantId = @TenantId AND Status = 'Active'",
            new { TenantId = tenantId });
        
        var result = new List<object>();
        foreach (var user in users)
        {
            var account = await _accountOperater.GetByIdAsync(user.AccountId);
            if (account == null) continue;
            
            // 如果提供了搜索条件，进行过滤
            if (!string.IsNullOrEmpty(email) && !account.Email?.Contains(email, StringComparison.OrdinalIgnoreCase) == true)
            {
                continue;
            }
            if (!string.IsNullOrEmpty(nickname) && !account.Nickname?.Contains(nickname, StringComparison.OrdinalIgnoreCase) == true)
            {
                continue;
            }
            
            result.Add(new
            {
                id = user.Id,
                accountId = account.Id,
                email = account.Email,
                nickname = account.Nickname,
                avatar = account.Avatar,
                isTenantAdmin = user.IsTenantAdmin,
                status = user.Status,
                joinedAt = user.JoinedAt,
                lastLoginAt = user.LastLoginAt
            });
        }
        
        return result;
    }
    
    /// <summary>
    /// DELETE /api/tenant-admin/users/{id} - 注销用户（租户管理员）
    /// </summary>
    [HttpDelete("/tenant-admin/users/{id}")]
    public async Task<object> DeleteTenantUser(int id)
    {
        // 检查是否是租户管理员
        if (!_currentUser.AccountId.HasValue || !_currentTenant.TenantId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        if (!_currentUser.IsTenantAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        var tenantId = _currentTenant.TenantId.Value;
        
        var user = await _userOperater.GetByIdAsync(id);
        if (user == null)
        {
            throw new ArgumentException("用户不存在");
        }
        
        // 验证用户是否属于当前租户
        if (user.TenantId != tenantId)
        {
            throw new UnauthorizedAccessException("您没有权限操作此用户");
        }
        
        // 防止删除自己
        if (user.AccountId == _currentUser.AccountId.Value)
        {
            throw new InvalidOperationException("不能注销自己的账号");
        }
        
        // 更新用户状态为 Inactive（软删除）
        user.Status = "Inactive";
        await _userOperater.UpdateAsync(user);
        
        _logger.LogInformation("租户管理员注销用户：UserId={Id}, TenantId={TenantId}, DeletedBy={DeletedBy}",
            id, tenantId, _currentUser.AccountId.Value);
        
        return new
        {
            message = "用户已注销"
        };
    }
    
    /// <summary>
    /// POST /api/tenant-admin/users/{id}/reset-password - 重置用户密码（租户管理员）
    /// </summary>
    [HttpPost("/tenant-admin/users/{id}/reset-password")]
    public async Task<object> ResetUserPassword(int id)
    {
        // 检查是否是租户管理员
        if (!_currentUser.AccountId.HasValue || !_currentTenant.TenantId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权，请先登录");
        }
        
        if (!_currentUser.IsTenantAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }
        
        var tenantId = _currentTenant.TenantId.Value;
        
        var user = await _userOperater.GetByIdAsync(id);
        if (user == null)
        {
            throw new ArgumentException("用户不存在");
        }
        
        // 验证用户是否属于当前租户
        if (user.TenantId != tenantId)
        {
            throw new UnauthorizedAccessException("您没有权限操作此用户");
        }
        
        var account = await _accountOperater.GetByIdAsync(user.AccountId);
        if (account == null)
        {
            throw new ArgumentException("账号不存在");
        }
        
        // 生成默认密码（例如：123456）
        var defaultPassword = "123456";
        var passwordHash = PasswordHelper.HashPassword(defaultPassword);
        
        // 更新密码
        account.PasswordHash = passwordHash;
        account.UpdatedAt = DateTime.UtcNow;
        await _accountOperater.UpdateAsync(account);
        
        _logger.LogInformation("租户管理员重置用户密码：UserId={Id}, AccountId={AccountId}, ResetBy={ResetBy}",
            id, user.AccountId, _currentUser.AccountId.Value);
        
        return new
        {
            message = "密码已重置为默认密码：123456",
            defaultPassword = defaultPassword
        };
    }
}

/// <summary>
/// 创建租户申请请求
/// </summary>
public class CreateTenantApplicationRequest
{
    // 注意：AccountId 不再需要，将从JWT中自动获取
    public Guid? TenantId { get; set; } // 申请绑定的租户ID（申请新租户时为null）
    public string ApplicationType { get; set; } = "New"; // New: 新租户, Bind: 绑定现有
    public string? CompanyName { get; set; }
    public string? CompanyDescription { get; set; }
    public string? ContactPerson { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
}

/// <summary>
/// 审核通过申请请求
/// </summary>
public class ApproveApplicationRequest
{
    public int? ReviewerAccountId { get; set; } // 审批人账号ID（可选）
}

/// <summary>
/// 拒绝申请请求
/// </summary>
public class RejectApplicationRequest
{
    public string Reason { get; set; } = string.Empty;
    public int? ReviewerAccountId { get; set; } // 审批人账号ID（可选）
}

/// <summary>
/// 更新租户请求
/// </summary>
public class UpdateTenantRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Status { get; set; }
}

