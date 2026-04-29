using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 演示请求 API
/// </summary>
[ApiRoute("/demo-requests")]
[PublicApi("/api/demo-requests")]
public class DemoRequestApi : IWebApi
{
    private readonly IDbEntityOperater<DemoRequest> _demoRequestOperater;
    private readonly IDbEntityOperater<Account> _accountOperater;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<DemoRequestApi> _logger;
    
    public DemoRequestApi(
        IDbEntityOperater<DemoRequest> demoRequestOperater,
        IDbEntityOperater<Account> accountOperater,
        ICurrentUser currentUser,
        ILogger<DemoRequestApi> logger)
    {
        _demoRequestOperater = demoRequestOperater;
        _accountOperater = accountOperater;
        _currentUser = currentUser;
        _logger = logger;
    }
    
    /// <summary>
    /// POST /api/demo-requests - 提交演示请求
    /// </summary>
    [HttpPost("")]
    public async Task<object> CreateDemoRequest([FromBody] CreateDemoRequestRequest request)
    {
        var demoRequest = new DemoRequest
        {
            Name = request.Name,
            Email = request.Email,
            Phone = request.Phone,
            Company = request.Company,
            Requirements = string.IsNullOrWhiteSpace(request.Requirements) ? null : request.Requirements,
            PreferredDate = !string.IsNullOrWhiteSpace(request.PreferredDate) ? DateTime.Parse(request.PreferredDate) : null,
            PreferredTime = string.IsNullOrWhiteSpace(request.PreferredTime) ? null : request.PreferredTime,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        
        await _demoRequestOperater.InsertAsync(demoRequest);
        
        _logger.LogInformation("收到演示请求: {Email}, 公司: {Company}", request.Email, request.Company);
        
        return new
        {
            message = "申请提交成功",
            requestId = demoRequest.Id
        };
    }
    
    /// <summary>
    /// GET /api/admin/demo-requests - 获取所有演示请求列表（管理员）
    /// </summary>
    [HttpGet("/admin/demo-requests")]
    public async Task<object> GetDemoRequests()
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
        
        // 获取所有演示请求，按创建时间倒序排列
        var demoRequests = await _demoRequestOperater.QueryAsync(
            "1=1 ORDER BY CreatedAt DESC",
            null);
        
        _logger.LogInformation("查询到 {Count} 条演示请求", demoRequests.Count());
        
        var result = demoRequests.Select(d => new
        {
            id = d.Id,
            name = d.Name,
            email = d.Email,
            phone = d.Phone,
            company = d.Company,
            requirements = d.Requirements,
            preferredDate = d.PreferredDate,
            preferredTime = d.PreferredTime,
            status = d.Status,
            scheduledAt = d.ScheduledAt,
            createdAt = d.CreatedAt,
            updatedAt = d.UpdatedAt
        }).ToArray();
        
        _logger.LogInformation("返回 {Count} 条演示请求数据", result.Length);
        
        return result;
    }
    
    /// <summary>
    /// PUT /api/admin/demo-requests/{id}/status - 更新演示请求状态（管理员）
    /// </summary>
    [HttpPut("/admin/demo-requests/{id}/status")]
    public async Task<object> UpdateDemoRequestStatus(int id, [FromBody] UpdateDemoRequestStatusRequest request)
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
        
        // 验证状态值
        var validStatuses = new[] { "Pending", "Scheduled", "Completed", "Cancelled" };
        if (!validStatuses.Contains(request.Status))
        {
            throw new ArgumentException($"无效的状态值，允许的值：{string.Join(", ", validStatuses)}");
        }
        
        // 获取演示请求
        var demoRequest = await _demoRequestOperater.GetByIdAsync(id);
        if (demoRequest == null)
        {
            throw new ArgumentException("演示请求不存在");
        }
        
        // 更新状态
        demoRequest.Status = request.Status;
        if (request.Status == "Scheduled" && request.ScheduledAt.HasValue)
        {
            demoRequest.ScheduledAt = request.ScheduledAt.Value;
        }
        demoRequest.UpdatedAt = DateTime.UtcNow;
        await _demoRequestOperater.UpdateAsync(demoRequest);
        
        _logger.LogInformation("管理员更新演示请求状态: DemoRequestId={Id}, Status={Status}, AccountId={AccountId}", 
            id, request.Status, _currentUser.AccountId.Value);
        
        return new
        {
            message = "状态更新成功",
            requestId = demoRequest.Id,
            status = demoRequest.Status
        };
    }
}

public class CreateDemoRequestRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string? Requirements { get; set; }
    public string? PreferredDate { get; set; }
    public string? PreferredTime { get; set; }
}

public class UpdateDemoRequestStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public DateTime? ScheduledAt { get; set; }
}

