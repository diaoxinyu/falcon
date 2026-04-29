using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.AIAD.Entities;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 客户评价 API
/// </summary>
[ApiRoute("/testimonials")]
[PublicApi("/api/testimonials")]
public class TestimonialsApi : IWebApi
{
    private readonly IDbEntityOperater<Testimonial> _testimonialOperater;
    private readonly ILogger<TestimonialsApi> _logger;
    
    public TestimonialsApi(
        IDbEntityOperater<Testimonial> testimonialOperater,
        ILogger<TestimonialsApi> logger)
    {
        _testimonialOperater = testimonialOperater;
        _logger = logger;
    }
    
    /// <summary>
    /// GET /api/testimonials - 获取客户评价列表
    /// </summary>
    [HttpGet("")]
    public async Task<object> GetTestimonials()
    {
        var testimonials = await _testimonialOperater.QueryAsync(
            "IsPublished = @IsPublished ORDER BY DisplayOrder ASC, CreatedAt DESC",
            new { IsPublished = true });
        
        return testimonials.Select(t => new
        {
            id = t.Id,
            author = t.Author,
            company = t.Company,
            position = t.Position,
            content = t.Content,
            rating = t.Rating,
            avatar = t.Avatar
        }).ToList();
    }
}

