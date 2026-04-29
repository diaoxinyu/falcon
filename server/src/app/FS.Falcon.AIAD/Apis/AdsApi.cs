using FS.Falcon.Abstract.AdPlatform;
using FS.Falcon.Abstract.AI;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.EntityOperaters;
using FS.Falcon.AIAD.Services.AI;
using FS.Falcon.AIAD.Services.AdPlatform;
using Microsoft.Extensions.Logging;
using EmbedIO;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Entities = FS.Falcon.AIAD.Entities;
using System.Collections;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 广告API
/// </summary>
[ApiRoute("/ads")]
public class AdsApi : IWebApi
{
    private readonly IDbEntityOperater<Entities.Ad> _adOperater;
    private readonly IDbEntityOperater<Entities.AdCampaign> _campaignOperater;
    private readonly IDbEntityOperater<Entities.AdAccount> _adAccountOperater;
    private readonly IDbEntityOperater<Entities.AdPublishRecord> _publishRecordOperater;
    private readonly IDbEntityOperater<Entities.AdPublishParams> _publishParamsOperater;
    private readonly IDbEntityOperater<Entities.AdPlatformAuthorization> _authorizationOperater;
    private readonly IDbEntityOperater<Entities.AdAttributionAiSuggestion> _attributionAiSuggestionOperater;
    private readonly IDbEntityOperater<Entities.ResourceItem> _resourceItemOperater;
    private readonly IDatabaseService _db;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly AdPlatformManager _platformManager;
    private readonly ILogger<AdsApi> _logger;
    private readonly AdPlatformAuthService _authService;
    private readonly AIManager _aiManager;

    private static string TruncateForLog(string? text, int maxChars)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        if (maxChars <= 0) return string.Empty;
        if (text.Length <= maxChars) return text;
        return text.Substring(0, maxChars) + $" ...[truncated, total={text.Length}]";
    }
    
    public AdsApi(
        IDbEntityOperater<Entities.Ad> adOperater,
        IDbEntityOperater<Entities.AdCampaign> campaignOperater,
        IDbEntityOperater<Entities.AdAccount> adAccountOperater,
        IDbEntityOperater<Entities.AdPublishRecord> publishRecordOperater,
        IDbEntityOperater<Entities.AdPublishParams> publishParamsOperater,
        IDbEntityOperater<Entities.AdPlatformAuthorization> authorizationOperater,
        IDbEntityOperater<Entities.AdAttributionAiSuggestion> attributionAiSuggestionOperater,
        IDbEntityOperater<Entities.ResourceItem> resourceItemOperater,
        IDatabaseServiceFactory databaseServiceFactory,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        AdPlatformManager platformManager,
        ILogger<AdsApi> logger,
        AdPlatformAuthService authService,
        AIManager aiManager,
        Microsoft.Extensions.Options.IOptions<DatabaseOptions> databaseOptions)
    {
        _adOperater = adOperater;
        _campaignOperater = campaignOperater;
        _adAccountOperater = adAccountOperater;
        _publishRecordOperater = publishRecordOperater;
        _publishParamsOperater = publishParamsOperater;
        _authorizationOperater = authorizationOperater;
        _attributionAiSuggestionOperater = attributionAiSuggestionOperater;
        _resourceItemOperater = resourceItemOperater;
        var dbOptions = databaseOptions.Value;
        _db = databaseServiceFactory.Create(dbOptions.DatabaseType, dbOptions.ConnectionString);
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _platformManager = platformManager;
        _logger = logger;
        _authService = authService;
        _aiManager = aiManager;
    }
    
    /// <summary>
    /// 从广告账户获取授权信息（从授权表获取）
    /// </summary>
    private async Task<AdPlatformAuth> GetAuthFromAccountAsync(Entities.AdAccount account)
    {
        return await _authService.GetAuthFromAccountAsync(account);
    }
    
    /// <summary>
    /// GET /api/ads - 获取广告列表
    /// </summary>
    [HttpGet("")]
    public async Task<object> GetAds([FromQuery] string? status = null, [FromQuery] int? campaignId = null, [FromQuery] int? adGroupId = null)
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
        
        // 默认排除已删除的记录（除非明确查询已删除状态）
        if (!string.IsNullOrEmpty(status) && status != "all")
        {
            conditions.Add("Status = @Status");
            parameters["Status"] = status;
        }
        else
        {
            // 当status为null或"all"时，排除已删除的记录
            conditions.Add("Status != @DeletedStatus");
            parameters["DeletedStatus"] = "Deleted";
        }

        // 可选：按本地 CampaignId / AdGroupId 过滤
        if (campaignId.HasValue)
        {
            conditions.Add("CampaignId = @CampaignId");
            parameters["CampaignId"] = campaignId.Value;
        }

        if (adGroupId.HasValue)
        {
            conditions.Add("AdGroupId = @AdGroupId");
            parameters["AdGroupId"] = adGroupId.Value;
        }
        
        var whereClause = conditions.Any() ? "WHERE " + string.Join(" AND ", conditions) : "";
        var sql = $@"SELECT * FROM Ads {whereClause} ORDER BY CreatedAt DESC";
        
        var ads = await _db.QueryAsync<Entities.Ad>(sql, parameters.Count > 0 ? parameters : null);
        
        // 获取每个广告的发布状态
        var result = new List<object>();
        foreach (var ad in ads)
        {
            var publishRecords = await _publishRecordOperater.QueryAsync(
                "ItemType = @ItemType AND ItemId = @ItemId",
                new { ItemType = "Ad", ItemId = ad.Id });
            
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
                id = ad.Id,
                campaignId = ad.CampaignId,
                adGroupId = ad.AdGroupId,
                adName = ad.AdName,
                adType = ad.AdType,
                headline = ad.Headline,
                description = ad.Description,
                imageUrl = ad.ImageUrl,
                videoUrl = ad.VideoUrl,
                displayUrl = ad.DisplayUrl,
                finalUrl = ad.FinalUrl,
                status = ad.Status,
                creative = string.IsNullOrEmpty(ad.CreativeJson) 
                    ? null 
                    : JsonSerializer.Deserialize<Dictionary<string, object>>(ad.CreativeJson),
                publishStatuses = publishStatuses,
                createdBy = ad.CreatedBy,
                createdAt = ad.CreatedAt,
                updatedAt = ad.UpdatedAt
            });
        }
        
        return new
        {
            data = result,
            total = result.Count
        };
    }
    
    /// <summary>
    /// GET /api/ads/{id} - 获取单个广告
    /// </summary>
    [HttpGet("{id}")]
    public async Task<object> GetAd(int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var ad = await _adOperater.GetByIdAsync(id);
        if (ad == null)
        {
            throw new ArgumentException($"广告 ID {id} 不存在");
        }
        
        // 获取发布状态
        var publishRecords = await _publishRecordOperater.QueryAsync(
            "ItemType = @ItemType AND ItemId = @ItemId",
            new { ItemType = "Ad", ItemId = id });
        
        return new
        {
            id = ad.Id,
            campaignId = ad.CampaignId,
            adGroupId = ad.AdGroupId,
            adName = ad.AdName,
            adType = ad.AdType,
            headline = ad.Headline,
            description = ad.Description,
            imageUrl = ad.ImageUrl,
            videoUrl = ad.VideoUrl,
            displayUrl = ad.DisplayUrl,
            finalUrl = ad.FinalUrl,
            status = ad.Status,
            creative = string.IsNullOrEmpty(ad.CreativeJson) 
                ? null 
                : JsonSerializer.Deserialize<Dictionary<string, object>>(ad.CreativeJson),
            publishStatuses = publishRecords.Select(pr => new
            {
                platformType = pr.PlatformType,
                platformItemId = pr.PlatformItemId,
                status = pr.Status,
                publishedAt = pr.PublishedAt,
                publishErrorMessage = pr.PublishErrorMessage,
                rejectReason = pr.RejectReason
            }).ToList(),
            createdBy = ad.CreatedBy,
            createdAt = ad.CreatedAt,
            updatedAt = ad.UpdatedAt
        };
    }
    
    /// <summary>
    /// POST /api/ads - 创建广告
    /// </summary>
    [HttpPost("")]
    public async Task<object> CreateAd([FromBody] CreateAdRequest request)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        // 验证必填字段
        if (string.IsNullOrWhiteSpace(request.AdName))
        {
            throw new ArgumentException("广告名称不能为空");
        }
        
        var ad = new Entities.Ad
        {
            TenantId = _currentTenant.TenantId,
            // 允许按本地层级关联（可选）
            CampaignId = request.CampaignId,
            AdGroupId = request.AdGroupId,
            AdName = request.AdName.Trim(),
            AdType = !string.IsNullOrWhiteSpace(request.AdType) ? request.AdType : "IMAGE",
            Headline = !string.IsNullOrWhiteSpace(request.Headline) ? request.Headline.Trim() : null,
            Description = !string.IsNullOrWhiteSpace(request.Description) ? request.Description.Trim() : null,
            ImageUrl = !string.IsNullOrWhiteSpace(request.ImageUrl) ? request.ImageUrl.Trim() : null,
            VideoUrl = !string.IsNullOrWhiteSpace(request.VideoUrl) ? request.VideoUrl.Trim() : null,
            DisplayUrl = !string.IsNullOrWhiteSpace(request.DisplayUrl) ? request.DisplayUrl.Trim() : null,
            FinalUrl = !string.IsNullOrWhiteSpace(request.FinalUrl) ? request.FinalUrl.Trim() : null,
            Status = "Draft",
            CreativeJson = request.Creative != null ? JsonSerializer.Serialize(request.Creative) : null,
            CreatedBy = _currentUser.AccountId.Value,
            CreatedAt = DateTime.UtcNow
        };
        
        try
        {
            var id = await _adOperater.InsertAsync(ad);
            
            _logger.LogInformation("创建广告: Id={Id}, AdName={AdName}", 
                id, ad.AdName);
            
            return new { id, message = "广告创建成功" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "创建广告失败: AdName={AdName}", 
                request.AdName);
            throw new InvalidOperationException($"创建广告失败: {ex.Message}", ex);
        }
    }
    
    /// <summary>
    /// PUT /api/ads/{id} - 更新广告
    /// </summary>
    [HttpPut("{id}")]
    public async Task<object> UpdateAd(int id, [FromBody] UpdateAdRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var ad = await _adOperater.GetByIdAsync(id);
        if (ad == null)
        {
            throw new ArgumentException($"广告 ID {id} 不存在");
        }
        
        if (!string.IsNullOrEmpty(request.AdName))
        {
            ad.AdName = request.AdName;
        }
        
        if (!string.IsNullOrEmpty(request.Status))
        {
            ad.Status = request.Status;
        }
        
        if (!string.IsNullOrEmpty(request.AdType))
        {
            ad.AdType = request.AdType;
        }

        if (request.CampaignId.HasValue)
        {
            ad.CampaignId = request.CampaignId.Value;
        }

        if (request.AdGroupId.HasValue)
        {
            ad.AdGroupId = request.AdGroupId.Value;
        }
        
        if (request.Headline != null)
        {
            ad.Headline = request.Headline;
        }
        
        if (request.Description != null)
        {
            ad.Description = request.Description;
        }
        
        if (request.ImageUrl != null)
        {
            ad.ImageUrl = request.ImageUrl;
        }
        
        if (request.VideoUrl != null)
        {
            ad.VideoUrl = request.VideoUrl;
        }
        
        if (request.DisplayUrl != null)
        {
            ad.DisplayUrl = request.DisplayUrl;
        }
        
        if (request.FinalUrl != null)
        {
            ad.FinalUrl = request.FinalUrl;
        }
        
        if (request.Creative != null)
        {
            ad.CreativeJson = JsonSerializer.Serialize(request.Creative);
        }
        
        ad.UpdatedAt = DateTime.UtcNow;
        
        await _adOperater.UpdateAsync(ad);
        
        _logger.LogInformation("更新广告: Id={Id}", id);
        
        return new { message = "广告更新成功" };
    }
    
    /// <summary>
    /// DELETE /api/ads/{id} - 删除广告
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<object> DeleteAd(int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var ad = await _adOperater.GetByIdAsync(id);
        if (ad == null)
        {
            throw new ArgumentException($"广告 ID {id} 不存在");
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
        
        // 1. 删除关联的发布记录（AdPublishRecords 中引用 Ads 的记录）
        var publishRecordsParams = new Dictionary<string, object> 
        { 
            ["ItemType"] = "Ad", 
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
            // 删除发布参数（如果存在）
            try
            {
                var publishParams = await _publishParamsOperater.QueryAsync("PublishRecordId = @PublishRecordId", 
                    new { PublishRecordId = recordId });
                foreach (var param in publishParams)
                {
                    await _publishParamsOperater.DeleteAsync(param.Id);
                    _logger.LogInformation("删除发布参数: ParamId={ParamId}, PublishRecordId={PublishRecordId}", param.Id, recordId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "删除发布参数时出错，继续执行: {Message}", ex.Message);
            }
            
            // 删除发布记录
            await _publishRecordOperater.DeleteAsync(recordId);
            _logger.LogInformation("删除广告发布记录: RecordId={RecordId}, AdId={AdId}", recordId, id);
        }
        
        // 2. 软删除：标记为已删除
        ad.Status = "Deleted";
        ad.UpdatedAt = DateTime.UtcNow;
        await _adOperater.UpdateAsync(ad);
        
        _logger.LogInformation("删除广告（软删除）: Id={Id}, AdName={AdName}", id, ad.AdName);
        
        return new { message = "广告删除成功" };
    }
    
    /// <summary>
    /// POST /api/ads/{id}/create-to-platform - 创建广告到平台（不启用）
    /// </summary>
    [HttpPost("{id}/create-to-platform")]
    public async Task<object> CreateAdToPlatform(int id, [FromBody] CreateAdToPlatformRequest request)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var ad = await _adOperater.GetByIdAsync(id);
        if (ad == null)
        {
            throw new ArgumentException($"广告 ID {id} 不存在");
        }
        
        // 从请求中获取广告账户
        var adAccount = await _adAccountOperater.GetByIdAsync(request.AdAccountId);
        if (adAccount == null)
        {
            throw new ArgumentException("广告账户不存在");
        }
        
        // 验证平台类型
        if (adAccount.PlatformType != request.PlatformType)
        {
            throw new ArgumentException($"广告账户的平台类型 ({adAccount.PlatformType}) 与请求的平台类型 ({request.PlatformType}) 不匹配");
        }
        
        // 验证项目ID（巨量引擎必填）
        if (request.PlatformType == "ByteDanceAds" && string.IsNullOrEmpty(request.ProjectId))
        {
            throw new ArgumentException("巨量引擎平台创建广告时，项目ID（ProjectId）为必填项");
        }
        
        // 验证广告系列和广告组（Google Ads 必填）
        if (request.PlatformType == "GoogleAds")
        {
            var campaignId = request.PlatformParams?.GetValueOrDefault("campaignId")?.ToString();
            var adGroupId = request.PlatformParams?.GetValueOrDefault("adGroupId")?.ToString();
            
            if (string.IsNullOrEmpty(campaignId))
            {
                throw new ArgumentException("Google Ads 平台创建广告时，广告系列ID（campaignId）为必填项。请在 PlatformParams 中提供 campaignId。");
            }
            
            if (string.IsNullOrEmpty(adGroupId))
            {
                throw new ArgumentException("Google Ads 平台创建广告时，广告组ID（adGroupId）为必填项。请在 PlatformParams 中提供 adGroupId。");
            }
        }
        
        // 检查是否已经创建过
        var existingRecord = await _publishRecordOperater.QueryFirstOrDefaultAsync(
            "ItemType = @ItemType AND ItemId = @ItemId AND PlatformType = @PlatformType",
            new { ItemType = "Ad", ItemId = id, PlatformType = request.PlatformType });
        
        if (existingRecord != null && !string.IsNullOrEmpty(existingRecord.PlatformItemId))
        {
            throw new InvalidOperationException($"广告已在平台创建，平台ID: {existingRecord.PlatformItemId}");
        }
        
        // 创建平台服务实例
        var platformService = _platformManager.Create(request.PlatformType);
        
        // 获取授权信息（优先从授权表获取）
        var auth = await GetAuthFromAccountAsync(adAccount);
        // 优先使用 AdvertiserId，如果没有则使用 PlatformAccountId（向后兼容）
        var advertiserId = !string.IsNullOrEmpty(adAccount.AdvertiserId) 
            ? adAccount.AdvertiserId 
            : adAccount.PlatformAccountId ?? "";
        
        // 构建广告信息
        var adInfoDict = new Dictionary<string, object>
        {
            ["adName"] = ad.AdName,
            ["adType"] = ad.AdType ?? "IMAGE",
            ["headline"] = ad.Headline ?? "",
            ["description"] = ad.Description ?? "",
            ["imageUrl"] = ad.ImageUrl ?? "",
            ["videoUrl"] = ad.VideoUrl ?? "",
            ["displayUrl"] = ad.DisplayUrl ?? "",
            ["finalUrl"] = ad.FinalUrl ?? "",
            ["creativeJson"] = ad.CreativeJson ?? ""
        };
        
        // 合并平台特定参数
        if (request.PlatformParams != null)
        {
            foreach (var kvp in request.PlatformParams)
            {
                adInfoDict[kvp.Key] = kvp.Value;
            }
        }
        
        // 对于 Google Ads，将 campaignId 和 adGroupId 添加到 adInfoDict
        if (request.PlatformType == "GoogleAds")
        {
            var campaignId = request.PlatformParams?.GetValueOrDefault("campaignId")?.ToString();
            var adGroupId = request.PlatformParams?.GetValueOrDefault("adGroupId")?.ToString();
            
            if (!string.IsNullOrEmpty(campaignId))
            {
                adInfoDict["campaignId"] = campaignId;
            }
            if (!string.IsNullOrEmpty(adGroupId))
            {
                adInfoDict["adGroupId"] = adGroupId;
            }
        }
        
        auth.AdditionalParams = new Dictionary<string, string>
        {
            ["advertiser_id"] = advertiserId,
            ["account_id"] = advertiserId,
            // 传递项目ID（从请求中获取）
            ["project_id"] = request.ProjectId ?? "",
            // 传递广告信息（JSON格式）
            ["ad_info"] = System.Text.Json.JsonSerializer.Serialize(adInfoDict),
            // 标记为只创建，不启用
            ["create_only"] = "true"
        };
        
        // 根据平台类型调用不同的创建接口
        PublishResult createResult;
        if (request.PlatformType == "ByteDanceAds" && platformService is ByteDanceAdsService byteDanceService)
        {
            // 调用创建接口（不启用）
            createResult = await _authService.ExecuteWithTokenRefreshAsync(
                async (auth) => await byteDanceService.CreatePromotionAsync(ad.Id.ToString(), auth),
                auth,
                adAccount,
                platformService
            );
        }
        else if (request.PlatformType == "GoogleAds")
        {
            // Google Ads 使用 PublishAdAsync 方法（但标记为只创建，不启用）
            createResult = await _authService.ExecuteWithTokenRefreshAsync(
                async (auth) => await platformService.PublishAdAsync(ad.Id.ToString(), auth),
                auth,
                adAccount,
                platformService
            );
        }
        else
        {
            // 其他平台暂不支持，抛出异常
            throw new NotSupportedException($"平台 {request.PlatformType} 暂不支持创建广告到平台功能");
        }
        
        if (!createResult.Success)
        {
            throw new InvalidOperationException($"创建广告到平台失败: {createResult.Message}");
        }
        
        // 创建发布记录（状态为 Created，未发布）
        var publishRecord = new Entities.AdPublishRecord
        {
            TenantId = _currentTenant.TenantId,
            ItemType = "Ad",
            ItemId = id,
            AdAccountId = request.AdAccountId,
            PlatformType = request.PlatformType,
            PlatformItemId = createResult.PlatformItemId ?? ad.Id.ToString(),
            Status = "Created", // 已创建但未发布
            PublishedAt = null,
            PublishErrorMessage = null,
            PublishedBy = _currentUser.AccountId.Value,
            CreatedAt = DateTime.UtcNow
        };
        
        if (existingRecord == null)
        {
            await _publishRecordOperater.InsertAsync(publishRecord);
        }
        else
        {
            publishRecord.Id = existingRecord.Id;
            publishRecord.PlatformItemId = createResult.PlatformItemId ?? existingRecord.PlatformItemId;
            publishRecord.UpdatedAt = DateTime.UtcNow;
            await _publishRecordOperater.UpdateAsync(publishRecord);
        }
        
        // 保存平台特定参数
        if (request.PlatformParams != null && request.PlatformParams.Count > 0)
        {
            await SavePublishParamsAsync(publishRecord.Id, request.PlatformType, request.PlatformParams);
        }
        
        _logger.LogInformation("创建广告到平台: AdId={AdId}, PlatformType={PlatformType}, PlatformItemId={PlatformItemId}", 
            id, request.PlatformType, createResult.PlatformItemId);
        
        return new
        {
            success = true,
            message = "广告已创建到平台（未启用）",
            platformItemId = createResult.PlatformItemId,
            publishRecordId = publishRecord.Id
        };
    }
    
    /// <summary>
    /// POST /api/ads/{id}/publish - 发布广告到平台（启用已创建的广告）
    /// </summary>
    [HttpPost("{id}/publish")]
    public async Task<object> PublishAd(int id, [FromBody] PublishAdRequest request)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var ad = await _adOperater.GetByIdAsync(id);
        if (ad == null)
        {
            throw new ArgumentException($"广告 ID {id} 不存在");
        }
        
        // 从请求中获取广告账户
        var adAccount = await _adAccountOperater.GetByIdAsync(request.AdAccountId);
        if (adAccount == null)
        {
            throw new ArgumentException("广告账户不存在");
        }
        
        // 验证平台类型
        if (adAccount.PlatformType != request.PlatformType)
        {
            throw new ArgumentException($"广告账户的平台类型 ({adAccount.PlatformType}) 与请求的平台类型 ({request.PlatformType}) 不匹配");
        }
        
        // 验证项目ID（巨量引擎必填）
        if (request.PlatformType == "ByteDanceAds" && string.IsNullOrEmpty(request.ProjectId))
        {
            throw new ArgumentException("巨量引擎平台发布广告时，项目ID（ProjectId）为必填项");
        }
        
        // 创建平台服务实例
        var platformService = _platformManager.Create(request.PlatformType);
        
        // 获取授权信息（优先从授权表获取）
        var auth = await GetAuthFromAccountAsync(adAccount);
        // 优先使用 AdvertiserId，如果没有则使用 PlatformAccountId（向后兼容）
        var advertiserId = !string.IsNullOrEmpty(adAccount.AdvertiserId) 
            ? adAccount.AdvertiserId 
            : adAccount.PlatformAccountId ?? "";
        
        // 构建广告信息
        var adInfoDict = new Dictionary<string, object>
        {
            ["adName"] = ad.AdName,
            ["adType"] = ad.AdType ?? "IMAGE",
            ["headline"] = ad.Headline ?? "",
            ["description"] = ad.Description ?? "",
            ["imageUrl"] = ad.ImageUrl ?? "",
            ["videoUrl"] = ad.VideoUrl ?? "",
            ["displayUrl"] = ad.DisplayUrl ?? "",
            ["finalUrl"] = ad.FinalUrl ?? "",
            ["creativeJson"] = ad.CreativeJson ?? ""
        };
        
        // 合并平台特定参数
        if (request.PlatformParams != null)
        {
            foreach (var kvp in request.PlatformParams)
            {
                adInfoDict[kvp.Key] = kvp.Value;
            }
        }
        
        // 构建授权参数，传递广告信息
        auth.AdditionalParams = new Dictionary<string, string>
        {
            ["advertiser_id"] = advertiserId,
            ["account_id"] = advertiserId,
            // 传递项目ID（从请求中获取）
            ["project_id"] = request.ProjectId ?? "",
            // 传递广告信息（JSON格式）
            ["ad_info"] = System.Text.Json.JsonSerializer.Serialize(adInfoDict)
            // 注意：不设置 create_only，这样 CreatePromotionAsync 会使用默认的 operation = "ENABLE"
        };
        
        // 调用平台服务发布（调用创建接口，设置 operation = "ENABLE" 来创建并启用广告）
        var publishResult = await _authService.ExecuteWithTokenRefreshAsync(
            async (auth) => await platformService.PublishAdAsync(ad.Id.ToString(), auth),
            auth,
            adAccount,
            platformService
        );
        
        // 查询或创建发布记录
        var existingRecord = await _publishRecordOperater.QueryFirstOrDefaultAsync(
            "ItemType = @ItemType AND ItemId = @ItemId AND PlatformType = @PlatformType",
            new { ItemType = "Ad", ItemId = id, PlatformType = request.PlatformType });
        
        // 更新或创建发布记录
        if (existingRecord == null)
        {
            existingRecord = new Entities.AdPublishRecord
            {
                TenantId = _currentTenant.TenantId,
                ItemType = "Ad",
                ItemId = id,
                AdAccountId = request.AdAccountId,
                PlatformType = request.PlatformType,
                PlatformItemId = publishResult.PlatformItemId ?? ad.Id.ToString(),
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
        
        // 发布成功后，保存平台特定参数
        if (publishResult.Success && request.PlatformParams != null && request.PlatformParams.Count > 0)
        {
            await SavePublishParamsAsync(existingRecord.Id, request.PlatformType, request.PlatformParams);
        }
        
        // 更新广告状态
        if (publishResult.Success && ad.Status == "Draft")
        {
            ad.Status = "Published";
            ad.UpdatedAt = DateTime.UtcNow;
            await _adOperater.UpdateAsync(ad);
        }
        
        _logger.LogInformation("发布广告: AdId={AdId}, PlatformType={PlatformType}, Success={Success}", 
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
    /// 保存发布参数到扩展实体
    /// </summary>
    private async Task SavePublishParamsAsync(int publishRecordId, string platformType, Dictionary<string, object> platformParams)
    {
        try
        {
            // 先删除该发布记录的旧参数（查询后逐个删除）
            var existingParams = await _publishParamsOperater.QueryAsync(
                "PublishRecordId = @PublishRecordId",
                new { PublishRecordId = publishRecordId });
            
            foreach (var existingParam in existingParams)
            {
                await _publishParamsOperater.DeleteAsync(existingParam.Id);
            }
            
            // 保存新参数
            foreach (var param in platformParams)
            {
                var paramEntity = new Entities.AdPublishParams
                {
                    TenantId = _currentTenant.TenantId,
                    PublishRecordId = publishRecordId,
                    PlatformType = platformType,
                    ParamKey = param.Key,
                    ParamValue = JsonSerializer.Serialize(param.Value),
                    ParamType = GetParamType(param.Value),
                    CreatedAt = DateTime.UtcNow
                };
                
                await _publishParamsOperater.InsertAsync(paramEntity);
            }
            
            _logger.LogInformation("保存发布参数成功: PublishRecordId={PublishRecordId}, ParamCount={Count}", 
                publishRecordId, platformParams.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存发布参数失败: PublishRecordId={PublishRecordId}", publishRecordId);
            // 不抛出异常，避免影响发布流程
        }
    }
    
    /// <summary>
    /// 获取参数类型
    /// </summary>
    private string GetParamType(object value)
    {
        if (value == null) return "String";
        
        return value switch
        {
            string => "String",
            int or long or float or double or decimal => "Number",
            bool => "Boolean",
            DateTime => "DateTime",
            IEnumerable => "Array",
            _ => "Object"
        };
    }

    /// <summary>
    /// GET /api/ads/{id}/attribution/ai-suggestions - 获取广告归因 AI 优化建议历史
    /// </summary>
    [HttpGet("{id}/attribution/ai-suggestions")]
    public async Task<object> GetAttributionAiSuggestions(
        int id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        // 确保广告存在且租户匹配（避免跨租户读取）
        await RequireAdAsync(id);

        var conditions = new List<string> { "AdId = @AdId" };
        var parameters = new Dictionary<string, object> { ["AdId"] = id };
        AddTenantFilter(conditions, parameters);

        var whereClause = string.Join(" AND ", conditions);
        var countSql = $"SELECT COUNT(*) FROM AdAttributionAiSuggestions WHERE {whereClause}";
        var totalResult = await _db.QueryAsync<int>(countSql, parameters);
        var total = totalResult?.FirstOrDefault() ?? 0;

        var orderByClause = "ORDER BY CreatedAt DESC, Id DESC";
        var limitClause = $"LIMIT {pageSize} OFFSET {(page - 1) * pageSize}";
        var sql = $"SELECT * FROM AdAttributionAiSuggestions WHERE {whereClause} {orderByClause} {limitClause}";
        var data = await _db.QueryAsync<Entities.AdAttributionAiSuggestion>(sql, parameters);

        return new
        {
            data = data ?? new List<Entities.AdAttributionAiSuggestion>(),
            total,
            page,
            pageSize
        };
    }

    /// <summary>
    /// DELETE /api/ads/{id}/attribution/ai-suggestions/{suggestionId} - 删除某条 AI 优化建议（仅允许删除自己生成的记录；平台管理员可删除任意记录）
    /// </summary>
    [HttpDelete("{id}/attribution/ai-suggestions/{suggestionId}")]
    public async Task<object> DeleteAttributionAiSuggestion(int id, int suggestionId)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        // 确保广告存在且租户匹配
        await RequireAdAsync(id);

        var existing = await _attributionAiSuggestionOperater.GetByIdAsync(suggestionId);
        if (existing == null)
        {
            throw new KeyNotFoundException("AI 建议不存在");
        }

        // 防止跨广告/跨租户删除
        if (existing.AdId != id)
        {
            throw new UnauthorizedAccessException("无权限删除该记录");
        }
        if (_currentTenant.TenantId.HasValue)
        {
            if (existing.TenantId != _currentTenant.TenantId.Value)
            {
                throw new UnauthorizedAccessException("无权限删除该记录");
            }
        }
        else
        {
            if (existing.TenantId != null)
            {
                throw new UnauthorizedAccessException("无权限删除该记录");
            }
        }

        // 默认只允许删除自己生成的建议；平台管理员可删除任意记录
        if (!_currentUser.IsPlatformAdmin && existing.CreatedBy != _currentUser.AccountId.Value)
        {
            throw new UnauthorizedAccessException("只能删除自己生成的 AI 建议");
        }

        await _attributionAiSuggestionOperater.DeleteAsync(suggestionId);
        return new { success = true, message = "删除成功" };
    }

    /// <summary>
    /// POST /api/ads/{id}/attribution/ai-suggestions - 基于归因数据生成 AI 优化建议并落库
    /// </summary>
    [HttpPost("{id}/attribution/ai-suggestions")]
    public async Task<object> CreateAttributionAiSuggestion(
        int id,
        [FromBody] CreateAdAttributionAiSuggestionRequest? request)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        request ??= new CreateAdAttributionAiSuggestionRequest();
        var ad = await RequireAdAsync(id);

        // 日期范围：默认最近30天（含今天）
        var utcToday = DateTime.UtcNow.Date;
        DateTime? startDate = null;
        DateTime? endDate = null;
        if (!string.IsNullOrWhiteSpace(request.StartDate) && DateTime.TryParse(request.StartDate, out var start))
        {
            startDate = start.Date;
        }
        if (!string.IsNullOrWhiteSpace(request.EndDate) && DateTime.TryParse(request.EndDate, out var end))
        {
            endDate = end.Date;
        }

        endDate ??= utcToday;
        startDate ??= endDate.Value.AddDays(-30);
        if (startDate > endDate)
        {
            (startDate, endDate) = (endDate, startDate);
        }

        // 拉取归因数据（上限，避免 prompt 过大）
        const int maxRows = 2000;
        var attrConditions = new List<string> { "AdId = @AdId" };
        var attrParams = new Dictionary<string, object> { ["AdId"] = id };
        AddTenantFilter(attrConditions, attrParams);
        attrConditions.Add("DataDate >= @StartDate");
        attrParams["StartDate"] = startDate.Value;
        attrConditions.Add("DataDate <= @EndDate");
        attrParams["EndDate"] = endDate.Value;

        var attrWhere = string.Join(" AND ", attrConditions);
        var attrSql = $"SELECT * FROM AdAttributionData WHERE {attrWhere} ORDER BY DataDate ASC, Id ASC LIMIT {maxRows}";
        var rows = (await _db.QueryAsync<Entities.AdAttributionData>(attrSql, attrParams))?.ToList()
                   ?? new List<Entities.AdAttributionData>();

        if (rows.Count == 0)
        {
            throw new InvalidOperationException("暂无归因数据，无法进行 AI 分析");
        }

        // 汇总统计（用于 prompt，避免传全量）
        long totalImpressions = rows.Sum(r => r.Impressions ?? 0);
        long totalClicks = rows.Sum(r => r.Clicks ?? 0);
        long totalConversions = rows.Sum(r => r.Conversions ?? 0);
        decimal totalCost = rows.Sum(r => r.Cost ?? 0m);

        double? ctr = totalImpressions > 0 ? (double)totalClicks / totalImpressions * 100 : null;
        double? cvr = totalClicks > 0 ? (double)totalConversions / totalClicks * 100 : null;
        decimal? cpc = totalClicks > 0 ? totalCost / totalClicks : null;
        decimal? cpa = totalConversions > 0 ? totalCost / totalConversions : null;
        decimal? cpm = totalImpressions > 0 ? totalCost / totalImpressions * 1000 : null;

        var daily = rows
            .GroupBy(r => r.DataDate.Date)
            .OrderBy(g => g.Key)
            .Select(g => new
            {
                date = g.Key.ToString("yyyy-MM-dd"),
                impressions = g.Sum(x => x.Impressions ?? 0),
                clicks = g.Sum(x => x.Clicks ?? 0),
                conversions = g.Sum(x => x.Conversions ?? 0),
                cost = g.Sum(x => x.Cost ?? 0m)
            })
            .ToList();

        // 仅保留最近 14 天走势（如不足则全量）
        var dailyTrend = daily.Count > 14 ? daily.Skip(Math.Max(0, daily.Count - 14)).ToList() : daily;

        var platformTypes = rows
            .Select(r => r.PlatformType)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .Take(10)
            .ToList();

        var campaignNames = rows
            .Select(r => r.CampaignName)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .Take(10)
            .ToList();

        var summary = new
        {
            ad = new
            {
                id = ad.Id,
                name = ad.AdName,
                type = ad.AdType,
                headline = ad.Headline,
                description = ad.Description,
                finalUrl = ad.FinalUrl
            },
            dateRange = new { startDate = startDate.Value.ToString("yyyy-MM-dd"), endDate = endDate.Value.ToString("yyyy-MM-dd") },
            rowCount = rows.Count,
            platformTypes,
            campaignNames,
            totals = new
            {
                impressions = totalImpressions,
                clicks = totalClicks,
                conversions = totalConversions,
                cost = totalCost,
                ctr,
                cvr,
                cpc,
                cpa,
                cpm
            },
            dailyTrend
        };

        // 加载关联的素材信息（如果启用）
        List<object>? materials = null;
        if (request.IncludeMaterials && !string.IsNullOrEmpty(ad.CreativeJson))
        {
            try
            {
                var creative = JsonSerializer.Deserialize<Dictionary<string, object>>(ad.CreativeJson);
                if (creative != null)
                {
                    var imageMaterialIds = new List<int>();
                    var videoMaterialIds = new List<int>();
                    
                    if (creative.TryGetValue("imageMaterials", out var imgMaterials) && imgMaterials != null)
                    {
                        if (imgMaterials is JsonElement imgElement && imgElement.ValueKind == JsonValueKind.Array)
                        {
                            imageMaterialIds = imgElement.EnumerateArray()
                                .Where(e => e.ValueKind == JsonValueKind.Number)
                                .Select(e => e.GetInt32())
                                .ToList();
                        }
                    }
                    
                    if (creative.TryGetValue("videoMaterials", out var vidMaterials) && vidMaterials != null)
                    {
                        if (vidMaterials is JsonElement vidElement && vidElement.ValueKind == JsonValueKind.Array)
                        {
                            videoMaterialIds = vidElement.EnumerateArray()
                                .Where(e => e.ValueKind == JsonValueKind.Number)
                                .Select(e => e.GetInt32())
                                .ToList();
                        }
                    }
                    
                    var allMaterialIds = imageMaterialIds.Concat(videoMaterialIds).Distinct().ToList();
                    if (allMaterialIds.Count > 0)
                    {
                        materials = new List<object>();
                        foreach (var materialId in allMaterialIds)
                        {
                            try
                            {
                                var resource = await _resourceItemOperater.GetByIdAsync(materialId);
                                if (resource != null)
                                {
                                    materials.Add(new
                                    {
                                        id = resource.Id,
                                        title = resource.Title,
                                        resourceType = resource.ResourceType,
                                        description = resource.Description,
                                        imageUrl = resource.ImageUrl,
                                        videoUrl = resource.VideoUrl,
                                        imageWidth = resource.ImageWidth,
                                        imageHeight = resource.ImageHeight,
                                        videoDuration = resource.VideoDuration
                                    });
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "加载素材 {MaterialId} 失败", materialId);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "解析广告 CreativeJson 失败");
            }
        }

        var summaryWithMaterials = new
        {
            ad = new
            {
                id = ad.Id,
                name = ad.AdName,
                type = ad.AdType,
                headline = ad.Headline,
                description = ad.Description,
                finalUrl = ad.FinalUrl
            },
            dateRange = new { startDate = startDate.Value.ToString("yyyy-MM-dd"), endDate = endDate.Value.ToString("yyyy-MM-dd") },
            rowCount = rows.Count,
            platformTypes,
            campaignNames,
            totals = new
            {
                impressions = totalImpressions,
                clicks = totalClicks,
                conversions = totalConversions,
                cost = totalCost,
                ctr,
                cvr,
                cpc,
                cpa,
                cpm
            },
            dailyTrend,
            materials = materials // 关联的素材信息
        };

        var summaryJson = JsonSerializer.Serialize(summaryWithMaterials);

        var focus = string.IsNullOrWhiteSpace(request.Focus) ? null : request.Focus.Trim();
        var prompt = BuildAttributionAiPrompt(summaryJson, focus, request.IncludeMaterials && materials != null && materials.Count > 0);

        var aiService = await _aiManager.CreateFromConfigAsync();
        var systemMessage = request.IncludeMaterials && materials != null && materials.Count > 0
            ? "你是一位资深广告投放优化专家和创意素材分析师。请基于给定的广告信息、归因数据摘要和关联素材信息，输出可落地的优化建议。特别关注素材质量、创意表现和优化方向，提供具体的素材优化建议。"
            : "你是一位资深广告投放优化专家。请基于给定的广告信息与归因数据摘要，输出可落地的优化建议。";
        
        var messages = new List<AIMessage>
        {
            new()
            {
                Role = "system",
                Content = systemMessage
            },
            new()
            {
                Role = "user",
                Content = prompt
            }
        };

        var sw = Stopwatch.StartNew();
        AIResponse aiResponse;
        try
        {
            _logger.LogInformation(
                "[AttributionAI] Start: adId={AdId}, tenantId={TenantId}, accountId={AccountId}, range={StartDate}~{EndDate}, focus={Focus}, rows={Rows}, promptLen={PromptLen}, summaryLen={SummaryLen}, aiService={AIServiceType}",
                id,
                _currentTenant.TenantId,
                _currentUser.AccountId,
                startDate?.ToString("yyyy-MM-dd"),
                endDate?.ToString("yyyy-MM-dd"),
                focus,
                rows.Count,
                prompt?.Length ?? 0,
                summaryJson?.Length ?? 0,
                aiService.AIServiceType);

            // 注意：prompt / summaryJson 可能很长，这里仅输出截断片段，避免刷屏
            _logger.LogInformation(
                "[AttributionAI] PromptPreview: {PromptPreview}",
                TruncateForLog(prompt, 1200));

            _logger.LogInformation(
                "[AttributionAI] SummaryPreview: {SummaryPreview}",
                TruncateForLog(summaryJson, 1200));

            // 先尝试一次（必要时可重试）
            aiResponse = await aiService.ChatAsync(messages, new AIOptions
            {
                Temperature = 0.2,
                MaxTokens = 900
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "[AttributionAI] Failed: adId={AdId}, tenantId={TenantId}, accountId={AccountId}, range={StartDate}~{EndDate}, focus={Focus}, rows={Rows}, aiService={AIServiceType}",
                id,
                _currentTenant.TenantId,
                _currentUser.AccountId,
                startDate?.ToString("yyyy-MM-dd"),
                endDate?.ToString("yyyy-MM-dd"),
                focus,
                rows.Count,
                aiService.AIServiceType);
            throw new InvalidOperationException($"AI 分析失败: {ex.Message}", ex);
        }
        finally
        {
            sw.Stop();
        }

        var rawContent = aiResponse.Content ?? string.Empty;
        var suggestionText = rawContent.Trim();

        // 空内容：视为失败（不落库占位内容），让前端明确显示错误并可重试
        if (string.IsNullOrWhiteSpace(suggestionText))
        {
            _logger.LogWarning(
                "[AttributionAI] EmptyContent: adId={AdId}, tenantId={TenantId}, accountId={AccountId}, aiService={AIServiceType}, model={Model}, tokens={TokensUsed}, elapsedMs={ElapsedMs}, rawLen={RawLen}",
                id,
                _currentTenant.TenantId,
                _currentUser.AccountId,
                aiService.AIServiceType,
                aiResponse.Model,
                aiResponse.TokensUsed,
                sw.ElapsedMilliseconds,
                rawContent.Length);

            // 可选：重试一次（某些模型偶发空响应）
            try
            {
                _logger.LogWarning("[AttributionAI] RetryOnce: adId={AdId}", id);
                aiResponse = await aiService.ChatAsync(messages, new AIOptions
                {
                    Temperature = 0.2,
                    MaxTokens = 900
                });
                rawContent = aiResponse.Content ?? string.Empty;
                suggestionText = rawContent.Trim();
            }
            catch (Exception retryEx)
            {
                _logger.LogError(retryEx, "[AttributionAI] RetryFailed: adId={AdId}", id);
            }

            if (string.IsNullOrWhiteSpace(suggestionText))
            {
                _logger.LogError(
                    "[AttributionAI] StillEmptyAfterRetry: adId={AdId}, tenantId={TenantId}, accountId={AccountId}, aiService={AIServiceType}, model={Model}, tokens={TokensUsed}, elapsedMs={ElapsedMs}, rawLen={RawLen}",
                    id,
                    _currentTenant.TenantId,
                    _currentUser.AccountId,
                    aiService.AIServiceType,
                    aiResponse.Model,
                    aiResponse.TokensUsed,
                    sw.ElapsedMilliseconds,
                    rawContent.Length);

                throw new InvalidOperationException("AI 未返回有效内容，请稍后重试");
            }
        }

        _logger.LogInformation(
            "[AttributionAI] Response: adId={AdId}, tenantId={TenantId}, accountId={AccountId}, aiService={AIServiceType}, model={Model}, tokens={TokensUsed}, elapsedMs={ElapsedMs}, contentLen={ContentLen}, contentPreview={ContentPreview}",
            id,
            _currentTenant.TenantId,
            _currentUser.AccountId,
            aiService.AIServiceType,
            aiResponse.Model,
            aiResponse.TokensUsed,
            sw.ElapsedMilliseconds,
            suggestionText.Length,
            TruncateForLog(suggestionText, 2000));

        var record = new Entities.AdAttributionAiSuggestion
        {
            TenantId = _currentTenant.TenantId,
            AdId = id,
            StartDate = startDate,
            EndDate = endDate,
            AttributionTotalRows = rows.Count,
            AttributionSummaryJson = summaryJson,
            Prompt = prompt,
            SuggestionText = suggestionText,
            Model = aiResponse.Model,
            TokensUsed = aiResponse.TokensUsed,
            ResponseTimeMs = (int)sw.ElapsedMilliseconds,
            CreatedBy = _currentUser.AccountId.Value,
            CreatedAt = DateTime.UtcNow
        };

        var newId = await _attributionAiSuggestionOperater.InsertAsync(record);

        return new
        {
            id = newId,
            suggestionText = record.SuggestionText,
            createdAt = record.CreatedAt,
            model = record.Model,
            tokensUsed = record.TokensUsed,
            responseTimeMs = record.ResponseTimeMs
        };
    }

    /// <summary>
    /// POST /api/ads/{id}/attribution/ai-suggestions/stream - 基于归因数据生成 AI 优化建议（SSE 流式返回）并落库
    /// 前端可按 data: {content:"..."} 实时拼接，最终会发送 data: {result:{...}} 与 data: [DONE]
    /// </summary>
    [HttpPost("{id}/attribution/ai-suggestions/stream")]
    public async Task CreateAttributionAiSuggestionStream(
        IHttpContext context,
        int id,
        [FromBody] CreateAdAttributionAiSuggestionRequest? request)
    {
        // SSE 需要认证；这里用和 ChatApi.Stream 一致的风格处理
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            context.Response.StatusCode = 401;
            await context.SendStringAsync("{\"error\":\"未授权\"}", "application/json", Encoding.UTF8);
            return;
        }

        // 设置 SSE 响应头
        context.Response.ContentType = "text/event-stream";
        context.Response.Headers.Add("Cache-Control", "no-cache");
        context.Response.Headers.Add("Connection", "keep-alive");
        // 避免反向代理缓冲 SSE（例如 Nginx）
        context.Response.Headers.Add("X-Accel-Buffering", "no");

        request ??= new CreateAdAttributionAiSuggestionRequest();

        try
        {
            var ad = await RequireAdAsync(id);

            // 日期范围：默认最近30天（含今天）
            var utcToday = DateTime.UtcNow.Date;
            DateTime? startDate = null;
            DateTime? endDate = null;
            if (!string.IsNullOrWhiteSpace(request.StartDate) && DateTime.TryParse(request.StartDate, out var start))
            {
                startDate = start.Date;
            }
            if (!string.IsNullOrWhiteSpace(request.EndDate) && DateTime.TryParse(request.EndDate, out var end))
            {
                endDate = end.Date;
            }

            endDate ??= utcToday;
            startDate ??= endDate.Value.AddDays(-30);
            if (startDate > endDate)
            {
                (startDate, endDate) = (endDate, startDate);
            }

            // 拉取归因数据（上限，避免 prompt 过大）
            const int maxRows = 2000;
            var attrConditions = new List<string> { "AdId = @AdId" };
            var attrParams = new Dictionary<string, object> { ["AdId"] = id };
            AddTenantFilter(attrConditions, attrParams);
            attrConditions.Add("DataDate >= @StartDate");
            attrParams["StartDate"] = startDate.Value;
            attrConditions.Add("DataDate <= @EndDate");
            attrParams["EndDate"] = endDate.Value;

            var attrWhere = string.Join(" AND ", attrConditions);
            var attrSql = $"SELECT * FROM AdAttributionData WHERE {attrWhere} ORDER BY DataDate ASC, Id ASC LIMIT {maxRows}";
            var rows = (await _db.QueryAsync<Entities.AdAttributionData>(attrSql, attrParams))?.ToList()
                       ?? new List<Entities.AdAttributionData>();

            if (rows.Count == 0)
            {
                throw new InvalidOperationException("暂无归因数据，无法进行 AI 分析");
            }

            // 汇总统计（用于 prompt，避免传全量）
            long totalImpressions = rows.Sum(r => r.Impressions ?? 0);
            long totalClicks = rows.Sum(r => r.Clicks ?? 0);
            long totalConversions = rows.Sum(r => r.Conversions ?? 0);
            decimal totalCost = rows.Sum(r => r.Cost ?? 0m);

            double? ctr = totalImpressions > 0 ? (double)totalClicks / totalImpressions * 100 : null;
            double? cvr = totalClicks > 0 ? (double)totalConversions / totalClicks * 100 : null;
            decimal? cpc = totalClicks > 0 ? totalCost / totalClicks : null;
            decimal? cpa = totalConversions > 0 ? totalCost / totalConversions : null;
            decimal? cpm = totalImpressions > 0 ? totalCost / totalImpressions * 1000 : null;

            var daily = rows
                .GroupBy(r => r.DataDate.Date)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    date = g.Key.ToString("yyyy-MM-dd"),
                    impressions = g.Sum(x => x.Impressions ?? 0),
                    clicks = g.Sum(x => x.Clicks ?? 0),
                    conversions = g.Sum(x => x.Conversions ?? 0),
                    cost = g.Sum(x => x.Cost ?? 0m)
                })
                .ToList();

            // 仅保留最近 14 天走势（如不足则全量）
            var dailyTrend = daily.Count > 14 ? daily.Skip(Math.Max(0, daily.Count - 14)).ToList() : daily;

            var platformTypes = rows
                .Select(r => r.PlatformType)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .Take(10)
                .ToList();

            var campaignNames = rows
                .Select(r => r.CampaignName)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .Take(10)
                .ToList();

            // 加载关联的素材信息（如果启用）
            List<object>? materials = null;
            if (request.IncludeMaterials && !string.IsNullOrEmpty(ad.CreativeJson))
            {
                try
                {
                    var creative = JsonSerializer.Deserialize<Dictionary<string, object>>(ad.CreativeJson);
                    if (creative != null)
                    {
                        var imageMaterialIds = new List<int>();
                        var videoMaterialIds = new List<int>();
                        
                        if (creative.TryGetValue("imageMaterials", out var imgMaterials) && imgMaterials != null)
                        {
                            if (imgMaterials is JsonElement imgElement && imgElement.ValueKind == JsonValueKind.Array)
                            {
                                imageMaterialIds = imgElement.EnumerateArray()
                                    .Where(e => e.ValueKind == JsonValueKind.Number)
                                    .Select(e => e.GetInt32())
                                    .ToList();
                            }
                        }
                        
                        if (creative.TryGetValue("videoMaterials", out var vidMaterials) && vidMaterials != null)
                        {
                            if (vidMaterials is JsonElement vidElement && vidElement.ValueKind == JsonValueKind.Array)
                            {
                                videoMaterialIds = vidElement.EnumerateArray()
                                    .Where(e => e.ValueKind == JsonValueKind.Number)
                                    .Select(e => e.GetInt32())
                                    .ToList();
                            }
                        }
                        
                        var allMaterialIds = imageMaterialIds.Concat(videoMaterialIds).Distinct().ToList();
                        if (allMaterialIds.Count > 0)
                        {
                            materials = new List<object>();
                            foreach (var materialId in allMaterialIds)
                            {
                                try
                                {
                                    var resource = await _resourceItemOperater.GetByIdAsync(materialId);
                                    if (resource != null)
                                    {
                                        materials.Add(new
                                        {
                                            id = resource.Id,
                                            title = resource.Title,
                                            resourceType = resource.ResourceType,
                                            description = resource.Description,
                                            imageUrl = resource.ImageUrl,
                                            videoUrl = resource.VideoUrl,
                                            imageWidth = resource.ImageWidth,
                                            imageHeight = resource.ImageHeight,
                                            videoDuration = resource.VideoDuration
                                        });
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogWarning(ex, "加载素材 {MaterialId} 失败", materialId);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "解析广告 CreativeJson 失败");
                }
            }

            var summary = new
            {
                ad = new
                {
                    id = ad.Id,
                    name = ad.AdName,
                    type = ad.AdType,
                    headline = ad.Headline,
                    description = ad.Description,
                    finalUrl = ad.FinalUrl
                },
                dateRange = new { startDate = startDate.Value.ToString("yyyy-MM-dd"), endDate = endDate.Value.ToString("yyyy-MM-dd") },
                rowCount = rows.Count,
                platformTypes,
                campaignNames,
                totals = new
                {
                    impressions = totalImpressions,
                    clicks = totalClicks,
                    conversions = totalConversions,
                    cost = totalCost,
                    ctr,
                    cvr,
                    cpc,
                    cpa,
                    cpm
                },
                dailyTrend,
                materials = materials // 关联的素材信息
            };

            var summaryJson = JsonSerializer.Serialize(summary);

            var focus = string.IsNullOrWhiteSpace(request.Focus) ? null : request.Focus.Trim();
            var prompt = BuildAttributionAiPrompt(summaryJson, focus, request.IncludeMaterials && materials != null && materials.Count > 0);

            var aiService = await _aiManager.CreateFromConfigAsync();
            var systemMessage = request.IncludeMaterials && materials != null && materials.Count > 0
                ? "你是一位资深广告投放优化专家和创意素材分析师。请基于给定的广告信息、归因数据摘要和关联素材信息，输出可落地的优化建议。特别关注素材质量、创意表现和优化方向，提供具体的素材优化建议。"
                : "你是一位资深广告投放优化专家。请基于给定的广告信息与归因数据摘要，输出可落地的优化建议。";
            
            var messages = new List<AIMessage>
            {
                new()
                {
                    Role = "system",
                    Content = systemMessage
                },
                new()
                {
                    Role = "user",
                    Content = prompt
                }
            };

            _logger.LogInformation(
                "[AttributionAI:Stream] Start: adId={AdId}, tenantId={TenantId}, accountId={AccountId}, range={StartDate}~{EndDate}, focus={Focus}, rows={Rows}, promptLen={PromptLen}, summaryLen={SummaryLen}, aiService={AIServiceType}",
                id,
                _currentTenant.TenantId,
                _currentUser.AccountId,
                startDate?.ToString("yyyy-MM-dd"),
                endDate?.ToString("yyyy-MM-dd"),
                focus,
                rows.Count,
                prompt?.Length ?? 0,
                summaryJson?.Length ?? 0,
                aiService.AIServiceType);

            _logger.LogInformation("[AttributionAI:Stream] PromptPreview: {PromptPreview}", TruncateForLog(prompt, 1200));
            _logger.LogInformation("[AttributionAI:Stream] SummaryPreview: {SummaryPreview}", TruncateForLog(summaryJson, 1200));

            var sw = Stopwatch.StartNew();
            var sb = new StringBuilder(capacity: 4096);
            var options = new AIOptions { Temperature = 0.2, MaxTokens = 900 };
            var chunkCount = 0;
            var chunkChars = 0;

            // 流式输出
            await aiService.ChatStreamAsync(messages, options, async (chunk) =>
            {
                if (string.IsNullOrEmpty(chunk))
                    return;

                chunkCount++;
                chunkChars += chunk.Length;
                sb.Append(chunk);

                // 仅打印前几段 chunk，避免刷屏（用于排障：确认服务端确实收到了流式内容）
                if (chunkCount <= 3)
                {
                    _logger.LogInformation(
                        "[AttributionAI:Stream] Chunk#{ChunkNo}: len={Len}, preview={Preview}",
                        chunkCount,
                        chunk.Length,
                        TruncateForLog(chunk, 400));
                }

                var data = JsonSerializer.Serialize(new { content = chunk });
                var sseData = $"data: {data}\n\n";
                var bytes = Encoding.UTF8.GetBytes(sseData);
                await context.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                await context.Response.OutputStream.FlushAsync();
            });

            sw.Stop();

            var suggestionText = sb.ToString().Trim();

            // 如果流式没拿到内容，做一次非流式兜底（仍然确保“明确返回”，不落库占位）
            if (string.IsNullOrWhiteSpace(suggestionText))
            {
                _logger.LogWarning(
                    "[AttributionAI:Stream] EmptyStreamContent -> fallback ChatAsync: adId={AdId}, tenantId={TenantId}, accountId={AccountId}, elapsedMs={ElapsedMs}",
                    id,
                    _currentTenant.TenantId,
                    _currentUser.AccountId,
                    sw.ElapsedMilliseconds);

                var fallback = await aiService.ChatAsync(messages, options);
                suggestionText = (fallback.Content ?? string.Empty).Trim();

                _logger.LogInformation(
                    "[AttributionAI:Stream] FallbackResponse: adId={AdId}, contentLen={ContentLen}, preview={Preview}",
                    id,
                    suggestionText.Length,
                    TruncateForLog(suggestionText, 2000));

                if (!string.IsNullOrWhiteSpace(suggestionText))
                {
                    var data = JsonSerializer.Serialize(new { content = suggestionText });
                    var sseData = $"data: {data}\n\n";
                    var bytes = Encoding.UTF8.GetBytes(sseData);
                    await context.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                    await context.Response.OutputStream.FlushAsync();
                }
            }

            if (string.IsNullOrWhiteSpace(suggestionText))
            {
                throw new InvalidOperationException("AI 未返回有效内容，请稍后重试");
            }

            _logger.LogInformation(
                "[AttributionAI:Stream] Completed: adId={AdId}, tenantId={TenantId}, accountId={AccountId}, elapsedMs={ElapsedMs}, contentLen={ContentLen}",
                id,
                _currentTenant.TenantId,
                _currentUser.AccountId,
                sw.ElapsedMilliseconds,
                suggestionText.Length);
            _logger.LogInformation(
                "[AttributionAI:Stream] Summary: adId={AdId}, chunks={ChunkCount}, chunkChars={ChunkChars}, finalLen={FinalLen}, finalPreview={FinalPreview}",
                id,
                chunkCount,
                chunkChars,
                suggestionText.Length,
                TruncateForLog(suggestionText, 2000));

            var record = new Entities.AdAttributionAiSuggestion
            {
                TenantId = _currentTenant.TenantId,
                AdId = id,
                StartDate = startDate,
                EndDate = endDate,
                AttributionTotalRows = rows.Count,
                AttributionSummaryJson = summaryJson,
                Prompt = prompt,
                SuggestionText = suggestionText,
                Model = options.Model,
                TokensUsed = null,
                ResponseTimeMs = (int)sw.ElapsedMilliseconds,
                CreatedBy = _currentUser.AccountId.Value,
                CreatedAt = DateTime.UtcNow
            };

            var newId = await _attributionAiSuggestionOperater.InsertAsync(record);

            // 发送落库结果
            var resultObj = new
            {
                result = new
                {
                    id = newId,
                    suggestionText = record.SuggestionText,
                    createdAt = record.CreatedAt,
                    model = record.Model,
                    tokensUsed = record.TokensUsed,
                    responseTimeMs = record.ResponseTimeMs
                }
            };
            var resultData = JsonSerializer.Serialize(resultObj);

            _logger.LogInformation(
                "[AttributionAI:Stream] Result: adId={AdId}, resultJson={ResultJson}",
                id,
                TruncateForLog(resultData, 2000));
            var resultSse = $"data: {resultData}\n\n";
            var resultBytes = Encoding.UTF8.GetBytes(resultSse);
            await context.Response.OutputStream.WriteAsync(resultBytes, 0, resultBytes.Length);
            await context.Response.OutputStream.FlushAsync();

            // 结束标记
            var doneBytes = Encoding.UTF8.GetBytes("data: [DONE]\n\n");
            await context.Response.OutputStream.WriteAsync(doneBytes, 0, doneBytes.Length);
            await context.Response.OutputStream.FlushAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[AttributionAI:Stream] Failed: adId={AdId}, tenantId={TenantId}, accountId={AccountId}", id, _currentTenant.TenantId, _currentUser.AccountId);

            try
            {
                var errorJson = JsonSerializer.Serialize(new { error = ex.Message });
                var errorSse = $"data: {errorJson}\n\n";
                var errorBytes = Encoding.UTF8.GetBytes(errorSse);
                await context.Response.OutputStream.WriteAsync(errorBytes, 0, errorBytes.Length);
                await context.Response.OutputStream.FlushAsync();

                // 结束标记（让客户端能干净收尾）
                var doneBytes = Encoding.UTF8.GetBytes("data: [DONE]\n\n");
                await context.Response.OutputStream.WriteAsync(doneBytes, 0, doneBytes.Length);
                await context.Response.OutputStream.FlushAsync();
            }
            catch (Exception writeEx)
            {
                // 客户端断开等情况下写入会失败；此时只能吞掉，避免二次异常
                _logger.LogWarning(writeEx, "[AttributionAI:Stream] Failed to write error SSE (client may have disconnected)");
            }
        }
    }

    private async Task<Entities.Ad> RequireAdAsync(int adId)
    {
        var ad = await _adOperater.GetByIdAsync(adId);
        if (ad == null)
        {
            throw new ArgumentException($"广告 ID {adId} 不存在");
        }

        // 多租户校验：如果当前租户已设置，只允许访问同租户的广告；否则只允许访问 TenantId 为空的数据
        if (_currentTenant.TenantId.HasValue)
        {
            if (ad.TenantId != _currentTenant.TenantId.Value)
            {
                throw new UnauthorizedAccessException("无权限访问该广告");
            }
        }
        else
        {
            if (ad.TenantId != null)
            {
                throw new UnauthorizedAccessException("无权限访问该广告");
            }
        }

        return ad;
    }

    private void AddTenantFilter(List<string> conditions, Dictionary<string, object> parameters)
    {
        if (_currentTenant.TenantId.HasValue)
        {
            conditions.Add("TenantId = @TenantId");
            parameters["TenantId"] = _currentTenant.TenantId.Value;
        }
        else
        {
            conditions.Add("TenantId IS NULL");
        }
    }

    private string BuildAttributionAiPrompt(string attributionSummaryJson, string? focus, bool hasMaterials = false)
    {
        var focusText = string.IsNullOrWhiteSpace(focus) ? "" : $"\n额外关注点：{focus}\n";
        var materialsText = hasMaterials 
            ? @"
5) 素材优化建议（重要）：
   - 如果 JSON 中包含关联的素材信息（materials 字段），请对每个素材进行详细分析：
     * 评估素材质量（图片清晰度、视频制作水平、视觉吸引力等）
     * 分析素材与广告目标的匹配度（是否传达正确的信息、是否符合目标受众喜好等）
     * 评估素材的创意表现（构图、色彩、文案、节奏等）
     * 提供具体的素材优化建议（如：更换图片、调整视频时长、优化文案、改进视觉元素等）
     * 建议可以尝试的新素材方向或创意风格
   - 将素材优化建议整合到上述优化建议中，或单独列出素材优化章节
   - 如果素材表现良好，也要指出哪些素材效果好，建议复用或作为参考"
            : "";

        return
$@"下面是广告与归因数据摘要（JSON）。请你完成：
1) 用 3-5 句话总结当前投放表现与主要问题（若数据不足请说明）。
2) 给出 6-10 条可执行优化建议，并按优先级分组（P0 必做 / P1 建议 / P2 可选）。
3) 每条建议都要说明：建议动作、原因（基于哪些指标/现象）、预期影响、验证方式（要看哪些指标）。
4) 如果你认为需要更多数据才能做更准确判断，请列出你需要补充的 3-5 个数据点。
{materialsText}
输出格式要求：用中文、分段清晰、可直接复制到运营工单。如果包含素材分析，请将素材优化建议单独成段，便于识别和执行。
{focusText}
归因摘要 JSON：
{attributionSummaryJson}";
    }
}

/// <summary>
/// 创建广告请求
/// </summary>
public class CreateAdRequest
{
    public int? CampaignId { get; set; }
    public int? AdGroupId { get; set; }
    public string? AdName { get; set; }
    public string? AdType { get; set; }
    public string? Headline { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string? VideoUrl { get; set; }
    public string? DisplayUrl { get; set; }
    public string? FinalUrl { get; set; }
    public Dictionary<string, object>? Creative { get; set; }
}

/// <summary>
/// 更新广告请求
/// </summary>
public class UpdateAdRequest
{
    public int? CampaignId { get; set; }
    public int? AdGroupId { get; set; }
    public string? AdName { get; set; }
    public string? Status { get; set; }
    public string? AdType { get; set; }
    public string? Headline { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string? VideoUrl { get; set; }
    public string? DisplayUrl { get; set; }
    public string? FinalUrl { get; set; }
    public Dictionary<string, object>? Creative { get; set; }
}

/// <summary>
/// 创建广告到平台请求
/// </summary>
public class CreateAdToPlatformRequest
{
    public string PlatformType { get; set; } = string.Empty; // ByteDanceAds等
    public int AdAccountId { get; set; } // 广告账户ID
    public string? ProjectId { get; set; } // 项目ID（巨量引擎必填）
    public Dictionary<string, object>? PlatformParams { get; set; } // 平台特定参数
}

/// <summary>
/// 发布广告请求（启用已创建的广告）
/// </summary>
public class PublishAdRequest
{
    public string PlatformType { get; set; } = string.Empty; // ByteDanceAds等
    public int AdAccountId { get; set; } // 广告账户ID
    public string? ProjectId { get; set; } // 项目ID（可选，用于验证）
    public Dictionary<string, object>? PlatformParams { get; set; } // 平台特定参数
}

/// <summary>
/// 创建归因 AI 优化建议请求
/// </summary>
public class CreateAdAttributionAiSuggestionRequest
{
    public string? StartDate { get; set; } // yyyy-MM-dd
    public string? EndDate { get; set; }   // yyyy-MM-dd
    public string? Focus { get; set; }     // 可选：额外关注点（如"降低CPA""提升CTR"等）
    public bool IncludeMaterials { get; set; } // 是否连带分析素材
}
