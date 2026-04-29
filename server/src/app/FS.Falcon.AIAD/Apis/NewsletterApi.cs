using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.AIAD.Entities;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 邮件订阅 API
/// </summary>
[ApiRoute("/newsletter")]
[PublicApi("/api/newsletter")]
public class NewsletterApi : IWebApi
{
    private readonly IDbEntityOperater<NewsletterSubscriber> _subscriberOperater;
    private readonly ILogger<NewsletterApi> _logger;
    
    public NewsletterApi(
        IDbEntityOperater<NewsletterSubscriber> subscriberOperater,
        ILogger<NewsletterApi> logger)
    {
        _subscriberOperater = subscriberOperater;
        _logger = logger;
    }
    
    /// <summary>
    /// POST /api/newsletter/subscribe - 订阅邮件
    /// </summary>
    [HttpPost("subscribe")]
    public async Task<object> Subscribe([FromBody] SubscribeRequest request)
    {
        // 检查是否已经订阅
        var existing = await _subscriberOperater.QueryFirstOrDefaultAsync(
            "Email = @Email AND Status = 'Active'",
            new { Email = request.Email });
        
        if (existing != null)
        {
            return new
            {
                message = "该邮箱已经订阅"
            };
        }
        
        // 如果之前取消过订阅，更新状态
        var unsubscribed = await _subscriberOperater.QueryFirstOrDefaultAsync(
            "Email = @Email",
            new { Email = request.Email });
        
        if (unsubscribed != null)
        {
            unsubscribed.Status = "Active";
            unsubscribed.UnsubscribedAt = null;
            await _subscriberOperater.UpdateAsync(unsubscribed);
            
            _logger.LogInformation("重新订阅邮件: {Email}", request.Email);
            
            return new
            {
                message = "重新订阅成功"
            };
        }
        
        // 创建新订阅
        var subscriber = new NewsletterSubscriber
        {
            Email = request.Email,
            Name = request.Name,
            Status = "Active",
            CreatedAt = DateTime.UtcNow
        };
        
        await _subscriberOperater.InsertAsync(subscriber);
        
        _logger.LogInformation("新邮件订阅: {Email}", request.Email);
        
        return new
        {
            message = "订阅成功"
        };
    }
}

public class SubscribeRequest
{
    public string Email { get; set; } = string.Empty;
    public string? Name { get; set; }
}

