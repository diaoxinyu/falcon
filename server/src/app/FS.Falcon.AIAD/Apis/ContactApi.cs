using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 联系表单 API
/// </summary>
[ApiRoute("/contacts")]
[PublicApi("/api/contacts")]
public class ContactApi : IWebApi
{
    private readonly IDbEntityOperater<Contact> _contactOperater;
    private readonly IDbEntityOperater<Account> _accountOperater;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<ContactApi> _logger;
    
    public ContactApi(
        IDbEntityOperater<Contact> contactOperater,
        IDbEntityOperater<Account> accountOperater,
        ICurrentUser currentUser,
        ILogger<ContactApi> logger)
    {
        _contactOperater = contactOperater;
        _accountOperater = accountOperater;
        _currentUser = currentUser;
        _logger = logger;
    }
    
    /// <summary>
    /// POST /api/contacts - 提交联系表单
    /// </summary>
    [HttpPost("")]
    public async Task<object> CreateContact([FromBody] CreateContactRequest request)
    {
        var contact = new Contact
        {
            Name = request.Name,
            Email = request.Email,
            Phone = request.Phone,
            Company = request.Company,
            Subject = request.Subject,
            Message = request.Message,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        
        await _contactOperater.InsertAsync(contact);
        
        _logger.LogInformation("收到联系表单提交: {Email}, 主题: {Subject}", request.Email, request.Subject);
        
        return new
        {
            message = "提交成功",
            contactId = contact.Id
        };
    }
    
    /// <summary>
    /// GET /api/admin/contacts - 获取所有联系人列表（管理员）
    /// </summary>
    [HttpGet("/admin/contacts")]
    public async Task<object> GetContacts()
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
        
        // 获取所有联系人，按创建时间倒序排列
        var contacts = await _contactOperater.QueryAsync(
            "1=1 ORDER BY CreatedAt DESC",
            null);
        
        var result = contacts.Select(c => new
        {
            id = c.Id,
            name = c.Name,
            email = c.Email,
            phone = c.Phone,
            company = c.Company,
            subject = c.Subject,
            message = c.Message,
            status = c.Status,
            createdAt = c.CreatedAt,
            updatedAt = c.UpdatedAt
        }).ToArray();
        
        return result;
    }
    
    /// <summary>
    /// PUT /api/admin/contacts/{id}/status - 更新联系人状态（管理员）
    /// </summary>
    [HttpPut("/admin/contacts/{id}/status")]
    public async Task<object> UpdateContactStatus(int id, [FromBody] UpdateContactStatusRequest request)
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
        var validStatuses = new[] { "Pending", "Replied", "Archived" };
        if (!validStatuses.Contains(request.Status))
        {
            throw new ArgumentException($"无效的状态值，允许的值：{string.Join(", ", validStatuses)}");
        }
        
        // 获取联系人
        var contact = await _contactOperater.GetByIdAsync(id);
        if (contact == null)
        {
            throw new ArgumentException("联系人不存在");
        }
        
        // 更新状态
        contact.Status = request.Status;
        contact.UpdatedAt = DateTime.UtcNow;
        await _contactOperater.UpdateAsync(contact);
        
        _logger.LogInformation("管理员更新联系人状态: ContactId={Id}, Status={Status}, AccountId={AccountId}", 
            id, request.Status, _currentUser.AccountId.Value);
        
        return new
        {
            message = "状态更新成功",
            contactId = contact.Id,
            status = contact.Status
        };
    }
}

public class CreateContactRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Company { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class UpdateContactStatusRequest
{
    public string Status { get; set; } = string.Empty;
}

