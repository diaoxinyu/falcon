using FS.Falcon.Abstract.AdPlatform;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.EntityOperaters;
using FS.Falcon.AIAD.Models.ByteDance;
using FS.Falcon.AIAD.Models.ByteDance.Responses;
using FS.Falcon.AIAD.Services.AdPlatform;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.RegularExpressions;
using Entities = FS.Falcon.AIAD.Entities;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 广告系列API
/// </summary>
[ApiRoute("/campaigns")]
public class CampaignsApi : IWebApi
{
    private readonly IDbEntityOperater<Entities.AdCampaign> _campaignOperater;
    private readonly IDbEntityOperater<Entities.AdAccount> _adAccountOperater;
    private readonly IDbEntityOperater<Entities.AdPublishRecord> _publishRecordOperater;
    private readonly IDbEntityOperater<Entities.AdPlatformAuthorization> _authorizationOperater;
    private readonly IDbEntityOperater<Entities.Ad> _adOperater;
    private readonly IDatabaseService _db;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly AdPlatformManager _platformManager;
    private readonly ILogger<CampaignsApi> _logger;
    private readonly AdPlatformAuthService _authService;
    
    public CampaignsApi(
        IDbEntityOperater<Entities.AdCampaign> campaignOperater,
        IDbEntityOperater<Entities.AdAccount> adAccountOperater,
        IDbEntityOperater<Entities.AdPublishRecord> publishRecordOperater,
        IDbEntityOperater<Entities.AdPlatformAuthorization> authorizationOperater,
        IDbEntityOperater<Entities.Ad> adOperater,
        IDatabaseServiceFactory databaseServiceFactory,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        AdPlatformManager platformManager,
        ILogger<CampaignsApi> logger,
        AdPlatformAuthService authService,
        Microsoft.Extensions.Options.IOptions<DatabaseOptions> databaseOptions)
    {
        _campaignOperater = campaignOperater;
        _adAccountOperater = adAccountOperater;
        _publishRecordOperater = publishRecordOperater;
        _authorizationOperater = authorizationOperater;
        _adOperater = adOperater;
        var dbOptions = databaseOptions.Value;
        _db = databaseServiceFactory.Create(dbOptions.DatabaseType, dbOptions.ConnectionString);
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _platformManager = platformManager;
        _logger = logger;
        _authService = authService;
    }
    
    /// <summary>
    /// 从广告账户获取授权信息（从授权表获取）
    /// </summary>
    private async Task<AdPlatformAuth> GetAuthFromAccountAsync(Entities.AdAccount account)
    {
        return await _authService.GetAuthFromAccountAsync(account);
    }
    
    /// <summary>
    /// GET /api/campaigns - 获取广告系列列表
    /// </summary>
    [HttpGet("")]
    public async Task<object> GetCampaigns([FromQuery] int? adAccountId = null, [FromQuery] string? status = null)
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
        
        if (adAccountId.HasValue)
        {
            conditions.Add("AdAccountId = @AdAccountId");
            parameters["AdAccountId"] = adAccountId.Value;
        }
        
        if (!string.IsNullOrEmpty(status) && status != "all")
        {
            conditions.Add("Status = @Status");
            parameters["Status"] = status;
        }
        
        var whereClause = conditions.Any() ? "WHERE " + string.Join(" AND ", conditions) : "";
        var sql = $@"SELECT * FROM AdCampaigns {whereClause} ORDER BY CreatedAt DESC";
        
        var campaigns = await _db.QueryAsync<Entities.AdCampaign>(sql, parameters.Count > 0 ? parameters : null);
        
        // 获取每个系列的发布状态
        var result = new List<object>();
        foreach (var campaign in campaigns)
        {
            var publishRecords = await _publishRecordOperater.QueryAsync(
                "ItemType = @ItemType AND ItemId = @ItemId",
                new { ItemType = "Campaign", ItemId = campaign.Id });
            
            var publishStatuses = publishRecords.Select(pr => new
            {
                platformType = pr.PlatformType,
                platformItemId = pr.PlatformItemId,
                status = pr.Status,
                publishedAt = pr.PublishedAt,
                publishErrorMessage = pr.PublishErrorMessage
            }).ToList();
            
            result.Add(new
            {
                id = campaign.Id,
                adAccountId = campaign.AdAccountId,
                campaignName = campaign.CampaignName,
                campaignType = campaign.CampaignType,
                budget = campaign.Budget,
                budgetType = campaign.BudgetType,
                startDate = campaign.StartDate,
                endDate = campaign.EndDate,
                status = campaign.Status,
                isActive = campaign.IsActive,
                specialAdCategory = campaign.SpecialAdCategory,
                budgetOptimization = campaign.BudgetOptimization,
                spendingLimitType = campaign.SpendingLimitType,
                spendingLimit = campaign.SpendingLimit,
                spendingLimitCurrency = campaign.SpendingLimitCurrency,
                config = string.IsNullOrEmpty(campaign.ConfigJson) 
                    ? null 
                    : JsonSerializer.Deserialize<Dictionary<string, object>>(campaign.ConfigJson),
                publishStatuses = publishStatuses,
                createdBy = campaign.CreatedBy,
                createdAt = campaign.CreatedAt,
                updatedAt = campaign.UpdatedAt
            });
        }
        
        return new
        {
            data = result,
            total = result.Count
        };
    }
    
    /// <summary>
    /// GET /api/campaigns/{id} - 获取单个广告系列
    /// </summary>
    [HttpGet("{id}")]
    public async Task<object> GetCampaign(int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var campaign = await _campaignOperater.GetByIdAsync(id);
        if (campaign == null)
        {
            throw new ArgumentException($"广告系列 ID {id} 不存在");
        }
        
        // 获取发布状态
        var publishRecords = await _publishRecordOperater.QueryAsync(
            "ItemType = @ItemType AND ItemId = @ItemId",
            new { ItemType = "Campaign", ItemId = id });
        
        return new
        {
            id = campaign.Id,
            adAccountId = campaign.AdAccountId,
            campaignName = campaign.CampaignName,
            campaignType = campaign.CampaignType,
            budget = campaign.Budget,
            budgetType = campaign.BudgetType,
            startDate = campaign.StartDate,
            endDate = campaign.EndDate,
            status = campaign.Status,
            isActive = campaign.IsActive,
            specialAdCategory = campaign.SpecialAdCategory,
            budgetOptimization = campaign.BudgetOptimization,
            spendingLimitType = campaign.SpendingLimitType,
            spendingLimit = campaign.SpendingLimit,
            config = string.IsNullOrEmpty(campaign.ConfigJson) 
                ? null 
                : JsonSerializer.Deserialize<Dictionary<string, object>>(campaign.ConfigJson),
            publishStatuses = publishRecords.Select(pr => new
            {
                platformType = pr.PlatformType,
                platformItemId = pr.PlatformItemId,
                status = pr.Status,
                publishedAt = pr.PublishedAt,
                publishErrorMessage = pr.PublishErrorMessage,
                rejectReason = pr.RejectReason
            }).ToList(),
            createdBy = campaign.CreatedBy,
            createdAt = campaign.CreatedAt,
            updatedAt = campaign.UpdatedAt
        };
    }
    
    /// <summary>
    /// POST /api/campaigns - 创建广告系列
    /// </summary>
    [HttpPost("")]
    public async Task<object> CreateCampaign([FromBody] CreateCampaignRequest request)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        // 验证必填字段
        if (string.IsNullOrWhiteSpace(request.CampaignName))
        {
            throw new ArgumentException("广告系列名称不能为空");
        }
        
        Entities.AdAccount? adAccount = null;
        
        // 如果提供了广告账户ID，验证广告账户是否存在
        if (request.AdAccountId.HasValue)
        {
            adAccount = await _adAccountOperater.GetByIdAsync(request.AdAccountId.Value);
            if (adAccount == null)
            {
                throw new ArgumentException("广告账户不存在");
            }
        }
        
        // 如果选择同步到平台，必须提供广告账户
        if (request.SyncToPlatform == true)
        {
            if (!request.AdAccountId.HasValue)
            {
                throw new ArgumentException("同步到平台时，必须选择广告账户");
            }
            
            if (adAccount == null)
            {
                throw new ArgumentException("广告账户不存在");
            }
            
            if (string.IsNullOrEmpty(request.PlatformType))
            {
                throw new ArgumentException("同步到平台时，平台类型不能为空");
            }
            
            if (adAccount.PlatformType != request.PlatformType)
            {
                throw new ArgumentException($"广告账户的平台类型 ({adAccount.PlatformType}) 与请求的平台类型 ({request.PlatformType}) 不匹配");
            }
            
            // 验证广告账户是否有有效的授权信息
            // 优先检查授权表，如果没有则检查账户字段（兼容旧数据）
            var hasAuth = adAccount.AuthorizationId.HasValue || !string.IsNullOrEmpty(adAccount.AccessToken);
            if (!hasAuth)
            {
                throw new ArgumentException("广告账户未授权，无法同步到平台");
            }
        }
        
        // 创建本地广告系列记录
        var campaign = new Entities.AdCampaign
        {
            TenantId = _currentTenant.TenantId,
            AdAccountId = request.AdAccountId, // 可为空
            CampaignName = request.CampaignName ?? string.Empty,
            CampaignType = request.CampaignType ?? "NORMAL",
            Budget = request.Budget,
            BudgetType = request.BudgetType ?? "Daily",
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = "Draft",
            IsActive = request.IsActive ?? true,
            SpecialAdCategory = request.SpecialAdCategory,
            BudgetOptimization = request.BudgetOptimization ?? false,
            SpendingLimitType = request.SpendingLimitType ?? "unlimited",
            SpendingLimit = request.SpendingLimit,
            SpendingLimitCurrency = request.SpendingLimitCurrency,
            // 存储配置时，如果包含ByteDanceProjectConfig，需要确保正确序列化
            ConfigJson = request.Config != null ? JsonSerializer.Serialize(request.Config, new JsonSerializerOptions
            {
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                WriteIndented = false
            }) : null,
            CreatedBy = _currentUser.AccountId.Value,
            CreatedAt = DateTime.UtcNow
        };
        
        var id = await _campaignOperater.InsertAsync(campaign);
        
        string? platformCampaignId = null;
        bool syncSuccess = false;
        string? syncErrorMessage = null;
        
        // 如果选择同步到平台，立即创建到平台
        if (request.SyncToPlatform == true && !string.IsNullOrEmpty(request.PlatformType) && adAccount != null)
        {
            try
            {
                // 创建平台服务实例
                var platformService = _platformManager.Create(request.PlatformType);
                
                // 构建授权信息
                // 获取授权信息（优先从授权表获取）
                var auth = await GetAuthFromAccountAsync(adAccount);
                // 优先使用 AdvertiserId，如果没有则使用 PlatformAccountId（向后兼容）
                var advertiserId = !string.IsNullOrEmpty(adAccount.AdvertiserId) 
                    ? adAccount.AdvertiserId 
                    : adAccount.PlatformAccountId ?? "";
                
                auth.AdditionalParams = new Dictionary<string, string>
                {
                    ["advertiser_id"] = advertiserId,
                    ["account_id"] = advertiserId
                };
                
                // 构建创建请求
                var createRequest = new FS.Falcon.Abstract.AdPlatform.CreateCampaignRequest
                {
                    CampaignName = campaign.CampaignName,
                    CampaignType = campaign.CampaignType,
                    Budget = campaign.Budget,
                    BudgetType = campaign.BudgetType,
                    StartDate = campaign.StartDate,
                    EndDate = campaign.EndDate,
                    Config = request.Config
                };
                
                
                // 调用平台服务创建（带 token 刷新重试）
                var platformCampaign = await _authService.ExecuteWithTokenRefreshAsync(
                    async (auth) => await platformService.CreateCampaignAsync(
                        adAccount.PlatformAccountId,
                        createRequest,
                        auth),
                    auth,
                    adAccount,
                    platformService
                );
                
                platformCampaignId = platformCampaign.CampaignId;
                syncSuccess = true;
                
                // 创建发布记录
                var publishRecord = new Entities.AdPublishRecord
                {
                    TenantId = _currentTenant.TenantId,
                    ItemType = "Campaign",
                    ItemId = id,
                    AdAccountId = campaign.AdAccountId ?? 0, // 此时肯定有值
                    PlatformType = request.PlatformType,
                    PlatformItemId = platformCampaignId,
                    Status = "Published",
                    PublishedAt = DateTime.UtcNow,
                    PublishedBy = _currentUser.AccountId.Value,
                    CreatedAt = DateTime.UtcNow
                };
                await _publishRecordOperater.InsertAsync(publishRecord);
                
                // 更新系列状态为已发布
                campaign.Status = "Published";
                campaign.UpdatedAt = DateTime.UtcNow;
                await _campaignOperater.UpdateAsync(campaign);
                
                _logger.LogInformation("广告系列已同步到平台: CampaignId={CampaignId}, PlatformCampaignId={PlatformCampaignId}, PlatformType={PlatformType}",
                    id, platformCampaignId, request.PlatformType);
            }
            catch (Exception ex)
            {
                syncSuccess = false;
                syncErrorMessage = ex.Message;
                _logger.LogError(ex, "同步广告系列到平台失败: CampaignId={CampaignId}, PlatformType={PlatformType}",
                    id, request.PlatformType);
                
                // 即使同步失败，本地记录已创建，返回成功但提示同步失败
            }
        }
        
        _logger.LogInformation("创建广告系列: Id={Id}, CampaignName={CampaignName}, AdAccountId={AdAccountId}, SyncToPlatform={SyncToPlatform}, SyncSuccess={SyncSuccess}",
            id, campaign.CampaignName, request.AdAccountId, request.SyncToPlatform, syncSuccess);
        
        return new
        {
            id,
            message = syncSuccess
                ? "广告系列创建并同步到平台成功"
                : (request.SyncToPlatform == true
                    ? $"广告系列创建成功，但同步到平台失败: {syncErrorMessage}"
                    : "广告系列创建成功"),
            platformCampaignId = platformCampaignId,
            syncSuccess = syncSuccess,
            syncErrorMessage = syncErrorMessage
        };
    }
    
    /// <summary>
    /// PUT /api/campaigns/{id} - 更新广告系列
    /// </summary>
    [HttpPut("{id}")]
    public async Task<object> UpdateCampaign(int id, [FromBody] UpdateCampaignRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var campaign = await _campaignOperater.GetByIdAsync(id);
        if (campaign == null)
        {
            throw new ArgumentException($"广告系列 ID {id} 不存在");
        }
        
        if (!string.IsNullOrEmpty(request.CampaignName))
        {
            campaign.CampaignName = request.CampaignName;
        }
        
        if (!string.IsNullOrEmpty(request.Status))
        {
            campaign.Status = request.Status;
        }
        
        if (request.Budget.HasValue)
        {
            campaign.Budget = request.Budget;
        }
        
        if (!string.IsNullOrEmpty(request.BudgetType))
        {
            campaign.BudgetType = request.BudgetType;
        }
        
        if (request.StartDate.HasValue)
        {
            campaign.StartDate = request.StartDate;
        }
        
        if (request.EndDate.HasValue)
        {
            campaign.EndDate = request.EndDate;
        }
        
        if (request.IsActive.HasValue)
        {
            campaign.IsActive = request.IsActive.Value;
        }
        
        if (request.SpecialAdCategory != null)
        {
            campaign.SpecialAdCategory = request.SpecialAdCategory;
        }
        
        if (request.BudgetOptimization.HasValue)
        {
            campaign.BudgetOptimization = request.BudgetOptimization.Value;
        }
        
        if (request.SpendingLimitType != null)
        {
            campaign.SpendingLimitType = request.SpendingLimitType;
        }
        
        if (request.SpendingLimit.HasValue)
        {
            campaign.SpendingLimit = request.SpendingLimit;
        }
        
        if (request.SpendingLimitCurrency != null)
        {
            campaign.SpendingLimitCurrency = request.SpendingLimitCurrency;
        }
        
        if (request.Config != null)
        {
            campaign.ConfigJson = JsonSerializer.Serialize(request.Config);
        }
        
        campaign.UpdatedAt = DateTime.UtcNow;
        
        await _campaignOperater.UpdateAsync(campaign);
        
        _logger.LogInformation("更新广告系列: Id={Id}", id);
        
        return new { message = "广告系列更新成功" };
    }
    
    /// <summary>
    /// DELETE /api/campaigns/{id} - 删除广告系列
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<object> DeleteCampaign(int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var campaign = await _campaignOperater.GetByIdAsync(id);
        if (campaign == null)
        {
            throw new ArgumentException($"广告系列 ID {id} 不存在");
        }
        
        // 构建多租户过滤条件
        var tenantCondition = "";
        var tenantParams = new Dictionary<string, object>();
        if (_currentTenant.TenantId.HasValue)
        {
            tenantCondition = " AND TenantId = @TenantId";
            tenantParams["TenantId"] = _currentTenant.TenantId.Value;
        }
        else
        {
            tenantCondition = " AND TenantId IS NULL";
        }
        
        // 1. 先删除关联的广告（Ads）- 使用数据库服务直接查询和删除
        // 注意：如果表中没有 CampaignId 列，会捕获异常并跳过删除广告的步骤
        try
        {
            var adsParams = new Dictionary<string, object> { ["CampaignId"] = id };
            if (_currentTenant.TenantId.HasValue)
            {
                adsParams["TenantId"] = _currentTenant.TenantId.Value;
                var adsSql = "SELECT Id FROM Ads WHERE CampaignId = @CampaignId AND TenantId = @TenantId";
                var adIds = await _db.QueryAsync<int>(adsSql, adsParams);
                foreach (var adId in adIds)
                {
                    await _adOperater.DeleteAsync(adId);
                    _logger.LogInformation("删除广告: AdId={AdId}, CampaignId={CampaignId}", adId, id);
                }
            }
            else
            {
                var adsSql = "SELECT Id FROM Ads WHERE CampaignId = @CampaignId AND TenantId IS NULL";
                var adIds = await _db.QueryAsync<int>(adsSql, adsParams);
                foreach (var adId in adIds)
                {
                    await _adOperater.DeleteAsync(adId);
                    _logger.LogInformation("删除广告: AdId={AdId}, CampaignId={CampaignId}", adId, id);
                }
            }
        }
        catch (Exception ex) when (ex.Message.Contains("no such column: CampaignId", StringComparison.OrdinalIgnoreCase))
        {
            // 如果表中没有 CampaignId 列，记录警告并继续执行
            _logger.LogWarning("Ads 表中不存在 CampaignId 列，跳过删除关联广告的步骤。请执行迁移脚本添加该列。");
        }
        
        // 2. 先删除关联的广告组发布记录（AdPublishRecords 中引用 AdGroups 的记录）
        // 需要先查询出所有相关的 AdGroupId，然后删除对应的发布记录
        try
        {
            var adGroupsParams = new Dictionary<string, object> { ["CampaignId"] = id };
            if (_currentTenant.TenantId.HasValue)
            {
                adGroupsParams["TenantId"] = _currentTenant.TenantId.Value;
                // 查询所有相关的 AdGroupId
                var adGroupIds = await _db.QueryAsync<int>(
                    "SELECT Id FROM AdGroups WHERE CampaignId = @CampaignId AND TenantId = @TenantId", 
                    adGroupsParams);
                
                // 删除这些 AdGroups 的发布记录
                foreach (var adGroupId in adGroupIds)
                {
                    var adGroupPublishParams = new Dictionary<string, object> 
                    { 
                        ["ItemType"] = "AdGroup", 
                        ["ItemId"] = adGroupId 
                    };
                    adGroupPublishParams["TenantId"] = _currentTenant.TenantId.Value;
                    
                    var adGroupPublishRecordIds = await _db.QueryAsync<int>(
                        "SELECT Id FROM AdPublishRecords WHERE ItemType = @ItemType AND ItemId = @ItemId AND TenantId = @TenantId",
                        adGroupPublishParams);
                    
                    foreach (var recordId in adGroupPublishRecordIds)
                    {
                        await _publishRecordOperater.DeleteAsync(recordId);
                        _logger.LogInformation("删除广告组发布记录: RecordId={RecordId}, AdGroupId={AdGroupId}", recordId, adGroupId);
                    }
                }
            }
            else
            {
                // 查询所有相关的 AdGroupId
                var adGroupIds = await _db.QueryAsync<int>(
                    "SELECT Id FROM AdGroups WHERE CampaignId = @CampaignId AND TenantId IS NULL", 
                    adGroupsParams);
                
                // 删除这些 AdGroups 的发布记录
                foreach (var adGroupId in adGroupIds)
                {
                    var adGroupPublishParams = new Dictionary<string, object> 
                    { 
                        ["ItemType"] = "AdGroup", 
                        ["ItemId"] = adGroupId 
                    };
                    
                    var adGroupPublishRecordIds = await _db.QueryAsync<int>(
                        "SELECT Id FROM AdPublishRecords WHERE ItemType = @ItemType AND ItemId = @ItemId AND TenantId IS NULL",
                        adGroupPublishParams);
                    
                    foreach (var recordId in adGroupPublishRecordIds)
                    {
                        await _publishRecordOperater.DeleteAsync(recordId);
                        _logger.LogInformation("删除广告组发布记录: RecordId={RecordId}, AdGroupId={AdGroupId}", recordId, adGroupId);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "删除广告组发布记录时出错，继续执行: {Message}", ex.Message);
        }
        
        // 3. 删除关联的广告组（AdGroups）- 使用数据库服务直接删除
        // 注意：如果遇到外键约束错误，可能是 SQLite 外键约束检查导致，尝试禁用外键约束后删除
        try
        {
            var adGroupsParams2 = new Dictionary<string, object> { ["CampaignId"] = id };
            
            // 对于 SQLite，尝试先禁用外键约束，然后删除，再启用
            // 注意：由于 DatabaseService 每次操作都创建新连接，PRAGMA 可能不起作用
            // 所以使用 try-catch 来处理外键约束错误
            if (_currentTenant.TenantId.HasValue)
            {
                adGroupsParams2["TenantId"] = _currentTenant.TenantId.Value;
                await _db.ExecuteAsync($"DELETE FROM AdGroups WHERE CampaignId = @CampaignId AND TenantId = @TenantId", adGroupsParams2);
            }
            else
            {
                await _db.ExecuteAsync($"DELETE FROM AdGroups WHERE CampaignId = @CampaignId AND TenantId IS NULL", adGroupsParams2);
            }
            _logger.LogInformation("删除广告组: CampaignId={CampaignId}", id);
        }
        catch (Exception ex) when (ex.Message.Contains("FOREIGN KEY constraint failed", StringComparison.OrdinalIgnoreCase))
        {
            // 如果遇到外键约束错误，尝试逐条删除
            _logger.LogWarning(ex, "批量删除广告组时遇到外键约束错误，尝试逐条删除: CampaignId={CampaignId}", id);
            
            try
            {
                var adGroupsParams2 = new Dictionary<string, object> { ["CampaignId"] = id };
                List<int> adGroupIdsToDelete;
                
                if (_currentTenant.TenantId.HasValue)
                {
                    adGroupsParams2["TenantId"] = _currentTenant.TenantId.Value;
                    adGroupIdsToDelete = (await _db.QueryAsync<int>(
                        "SELECT Id FROM AdGroups WHERE CampaignId = @CampaignId AND TenantId = @TenantId", 
                        adGroupsParams2)).ToList();
                }
                else
                {
                    adGroupIdsToDelete = (await _db.QueryAsync<int>(
                        "SELECT Id FROM AdGroups WHERE CampaignId = @CampaignId AND TenantId IS NULL", 
                        adGroupsParams2)).ToList();
                }
                
                // 逐条删除
                foreach (var adGroupId in adGroupIdsToDelete)
                {
                    try
                    {
                        await _db.ExecuteAsync("DELETE FROM AdGroups WHERE Id = @Id", new { Id = adGroupId });
                        _logger.LogInformation("删除广告组: AdGroupId={AdGroupId}, CampaignId={CampaignId}", adGroupId, id);
                    }
                    catch (Exception ex2) when (ex2.Message.Contains("FOREIGN KEY constraint failed", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogWarning(ex2, "删除广告组失败（外键约束）: AdGroupId={AdGroupId}, CampaignId={CampaignId}，跳过", adGroupId, id);
                    }
                }
            }
            catch (Exception ex2)
            {
                _logger.LogWarning(ex2, "逐条删除广告组时出错，继续执行: {Message}", ex2.Message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "删除广告组时出错，继续执行: {Message}", ex.Message);
        }
        
        // 4. 删除关联的发布记录（AdPublishRecords 中引用 AdCampaigns 的记录）- 使用数据库服务直接查询和删除
        var publishRecordsParams = new Dictionary<string, object> 
        { 
            ["ItemType"] = "Campaign", 
            ["ItemId"] = id 
        };
        foreach (var kvp in tenantParams)
        {
            publishRecordsParams[kvp.Key] = kvp.Value;
        }
        
        string publishRecordsSql = $"SELECT Id FROM AdPublishRecords WHERE ItemType = @ItemType AND ItemId = @ItemId{tenantCondition}";
        var publishRecordIds = await _db.QueryAsync<int>(publishRecordsSql, publishRecordsParams);
        
        foreach (var recordId in publishRecordIds)
        {
            await _publishRecordOperater.DeleteAsync(recordId);
            _logger.LogInformation("删除广告系列发布记录: RecordId={RecordId}, CampaignId={CampaignId}", recordId, id);
        }
        
        // 4. 最后删除广告系列本身
        await _campaignOperater.DeleteAsync(id);
        
        _logger.LogInformation("删除广告系列: Id={Id}, CampaignName={CampaignName}", id, campaign.CampaignName);
        
        return new { message = "广告系列删除成功" };
    }
    
    /// <summary>
    /// POST /api/campaigns/{id}/publish - 发布广告系列到平台
    /// </summary>
    /// <summary>
    /// GET /api/campaigns/optimize-goals - 获取可用优化目标
    /// </summary>
    /// <summary>
    /// 获取可用优化目标（升级版 v3.0）
    /// GET /api/campaigns/optimize-goals
    /// 参考文档：https://open.oceanengine.com/labels/7/docs/1740944984250381
    /// </summary>
    [HttpGet("optimize-goals")]
    public async Task<object> GetOptimizeGoals(
        [FromQuery] int? adAccountId,
        [FromQuery] string? landingType,
        [FromQuery] string? adType,
        [FromQuery] string? assetType,  // 必填（新增）
        [FromQuery] string? deliveryMode,
        [FromQuery] string? marketingGoal,
        [FromQuery] string? appPromotionType,
        [FromQuery] long? assetId,
        [FromQuery] string? packageName,
        [FromQuery] string? appType,
        [FromQuery] string? multiAssetType,
        [FromQuery] long? quickAppId,
        [FromQuery] string? miniProgramId,
        [FromQuery] string? dpaAdtype,
        [FromQuery] string? microPromotionType,
        [FromQuery] long? microAppInstanceId,
        [FromQuery] string? deliveryType)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        if (!adAccountId.HasValue)
        {
            throw new ArgumentException("广告账户ID不能为空");
        }
        
        if (string.IsNullOrEmpty(landingType))
        {
            throw new ArgumentException("推广目的（landingType）不能为空");
        }
        
        if (string.IsNullOrEmpty(adType))
        {
            throw new ArgumentException("广告类型（adType）不能为空");
        }
        
        if (string.IsNullOrEmpty(assetType))
        {
            throw new ArgumentException("资产类型（assetType）不能为空");
        }
        
        var account = await _adAccountOperater.GetByIdAsync(adAccountId.Value);
        if (account == null)
        {
            throw new ArgumentException("广告账户不存在");
        }
        
        // 验证平台类型
        if (account.PlatformType != "ByteDanceAds")
        {
            throw new ArgumentException("此接口仅支持巨量引擎平台");
        }
        
        // 获取平台服务
        var platformService = _platformManager.Create(account.PlatformType);
        if (platformService is not ByteDanceAdsService byteDanceService)
        {
            throw new InvalidOperationException("无法获取巨量引擎服务实例");
        }
        
        // 获取授权信息
        var auth = await GetAuthFromAccountAsync(account);
        
        // 使用带 token 刷新的重试机制调用服务方法获取可用优化目标（升级版）
        var response = await _authService.ExecuteWithTokenRefreshAsync(
            async (currentAuth) => await byteDanceService.GetAvailableOptimizeGoalsAsync(
                account.PlatformAccountId,
                currentAuth,
                landingType,
                adType,
                assetType,
                deliveryMode,
                marketingGoal,
                appPromotionType,
                assetId,
                packageName,
                appType,
                multiAssetType,
                quickAppId,
                miniProgramId,
                dpaAdtype,
                microPromotionType,
                microAppInstanceId,
                deliveryType),
            auth,
            account,
            platformService);
        
        if (response.Code != 0)
        {
            _logger.LogError("获取可用优化目标失败 - Code: {Code}, Message: {Message}", response.Code, response.Message);
            throw new Exception($"获取可用优化目标失败: {response.Message}");
        }
        
        // 添加详细的调试日志
        _logger.LogInformation("获取优化目标响应 - Code: {Code}, Message: {Message}, Data是否为null: {IsDataNull}", 
            response.Code, response.Message ?? "无消息", response.Data == null);
        
        if (response.Data != null)
        {
            _logger.LogInformation("原始数据 - Goals数量: {GoalsCount}, AssetIds数量: {AssetIdsCount}", 
                response.Data.Goals?.Count ?? 0, response.Data.AssetIds?.Count ?? 0);
            
            if (response.Data.Goals != null && response.Data.Goals.Any())
            {
                var firstGoal = response.Data.Goals.First();
                _logger.LogInformation("第一个Goal示例 - ExternalAction: {ExternalAction}, OptimizationName: {OptimizationName}, DeepGoals数量: {DeepGoalsCount}",
                    firstGoal.ExternalAction ?? "null",
                    firstGoal.OptimizationName ?? "null",
                    firstGoal.DeepGoals?.Count ?? 0);
            }
            else
            {
                _logger.LogWarning("Goals列表为空或null");
            }
        }
        else
        {
            _logger.LogWarning("响应Data为null");
        }
        
        // 适配新的响应格式
        var goals = response.Data?.Goals ?? new List<OptimizeGoalItem>();
        
        _logger.LogInformation("处理后的goals数量: {GoalsCount}", goals.Count);
        
        // 提取优化目标和深度优化目标
        var externalActions = goals
            .Where(g => !string.IsNullOrEmpty(g.ExternalAction))
            .Select(g => new
            {
                value = g.ExternalAction,
                label = g.OptimizationName ?? g.ExternalAction,
                historyBack = g.HistoryBack,
                twentyFourHourBack = g.TwentyFourHourBack,
                valueType = g.ValueType,
                needAppForce = g.NeedAppForce,
                assetTypes = g.AssetTypes
            })
            .ToList();
        
        _logger.LogInformation("提取的externalActions数量: {Count}", externalActions.Count);
        
        var deepExternalActions = goals
            .Where(g => g.DeepGoals != null && g.DeepGoals.Any())
            .SelectMany(g => g.DeepGoals!)
            .Where(dg => !string.IsNullOrEmpty(dg.DeepExternalAction))
            .Select(dg => new
            {
                value = dg.DeepExternalAction,
                label = dg.OptimizationName ?? dg.DeepExternalAction,
                historyBack = dg.HistoryBack,
                twentyFourHourBack = dg.TwentyFourHourBack,
                assetTypes = dg.AssetTypes
            })
            .GroupBy(x => x.value)
            .Select(g => g.First())
            .ToList();
        
        _logger.LogInformation("提取的deepExternalActions数量: {Count}", deepExternalActions.Count);
        
        var result = new
        {
            externalActions = externalActions.Select(x => (object)x).ToList(),
            deepExternalActions = deepExternalActions.Select(x => (object)x).ToList(),
            assetIds = response.Data?.AssetIds ?? new List<long>()
        };
        
        _logger.LogInformation("最终返回结果 - externalActions: {ExtCount}, deepExternalActions: {DeepCount}, assetIds: {AssetIdsCount}",
            result.externalActions.Count, result.deepExternalActions.Count, result.assetIds.Count);
        
        return result;
    }
    
    [HttpPost("{id}/publish")]
    public async Task<object> PublishCampaign(int id, [FromBody] PublishCampaignRequest request)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var campaign = await _campaignOperater.GetByIdAsync(id);
        if (campaign == null)
        {
            throw new ArgumentException($"广告系列 ID {id} 不存在");
        }
        
        // 确定使用哪个广告账户
        int? adAccountIdToUse = null;
        
        // 如果请求中提供了广告账户ID，使用请求中的
        if (request.AdAccountId.HasValue)
        {
            adAccountIdToUse = request.AdAccountId.Value;
        }
        // 否则，如果广告系列已有关联的账户，使用已关联的
        else if (campaign.AdAccountId.HasValue)
        {
            adAccountIdToUse = campaign.AdAccountId.Value;
        }
        // 如果都没有，要求必须提供
        else
        {
            throw new ArgumentException("发布时必须选择广告账户。请在发布请求中提供 AdAccountId。");
        }
        
        var adAccount = await _adAccountOperater.GetByIdAsync(adAccountIdToUse.Value);
        if (adAccount == null)
        {
            throw new ArgumentException("广告账户不存在");
        }
        
        // 验证平台类型
        if (adAccount.PlatformType != request.PlatformType)
        {
            throw new ArgumentException($"广告账户的平台类型 ({adAccount.PlatformType}) 与请求的平台类型 ({request.PlatformType}) 不匹配");
        }
        
        // 如果发布时选择了新的广告账户，更新广告系列的关联
        if (request.AdAccountId.HasValue && campaign.AdAccountId != request.AdAccountId.Value)
        {
            var oldAdAccountId = campaign.AdAccountId;
            campaign.AdAccountId = request.AdAccountId.Value;
            campaign.UpdatedAt = DateTime.UtcNow;
            await _campaignOperater.UpdateAsync(campaign);
            _logger.LogInformation("更新广告系列关联的广告账户: CampaignId={CampaignId}, OldAdAccountId={OldAdAccountId}, NewAdAccountId={NewAdAccountId}",
                id, oldAdAccountId, request.AdAccountId.Value);
        }
        
        // 创建平台服务实例
        var platformService = _platformManager.Create(request.PlatformType);
        
        // 构建授权信息
        // 获取授权信息（优先从授权表获取）
        var auth = await GetAuthFromAccountAsync(adAccount);
        
        // 优先使用 AdvertiserId，如果没有则使用 PlatformAccountId（向后兼容）
        var advertiserId = !string.IsNullOrEmpty(adAccount.AdvertiserId) 
            ? adAccount.AdvertiserId 
            : adAccount.PlatformAccountId ?? "";
        
        auth.AdditionalParams = new Dictionary<string, string>
        {
            ["advertiser_id"] = advertiserId,
            ["account_id"] = advertiserId
        };
        
        // 检查是否已经发布过（是否有发布记录）
        var existingRecord = await _publishRecordOperater.QueryFirstOrDefaultAsync(
            "ItemType = @ItemType AND ItemId = @ItemId AND PlatformType = @PlatformType",
            new { ItemType = "Campaign", ItemId = id, PlatformType = request.PlatformType });
        
        string platformCampaignId;
        PublishResult publishResult;
        
        // 如果是第一次发布，需要先创建到平台
        if (existingRecord == null || string.IsNullOrEmpty(existingRecord.PlatformItemId))
        {
            // 构建创建请求
            // 如果ConfigJson中包含ByteDanceProjectConfig，需要正确传递
            Dictionary<string, object>? configDict = null;
            if (!string.IsNullOrEmpty(campaign.ConfigJson))
            {
                try
                {
                    configDict = JsonSerializer.Deserialize<Dictionary<string, object>>(campaign.ConfigJson);
                    _logger.LogInformation("从 ConfigJson 反序列化配置: CampaignId={CampaignId}, ConfigJson={ConfigJson}", id, campaign.ConfigJson);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "反序列化 ConfigJson 失败，尝试作为字符串处理: CampaignId={CampaignId}, ConfigJson={ConfigJson}", id, campaign.ConfigJson);
                    // 如果反序列化失败，尝试作为字符串处理
                    configDict = new Dictionary<string, object>
                    {
                        ["ByteDanceProjectConfig"] = campaign.ConfigJson
                    };
                }
            }
            else
            {
                _logger.LogWarning("广告系列 ConfigJson 为空: CampaignId={CampaignId}", id);
            }
            
            // 验证配置是否包含必填字段（针对巨量引擎平台）
            if (request.PlatformType == "ByteDance" && configDict != null)
            {
                if (configDict.TryGetValue("ByteDanceProjectConfig", out var configObj))
                {
                    // 尝试反序列化配置以验证必填字段
                    try
                    {
                        // 创建专门的反序列化选项，确保正确映射JsonPropertyName特性
                        var deserializeOptions = new JsonSerializerOptions
                        {
                            PropertyNamingPolicy = null, // 不使用命名策略，尊重JsonPropertyName特性
                            PropertyNameCaseInsensitive = true, // 忽略大小写，提高兼容性
                            ReadCommentHandling = JsonCommentHandling.Skip,
                            AllowTrailingCommas = true
                        };
                        
                        ByteDanceProjectConfig? byteDanceConfig = null;
                        if (configObj is JsonElement jsonElement)
                        {
                            var jsonText = jsonElement.GetRawText();
                            _logger.LogInformation("从 JsonElement 反序列化 ByteDanceProjectConfig: CampaignId={CampaignId}, JsonText={JsonText}", id, jsonText);
                            byteDanceConfig = JsonSerializer.Deserialize<ByteDanceProjectConfig>(jsonElement, deserializeOptions);
                            
                            // 如果直接反序列化失败，可能是驼峰命名问题，尝试转换后反序列化
                            if (byteDanceConfig == null || (string.IsNullOrEmpty(byteDanceConfig.LandingType) && string.IsNullOrEmpty(byteDanceConfig.MarketingGoal) && string.IsNullOrEmpty(byteDanceConfig.AdType)))
                            {
                                _logger.LogWarning("直接反序列化JsonElement失败，尝试转换驼峰命名为蛇形命名后反序列化: CampaignId={CampaignId}, JsonText={JsonText}", id, jsonText);
                                var convertedJson = ConvertCamelCaseToSnakeCase(jsonText);
                                byteDanceConfig = JsonSerializer.Deserialize<ByteDanceProjectConfig>(convertedJson, deserializeOptions);
                            }
                        }
                        else if (configObj is string configJson)
                        {
                            _logger.LogInformation("从字符串反序列化 ByteDanceProjectConfig: CampaignId={CampaignId}, ConfigJson={ConfigJson}", id, configJson);
                            byteDanceConfig = JsonSerializer.Deserialize<ByteDanceProjectConfig>(configJson, deserializeOptions);
                            
                            // 如果反序列化失败，尝试转换驼峰命名
                            if (byteDanceConfig == null || (string.IsNullOrEmpty(byteDanceConfig.LandingType) && string.IsNullOrEmpty(byteDanceConfig.MarketingGoal) && string.IsNullOrEmpty(byteDanceConfig.AdType)))
                            {
                                _logger.LogWarning("从字符串反序列化失败，尝试转换驼峰命名为蛇形命名: CampaignId={CampaignId}, ConfigJson={ConfigJson}", id, configJson);
                                var convertedJson = ConvertCamelCaseToSnakeCase(configJson);
                                byteDanceConfig = JsonSerializer.Deserialize<ByteDanceProjectConfig>(convertedJson, deserializeOptions);
                            }
                        }
                        else
                        {
                            var serialized = JsonSerializer.Serialize(configObj);
                            _logger.LogInformation("从对象序列化后反序列化 ByteDanceProjectConfig: CampaignId={CampaignId}, Serialized={Serialized}", id, serialized);
                            byteDanceConfig = JsonSerializer.Deserialize<ByteDanceProjectConfig>(serialized, deserializeOptions);
                            
                            // 如果反序列化失败，尝试转换驼峰命名
                            if (byteDanceConfig == null || (string.IsNullOrEmpty(byteDanceConfig.LandingType) && string.IsNullOrEmpty(byteDanceConfig.MarketingGoal) && string.IsNullOrEmpty(byteDanceConfig.AdType)))
                            {
                                _logger.LogWarning("从对象序列化后反序列化失败，尝试转换驼峰命名为蛇形命名: CampaignId={CampaignId}, Serialized={Serialized}", id, serialized);
                                var convertedJson = ConvertCamelCaseToSnakeCase(serialized);
                                byteDanceConfig = JsonSerializer.Deserialize<ByteDanceProjectConfig>(convertedJson, deserializeOptions);
                            }
                        }
                        
                        // 检查必填字段
                        if (byteDanceConfig != null)
                        {
                            _logger.LogInformation("反序列化后的配置: CampaignId={CampaignId}, LandingType={LandingType}, MarketingGoal={MarketingGoal}, AdType={AdType}", 
                                id, byteDanceConfig.LandingType, byteDanceConfig.MarketingGoal, byteDanceConfig.AdType);
                            
                            var missingFields = new List<string>();
                            if (string.IsNullOrEmpty(byteDanceConfig.LandingType))
                                missingFields.Add("landing_type（推广目的）");
                            if (string.IsNullOrEmpty(byteDanceConfig.MarketingGoal))
                                missingFields.Add("marketing_goal（营销场景）");
                            if (string.IsNullOrEmpty(byteDanceConfig.AdType))
                                missingFields.Add("ad_type（广告类型）");
                            
                            if (missingFields.Count > 0)
                            {
                                throw new ArgumentException($"广告系列配置缺少必填参数：{string.Join("、", missingFields)}。请先完善广告系列配置后再发布。");
                            }
                            
                            // 确保配置正确传递：重新序列化并放入 configDict，确保格式正确
                            var configJsonString = JsonSerializer.Serialize(byteDanceConfig);
                            configDict["ByteDanceProjectConfig"] = JsonSerializer.Deserialize<JsonElement>(configJsonString);
                            _logger.LogInformation("重新序列化配置以确保格式正确: CampaignId={CampaignId}", id);
                        }
                        else
                        {
                            _logger.LogWarning("反序列化后的配置为 null: CampaignId={CampaignId}", id);
                        }
                    }
                    catch (ArgumentException)
                    {
                        // 重新抛出验证异常
                        throw;
                    }
                    catch (Exception ex)
                    {
                        // 其他反序列化错误，记录日志但继续执行（让后续验证处理）
                        _logger.LogWarning(ex, "反序列化 ByteDanceProjectConfig 时出错，将在后续验证中处理: CampaignId={CampaignId}", id);
                    }
                }
                else
                {
                    _logger.LogWarning("配置字典中缺少 ByteDanceProjectConfig: CampaignId={CampaignId}, ConfigDictKeys={Keys}", 
                        id, string.Join(", ", configDict.Keys));
                    throw new ArgumentException("广告系列配置缺少 ByteDanceProjectConfig。请先完善广告系列配置后再发布。");
                }
            }
            else if (request.PlatformType == "ByteDance" && configDict == null)
            {
                _logger.LogWarning("巨量引擎平台但配置字典为 null: CampaignId={CampaignId}", id);
                throw new ArgumentException("广告系列配置为空。请先完善广告系列配置（包括推广目的、营销场景、广告类型等必填参数）后再发布。");
            }
            
            _logger.LogInformation("构建创建请求: CampaignId={CampaignId}, HasConfig={HasConfig}, ConfigKeys={ConfigKeys}", 
                id, configDict != null, configDict != null ? string.Join(", ", configDict.Keys) : "null");
            
            var createRequest = new FS.Falcon.Abstract.AdPlatform.CreateCampaignRequest
            {
                CampaignName = campaign.CampaignName,
                CampaignType = campaign.CampaignType,
                Budget = campaign.Budget,
                BudgetType = campaign.BudgetType,
                StartDate = campaign.StartDate,
                EndDate = campaign.EndDate,
                Config = configDict
            };
            
            // 先创建到平台（带 token 刷新重试）
            var platformCampaign = await _authService.ExecuteWithTokenRefreshAsync(
                async (auth) => await platformService.CreateCampaignAsync(
                    adAccount.PlatformAccountId,
                    createRequest,
                    auth),
                auth,
                adAccount,
                platformService
            );
            
            platformCampaignId = platformCampaign.CampaignId;
            
            // 创建成功后，直接启用（发布）（带 token 刷新重试）
            publishResult = await _authService.ExecuteWithTokenRefreshAsync(
                async (auth) => await platformService.PublishCampaignAsync(platformCampaignId, auth),
                auth,
                adAccount,
                platformService
            );
            
            _logger.LogInformation("首次发布广告系列，已创建到平台: CampaignId={CampaignId}, PlatformCampaignId={PlatformCampaignId}",
                id, platformCampaignId);
        }
        else
        {
            // 如果已经发布过，直接启用（带 token 刷新重试）
            platformCampaignId = existingRecord.PlatformItemId;
            publishResult = await _authService.ExecuteWithTokenRefreshAsync(
                async (auth) => await platformService.PublishCampaignAsync(platformCampaignId, auth),
                auth,
                adAccount,
                platformService
            );
            
            _logger.LogInformation("重新发布广告系列: CampaignId={CampaignId}, PlatformCampaignId={PlatformCampaignId}",
                id, platformCampaignId);
        }
        
        // 更新或创建发布记录
        if (existingRecord == null)
        {
            existingRecord = new Entities.AdPublishRecord
            {
                TenantId = _currentTenant.TenantId,
                ItemType = "Campaign",
                ItemId = id,
                AdAccountId = adAccountIdToUse.Value, // 使用确定的广告账户ID
                PlatformType = request.PlatformType,
                PlatformItemId = publishResult.PlatformItemId ?? platformCampaignId,
                Status = publishResult.Success ? "Published" : "Failed",
                PublishedAt = publishResult.Success ? DateTime.UtcNow : null,
                PublishErrorMessage = publishResult.Success ? null : publishResult.Message,
                PublishedBy = _currentUser.AccountId.Value,
                CreatedAt = DateTime.UtcNow
            };
            await _publishRecordOperater.InsertAsync(existingRecord);
        }
        else
        {
            existingRecord.PlatformItemId = publishResult.PlatformItemId ?? existingRecord.PlatformItemId;
            existingRecord.Status = publishResult.Success ? "Published" : "Failed";
            existingRecord.PublishedAt = publishResult.Success ? DateTime.UtcNow : existingRecord.PublishedAt;
            existingRecord.PublishErrorMessage = publishResult.Success ? null : publishResult.Message;
            existingRecord.UpdatedAt = DateTime.UtcNow;
            await _publishRecordOperater.UpdateAsync(existingRecord);
        }
        
        // 更新系列状态
        if (publishResult.Success && campaign.Status == "Draft")
        {
            campaign.Status = "Published";
            campaign.UpdatedAt = DateTime.UtcNow;
            await _campaignOperater.UpdateAsync(campaign);
        }
        
        _logger.LogInformation("发布广告系列: CampaignId={CampaignId}, PlatformType={PlatformType}, Success={Success}", 
            id, request.PlatformType, publishResult.Success);
        
        return new
        {
            success = publishResult.Success,
            message = publishResult.Message,
            platformItemId = publishResult.PlatformItemId,
            publishRecordId = existingRecord.Id
        };
    }
    
    /// <summary>
    /// 将JSON字符串中的驼峰命名属性转换为蛇形命名
    /// 例如：landingType -> landing_type, appPromotionType -> app_promotion_type
    /// </summary>
    private static string ConvertCamelCaseToSnakeCase(string json)
    {
        if (string.IsNullOrEmpty(json))
            return json;
        
        // 使用正则表达式匹配JSON属性名（在引号内的驼峰命名）
        // 匹配模式：\"([a-z][a-zA-Z0-9]*)\":  匹配 "propertyName": 格式
        return Regex.Replace(json, @"""([a-z][a-zA-Z0-9]*)""\s*:", match =>
        {
            var camelCaseName = match.Groups[1].Value;
            // 将驼峰命名转换为蛇形命名
            var snakeCaseName = Regex.Replace(camelCaseName, @"([a-z0-9])([A-Z])", "$1_$2").ToLower();
            return $"\"{snakeCaseName}\":";
        }, RegexOptions.Compiled);
    }
}

/// <summary>
/// 创建广告系列请求
/// </summary>
public class CreateCampaignRequest
{
    /// <summary>
    /// 广告账户ID（可选：创建时可以不选择，但发布时必须关联）
    /// </summary>
    public int? AdAccountId { get; set; }
    public string? CampaignName { get; set; }
    public string? CampaignType { get; set; }
    public decimal? Budget { get; set; }
    public string? BudgetType { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Dictionary<string, object>? Config { get; set; }
    
    /// <summary>
    /// 是否立即同步到平台（可选，默认为false）
    /// </summary>
    public bool? SyncToPlatform { get; set; }
    
    /// <summary>
    /// 平台类型（当SyncToPlatform为true时必需）
    /// </summary>
    public string? PlatformType { get; set; }
    
    /// <summary>
    /// 广告系列状态（启用/禁用）
    /// </summary>
    public bool? IsActive { get; set; }
    
    /// <summary>
    /// 特殊广告类别（NONE: 无, EMPLOYMENT: 招聘, HOUSING: 住房, CREDIT: 信贷）
    /// </summary>
    public string? SpecialAdCategory { get; set; }
    
    /// <summary>
    /// 赋能型广告系列预算优化（CBO）
    /// </summary>
    public bool? BudgetOptimization { get; set; }
    
    /// <summary>
    /// 花费限额类型（unlimited: 不限, custom: 自定义）
    /// </summary>
    public string? SpendingLimitType { get; set; }
    
    /// <summary>
    /// 花费限额金额（当SpendingLimitType为custom时使用）
    /// </summary>
    public decimal? SpendingLimit { get; set; }
    
    /// <summary>
    /// 花费限额货币单位（如：CNY, USD, EUR等）
    /// </summary>
    public string? SpendingLimitCurrency { get; set; }
}

/// <summary>
/// 更新广告系列请求
/// </summary>
public class UpdateCampaignRequest
{
    public string? CampaignName { get; set; }
    public string? Status { get; set; }
    public decimal? Budget { get; set; }
    public string? BudgetType { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Dictionary<string, object>? Config { get; set; }
    
    /// <summary>
    /// 广告系列状态（启用/禁用）
    /// </summary>
    public bool? IsActive { get; set; }
    
    /// <summary>
    /// 特殊广告类别（NONE: 无, EMPLOYMENT: 招聘, HOUSING: 住房, CREDIT: 信贷）
    /// </summary>
    public string? SpecialAdCategory { get; set; }
    
    /// <summary>
    /// 赋能型广告系列预算优化（CBO）
    /// </summary>
    public bool? BudgetOptimization { get; set; }
    
    /// <summary>
    /// 花费限额类型（unlimited: 不限, custom: 自定义）
    /// </summary>
    public string? SpendingLimitType { get; set; }
    
    /// <summary>
    /// 花费限额金额（当SpendingLimitType为custom时使用）
    /// </summary>
    public decimal? SpendingLimit { get; set; }
    
    /// <summary>
    /// 花费限额货币单位（如：CNY, USD, EUR等）
    /// </summary>
    public string? SpendingLimitCurrency { get; set; }
}

/// <summary>
/// 发布广告系列请求
/// </summary>
public class PublishCampaignRequest
{
    public string PlatformType { get; set; } = string.Empty; // ByteDanceAds等
    
    /// <summary>
    /// 广告账户ID（可选：如果提供，将使用此账户发布并更新广告系列的关联；如果不提供，将使用广告系列已关联的账户）
    /// </summary>
    public int? AdAccountId { get; set; }
}

