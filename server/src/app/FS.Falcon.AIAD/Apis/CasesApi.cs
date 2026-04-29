using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.AIAD.Entities;
using Microsoft.Extensions.Logging;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 成功案例 API
/// </summary>
[ApiRoute("/cases")]
[PublicApi("/api/cases")]
public class CasesApi : IWebApi
{
    private readonly IDbEntityOperater<CaseStudy> _caseStudyOperater;
    private readonly ILogger<CasesApi> _logger;
    
    public CasesApi(
        IDbEntityOperater<CaseStudy> caseStudyOperater,
        ILogger<CasesApi> logger)
    {
        _caseStudyOperater = caseStudyOperater;
        _logger = logger;
    }
    
    /// <summary>
    /// GET /api/cases - 获取成功案例列表
    /// </summary>
    [HttpGet("")]
    public async Task<object> GetCaseStudies()
    {
        var cases = await _caseStudyOperater.QueryAsync(
            "IsPublished = @IsPublished ORDER BY DisplayOrder ASC, CreatedAt DESC",
            new { IsPublished = true });
        
        return cases.Select(c => new
        {
            id = c.Id,
            title = c.Title,
            company = c.Company,
            industry = c.Industry,
            challenge = c.Challenge,
            solution = c.Solution,
            results = c.Results,
            logo = c.Logo
        }).ToList();
    }
}

