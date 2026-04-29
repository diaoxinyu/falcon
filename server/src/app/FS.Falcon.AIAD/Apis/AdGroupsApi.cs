using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Entities = FS.Falcon.AIAD.Entities;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 广告组 API（本地数据模型）
/// </summary>
[ApiRoute("/ad-groups")]
public class AdGroupsApi : IWebApi
{
    private readonly IDbEntityOperater<Entities.AdGroup> _adGroupOperater;
    private readonly IDatabaseService _db;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<AdGroupsApi> _logger;

    public AdGroupsApi(
        IDbEntityOperater<Entities.AdGroup> adGroupOperater,
        IDatabaseServiceFactory databaseServiceFactory,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        ILogger<AdGroupsApi> logger,
        Microsoft.Extensions.Options.IOptions<DatabaseOptions> databaseOptions)
    {
        _adGroupOperater = adGroupOperater;
        var dbOptions = databaseOptions.Value;
        _db = databaseServiceFactory.Create(dbOptions.DatabaseType, dbOptions.ConnectionString);
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _logger = logger;
    }

    /// <summary>
    /// GET /api/ad-groups - 获取广告组列表
    /// </summary>
    [HttpGet("")]
    public async Task<object> GetAdGroups([FromQuery] int? campaignId = null, [FromQuery] string? status = null)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        var conditions = new List<string>();
        var parameters = new Dictionary<string, object>();

        // 多租户过滤
        if (_currentTenant.TenantId.HasValue)
        {
            conditions.Add("TenantId = @TenantId");
            parameters["TenantId"] = _currentTenant.TenantId.Value;
        }
        else
        {
            conditions.Add("TenantId IS NULL");
        }

        if (campaignId.HasValue)
        {
            conditions.Add("CampaignId = @CampaignId");
            parameters["CampaignId"] = campaignId.Value;
        }

        // 默认排除 Deleted（除非明确查询）
        if (!string.IsNullOrEmpty(status) && status != "all")
        {
            conditions.Add("Status = @Status");
            parameters["Status"] = status;
        }
        else
        {
            conditions.Add("Status != @DeletedStatus");
            parameters["DeletedStatus"] = "Deleted";
        }

        var whereClause = conditions.Any() ? "WHERE " + string.Join(" AND ", conditions) : "";
        var sql = $@"SELECT * FROM AdGroups {whereClause} ORDER BY CreatedAt DESC";

        var groups = await _db.QueryAsync<Entities.AdGroup>(sql, parameters.Count > 0 ? parameters : null);

        var result = (groups ?? new List<Entities.AdGroup>()).Select(g => new
        {
            id = g.Id,
            campaignId = g.CampaignId,
            adGroupName = g.AdGroupName,
            bidAmount = g.BidAmount,
            bidType = g.BidType,
            bidStrategy = g.BidStrategy,
            targetCpa = g.TargetCpa,
            status = g.Status,
            config = string.IsNullOrEmpty(g.ConfigJson)
                ? null
                : JsonSerializer.Deserialize<Dictionary<string, object>>(g.ConfigJson),
            platformAdGroupId = g.PlatformAdGroupId,
            createdBy = g.CreatedBy,
            createdAt = g.CreatedAt,
            updatedAt = g.UpdatedAt
        }).ToList();

        return new
        {
            data = result,
            total = result.Count
        };
    }

    /// <summary>
    /// GET /api/ad-groups/{id} - 获取单个广告组
    /// </summary>
    [HttpGet("{id}")]
    public async Task<object> GetAdGroup(int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        var group = await _adGroupOperater.GetByIdAsync(id);
        if (group == null)
        {
            throw new ArgumentException($"广告组 ID {id} 不存在");
        }

        return new
        {
            id = group.Id,
            campaignId = group.CampaignId,
            adGroupName = group.AdGroupName,
            bidAmount = group.BidAmount,
            bidType = group.BidType,
            bidStrategy = group.BidStrategy,
            targetCpa = group.TargetCpa,
            status = group.Status,
            config = string.IsNullOrEmpty(group.ConfigJson)
                ? null
                : JsonSerializer.Deserialize<Dictionary<string, object>>(group.ConfigJson),
            platformAdGroupId = group.PlatformAdGroupId,
            createdBy = group.CreatedBy,
            createdAt = group.CreatedAt,
            updatedAt = group.UpdatedAt
        };
    }

    /// <summary>
    /// POST /api/ad-groups - 创建广告组
    /// </summary>
    [HttpPost("")]
    public async Task<object> CreateAdGroup([FromBody] CreateAdGroupRequest request)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        if (request.CampaignId <= 0)
        {
            throw new ArgumentException("广告系列ID不能为空");
        }

        if (string.IsNullOrWhiteSpace(request.AdGroupName))
        {
            throw new ArgumentException("广告组名称不能为空");
        }

        var group = new Entities.AdGroup
        {
            TenantId = _currentTenant.TenantId,
            CampaignId = request.CampaignId,
            AdGroupName = request.AdGroupName.Trim(),
            BidAmount = request.BidAmount,
            BidType = request.BidType,
            BidStrategy = request.BidStrategy,
            TargetCpa = request.TargetCpa,
            Status = "Draft",
            ConfigJson = request.Config != null ? JsonSerializer.Serialize(request.Config) : null,
            CreatedBy = _currentUser.AccountId.Value,
            CreatedAt = DateTime.UtcNow
        };

        var id = await _adGroupOperater.InsertAsync(group);

        _logger.LogInformation("创建广告组: Id={Id}, CampaignId={CampaignId}, AdGroupName={AdGroupName}",
            id, group.CampaignId, group.AdGroupName);

        return new { id, message = "广告组创建成功" };
    }

    /// <summary>
    /// PUT /api/ad-groups/{id} - 更新广告组
    /// </summary>
    [HttpPut("{id}")]
    public async Task<object> UpdateAdGroup(int id, [FromBody] UpdateAdGroupRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        var group = await _adGroupOperater.GetByIdAsync(id);
        if (group == null)
        {
            throw new ArgumentException($"广告组 ID {id} 不存在");
        }

        if (request.AdGroupName != null)
        {
            group.AdGroupName = request.AdGroupName.Trim();
        }

        if (request.BidAmount.HasValue)
        {
            group.BidAmount = request.BidAmount.Value;
        }

        if (request.BidType != null)
        {
            group.BidType = request.BidType;
        }

        if (request.BidStrategy != null)
        {
            group.BidStrategy = request.BidStrategy;
        }

        if (request.TargetCpa.HasValue)
        {
            group.TargetCpa = request.TargetCpa.Value;
        }

        if (!string.IsNullOrEmpty(request.Status))
        {
            group.Status = request.Status;
        }

        if (request.Config != null)
        {
            group.ConfigJson = JsonSerializer.Serialize(request.Config);
        }

        group.UpdatedAt = DateTime.UtcNow;

        await _adGroupOperater.UpdateAsync(group);

        _logger.LogInformation("更新广告组: Id={Id}", id);

        return new { message = "广告组更新成功" };
    }

    /// <summary>
    /// DELETE /api/ad-groups/{id} - 删除广告组（软删除）
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<object> DeleteAdGroup(int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        var group = await _adGroupOperater.GetByIdAsync(id);
        if (group == null)
        {
            throw new ArgumentException($"广告组 ID {id} 不存在");
        }

        group.Status = "Deleted";
        group.UpdatedAt = DateTime.UtcNow;

        await _adGroupOperater.UpdateAsync(group);

        _logger.LogInformation("删除广告组（软删除）: Id={Id}, CampaignId={CampaignId}", id, group.CampaignId);

        return new { message = "广告组删除成功" };
    }
}

public class CreateAdGroupRequest
{
    public int CampaignId { get; set; }
    public string? AdGroupName { get; set; }
    public decimal? BidAmount { get; set; }
    public string? BidType { get; set; }
    public string? BidStrategy { get; set; }
    public decimal? TargetCpa { get; set; }
    public Dictionary<string, object>? Config { get; set; }
}

public class UpdateAdGroupRequest
{
    public string? AdGroupName { get; set; }
    public decimal? BidAmount { get; set; }
    public string? BidType { get; set; }
    public string? BidStrategy { get; set; }
    public decimal? TargetCpa { get; set; }
    public string? Status { get; set; }
    public Dictionary<string, object>? Config { get; set; }
}

