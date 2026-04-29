using FS.Falcon.Abstract.AdPlatform;
using FS.Falcon.Abstract.ConfigSchema;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Models.ByteDance;
using FS.Falcon.AIAD.Models.ByteDance.Responses;
using FS.Falcon.AIAD.Services.AdPlatform.ByteDance;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.AIAD.Services.AdPlatform;

/// <summary>
/// 巨量引擎（字节跳动）广告平台服务实现
/// </summary>
[ConfigItemAttribute(
    "AdPlatform.ByteDance.AppId",
    ConfigValueType.String,
    "巨量引擎AppId",
    "巨量引擎开放平台的AppId",
    true,
    null,
    0,
    false,
    false,
    groupKey: "AdPlatform.ByteDance",
    groupDisplayName: "巨量引擎配置",
    groupIndex: 3,
    inGroupIndex: 0)]
[ConfigItemAttribute(
    "AdPlatform.ByteDance.AppSecret",
    ConfigValueType.String,
    "巨量引擎AppSecret",
    "巨量引擎开放平台的AppSecret",
    true,
    null,
    0,
    false,
    false,
    groupKey: "AdPlatform.ByteDance",
    groupDisplayName: "巨量引擎配置",
    groupIndex: 3,
    inGroupIndex: 1)]
public class ByteDanceAdsService : IAdPlatformService, INeedConfig, ISingletonDependency
{
    public string PlatformType => "ByteDanceAds";
    
    private readonly IConfigManager _configManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<ByteDanceAdsService> _logger;
    private readonly HttpClient _httpClient;
    private readonly ILogger<ByteDanceHttpClient> _httpClientLogger;
    private readonly ILogger<ByteDanceMaterialService> _materialServiceLogger;
    private readonly ByteDanceMaterialService _materialService;
    private readonly ByteDanceAdValidator _validator;
    private ByteDanceHttpClient? _byteDanceHttpClient;
    
    public ByteDanceAdsService(
        IConfigManager configManager,
        ICurrentTenant currentTenant,
        ILogger<ByteDanceAdsService> logger,
        IHttpClientFactory httpClientFactory,
        ILogger<ByteDanceHttpClient> httpClientLogger,
        ILogger<ByteDanceMaterialService> materialServiceLogger)
    {
        _configManager = configManager;
        _currentTenant = currentTenant;
        _logger = logger;
        _httpClientLogger = httpClientLogger;
        _materialServiceLogger = materialServiceLogger;
        _httpClient = httpClientFactory.CreateClient("ByteDance") ?? new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        _materialService = new ByteDanceMaterialService(_httpClient, _materialServiceLogger);
        _validator = new ByteDanceAdValidator();
    }
    
    /// <summary>
    /// 获取或创建HTTP客户端（延迟初始化）
    /// </summary>
    private async Task<ByteDanceHttpClient> GetHttpClientAsync()
    {
        if (_byteDanceHttpClient == null)
        {
            var config = await GetConfigAsync();
            _byteDanceHttpClient = new ByteDanceHttpClient(_httpClient, _httpClientLogger, config);
        }
        return _byteDanceHttpClient;
    }
    
    public bool SupportsCapability(AdPlatformCapability capability)
    {
        return capability switch
        {
            AdPlatformCapability.AccountManagement => true,
            AdPlatformCapability.CampaignManagement => true,
            AdPlatformCapability.AdGroupManagement => true,
            AdPlatformCapability.AdManagement => true,
            AdPlatformCapability.Publishing => true,
            AdPlatformCapability.Attribution => true,
            AdPlatformCapability.Reporting => true,
            _ => false
        };
    }
    
    private async Task<ByteDanceConfig> GetConfigAsync()
    {
        // 使用跳过权限检查的方法，因为可能在OAuth回调等公开场景下调用
        var appId = await _configManager.GetValueWithoutPermissionCheckAsync<string>("AdPlatform.ByteDance.AppId");
        var appSecret = await _configManager.GetValueWithoutPermissionCheckAsync<string>("AdPlatform.ByteDance.AppSecret");
        
        if (string.IsNullOrEmpty(appId) || string.IsNullOrEmpty(appSecret))
        {
            throw new InvalidOperationException("巨量引擎配置不完整：缺少 AppId 或 AppSecret");
        }
        
        return new ByteDanceConfig
        {
            AppId = appId,
            AppSecret = appSecret,
            ApiBaseUrl = ByteDanceConstants.ApiBaseUrl
        };
    }
    
    private async Task<HttpRequestMessage> CreateRequestAsync(
        HttpMethod method,
        string endpoint,
        AdPlatformAuth auth,
        object? body = null)
    {
        var httpClient = await GetHttpClientAsync();
        return await httpClient.CreateRequestAsync(method, endpoint, auth, body);
    }
    
    /// <summary>
    /// 执行API请求（包装方法，保持向后兼容）
    /// </summary>
    private async Task<T> ExecuteRequestAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var httpClient = await GetHttpClientAsync();
        return await httpClient.ExecuteRequestAsync<T>(request, cancellationToken, isOAuthResponse: false);
    }
    
    /// <summary>
    /// 添加 Access-Token 请求头（用于直接HTTP请求，不通过ByteDanceHttpClient）
    /// </summary>
    private void AddAccessTokenHeader(HttpRequestMessage request, AdPlatformAuth auth)
    {
        if (!string.IsNullOrEmpty(auth.AccessToken))
        {
            request.Headers.Add("Access-Token", auth.AccessToken);
        }
    }
    
    /// <summary>
    /// 执行OAuth接口请求（包装方法，保持向后兼容）
    /// </summary>
    private async Task<T> ExecuteOAuthRequestAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var httpClient = await GetHttpClientAsync();
        return await httpClient.ExecuteOAuthRequestAsync<T>(request, cancellationToken);
    }
    
    /// <summary>
    /// 从授权信息中获取广告主ID
    /// </summary>
    private string GetAdvertiserId(AdPlatformAuth auth)
    {
        return auth.AdditionalParams?["advertiser_id"] ?? "0";
    }
    
    // ========== 广告发布功能实现 ==========
    
    public async Task<PublishResult> PublishCampaignAsync(
        string campaignId,
        AdPlatformAuth auth,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("发布巨量引擎广告系列: {CampaignId}", campaignId);
        
        try
        {
            var advertiserId = GetAdvertiserId(auth);
            var body = new
            {
                advertiser_id = long.Parse(advertiserId),
                campaign_ids = new[] { long.Parse(campaignId) },
                operation = "enable"
            };
            
            var request = await CreateRequestAsync(
                HttpMethod.Post,
                "campaign/update_status/",
                auth,
                body);
            
            var response = await ExecuteRequestAsync<ByteDanceUpdateStatusResponse>(request, cancellationToken);
            
            return new PublishResult
            {
                ItemId = campaignId,
                Success = response.Success ?? false,
                PlatformItemId = campaignId,
                Message = response.Success == true ? "发布成功" : "发布失败"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "发布巨量引擎广告系列失败: {CampaignId}", campaignId);
            return new PublishResult
            {
                ItemId = campaignId,
                Success = false,
                Message = ex.Message
            };
        }
    }
    
    /// <summary>
    /// 发布广告（调用创建接口，设置 operation = "ENABLE" 来创建并启用广告）
    /// 根据巨量引擎文档，发布广告应使用创建接口 promotion/create/，设置 operation = "ENABLE"
    /// </summary>
    public async Task<PublishResult> PublishAdAsync(
        string adId,
        AdPlatformAuth auth,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("发布巨量引擎广告: {AdId}", adId);
        
        try
        {
            var projectId = auth.AdditionalParams?["project_id"];
            var adInfoJson = auth.AdditionalParams?["ad_info"];
            
            // 验证必要参数
            if (string.IsNullOrEmpty(projectId))
            {
                return new PublishResult
                {
                    ItemId = adId,
                    Success = false,
                    Message = "缺少项目ID（project_id），无法发布广告"
                };
            }
            
            if (string.IsNullOrEmpty(adInfoJson))
            {
                return new PublishResult
                {
                    ItemId = adId,
                    Success = false,
                    Message = "缺少广告信息，无法发布广告"
                };
            }
            
            // 确保不设置 create_only 标记，这样会使用默认的 operation = "ENABLE"
            if (auth.AdditionalParams != null && auth.AdditionalParams.ContainsKey("create_only"))
            {
                auth.AdditionalParams.Remove("create_only");
            }
            
            // 调用创建接口，设置 operation = "ENABLE" 来创建并启用广告
            // CreatePromotionAsync 默认会设置 operation = "ENABLE"（除非设置了 create_only = "true"）
            _logger.LogInformation("调用创建接口发布广告（创建并启用）: AdId={AdId}, ProjectId={ProjectId}", adId, projectId);
            
            return await CreatePromotionAsync(adId, auth, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "发布巨量引擎广告失败: {AdId}", adId);
            return new PublishResult
            {
                ItemId = adId,
                Success = false,
                Message = ex.Message
            };
        }
    }
    
    /// <summary>
    /// 检查广告是否已在平台存在
    /// </summary>
    private async Task<bool> CheckAdExistsAsync(string adId, AdPlatformAuth auth, CancellationToken cancellationToken)
    {
        try
        {
            var advertiserId = GetAdvertiserId(auth);
            var body = new
            {
                advertiser_id = long.Parse(advertiserId),
                ad_ids = new[] { long.Parse(adId) }
            };
            var request = await CreateRequestAsync(
                HttpMethod.Get,
                "ad/get/",
                auth,
                body);
            
            var response = await ExecuteRequestAsync<ByteDanceAdResponse>(request, cancellationToken);
            return response.List != null && response.List.Any();
        }
        catch
        {
            // 如果查询失败，假设广告不存在
            return false;
        }
    }
    
    /// <summary>
    /// 创建广告（使用巨量引擎升级版API: promotion/create/）
    /// 按照接口文档完整实现：https://open.oceanengine.com/labels/7/docs/1740946299496459
    /// </summary>
    /// <summary>
    /// 创建广告到平台（不启用）
    /// 注意：此方法只负责创建广告，不负责启用
    /// 如需启用广告，请调用 PublishAdAsync
    /// </summary>
    public async Task<PublishResult> CreatePromotionAsync(
        string adId,
        AdPlatformAuth auth,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("========== 开始创建巨量引擎广告 ==========");
            _logger.LogInformation("入参 - AdId: {AdId}", adId);
            
            var advertiserId = GetAdvertiserId(auth);
            var projectId = auth.AdditionalParams?["project_id"];
            var adInfoJson = auth.AdditionalParams?["ad_info"];
            
            _logger.LogInformation("入参 - AdvertiserId: {AdvertiserId}, ProjectId: {ProjectId}", advertiserId, projectId);
            
            // 记录 AdditionalParams 的关键信息（不记录敏感信息）
            if (auth.AdditionalParams != null)
            {
                var safeParams = new Dictionary<string, string>();
                foreach (var kvp in auth.AdditionalParams)
                {
                    // 只记录非敏感字段，敏感字段只记录是否存在
                    if (kvp.Key == "ad_info" || kvp.Key == "campaign_info")
                    {
                        safeParams[kvp.Key] = !string.IsNullOrEmpty(kvp.Value) ? $"[已设置，长度:{kvp.Value.Length}]" : "[未设置]";
                    }
                    else
                    {
                        safeParams[kvp.Key] = kvp.Value ?? "[null]";
                    }
                }
                _logger.LogInformation("入参 - AdditionalParams: {Params}", 
                    System.Text.Json.JsonSerializer.Serialize(safeParams));
            }
            
            // 记录 Token 信息（部分信息，不完整记录）
            if (auth != null)
            {
                var tokenInfo = !string.IsNullOrEmpty(auth.AccessToken) 
                    ? $"已设置(长度:{auth.AccessToken.Length})" 
                    : "未设置";
                _logger.LogInformation("入参 - AccessToken: {TokenInfo}", tokenInfo);
                
                if (auth.AccessToken != null && auth.AccessToken.Length > 10)
                {
                    _logger.LogInformation("入参 - AccessToken前缀: {TokenPrefix}...", auth.AccessToken.Substring(0, 10));
                }
            }
            
            if (string.IsNullOrEmpty(projectId))
            {
                throw new ArgumentException("缺少项目ID（project_id），无法创建广告");
            }
            
            if (string.IsNullOrEmpty(adInfoJson))
            {
                throw new ArgumentException("缺少广告信息，无法创建广告");
            }
            
            // 解析广告信息
            var adInfo = JsonSerializer.Deserialize<Dictionary<string, object>>(adInfoJson);
            if (adInfo == null)
            {
                throw new ArgumentException("广告信息格式错误");
            }
            
            // 记录 adInfo 的关键字段
            _logger.LogInformation("入参 - AdInfo关键字段: AdName={AdName}, AdType={AdType}, Headline={Headline}, ImageUrl={ImageUrl}, VideoUrl={VideoUrl}, FinalUrl={FinalUrl}",
                adInfo.GetValueOrDefault("adName")?.ToString() ?? "[null]",
                adInfo.GetValueOrDefault("adType")?.ToString() ?? "[null]",
                adInfo.GetValueOrDefault("headline")?.ToString() ?? "[null]",
                adInfo.GetValueOrDefault("imageUrl")?.ToString() ?? "[null]",
                adInfo.GetValueOrDefault("videoUrl")?.ToString() ?? "[null]",
                adInfo.GetValueOrDefault("finalUrl")?.ToString() ?? "[null]");
            
            // 验证并处理广告名称（必填，1-50个字，两个英文字符占1个字）
            var adName = adInfo.GetValueOrDefault("adName")?.ToString()?.Trim() ?? $"广告_{adId}";
            var nameValidation = _validator.ValidateAdName(adName);
            if (!nameValidation.IsValid)
            {
                throw new ArgumentException(nameValidation.ErrorMessage);
            }
            
            // 判断创建时是否启用
            // 如果 AdditionalParams 中有 "create_only" = "true"，则创建为 DISABLE 状态
            // 否则默认为 ENABLE（创建后直接启用，保持向后兼容）
            var createOnly = auth.AdditionalParams?.GetValueOrDefault("create_only") == "true";
            var operation = createOnly ? "DISABLE" : "ENABLE";
            
            // 构建创建广告的请求体（基础参数）
            var body = new Dictionary<string, object>
            {
                ["advertiser_id"] = long.Parse(advertiserId),
                ["project_id"] = long.Parse(projectId),
                ["name"] = adName,
                ["operation"] = operation // 根据 create_only 参数决定是否启用
            };
            
            // ========== 构建 promotion_materials（必填） ==========
            var promotionMaterials = new Dictionary<string, object>();
            
            // 视频素材（video_material_list 与 image_material_list 最少传入一种）
            if (adInfo.ContainsKey("videoUrl") && !string.IsNullOrEmpty(adInfo["videoUrl"]?.ToString()))
            {
                var videoId = adInfo["videoUrl"].ToString()!.Trim();
                var videoCoverId = adInfo.GetValueOrDefault("imageUrl")?.ToString()?.Trim();
                
                // 如果videoId看起来像URL，记录警告
                if (videoId.StartsWith("http://") || videoId.StartsWith("https://"))
                {
                    _logger.LogWarning("videoUrl 看起来是URL而不是视频ID，可能需要先上传视频获取ID: {VideoUrl}", videoId);
                }
                
                // video_cover_id 在视频素材时是条件必填（根据接口文档）
                if (string.IsNullOrEmpty(videoCoverId))
                {
                    throw new ArgumentException("视频素材缺少 video_cover_id（视频封面图片ID），这是必填项。请提供图片ID或先上传图片获取ID。");
                }
                
                // 如果videoCoverId是URL，先上传图片获取ID
                string finalVideoCoverId;
                if (videoCoverId.StartsWith("http://") || videoCoverId.StartsWith("https://"))
                {
                    _logger.LogInformation("检测到视频封面图片URL，开始上传到巨量引擎获取图片ID: {ImageUrl}", videoCoverId);
                    try
                    {
                        finalVideoCoverId = await _materialService.UploadImageByUrlAsync(advertiserId, videoCoverId, auth, cancellationToken);
                        _logger.LogInformation("视频封面图片上传成功，获取到图片ID: {ImageId}", finalVideoCoverId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "上传视频封面图片到巨量引擎失败: {ImageUrl}", videoCoverId);
                        throw new InvalidOperationException($"上传视频封面图片到巨量引擎失败: {ex.Message}。请确保图片URL可公开访问。", ex);
                    }
                }
                else
                {
                    finalVideoCoverId = videoCoverId;
                }
                
                promotionMaterials["video_material_list"] = new[]
                {
                    new Dictionary<string, object>
                    {
                        ["image_mode"] = "CREATIVE_IMAGE_MODE_VIDEO", // 横版视频，也可根据实际情况选择 CREATIVE_IMAGE_MODE_VIDEO_VERTICAL
                        ["video_id"] = videoId,
                        ["video_cover_id"] = finalVideoCoverId
                    }
                };
            }
            
            // 图片素材（video_material_list 与 image_material_list 最少传入一种）
            if (adInfo.ContainsKey("imageUrl") && !string.IsNullOrEmpty(adInfo["imageUrl"]?.ToString()) && 
                !promotionMaterials.ContainsKey("video_material_list"))
            {
                var imageUrlOrId = adInfo["imageUrl"].ToString()!.Trim();
                string imageId;
                
                // 如果imageUrlOrId是URL，先上传图片获取ID
                if (imageUrlOrId.StartsWith("http://") || imageUrlOrId.StartsWith("https://"))
                {
                    _logger.LogInformation("检测到图片URL，开始上传到巨量引擎获取图片ID: {ImageUrl}", imageUrlOrId);
                    try
                    {
                        imageId = await _materialService.UploadImageByUrlAsync(advertiserId, imageUrlOrId, auth, cancellationToken);
                        _logger.LogInformation("图片上传成功，获取到图片ID: {ImageId}", imageId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "上传图片到巨量引擎失败: {ImageUrl}", imageUrlOrId);
                        throw new InvalidOperationException($"上传图片到巨量引擎失败: {ex.Message}。请确保图片URL可公开访问。", ex);
                    }
                }
                else
                {
                    // 已经是图片ID，直接使用
                    imageId = imageUrlOrId;
                }
                
                promotionMaterials["image_material_list"] = new[]
                {
                    new Dictionary<string, object>
                    {
                        ["image_mode"] = "CREATIVE_IMAGE_MODE_SMALL", // 小图，也可根据实际情况选择其他类型
                        ["images"] = new[]
                        {
                            new Dictionary<string, object>
                            {
                                ["image_id"] = imageId
                            }
                        }
                    }
                };
            }
            
            // 确保至少有一种素材
            if (!promotionMaterials.ContainsKey("video_material_list") && 
                !promotionMaterials.ContainsKey("image_material_list"))
            {
                throw new ArgumentException("创建广告需要至少提供视频素材或图片素材");
            }
            
            // 标题素材（必填，非直播链路，上限10个，长度5-30个字）
            var titleMaterialList = new List<Dictionary<string, object>>();
            var headline = adInfo.GetValueOrDefault("headline")?.ToString()?.Trim();
            
            if (string.IsNullOrEmpty(headline))
            {
                // 如果没有标题，使用广告名称（但需要确保长度符合要求）
                headline = adName;
            }
            
            // 验证标题长度（5-30个字，两个英文字符占1位）
            var titleValidation = _validator.ValidateHeadline(headline);
            if (!titleValidation.IsValid)
            {
                if (titleValidation.ErrorMessage?.Contains("超过") == true)
                {
                    // 如果超过30个字，需要截取
                    headline = _validator.TruncateToCharCount(headline, ByteDanceConstants.MaxHeadlineLength);
                    _logger.LogWarning("标题长度超过30个字，已自动截取: 内容={Headline}", headline);
                }
                else
                {
                    throw new ArgumentException(titleValidation.ErrorMessage);
                }
            }
            
            titleMaterialList.Add(new Dictionary<string, object>
            {
                ["title"] = headline
            });
            promotionMaterials["title_material_list"] = titleMaterialList;
            
            // 落地页素材（external_url_material_list，条件必填）
            // 当landing_type = APP 且 download_type = EXTERNAL_URL 时，至少传入一个
            // 当landing_type = LINK 和 SHOP 类型时，可能需要传入
            var externalUrl = adInfo.GetValueOrDefault("finalUrl")?.ToString()?.Trim() 
                           ?? adInfo.GetValueOrDefault("displayUrl")?.ToString()?.Trim();
            if (!string.IsNullOrEmpty(externalUrl))
            {
                // 验证URL格式（应该是https）
                if (!externalUrl.StartsWith("https://"))
                {
                    _logger.LogWarning("落地页链接不是https格式: {Url}", externalUrl);
                }
                promotionMaterials["external_url_material_list"] = new[] { externalUrl };
            }
            
            // 行动号召文案（必填，字数限制：[2-6]，数组上限为10）
            var callToActionButtons = new List<string> { "立即查看" };
            // 验证每个按钮的字数
            foreach (var button in callToActionButtons)
            {
                var buttonValidation = _validator.ValidateCallToAction(button);
                if (!buttonValidation.IsValid)
                {
                    _logger.LogWarning("行动号召文案长度不符合要求: {Button}, {Error}", button, buttonValidation.ErrorMessage);
                }
            }
            promotionMaterials["call_to_action_buttons"] = callToActionButtons;
            
            body["promotion_materials"] = promotionMaterials;
            
            // ========== 广告预算与出价（条件必填） ==========
            // 根据接口文档：
            // budget_mode: 可选，默认值 BUDGET_MODE_DAY（日预算）
            // budget: 条件必填
            // 当pricing=CPM/CPC时，日预算≥100；当pricing=oCPM/oCPC时，日预算≥300
            // 总预算范围：300-9999999
            
            // 从 ad_info 或 AdditionalParams 中获取预算信息
            decimal? budget = null;
            string? budgetMode = null;
            
            // 优先从 ad_info 中获取
            if (adInfo.ContainsKey("budget"))
            {
                var budgetValue = adInfo["budget"];
                if (budgetValue != null && decimal.TryParse(budgetValue.ToString(), out var budgetVal))
                {
                    budget = budgetVal;
                }
            }
            
            if (adInfo.ContainsKey("budget_mode"))
            {
                budgetMode = adInfo["budget_mode"]?.ToString();
            }
            else if (adInfo.ContainsKey("budgetType"))
            {
                // 兼容 budgetType 字段（Lifetime -> BUDGET_MODE_TOTAL）
                var budgetType = adInfo["budgetType"]?.ToString();
                budgetMode = budgetType == "Lifetime" ? "BUDGET_MODE_TOTAL" : "BUDGET_MODE_DAY";
            }
            
            // 如果 ad_info 中没有，尝试从 AdditionalParams 中获取
            if (!budget.HasValue)
            {
                var budgetFromParams = auth.AdditionalParams?.GetValueOrDefault("budget");
                if (!string.IsNullOrEmpty(budgetFromParams) && decimal.TryParse(budgetFromParams, out var budgetVal))
                {
                    budget = budgetVal;
                }
            }
            
            if (string.IsNullOrEmpty(budgetMode))
            {
                budgetMode = auth.AdditionalParams?.GetValueOrDefault("budget_mode");
            }
            
            // 如果没有获取到预算，设置默认值（根据接口文档，日预算最低300元）
            if (!budget.HasValue)
            {
                budget = 300; // 默认日预算300元（满足 oCPM/oCPC 的最低要求）
                _logger.LogWarning("未获取到预算信息，使用默认值300元");
            }
            
            if (string.IsNullOrEmpty(budgetMode))
            {
                budgetMode = "BUDGET_MODE_DAY"; // 默认日预算（接口文档默认值）
            }
            
            body["budget_mode"] = budgetMode;
            body["budget"] = budget.Value;
            
            // 出价参数（条件必填，取决于出价方式）
            // 根据接口文档：
            // bid: 当pricing为CPC、CPM出价方式时必填
            // cpa_bid: 当pricing为OCPM、OCPC出价方式时必填
            
            // 从 ad_info 或 AdditionalParams 中获取出价信息
            string? bidType = null;
            decimal? bidAmount = null;
            decimal? targetCpa = null;
            
            // 优先从 ad_info 中获取
            bidType = adInfo.GetValueOrDefault("bid_type")?.ToString() 
                   ?? adInfo.GetValueOrDefault("bidType")?.ToString(); // 兼容大小写
            
            var bidAmountValue = adInfo.GetValueOrDefault("bid_amount") 
                              ?? adInfo.GetValueOrDefault("bidAmount"); // 兼容大小写
            if (bidAmountValue != null && decimal.TryParse(bidAmountValue.ToString(), out var bid))
            {
                bidAmount = bid;
            }
            
            var targetCpaValue = adInfo.GetValueOrDefault("cpa_bid")
                              ?? adInfo.GetValueOrDefault("target_cpa")
                              ?? adInfo.GetValueOrDefault("targetCpa"); // 兼容多种命名
            if (targetCpaValue != null && decimal.TryParse(targetCpaValue.ToString(), out var cpa))
            {
                targetCpa = cpa;
            }
            
            // 如果 ad_info 中没有，尝试从 AdditionalParams 中获取
            if (string.IsNullOrEmpty(bidType))
            {
                bidType = auth.AdditionalParams?.GetValueOrDefault("bid_type")
                       ?? auth.AdditionalParams?.GetValueOrDefault("bidType");
            }
            
            if (!bidAmount.HasValue)
            {
                var bidAmountFromParams = auth.AdditionalParams?.GetValueOrDefault("bid_amount")
                                       ?? auth.AdditionalParams?.GetValueOrDefault("bidAmount");
                if (!string.IsNullOrEmpty(bidAmountFromParams) && decimal.TryParse(bidAmountFromParams, out var bidVal))
                {
                    bidAmount = bidVal;
                }
            }
            
            if (!targetCpa.HasValue)
            {
                var targetCpaFromParams = auth.AdditionalParams?.GetValueOrDefault("cpa_bid")
                                       ?? auth.AdditionalParams?.GetValueOrDefault("target_cpa")
                                       ?? auth.AdditionalParams?.GetValueOrDefault("targetCpa");
                if (!string.IsNullOrEmpty(targetCpaFromParams) && decimal.TryParse(targetCpaFromParams, out var cpaVal))
                {
                    targetCpa = cpaVal;
                }
            }
            
            // 如果没有获取到出价类型，使用默认值
            if (string.IsNullOrEmpty(bidType))
            {
                bidType = "CPC"; // 默认CPC出价
            }
            
            if (bidType == "CPC" || bidType == "CPM")
            {
                // CPC/CPM 出价方式
                if (bidAmount.HasValue)
                {
                    if (bidType == "CPM")
                    {
                        if (bidAmount < 4 || bidAmount > 100)
                        {
                            _logger.LogWarning("CPM出价范围应为4-100，当前值: {Bid}", bidAmount);
                        }
                    }
                    else if (bidType == "CPC")
                    {
                        if (bidAmount < 0.1m || bidAmount > 100)
                        {
                            _logger.LogWarning("CPC出价范围应为0.1-100，当前值: {Bid}", bidAmount);
                        }
                    }
                    body["bid"] = bidAmount.Value;
                }
                else
                {
                    // 如果没有出价，使用默认值
                    body["bid"] = 0.5m; // 默认CPC出价0.5元
                    _logger.LogWarning("未获取到出价信息，使用默认CPC出价0.5元");
                }
            }
            else if (bidType == "CPA" || bidType == "OCPM" || bidType == "OCPC")
            {
                // OCPM/OCPC 出价方式
                if (targetCpa.HasValue)
                {
                    if (targetCpa < 0.01m || targetCpa > 10000)
                    {
                        _logger.LogWarning("目标转化出价范围应为0.01-10000，当前值: {CpaBid}", targetCpa);
                    }
                    body["cpa_bid"] = targetCpa.Value;
                }
                else if (bidAmount.HasValue)
                {
                    // 如果没有targetCpa，使用bidAmount作为cpa_bid
                    body["cpa_bid"] = bidAmount.Value;
                }
                else
                {
                    // 如果没有出价，使用默认值
                    body["cpa_bid"] = 10m; // 默认CPA出价10元
                    _logger.LogWarning("未获取到CPA出价信息，使用默认值10元");
                }
            }
            
            // ========== 创意设置 ==========
            // source（条件必填）：当landing_type = LINK、MICRO_GAME、SHOP、QUICK_APP、DPA 时必填
            // 字数限制：[2-10]（英文字符限制：[4-20]）
            body["source"] = "广告平台";
            
            // is_comment_disable: ON（启用，默认值）或 OFF（不启用）
            body["is_comment_disable"] = "ON";
            
            // ad_download_status: ON（启用）或 OFF（不启用，默认值）
            body["ad_download_status"] = "OFF";
            
            // ========== 发送请求 ==========
            // 注意：此接口使用 v3.0 API，需要直接指定完整URL
            var url = "https://api.oceanengine.com/open_api/v3.0/promotion/create/";
            
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
            AddAccessTokenHeader(httpRequest, auth);
            
            var json = JsonSerializer.Serialize(body, new JsonSerializerOptions
            {
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                WriteIndented = false
            });
            httpRequest.Content = new StringContent(json, Encoding.UTF8, "application/json");
            
            _logger.LogInformation("========== 创建巨量引擎广告请求 ==========");
            _logger.LogInformation("AdId: {AdId}, ProjectId: {ProjectId}, AdvertiserId: {AdvertiserId}", 
                adId, projectId, advertiserId);
            _logger.LogInformation("Operation: {Operation}, AdName: {AdName}", operation, adName);
            _logger.LogInformation("Budget: {Budget}, BudgetMode: {BudgetMode}", budget, budgetMode);
            _logger.LogInformation("BidType: {BidType}, BidAmount: {BidAmount}, TargetCpa: {TargetCpa}", 
                bidType ?? "[null]", bidAmount, targetCpa);
            _logger.LogInformation("完整请求体: {RequestBody}", json);
            
            var result = await ExecuteRequestAsync<ByteDancePromotionCreateResponse>(httpRequest, cancellationToken);
            
            var promotionId = result.PromotionId?.ToString() ?? adId;
            
            _logger.LogInformation("广告创建成功: AdId={AdId}, PromotionId={PromotionId}", adId, promotionId);
            
            return new PublishResult
            {
                ItemId = adId,
                Success = true,
                PlatformItemId = promotionId,
                Message = "广告创建成功"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("========== 创建巨量引擎广告失败 ==========");
            _logger.LogError(ex, "创建巨量引擎广告失败: AdId={AdId}, 异常类型: {ExceptionType}, 异常消息: {Message}", 
                adId, ex.GetType().Name, ex.Message);
            
            // 记录内部异常信息
            if (ex.InnerException != null)
            {
                _logger.LogError("内部异常: {InnerExceptionType}, 消息: {InnerMessage}", 
                    ex.InnerException.GetType().Name, ex.InnerException.Message);
            }
            
            // 记录堆栈跟踪（仅前500个字符）
            if (!string.IsNullOrEmpty(ex.StackTrace))
            {
                var stackTracePreview = ex.StackTrace.Length > 500 
                    ? ex.StackTrace.Substring(0, 500) + "..." 
                    : ex.StackTrace;
                _logger.LogError("堆栈跟踪（前500字符）: {StackTrace}", stackTracePreview);
            }
            
            return new PublishResult
            {
                ItemId = adId,
                Success = false,
                Message = $"创建广告失败: {ex.Message}"
            };
        }
    }
    
    public async Task<List<PublishResult>> PublishAdsAsync(
        List<string> adIds,
        AdPlatformAuth auth,
        CancellationToken cancellationToken = default)
    {
        var results = new List<PublishResult>();
        
        foreach (var adId in adIds)
        {
            var result = await PublishAdAsync(adId, auth, cancellationToken);
            results.Add(result);
        }
        
        return results;
    }
    
    public async Task<PublishStatus> GetPublishStatusAsync(
        string adId,
        AdPlatformAuth auth,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var advertiserId = GetAdvertiserId(auth);
            var body = new
            {
                advertiser_id = long.Parse(advertiserId),
                ad_ids = new[] { long.Parse(adId) }
            };
            var request = await CreateRequestAsync(
                HttpMethod.Get,
                "ad/get/",
                auth,
                body);
            
            var response = await ExecuteRequestAsync<ByteDanceAdResponse>(request, cancellationToken);
            
            var ad = response.List?.FirstOrDefault();
            if (ad == null)
            {
                return new PublishStatus
                {
                    ItemId = adId,
                    Status = "NotFound"
                };
            }
            
            return new PublishStatus
            {
                ItemId = adId,
                Status = ad.Status == "AD_STATUS_DELIVERY_OK" ? "Published" : "Draft",
                PublishAt = ad.CreateTime
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取巨量引擎广告发布状态失败: {AdId}", adId);
            return new PublishStatus
            {
                ItemId = adId,
                Status = "Failed"
            };
        }
    }
    
    // ========== 归因数据获取功能实现 ==========
    
    public async Task<List<AdAttributionData>> GetAttributionDataAsync(
        AttributionDataRequest request,
        AdPlatformAuth auth,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("获取巨量引擎归因数据: {StartDate} - {EndDate}", 
            request.StartDate, request.EndDate);
        
        try
        {
            var advertiserId = GetAdvertiserId(auth);
            var body = new
            {
                advertiser_id = long.Parse(advertiserId),
                start_date = request.StartDate.ToString("yyyy-MM-dd"),
                end_date = request.EndDate.ToString("yyyy-MM-dd"),
                campaign_ids = !string.IsNullOrEmpty(request.CampaignId) 
                    ? new[] { long.Parse(request.CampaignId) } 
                    : null,
                ad_ids = !string.IsNullOrEmpty(request.AdId) 
                    ? new[] { long.Parse(request.AdId) } 
                    : null,
                event_type = request.EventType,
                attribution_model = request.AttributionModel
            };
            
            var httpRequest = await CreateRequestAsync(
                HttpMethod.Post,
                "tools/attribution/get/",
                auth,
                body);
            
            var response = await ExecuteRequestAsync<ByteDanceAttributionResponse>(httpRequest, cancellationToken);
            
            return response.List?.Select(item => new AdAttributionData
            {
                AttributionId = item.AttributionId ?? Guid.NewGuid().ToString(),
                CampaignId = item.CampaignId?.ToString(),
                AdId = item.AdId?.ToString(),
                EventType = item.EventType ?? "Conversion",
                EventTime = item.EventTime ?? DateTime.UtcNow,
                ClickId = item.ClickId,
                ConversionId = item.ConversionId,
                ConversionType = item.ConversionType,
                ConversionValue = item.ConversionValue,
                AttributionModel = item.AttributionModel,
                UserId = item.UserId,
                DeviceId = item.DeviceId,
                AdditionalData = JsonSerializer.Deserialize<Dictionary<string, object>>(item.DataJson ?? "{}")
            }).ToList() ?? new List<AdAttributionData>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取巨量引擎归因数据失败");
            throw;
        }
    }
    
    public async Task<int> SyncAttributionDataAsync(
        string accountId,
        DateTime startDate,
        DateTime endDate,
        AdPlatformAuth auth,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("同步巨量引擎归因数据: {AccountId}, {StartDate} - {EndDate}", 
            accountId, startDate, endDate);
        
        var request = new AttributionDataRequest
        {
            AccountId = accountId,
            StartDate = startDate,
            EndDate = endDate
        };
        
        var attributionData = await GetAttributionDataAsync(request, auth, cancellationToken);
        
        return attributionData.Count;
    }
    
    // ========== 账户管理 ==========
    
    /// <summary>
    /// 获取账户列表（使用OAuth2.0授权接口获取已授权账户）
    /// 
    /// 注意：此接口返回的是已授权的账户列表，可能包括：
    /// - 广告主（Advertiser）：account_role = ADVERTISER
    /// - 工作台账户（Customer Center Account）：account_role = CUSTOMER_ADMIN/CUSTOMER_OPERATOR等
    /// - 代理商账户：account_role = AGENT
    /// - 抖音号：account_role = PLATFORM_ROLE_AWEME
    /// - 其他类型的账户
    /// 
    /// 参考文档：https://open.oceanengine.com/labels/7/docs/1696710506574848
    /// </summary>
    public async Task<List<AdAccountInfo>> GetAccountsAsync(
        AdPlatformAuth auth, 
        string? parentAccountId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 使用OAuth2.0授权接口获取已授权账户列表
            // 接口地址：https://api.oceanengine.com/open_api/oauth2/advertiser/get/
            // 注意：虽然接口路径包含"advertiser"，但实际返回的是所有已授权的账户类型
            // 请求方法：GET
            // 请求参数：access_token（作为查询参数）
            
            _logger.LogInformation("开始获取巨量引擎已授权账户列表，AccessToken长度: {TokenLength}", 
                auth.AccessToken?.Length ?? 0);
            
            if (string.IsNullOrEmpty(auth.AccessToken))
            {
                throw new ArgumentException("AccessToken不能为空");
            }
            
            // OAuth接口使用不同的基础URL
            var oauthUrl = $"https://api.oceanengine.com/open_api/oauth2/advertiser/get/?access_token={Uri.EscapeDataString(auth.AccessToken)}";
            
            var request = new HttpRequestMessage(HttpMethod.Get, oauthUrl);
            
            // 添加 Access-Token 请求头（巨量引擎要求）
            AddAccessTokenHeader(request, auth);
            
            var response = await ExecuteOAuthRequestAsync<ByteDanceOAuthAdvertiserListResponse>(request, cancellationToken);
            
            // 检查响应码
            if (response.Code != 0)
            {
                throw new Exception($"获取已授权账户列表失败: Code={response.Code}, Message={response.Message ?? "未知错误"}");
            }
            
            var accounts = new List<AdAccountInfo>();
            foreach (var advertiserInfo in response.Data?.List ?? new List<ByteDanceOAuthAdvertiser>())
            {
                // 只返回有效的账户（is_valid = true）
                if (advertiserInfo.IsValid != true)
                {
                    _logger.LogWarning("跳过无效账户: AdvertiserId={AdvertiserId}, AccountRole={AccountRole}, IsValid={IsValid}", 
                        advertiserInfo.AdvertiserId, advertiserInfo.AccountRole, advertiserInfo.IsValid);
                    continue;
                }
                
                // 根据账户角色确定账户类型和ID
                var accountInfo = CreateAccountInfoFromOAuthResponse(advertiserInfo);
                accounts.Add(accountInfo);
                
                _logger.LogInformation("已授权账户: AccountId={AccountId}, AdvertiserId={AdvertiserId}, Name={Name}, Role={Role}", 
                    accountInfo.AccountId, accountInfo.AdvertiserId, accountInfo.AccountName, accountInfo.AccountRole);
            }
            
            _logger.LogInformation("成功获取巨量引擎已授权账户列表，账户数量: {Count} (总返回: {Total})", 
                accounts.Count, response.Data?.List?.Count ?? 0);
            
            // 尝试获取工作台下的所有广告主（用于广告发布时的账号选择）
            // 从已授权账户中找到工作台账户
            var workspaceAccount = response.Data?.List?.FirstOrDefault(a => 
                a.IsValid == true && 
                (a.AccountRole == "CUSTOMER_ADMIN" || 
                 a.AccountRole == "CUSTOMER_OPERATOR" ||
                 a.AccountRole == "PLATFORM_ROLE_ENTERPRISE_BP_ADMIN" ||
                 a.AccountRole == "PLATFORM_ROLE_ENTERPRISE_BP_OPERATOR"));
            
            if (workspaceAccount != null)
            {
                try
                {
                    // 注意：当 account_role 为工作台角色时，advertiser_id 实际上对应的是工作台账户ID（cc_account_id）
                    var ccAccountId = workspaceAccount.AdvertiserId;
                    
                    _logger.LogInformation("发现工作台账户: CcAccountId={CcAccountId}, Role={Role}，开始获取工作台下所有广告主", 
                        ccAccountId, workspaceAccount.AccountRole);
                    
                    // 获取工作台下的所有广告主
                    var workspaceAdvertisers = await GetWorkspaceAccountsAsync(
                        auth, 
                        ccAccountId, 
                        accountSource: "AD", // 默认获取广告主账号
                        cancellationToken: cancellationToken);
                    
                    // 创建已授权账户ID集合，用于标记
                    var authorizedAccountIds = new HashSet<string>(
                        accounts.Where(a => !string.IsNullOrEmpty(a.AdvertiserId))
                               .Select(a => a.AdvertiserId!));
                    
                    // 合并工作台广告主列表，标记授权状态
                    foreach (var wsAdvertiser in workspaceAdvertisers)
                    {
                        // 如果广告主已存在（已授权），更新信息
                        var existingAccount = accounts.FirstOrDefault(a => 
                            !string.IsNullOrEmpty(a.AdvertiserId) && 
                            a.AdvertiserId == wsAdvertiser.AdvertiserId);
                        
                        if (existingAccount != null)
                        {
                            // 更新已授权账户的信息
                            existingAccount.AccountName = wsAdvertiser.AccountName;
                            existingAccount.AccountEmail = wsAdvertiser.AccountEmail;
                            existingAccount.Currency = wsAdvertiser.Currency;
                            existingAccount.Timezone = wsAdvertiser.Timezone;
                            existingAccount.Status = wsAdvertiser.Status;
                            existingAccount.Balance = wsAdvertiser.Balance;
                            existingAccount.AccountType = wsAdvertiser.AccountType;
                        }
                        else if (!string.IsNullOrEmpty(wsAdvertiser.AdvertiserId))
                        {
                            // 添加未授权的广告主（标记为未授权）
                            wsAdvertiser.IsAuthorized = false;
                            accounts.Add(wsAdvertiser);
                        }
                    }
                    
                    _logger.LogInformation("合并工作台广告主列表完成，总账户数: {Total}, 已授权: {Authorized}, 未授权: {Unauthorized}", 
                        accounts.Count, 
                        accounts.Count(a => a.IsAuthorized), 
                        accounts.Count(a => !a.IsAuthorized));
                }
                catch (Exception ex)
                {
                    // 如果获取工作台账户失败，不影响已授权账户的返回
                    _logger.LogWarning(ex, "获取工作台广告主列表失败，仅返回已授权账户");
                }
            }
            else
            {
                _logger.LogInformation("未发现工作台账户，仅返回已授权账户列表");
            }
            
            return accounts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取巨量引擎已授权账户列表失败");
            throw;
        }
    }
    
    /// <summary>
    /// 从OAuth响应创建账户信息
    /// 根据 account_role 正确设置账户类型和ID
    /// </summary>
    private AdAccountInfo CreateAccountInfoFromOAuthResponse(ByteDanceOAuthAdvertiser advertiserInfo)
    {
        var accountInfo = new AdAccountInfo
        {
            // 通用字段
            AccountName = advertiserInfo.AdvertiserName ?? $"账户_{advertiserInfo.AdvertiserId}",
            Status = "Active",
            Currency = "CNY",
            IsAuthorized = true,
            AccountRole = advertiserInfo.AccountRole,
            AccountStringId = advertiserInfo.AccountStringId
        };
        
        // 根据账户角色确定账户类型和ID
        switch (advertiserInfo.AccountRole)
        {
            case "ADVERTISER":
                // 广告主：advertiser_id 就是广告主ID
                accountInfo.AccountId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AdvertiserId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AccountType = "AD";
                break;
                
            case "CUSTOMER_ADMIN":
            case "CUSTOMER_OPERATOR":
            case "PLATFORM_ROLE_ENTERPRISE_BP_ADMIN":
            case "PLATFORM_ROLE_ENTERPRISE_BP_OPERATOR":
                // 工作台账户：advertiser_id 实际上对应工作台账户ID（cc_account_id）
                accountInfo.AccountId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.CustomerCenterAccountId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AccountType = "AD"; // 工作台账户本身不是广告主，但用于管理广告主
                break;
                
            case "PLATFORM_ROLE_AWEME":
                // 抖音号：使用 account_string_id（aweme_sec_uid）作为主ID
                accountInfo.AccountId = advertiserInfo.AccountStringId ?? advertiserInfo.AdvertiserId.ToString();
                accountInfo.AdvertiserId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AccountStringId = advertiserInfo.AccountStringId;
                accountInfo.AccountType = "AWEME";
                break;
                
            case "AGENT":
            case "CHILD_AGENT":
                // 代理商账户
                accountInfo.AccountId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AdvertiserId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AccountType = "AGENT";
                break;
                
            case "PLATFORM_ROLE_SHOP_ACCOUNT":
                // 抖音店铺账户
                accountInfo.AccountId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AdvertiserId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AccountType = "SHOP";
                break;
                
            case "PLATFORM_ROLE_LIFE":
                // 抖音来客账户
                accountInfo.AccountId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AdvertiserId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AccountType = "LIFE";
                break;
                
            default:
                // 其他类型：默认使用 advertiser_id
                accountInfo.AccountId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AdvertiserId = advertiserInfo.AdvertiserId.ToString();
                accountInfo.AccountType = "UNKNOWN";
                break;
        }
        
        return accountInfo;
    }
    
    /// <summary>
    /// 获取工作台下的广告主列表（用于广告发布时的账号选择）
    /// 
    /// 注意：此接口返回的是工作台账户（Customer Center Account）下管理的广告主（Advertiser）列表
    /// 接口地址：https://ad.oceanengine.com/open_api/2/customer_center/advertiser/list/
    /// 参考文档：https://open.oceanengine.com/labels/7/docs/1696710520884224
    /// </summary>
    public async Task<List<AdAccountInfo>> GetWorkspaceAccountsAsync(
        AdPlatformAuth auth,
        long ccAccountId,
        string? accountSource = null,  // AD/ENTERPRISE/LOCAL
        int page = 1,
        int pageSize = 100,
        string? accountNameFilter = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("开始获取工作台下的广告主列表: CcAccountId={CcAccountId}, AccountSource={AccountSource}, Page={Page}, PageSize={PageSize}", 
                ccAccountId, accountSource ?? "AD", page, pageSize);
            
            if (string.IsNullOrEmpty(auth.AccessToken))
            {
                throw new ArgumentException("AccessToken不能为空");
            }
            
            // 构建请求URL
            var baseUrl = "https://ad.oceanengine.com/open_api/2/customer_center/advertiser/list/";
            var queryParams = new List<string>
            {
                $"cc_account_id={ccAccountId}",
                $"page={page}",
                $"page_size={pageSize}"
            };
            
            if (!string.IsNullOrEmpty(accountSource))
            {
                queryParams.Add($"account_source={Uri.EscapeDataString(accountSource)}");
            }
            
            if (!string.IsNullOrEmpty(accountNameFilter))
            {
                // 账户名称过滤需要通过 filtering 参数传递
                queryParams.Add($"filtering={Uri.EscapeDataString(System.Text.Json.JsonSerializer.Serialize(new { account_name = accountNameFilter }))}");
            }
            
            var url = baseUrl + "?" + string.Join("&", queryParams);
            
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            
            // 添加 Access-Token 请求头
            AddAccessTokenHeader(request, auth);
            
            var response = await ExecuteOAuthRequestAsync<ByteDanceWorkspaceAccountListResponse>(request, cancellationToken);
            
            // 检查响应码
            if (response.Code != 0)
            {
                throw new Exception($"获取工作台广告主列表失败: Code={response.Code}, Message={response.Message ?? "未知错误"}");
            }
            
            var accounts = new List<AdAccountInfo>();
            foreach (var item in response.Data?.List ?? new List<ByteDanceWorkspaceAccount>())
            {
                // 工作台接口可能返回广告主或企业号
                if (item.AdvertiserId.HasValue)
                {
                    // 广告主账户
                    accounts.Add(new AdAccountInfo
                    {
                        AccountId = item.AdvertiserId.Value.ToString(),
                        AccountName = item.AdvertiserName ?? $"广告主_{item.AdvertiserId.Value}",
                        AdvertiserId = item.AdvertiserId.Value.ToString(), // 明确这是广告主ID
                        CustomerCenterAccountId = ccAccountId.ToString(), // 所属的工作台账户ID
                        Status = "Active",
                        Currency = "CNY",
                        AccountType = accountSource ?? "AD",
                        IsAuthorized = false, // 默认标记为未授权，后续会通过对比已授权列表更新
                        AccountRole = item.AdvertiserType ?? "ADVERTISER"
                    });
                }
                else if (!string.IsNullOrEmpty(item.EDouyinId))
                {
                    // 企业号账户
                    accounts.Add(new AdAccountInfo
                    {
                        AccountId = item.EDouyinId,
                        AccountName = item.EDouyinName ?? $"企业号_{item.EDouyinId}",
                        CustomerCenterAccountId = ccAccountId.ToString(), // 所属的工作台账户ID
                        Status = "Active",
                        Currency = "CNY",
                        AccountType = "ENTERPRISE",
                        IsAuthorized = false,
                        AccountRole = item.AdvertiserType ?? "ENTERPRISE"
                    });
                }
                else
                {
                    _logger.LogWarning("工作台广告主项缺少ID信息，跳过");
                    continue;
                }
            }
            
            _logger.LogInformation("成功获取工作台广告主列表，账户数量: {Count} (Page={Page}, Total={Total})", 
                accounts.Count, page, response.Data?.PageInfo?.TotalNumber ?? 0);
            
            // 如果还有更多页，递归获取（可选，根据需求决定是否获取所有页）
            if (response.Data?.PageInfo != null && 
                response.Data.PageInfo.TotalPage > page && 
                pageSize >= 100) // 只在页面大小足够大时才获取所有页
            {
                // 这里可以选择是否获取所有页，为了性能考虑，暂时只返回第一页
                // 如果需要获取所有页，可以在这里添加递归调用
            }
            
            return accounts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取工作台广告主列表失败: CcAccountId={CcAccountId}", ccAccountId);
            throw;
        }
    }
    
    /// <summary>
    /// 获取权限能力信息（简化版 - 默认拥有所有权限）
    /// </summary>
    public async Task<AdPlatformPermissions> GetPermissionsAsync(
        AdPlatformAuth auth, 
        CancellationToken cancellationToken = default)
    {
        return new AdPlatformPermissions
        {
            RetrievedAt = DateTime.UtcNow,
            PlatformScopes = auth.Scopes ?? new List<string>(),
            HasFullAccess = true // 默认拥有所有权限
        };
    }
    
    /// <summary>
    /// 获取账户信息
    /// </summary>
    public async Task<AdAccountInfo> GetAccountInfoAsync(string accountId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            // 根据巨量引擎API文档，使用GET请求，但参数通过请求体传递
            // GET /open_api/2/advertiser/info/
            var body = new
            {
                advertiser_ids = new[] { long.Parse(accountId) },
                fields = new[] { "id", "name", "status", "email", "timezone", "balance" }
            };
            
            var request = await CreateRequestAsync(
                HttpMethod.Get,
                "advertiser/info/",
                auth,
                body);
            
            var response = await ExecuteRequestAsync<ByteDanceAdvertiserInfoResponse>(request, cancellationToken);
            
            var advertiser = response.List?.FirstOrDefault();
            if (advertiser == null)
            {
                throw new ArgumentException($"广告主不存在: {accountId}");
            }
            
            return new AdAccountInfo
            {
                AccountId = accountId,
                AccountName = advertiser.Name ?? $"广告主_{accountId}",
                AccountEmail = advertiser.Email,
                Currency = "CNY",
                Timezone = advertiser.Timezone,
                Status = advertiser.Status == "STATUS_CONFIRM" ? "Active" : "Inactive",
                Balance = advertiser.Balance
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取巨量引擎账户信息失败: AccountId={AccountId}", accountId);
            throw;
        }
    }
    
    // ========== 广告系列管理 ==========
    
    /// <summary>
    /// 获取广告系列列表
    /// </summary>
    public async Task<List<AdCampaign>> GetCampaignsAsync(string accountId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            var body = new
            {
                advertiser_id = long.Parse(accountId),
                page = 1,
                page_size = 100
            };
            var request = await CreateRequestAsync(
                HttpMethod.Get,
                "campaign/get/",
                auth,
                body);
            
            var response = await ExecuteRequestAsync<ByteDanceCampaignListResponse>(request, cancellationToken);
            
            var campaigns = new List<AdCampaign>();
            foreach (var campaign in response.List ?? new List<ByteDanceCampaign>())
            {
                campaigns.Add(new AdCampaign
                {
                    CampaignId = campaign.CampaignId.ToString(),
                    CampaignName = campaign.CampaignName ?? "",
                    CampaignType = campaign.CampaignType ?? "NORMAL",
                    Status = MapCampaignStatus(campaign.Status),
                    Budget = campaign.Budget,
                    BudgetType = campaign.BudgetType == "BUDGET_MODE_DAY" ? "Daily" : "Lifetime",
                    StartDate = campaign.StartTime,
                    EndDate = campaign.EndTime,
                    Config = new Dictionary<string, object>
                    {
                        ["objective"] = campaign.Objective ?? "",
                        ["landing_type"] = campaign.LandingType ?? ""
                    }
                });
            }
            
            return campaigns;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取巨量引擎广告系列列表失败: AccountId={AccountId}", accountId);
            throw;
        }
    }
    
    /// <summary>
    /// 获取项目列表（巨量引擎升级版）
    /// 接口地址：https://api.oceanengine.com/open_api/v3.0/project/list/
    /// 参考文档：https://open.oceanengine.com/labels/34/docs/1740937147595776
    /// </summary>
    public async Task<List<AdCampaign>> GetProjectsAsync(string accountId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            // 使用 GET 请求，参数通过 QueryString 传递（根据文档要求）
            var queryParams = new List<string>
            {
                $"advertiser_id={Uri.EscapeDataString(accountId)}",
                "page=1",
                "page_size=100"
            };
            
            var queryString = string.Join("&", queryParams);
            var url = $"https://api.oceanengine.com/open_api/v3.0/project/list/?{queryString}";
            
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            AddAccessTokenHeader(request, auth);
            
            var response = await ExecuteRequestAsync<ByteDanceProjectListResponse>(request, cancellationToken);
            
            var projects = new List<AdCampaign>();
            foreach (var project in response.List ?? new List<ByteDanceProject>())
            {
                projects.Add(new AdCampaign
                {
                    CampaignId = project.ProjectId.ToString(),
                    CampaignName = project.ProjectName ?? "",
                    CampaignType = project.DeliveryMode ?? "MANUAL",
                    Status = MapCampaignStatus(project.Status),
                    Budget = project.Budget,
                    BudgetType = project.BudgetMode == "BUDGET_MODE_DAY" ? "Daily" : "Lifetime",
                    StartDate = project.StartTime,
                    EndDate = project.EndTime,
                    Config = new Dictionary<string, object>
                    {
                        ["landing_type"] = project.LandingType ?? "",
                        ["marketing_goal"] = project.MarketingGoal ?? "",
                        ["ad_type"] = project.AdType ?? ""
                    }
                });
            }
            
            return projects;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取巨量引擎项目列表失败: AccountId={AccountId}", accountId);
            throw;
        }
    }
    
    /// <summary>
    /// 创建广告系列（项目）
    /// 接口地址：https://api.oceanengine.com/open_api/v3.0/project/create/
    /// 参考文档：https://open.oceanengine.com/labels/7/docs/1740868093375503
    /// </summary>
    public async Task<AdCampaign> CreateCampaignAsync(string accountId, CreateCampaignRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            // 从Config中反序列化平台特定配置
            // 创建专门的反序列化选项，确保正确映射JsonPropertyName特性
            var deserializeOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = null, // 不使用命名策略，尊重JsonPropertyName特性
                PropertyNameCaseInsensitive = true, // 忽略大小写，提高兼容性
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };
            
            ByteDanceProjectConfig? config = null;
            if (request.Config != null && request.Config.TryGetValue("ByteDanceProjectConfig", out var configObj))
            {
                if (configObj is JsonElement jsonElement)
                {
                    // 直接反序列化JsonElement，这是推荐的方式
                    var jsonText = jsonElement.GetRawText();
                    _logger.LogDebug("从 JsonElement 反序列化 ByteDanceProjectConfig: JsonText={JsonText}", jsonText);
                    config = JsonSerializer.Deserialize<ByteDanceProjectConfig>(jsonElement, deserializeOptions);
                    
                    // 如果反序列化失败（关键字段为空），可能是驼峰命名问题，尝试转换后反序列化
                    if (config == null || (string.IsNullOrEmpty(config.LandingType) && string.IsNullOrEmpty(config.MarketingGoal) && string.IsNullOrEmpty(config.AdType)))
                    {
                        _logger.LogWarning("直接反序列化JsonElement失败，尝试转换驼峰命名为蛇形命名后反序列化: JsonText={JsonText}", jsonText);
                        var convertedJson = ConvertCamelCaseToSnakeCase(jsonText);
                        _logger.LogDebug("转换后的JSON: ConvertedJson={ConvertedJson}", convertedJson);
                        config = JsonSerializer.Deserialize<ByteDanceProjectConfig>(convertedJson, deserializeOptions);
                    }
                }
                else if (configObj is string configJson)
                {
                    _logger.LogDebug("从字符串反序列化 ByteDanceProjectConfig: ConfigJson={ConfigJson}", configJson);
                    config = JsonSerializer.Deserialize<ByteDanceProjectConfig>(configJson, deserializeOptions);
                    
                    // 如果反序列化失败，尝试转换驼峰命名
                    if (config == null || (string.IsNullOrEmpty(config.LandingType) && string.IsNullOrEmpty(config.MarketingGoal) && string.IsNullOrEmpty(config.AdType)))
                    {
                        _logger.LogWarning("从字符串反序列化失败，尝试转换驼峰命名为蛇形命名: ConfigJson={ConfigJson}", configJson);
                        var convertedJson = ConvertCamelCaseToSnakeCase(configJson);
                        config = JsonSerializer.Deserialize<ByteDanceProjectConfig>(convertedJson, deserializeOptions);
                    }
                }
                else
                {
                    var serialized = JsonSerializer.Serialize(configObj);
                    _logger.LogDebug("从对象序列化后反序列化 ByteDanceProjectConfig: Serialized={Serialized}", serialized);
                    config = JsonSerializer.Deserialize<ByteDanceProjectConfig>(serialized, deserializeOptions);
                    
                    // 如果反序列化失败，尝试转换驼峰命名
                    if (config == null || (string.IsNullOrEmpty(config.LandingType) && string.IsNullOrEmpty(config.MarketingGoal) && string.IsNullOrEmpty(config.AdType)))
                    {
                        _logger.LogWarning("从对象序列化后反序列化失败，尝试转换驼峰命名为蛇形命名: Serialized={Serialized}", serialized);
                        var convertedJson = ConvertCamelCaseToSnakeCase(serialized);
                        config = JsonSerializer.Deserialize<ByteDanceProjectConfig>(convertedJson, deserializeOptions);
                    }
                }
                
                // 记录反序列化结果
                if (config != null)
                {
                    _logger.LogDebug("反序列化后的配置: LandingType={LandingType}, MarketingGoal={MarketingGoal}, AdType={AdType}", 
                        config.LandingType, config.MarketingGoal, config.AdType);
                }
                else
                {
                    _logger.LogWarning("反序列化ByteDanceProjectConfig失败，结果为null");
                }
            }
            
            // 如果没有配置，创建一个默认配置（但必填参数需要验证）
            config ??= new ByteDanceProjectConfig();
            
            // 验证必填参数
            ValidateProjectConfig(config);
            
            // 构建请求体
            var body = BuildProjectCreateBody(accountId, request, config);
            
            // 使用 v3.0 API 的完整URL
            var url = "https://api.oceanengine.com/open_api/v3.0/project/create/";
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
            
            // 添加 Access-Token 请求头
            if (!string.IsNullOrEmpty(auth.AccessToken))
            {
                httpRequest.Headers.Add("Access-Token", auth.AccessToken);
            }
            
            // 设置请求体
            // 使用自定义的序列化选项，确保字段名符合API要求（snake_case）
            // 注意：配置类使用了JsonPropertyName属性，所以需要尊重这些属性名
            var jsonOptions = new JsonSerializerOptions
            {
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                WriteIndented = false,
                // 不使用PropertyNamingPolicy，因为配置类已经通过JsonPropertyName指定了字段名
                PropertyNamingPolicy = null
            };
            var json = JsonSerializer.Serialize(body, jsonOptions);
            httpRequest.Content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await ExecuteRequestAsync<ByteDanceProjectCreateResponse>(httpRequest, cancellationToken);
            
            // 获取创建的项目信息
            var projectId = response.ProjectId.ToString();
            var campaigns = await GetCampaignsAsync(accountId, auth, cancellationToken);
            var createdCampaign = campaigns.FirstOrDefault(c => c.CampaignId == projectId);
            
            if (createdCampaign == null)
            {
                throw new Exception("创建广告项目成功但无法获取项目信息");
            }
            
            return createdCampaign;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "创建巨量引擎广告系列失败: AccountId={AccountId}", accountId);
            throw;
        }
    }
    
    /// <summary>
    /// 验证项目配置的必填参数
    /// </summary>
    private void ValidateProjectConfig(ByteDanceProjectConfig config)
    {
        // ========== 基础必填字段验证 ==========
        if (string.IsNullOrEmpty(config.LandingType))
        {
            throw new ArgumentException("landing_type（推广目的）是必填参数");
        }
        
        // 验证推广目的允许值
        var allowedLandingTypes = new[] { "APP", "LINK", "MICRO_GAME", "SHOP", "QUICK_APP", "NATIVE_ACTION", "DPA" };
        if (!allowedLandingTypes.Contains(config.LandingType))
        {
            throw new ArgumentException($"landing_type（推广目的）的值 '{config.LandingType}' 不在允许列表中。允许值：{string.Join("、", allowedLandingTypes)}");
        }
        
        if (string.IsNullOrEmpty(config.MarketingGoal))
        {
            throw new ArgumentException("marketing_goal（营销场景）是必填参数");
        }
        
        // 验证营销场景允许值
        var allowedMarketingGoals = new[] { "VIDEO_AND_IMAGE", "LIVE" };
        if (!allowedMarketingGoals.Contains(config.MarketingGoal))
        {
            throw new ArgumentException($"marketing_goal（营销场景）的值 '{config.MarketingGoal}' 不在允许列表中。允许值：{string.Join("、", allowedMarketingGoals)}");
        }
        
        if (string.IsNullOrEmpty(config.AdType))
        {
            throw new ArgumentException("ad_type（广告类型）是必填参数");
        }
        
        // 验证广告类型允许值
        var allowedAdTypes = new[] { "ALL", "SEARCH" };
        if (!allowedAdTypes.Contains(config.AdType))
        {
            throw new ArgumentException($"ad_type（广告类型）的值 '{config.AdType}' 不在允许列表中。允许值：{string.Join("、", allowedAdTypes)}");
        }
        
        // ========== 参数组合限制验证 ==========
        // marketing_goal = LIVE 时，仅支持 ad_type = ALL
        if (config.MarketingGoal == "LIVE" && config.AdType != "ALL")
        {
            throw new ArgumentException("当marketing_goal = LIVE（直播）时，仅支持ad_type = ALL（通投广告）");
        }
        
        // ad_type = SEARCH 时，仅支持 inventory_catalog = MANUAL
        if (config.AdType == "SEARCH" && config.DeliveryRange?.InventoryCatalog == "UNIVERSAL_SMART")
        {
            throw new ArgumentException("当ad_type = SEARCH（搜索广告）时，仅支持inventory_catalog = MANUAL（首选媒体）");
        }
        
        // ========== 推广目的相关条件必填验证 ==========
        // 当landing_type = APP时，app_promotion_type必填
        if (config.LandingType == "APP" && string.IsNullOrEmpty(config.AppPromotionType))
        {
            throw new ArgumentException("当landing_type = APP时，app_promotion_type（子目标）是必填参数");
        }
        
        // 验证app_promotion_type允许值
        if (!string.IsNullOrEmpty(config.AppPromotionType))
        {
            var allowedAppPromotionTypes = new[] { "DOWNLOAD", "LAUNCH", "RESERVE" };
            if (!allowedAppPromotionTypes.Contains(config.AppPromotionType))
            {
                throw new ArgumentException($"app_promotion_type（子目标）的值 '{config.AppPromotionType}' 不在允许列表中。允许值：{string.Join("、", allowedAppPromotionTypes)}");
            }
        }
        
        // landing_type = APP 且 app_promotion_type = DOWNLOAD/LAUNCH 时，download_url必填
        if (config.LandingType == "APP" && 
            (config.AppPromotionType == "DOWNLOAD" || config.AppPromotionType == "LAUNCH") &&
            string.IsNullOrEmpty(config.DownloadUrl))
        {
            throw new ArgumentException("当landing_type = APP 且 app_promotion_type = DOWNLOAD/LAUNCH 时，download_url（下载链接）是必填参数");
        }
        
        // landing_type = APP 且 app_promotion_type = RESERVE 时，subscribe_url必填
        if (config.LandingType == "APP" && 
            config.AppPromotionType == "RESERVE" &&
            string.IsNullOrEmpty(config.SubscribeUrl))
        {
            throw new ArgumentException("当landing_type = APP 且 app_promotion_type = RESERVE 时，subscribe_url（预约下载链接）是必填参数");
        }
        
        // landing_type = APP 且 app_promotion_type = LAUNCH 时，launch_type必填
        if (config.LandingType == "APP" && 
            config.AppPromotionType == "LAUNCH" &&
            string.IsNullOrEmpty(config.LaunchType))
        {
            throw new ArgumentException("当landing_type = APP 且 app_promotion_type = LAUNCH 时，launch_type（调起方式）是必填参数");
        }
        
        // landing_type = MICRO_GAME 时，micro_promotion_type必填
        if (config.LandingType == "MICRO_GAME" && string.IsNullOrEmpty(config.MicroPromotionType))
        {
            throw new ArgumentException("当landing_type = MICRO_GAME 时，micro_promotion_type（小程序类型）是必填参数");
        }
        
        // landing_type = DPA 时，dpa_adtype必填
        if (config.LandingType == "DPA" && string.IsNullOrEmpty(config.DpaAdtype))
        {
            throw new ArgumentException("当landing_type = DPA 时，dpa_adtype（DPA广告类型）是必填参数");
        }
        
        // ========== 优化目标验证 ==========
        if (config.OptimizeGoal != null)
        {
            if (string.IsNullOrEmpty(config.OptimizeGoal.ExternalAction))
            {
                throw new ArgumentException("optimize_goal.external_action（优化目标）是必填参数");
            }
            
            // 条件必填：asset_ids 在某些场景下必填
            var needsAssetIds = false;
            var needsAssetIdsReason = "";
            
            // landing_type = APP 且子目标为 DOWNLOAD/LAUNCH 时，asset_ids必填
            if (config.LandingType == "APP" && 
                (config.AppPromotionType == "DOWNLOAD" || config.AppPromotionType == "LAUNCH"))
            {
                needsAssetIds = true;
                needsAssetIdsReason = "当landing_type = APP 且子目标为 DOWNLOAD/LAUNCH 时";
            }
            // landing_type = LINK/SHOP 且 asset_type = THIRDPARTY 时，asset_ids必填
            else if ((config.LandingType == "LINK" || config.LandingType == "SHOP") && 
                     config.AssetType == "THIRDPARTY")
            {
                needsAssetIds = true;
                needsAssetIdsReason = "当landing_type = LINK/SHOP 且 asset_type = THIRDPARTY 时";
            }
            // landing_type = QUICK_APP 时，asset_ids必填
            else if (config.LandingType == "QUICK_APP")
            {
                needsAssetIds = true;
                needsAssetIdsReason = "当landing_type = QUICK_APP 时";
            }
            
            if (needsAssetIds && (config.OptimizeGoal.AssetIds == null || config.OptimizeGoal.AssetIds.Count == 0))
            {
                throw new ArgumentException($"{needsAssetIdsReason}，optimize_goal.asset_ids（事件管理资产id）是必填参数");
            }
            
            // 验证asset_ids长度限制（预计2024年12月10日后只允许传入一个）
            if (config.OptimizeGoal.AssetIds != null && config.OptimizeGoal.AssetIds.Count > 1)
            {
                // 检查是否在特定场景下（字节小程序场景）
                var isByteMicroApp = (config.LandingType == "MICRO_GAME" && config.MicroPromotionType == "BYTE_APP") ||
                                     (config.LandingType == "SHOP" && config.AssetType == "MICRO_APP") ||
                                     (config.LandingType == "LINK" && config.AssetType == "MICRO_APP");
                
                if (isByteMicroApp)
                {
                    throw new ArgumentException("投放字节小程序场景下，optimize_goal.asset_ids 只允许传入一个资产id值");
                }
            }
        }
        
        // ========== 投放版位验证 ==========
        if (config.DeliveryRange != null)
        {
            if (string.IsNullOrEmpty(config.DeliveryRange.InventoryCatalog))
            {
                throw new ArgumentException("delivery_range.inventory_catalog（广告位大类）是必填参数");
            }
            
            // 验证广告位大类允许值
            var allowedInventoryCatalogs = new[] { "MANUAL", "UNIVERSAL_SMART" };
            if (!allowedInventoryCatalogs.Contains(config.DeliveryRange.InventoryCatalog))
            {
                throw new ArgumentException($"delivery_range.inventory_catalog（广告位大类）的值 '{config.DeliveryRange.InventoryCatalog}' 不在允许列表中。允许值：{string.Join("、", allowedInventoryCatalogs)}");
            }
            
            // 当inventory_catalog = MANUAL时，inventory_type必填
            if (config.DeliveryRange.InventoryCatalog == "MANUAL")
            {
                if (config.DeliveryRange.InventoryType == null || config.DeliveryRange.InventoryType.Count == 0)
                {
                    throw new ArgumentException("当inventory_catalog = MANUAL时，inventory_type（广告投放位置）是必填参数，且至少选择一个投放位置");
                }
                
                // 验证投放位置允许值
                var allowedInventoryTypes = new HashSet<string>
                {
                    "INVENTORY_FEED", "INVENTORY_VIDEO_FEED", "INVENTORY_AWEME_FEED", "INVENTORY_TOMATO_NOVEL",
                    "INVENTORY_UNION_SLOT", "UNION_BOUTIQUE_GAME", "INVENTORY_SEARCH", "INVENTORY_HOMED_AGGREGATE"
                };
                
                foreach (var inventoryType in config.DeliveryRange.InventoryType)
                {
                    if (!allowedInventoryTypes.Contains(inventoryType))
                    {
                        throw new ArgumentException($"inventory_type（广告投放位置）的值 '{inventoryType}' 不在允许列表中。允许值：{string.Join("、", allowedInventoryTypes)}");
                    }
                }
                
                // 验证投放位置与广告类型的关系
                if (config.AdType == "SEARCH")
                {
                    // 搜索广告仅支持INVENTORY_SEARCH
                    if (!config.DeliveryRange.InventoryType.Contains("INVENTORY_SEARCH") || 
                        config.DeliveryRange.InventoryType.Count > 1)
                    {
                        throw new ArgumentException("当ad_type = SEARCH（搜索广告）时，inventory_type（广告投放位置）仅支持选择 INVENTORY_SEARCH（搜索广告）");
                    }
                }
                
                // 验证投放位置与推广目的的关系
                if (config.DeliveryRange.InventoryType.Contains("INVENTORY_HOMED_AGGREGATE"))
                {
                    var allowedLandingTypesForHomed = new[] { "APP", "LINK", "SHOP", "DPA" };
                    if (!allowedLandingTypesForHomed.Contains(config.LandingType))
                    {
                        throw new ArgumentException("INVENTORY_HOMED_AGGREGATE（住小帮）仅支持推广目的为：应用推广、销售线索推广、电商店铺推广、商品目录");
                    }
                    
                    // 住小帮仅支持通投广告
                    if (config.AdType != "ALL")
                    {
                        throw new ArgumentException("INVENTORY_HOMED_AGGREGATE（住小帮）仅支持ad_type = ALL（通投广告）");
                    }
                }
                
                // 验证union_video_type：当仅选择穿山甲时必填
                if (config.DeliveryRange.InventoryType.Count == 1 && 
                    config.DeliveryRange.InventoryType.Contains("INVENTORY_UNION_SLOT"))
                {
                    if (config.MarketingGoal == "LIVE")
                    {
                        // 直播场景不支持union_video_type
                        if (!string.IsNullOrEmpty(config.DeliveryRange.UnionVideoType))
                        {
                            throw new ArgumentException("当marketing_goal = LIVE（直播）时，不支持设置union_video_type（投放形式）");
                        }
                    }
                    else
                    {
                        // 非直播场景，仅选择穿山甲时必填
                        if (string.IsNullOrEmpty(config.DeliveryRange.UnionVideoType))
                        {
                            throw new ArgumentException("当inventory_catalog = MANUAL 且仅选择 INVENTORY_UNION_SLOT（穿山甲）时，union_video_type（投放形式）是必填参数");
                        }
                        
                        // 验证union_video_type允许值
                        var allowedUnionVideoTypes = new[] { "ORIGINAL_VIDEO", "REWARDED_VIDEO", "SPLASH_VIDEO" };
                        if (!allowedUnionVideoTypes.Contains(config.DeliveryRange.UnionVideoType))
                        {
                            throw new ArgumentException($"union_video_type（投放形式）的值 '{config.DeliveryRange.UnionVideoType}' 不在允许列表中。允许值：{string.Join("、", allowedUnionVideoTypes)}");
                        }
                    }
                }
            }
            // 当inventory_catalog = UNIVERSAL_SMART 时，某些场景下不支持
            else if (config.DeliveryRange.InventoryCatalog == "UNIVERSAL_SMART")
            {
                // delivery_mode = PROCEDURAL 且 landing_type = APP/MICRO_GAME/LINK/SHOP 时仅支持通投智选
                // 这个限制已经在上面通过组合限制验证了
                
                // ad_type = SEARCH 时，仅支持 MANUAL
                if (config.AdType == "SEARCH")
                {
                    throw new ArgumentException("当ad_type = SEARCH（搜索广告）时，仅支持inventory_catalog = MANUAL（首选媒体）");
                }
                
                // landing_type = NATIVE_ACTION 时仅支持 MANUAL
                if (config.LandingType == "NATIVE_ACTION")
                {
                    throw new ArgumentException("当landing_type = NATIVE_ACTION（原生互动）时，仅支持inventory_catalog = MANUAL（首选媒体）");
                }
            }
        }
        else
        {
            throw new ArgumentException("delivery_range（投放版位）是必填参数");
        }
        
        // ========== 投放设置验证 ==========
        if (config.DeliverySetting != null)
        {
            if (string.IsNullOrEmpty(config.DeliverySetting.BudgetMode))
            {
                throw new ArgumentException("delivery_setting.budget_mode（项目预算类型）是必填参数");
            }
            
            // 验证预算类型允许值
            var allowedBudgetModes = new[] { "BUDGET_MODE_INFINITE", "BUDGET_MODE_DAY", "BUDGET_MODE_TOTAL" };
            if (!allowedBudgetModes.Contains(config.DeliverySetting.BudgetMode))
            {
                throw new ArgumentException($"delivery_setting.budget_mode（项目预算类型）的值 '{config.DeliverySetting.BudgetMode}' 不在允许列表中。允许值：{string.Join("、", allowedBudgetModes)}");
            }
            
            // 参数组合限制：delivery_mode = PROCEDURAL 且 landing_type = APP/MICRO_GAME/LINK 时仅支持日预算
            if (config.DeliveryMode == "PROCEDURAL" && 
                (config.LandingType == "APP" || config.LandingType == "MICRO_GAME" || config.LandingType == "LINK") &&
                config.DeliverySetting.BudgetMode != "BUDGET_MODE_DAY")
            {
                throw new ArgumentException("当delivery_mode = PROCEDURAL（自动投放）且 landing_type = APP/MICRO_GAME/LINK 时，仅支持budget_mode = BUDGET_MODE_DAY（日预算）");
            }
            
            // BUDGET_MODE_TOTAL 仅支持搜索极速智投-7日稳投
            if (config.DeliverySetting.BudgetMode == "BUDGET_MODE_TOTAL")
            {
                if (config.DeliveryType != "DURATION" || config.DeliverySetting.ScheduleType != "SCHEDULE_7_DAYS")
                {
                    throw new ArgumentException("budget_mode = BUDGET_MODE_TOTAL（总预算）仅支持搜索极速智投-7日稳投场景（delivery_type = DURATION 且 schedule_type = SCHEDULE_7_DAYS）");
                }
            }
            
            if (config.DeliverySetting.BudgetMode != "BUDGET_MODE_INFINITE" && config.DeliverySetting.Budget == null)
            {
                throw new ArgumentException("当budget_mode不为不限时，budget（项目预算）是必填参数");
            }
            
            // 验证预算范围
            if (config.DeliverySetting.Budget.HasValue)
            {
                var budget = (float)config.DeliverySetting.Budget.Value;
                
                // 当external_action = 点击量/展示量时，取值范围: ≥ 100
                if (config.OptimizeGoal?.ExternalAction == "AD_CONVERT_TYPE_CLICK_NUM" || 
                    config.OptimizeGoal?.ExternalAction == "AD_CONVERT_TYPE_SHOW_OFF_NUM")
                {
                    if (budget < 100)
                    {
                        throw new ArgumentException("当external_action = 点击量/展示量时，budget（项目预算）取值范围: ≥ 100元");
                    }
                }
                
                // 当delivery_type = DURATION 且 schedule_type = SCHEDULE_7_DAYS 时，取值范围为[2000, 9999999.99]
                if (config.DeliveryType == "DURATION" && config.DeliverySetting.ScheduleType == "SCHEDULE_7_DAYS")
                {
                    if (budget < 2000 || budget > 9999999.99f)
                    {
                        throw new ArgumentException("搜索广告极速智投-7日稳投时，budget（项目预算）取值范围为[2000, 9999999.99]元");
                    }
                }
                
                // 当bid_type = NO_BID 时，取值范围为[100, 999999.99]
                if (config.DeliverySetting.BidType == "NO_BID")
                {
                    if (budget < 100 || budget > 999999.99f)
                    {
                        throw new ArgumentException("当bid_type = NO_BID（最大转化）时，budget（项目预算）取值范围为[100, 999999.99]元");
                    }
                }
                
                // 当budget_optimize_switch = ON 时，取值范围为[300, 999999.99]
                if (config.DeliverySetting.BudgetOptimizeSwitch == "ON")
                {
                    if (budget < 300 || budget > 999999.99f)
                    {
                        throw new ArgumentException("当budget_optimize_switch = ON（开启预算择优分配）时，budget（项目预算）取值范围为[300, 999999.99]元");
                    }
                }
            }
            
            // 验证竞价策略
            if (!string.IsNullOrEmpty(config.DeliverySetting.BidType))
            {
                var allowedBidTypes = new[] { "CUSTOM", "NO_BID", "UPPER_CONTROL" };
                if (!allowedBidTypes.Contains(config.DeliverySetting.BidType))
                {
                    throw new ArgumentException($"delivery_setting.bid_type（竞价策略）的值 '{config.DeliverySetting.BidType}' 不在允许列表中。允许值：{string.Join("、", allowedBidTypes)}");
                }
                
                // bid_type = NO_BID 时，不支持设置 bid 和 roi_goal
                if (config.DeliverySetting.BidType == "NO_BID")
                {
                    if (config.DeliverySetting.Bid.HasValue)
                    {
                        throw new ArgumentException("当bid_type = NO_BID（最大转化投放）时，不支持设置bid（出价）");
                    }
                    if (config.DeliverySetting.RoiGoal.HasValue)
                    {
                        throw new ArgumentException("当bid_type = NO_BID（最大转化投放）时，不支持设置roi_goal（ROI系数）");
                    }
                }
            }
            
            // 验证付费方式
            if (!string.IsNullOrEmpty(config.DeliverySetting.Pricing))
            {
                var allowedPricings = new[] { "PRICING_CPM", "PRICING_CPC", "PRICING_OCPM", "PRICING_OCPC" };
                if (!allowedPricings.Contains(config.DeliverySetting.Pricing))
                {
                    throw new ArgumentException($"delivery_setting.pricing（付费方式）的值 '{config.DeliverySetting.Pricing}' 不在允许列表中。允许值：{string.Join("、", allowedPricings)}");
                }
                
                // delivery_mode = PROCEDURAL 时，仅支持 PRICING_OCPM
                if (config.DeliveryMode == "PROCEDURAL" && config.DeliverySetting.Pricing != "PRICING_OCPM")
                {
                    throw new ArgumentException("当delivery_mode = PROCEDURAL（自动投放）时，仅支持pricing = PRICING_OCPM（目标转化出价-按展示付费）");
                }
                
                // external_action = 展示量时，仅支持CPM
                if (config.OptimizeGoal?.ExternalAction == "AD_CONVERT_TYPE_SHOW_OFF_NUM" && 
                    config.DeliverySetting.Pricing != "PRICING_CPM")
                {
                    throw new ArgumentException("当external_action = AD_CONVERT_TYPE_SHOW_OFF_NUM（展示量）时，仅支持pricing = PRICING_CPM（按展示付费）");
                }
                
                // external_action = 点击量时，仅支持CPC
                if (config.OptimizeGoal?.ExternalAction == "AD_CONVERT_TYPE_CLICK_NUM" && 
                    config.DeliverySetting.Pricing != "PRICING_CPC")
                {
                    throw new ArgumentException("当external_action = AD_CONVERT_TYPE_CLICK_NUM（点击量）时，仅支持pricing = PRICING_CPC（按点击付费）");
                }
            }
            
            // 验证cpa_bid（目标转化出价）
            if (config.DeliverySetting.CpaBid.HasValue)
            {
                var cpaBid = config.DeliverySetting.CpaBid.Value;
                if (cpaBid < 0.01f || cpaBid > 10000f)
                {
                    throw new ArgumentException("cpa_bid（目标转化出价/预期成本）取值范围：0.01-10000元");
                }
            }
            
            // 条件必填：delivery_mode = PROCEDURAL 且 landing_type = APP/MICRO_GAME/LINK 时，cpa_bid必填
            if (config.DeliveryMode == "PROCEDURAL" && 
                (config.LandingType == "APP" || config.LandingType == "MICRO_GAME" || config.LandingType == "LINK") &&
                !config.DeliverySetting.CpaBid.HasValue)
            {
                throw new ArgumentException("当delivery_mode = PROCEDURAL（自动投放）且 landing_type = APP/MICRO_GAME/LINK 时，cpa_bid（目标转化出价/预期成本）是必填参数");
            }
            
            // 条件必填：delivery_type = DURATION 时，cpa_bid必填
            if (config.DeliveryType == "DURATION" && !config.DeliverySetting.CpaBid.HasValue)
            {
                throw new ArgumentException("当delivery_type = DURATION（搜索广告极速智投）时，cpa_bid（目标转化出价/预期成本）是必填参数");
            }
            
            // 验证deep_cpabid（深度优化出价）
            if (config.DeliverySetting.DeepCpabid.HasValue)
            {
                var deepCpabid = config.DeliverySetting.DeepCpabid.Value;
                if (deepCpabid < 0.1f || deepCpabid > 10000f)
                {
                    throw new ArgumentException("deep_cpabid（深度优化出价）取值范围：0.1~10000元");
                }
            }
            
            // 条件必填：deep_bid_type = DEEP_BID_MIN 时，deep_cpabid必填
            if (config.DeliverySetting.DeepBidType == "DEEP_BID_MIN" && !config.DeliverySetting.DeepCpabid.HasValue)
            {
                throw new ArgumentException("当deep_bid_type = DEEP_BID_MIN（自定义手动出价）时，deep_cpabid（深度优化出价）是必填参数");
            }
            
            // 验证bid（点击出价/展示出价）
            if (config.DeliverySetting.Bid.HasValue)
            {
                var bid = config.DeliverySetting.Bid.Value;
                if (bid < 0.2f || bid > 999f)
                {
                    throw new ArgumentException("bid（点击出价/展示出价）取值范围：0.2-999");
                }
            }
            
            // 验证roi_goal（ROI系数）
            if (config.DeliverySetting.RoiGoal.HasValue)
            {
                var roiGoal = config.DeliverySetting.RoiGoal.Value;
                
                // 应用推广、自动投放项目，ROI系数范围[0.01,5]
                if (config.LandingType == "APP" && config.DeliveryMode == "PROCEDURAL")
                {
                    if (roiGoal < 0.01f || roiGoal > 5f)
                    {
                        throw new ArgumentException("应用推广、自动投放项目，roi_goal（ROI系数）范围[0.01,5]");
                    }
                }
                // 电商推广、自动投放项目，ROI系数范围[0.01,100]
                else if (config.LandingType == "SHOP" && config.DeliveryMode == "PROCEDURAL")
                {
                    if (roiGoal < 0.01f || roiGoal > 100f)
                    {
                        throw new ArgumentException("电商推广、自动投放项目，roi_goal（ROI系数）范围[0.01,100]");
                    }
                }
            }
            
            // 验证search_bid_ratio（搜索快投出价系数）
            if (config.SearchBidRatio.HasValue)
            {
                var searchBidRatio = config.SearchBidRatio.Value;
                if (searchBidRatio < 1.00f || searchBidRatio > 2.00f)
                {
                    throw new ArgumentException("search_bid_ratio（出价系数）取值范围 [1.00,2.00]");
                }
            }
            
            // 验证schedule_type和日期
            if (!string.IsNullOrEmpty(config.DeliverySetting.ScheduleType))
            {
                if (config.DeliverySetting.ScheduleType == "SCHEDULE_START_END")
                {
                    if (string.IsNullOrEmpty(config.DeliverySetting.StartTime))
                    {
                        throw new ArgumentException("当schedule_type = SCHEDULE_START_END 时，start_time（投放起始时间）是必填参数");
                    }
                    if (string.IsNullOrEmpty(config.DeliverySetting.EndTime))
                    {
                        throw new ArgumentException("当schedule_type = SCHEDULE_START_END 时，end_time（投放结束时间）是必填参数");
                    }
                }
            }
        }
        else
        {
            throw new ArgumentException("delivery_setting（投放设置）是必填参数");
        }
        
        // ========== 商品相关验证 ==========
        if (config.RelatedProduct != null)
        {
            // delivery_mode = PROCEDURAL 且 landing_type = LINK 时，products必填
            if (config.DeliveryMode == "PROCEDURAL" && config.LandingType == "LINK")
            {
                if (config.RelatedProduct.Products == null || config.RelatedProduct.Products.Count == 0)
                {
                    throw new ArgumentException("当delivery_mode = PROCEDURAL（自动投放）且 landing_type = LINK（销售线索）时，related_product.products（产品ID列表）是必填参数");
                }
            }
            
            // product_setting = MULTI_PRODUCTS 时，products必填且数量限制为[2,30]
            if (config.RelatedProduct.ProductSetting == "MULTI_PRODUCTS")
            {
                if (config.RelatedProduct.Products == null || config.RelatedProduct.Products.Count < 2)
                {
                    throw new ArgumentException("当product_setting = MULTI_PRODUCTS（多品投放）时，related_product.products（产品ID列表）是必填参数，且至少需要2个产品");
                }
                if (config.RelatedProduct.Products.Count > 30)
                {
                    throw new ArgumentException("当product_setting = MULTI_PRODUCTS（多品投放）时，related_product.products（产品ID列表）最多支持30个产品");
                }
            }
        }
        
        // ========== 用户定向验证 ==========
        if (config.Audience != null)
        {
            // district = REGION/OVERSEA 时，region_version和city必填
            if (config.Audience.District == "REGION" || config.Audience.District == "OVERSEA")
            {
                if (string.IsNullOrEmpty(config.Audience.RegionVersion))
                {
                    throw new ArgumentException("当district = REGION/OVERSEA 时，region_version（行政区域版本号）是必填参数");
                }
                
                // 当前仅允许传入 2.3.2
                if (config.Audience.RegionVersion != "2.3.2")
                {
                    throw new ArgumentException("region_version（行政区域版本号）当前仅允许传入 2.3.2");
                }
                
                if (config.Audience.City == null || config.Audience.City.Count == 0)
                {
                    throw new ArgumentException("当district = REGION/OVERSEA 时，city（地域定向省市或者区县列表）是必填参数");
                }
            }
            
            // city有值时，location_type必填
            if (config.Audience.City != null && config.Audience.City.Count > 0 && string.IsNullOrEmpty(config.Audience.LocationType))
            {
                throw new ArgumentException("当city（地域定向）有值时，location_type（位置类型）是必填参数");
            }
            
            // delivery_mode = PROCEDURAL 且 landing_type = APP/MICRO_GAME 时，不支持定向包和自定义人群
            if (config.DeliveryMode == "PROCEDURAL" && 
                (config.LandingType == "APP" || config.LandingType == "MICRO_GAME"))
            {
                if (config.Audience.AudiencePackageId.HasValue)
                {
                    throw new ArgumentException("当delivery_mode = PROCEDURAL（自动投放）且 landing_type = APP/MICRO_GAME 时，不支持设置audience_package_id（定向包）");
                }
                if (config.Audience.RetargetingTagsInclude != null && config.Audience.RetargetingTagsInclude.Count > 0)
                {
                    throw new ArgumentException("当delivery_mode = PROCEDURAL（自动投放）且 landing_type = APP/MICRO_GAME 时，不支持设置retargeting_tags_include（定向人群包）");
                }
            }
        }
        
        // ========== 监测链接验证 ==========
        if (config.TrackUrlSetting != null)
        {
            // landing_type = APP 且 track_url_type = CUSTOM 时，action_track_url必填
            if (config.LandingType == "APP" && 
                config.TrackUrlSetting.TrackUrlType == "CUSTOM" &&
                (config.TrackUrlSetting.ActionTrackUrl == null || config.TrackUrlSetting.ActionTrackUrl.Count == 0))
            {
                throw new ArgumentException("当landing_type = APP 且 track_url_type = CUSTOM 时，action_track_url（点击监测链接）是必填参数");
            }
            
            // landing_type = SHOP 时，不支持传入 track_url_group_id
            if (config.LandingType == "SHOP" && config.TrackUrlSetting.TrackUrlGroupId.HasValue)
            {
                throw new ArgumentException("当landing_type = SHOP（电商）时，不支持传入track_url_group_id（监测链接组id）");
            }
        }
    }
    
    /// <summary>
    /// 构建创建项目的请求体
    /// </summary>
    private object BuildProjectCreateBody(string accountId, CreateCampaignRequest request, ByteDanceProjectConfig config)
    {
        // 验证项目名称（必填，1-50个字，两个英文字符占1个字）
        if (string.IsNullOrWhiteSpace(request.CampaignName))
        {
            throw new ArgumentException("项目名称（name）是必填参数");
        }
        
        var projectName = request.CampaignName.Trim();
        var nameCharCount = _validator.CountChineseChars(projectName);
        if (nameCharCount < 1 || nameCharCount > 50)
        {
            throw new ArgumentException($"项目名称长度不符合要求：应为1-50个字（当前{nameCharCount}个字）");
        }
        
        var body = new Dictionary<string, object?>
        {
            ["advertiser_id"] = long.Parse(accountId),
            ["name"] = projectName,
            ["operation"] = config.Operation ?? "ENABLE",
            ["landing_type"] = config.LandingType,
            ["marketing_goal"] = config.MarketingGoal,
            ["ad_type"] = config.AdType
        };
        
        // 添加可选的基础参数
        if (!string.IsNullOrEmpty(config.DeliveryMode))
            body["delivery_mode"] = config.DeliveryMode;
        
        if (!string.IsNullOrEmpty(config.AppPromotionType))
            body["app_promotion_type"] = config.AppPromotionType;
        
        if (!string.IsNullOrEmpty(config.DeliveryType))
            body["delivery_type"] = config.DeliveryType;
        
        if (config.BudgetGroupId.HasValue)
            body["budget_group_id"] = config.BudgetGroupId.Value;
        
        if (!string.IsNullOrEmpty(config.AigcDynamicCreativeSwitch))
            body["aigc_dynamic_creative_switch"] = config.AigcDynamicCreativeSwitch;
        
        if (config.StarTaskId.HasValue)
            body["star_task_id"] = config.StarTaskId.Value;
        
        if (!string.IsNullOrEmpty(config.StarAutoMaterialAdditionSwitch))
            body["star_auto_material_addition_switch"] = config.StarAutoMaterialAdditionSwitch;
        
        if (!string.IsNullOrEmpty(config.StarAutoDeliverySwitch))
            body["star_auto_delivery_switch"] = config.StarAutoDeliverySwitch;
        
        if (config.RtaId.HasValue)
            body["rta_id"] = config.RtaId.Value;
        
        // 搜索快投
        if (config.SearchBidRatio.HasValue)
            body["search_bid_ratio"] = config.SearchBidRatio.Value;
        
        if (!string.IsNullOrEmpty(config.AudienceExtend))
            body["audience_extend"] = config.AudienceExtend;
        
        // 搜索关键词
        if (config.Keywords != null && config.Keywords.Count > 0)
            body["keywords"] = config.Keywords;
        
        // 搜索蓝海流量投放
        if (config.BlueFlowPackage != null)
            body["blue_flow_package"] = config.BlueFlowPackage;
        
        // 商品
        if (config.RelatedProduct != null)
            body["related_product"] = config.RelatedProduct;
        
        // 推广产品与投放载体
        if (!string.IsNullOrEmpty(config.DownloadUrl))
            body["download_url"] = config.DownloadUrl;
        
        if (!string.IsNullOrEmpty(config.AppName))
            body["app_name"] = config.AppName;
        
        if (!string.IsNullOrEmpty(config.DownloadType))
            body["download_type"] = config.DownloadType;
        
        if (!string.IsNullOrEmpty(config.DownloadMode))
            body["download_mode"] = config.DownloadMode;
        
        if (config.QuickAppId.HasValue)
            body["quick_app_id"] = config.QuickAppId.Value;
        
        if (!string.IsNullOrEmpty(config.LaunchType))
            body["launch_type"] = config.LaunchType;
        
        if (!string.IsNullOrEmpty(config.PromotionType))
            body["promotion_type"] = config.PromotionType;
        
        if (!string.IsNullOrEmpty(config.OpenUrlType))
            body["open_url_type"] = config.OpenUrlType;
        
        if (!string.IsNullOrEmpty(config.OpenUrlParams))
            body["open_url_params"] = config.OpenUrlParams;
        
        if (!string.IsNullOrEmpty(config.OpenUrlField))
            body["open_url_field"] = config.OpenUrlField;
        
        if (!string.IsNullOrEmpty(config.OpenUrl))
            body["open_url"] = config.OpenUrl;
        
        if (!string.IsNullOrEmpty(config.UlinkUrlType))
            body["ulink_url_type"] = config.UlinkUrlType;
        
        if (!string.IsNullOrEmpty(config.UlinkUrl))
            body["ulink_url"] = config.UlinkUrl;
        
        if (!string.IsNullOrEmpty(config.SubscribeUrl))
            body["subscribe_url"] = config.SubscribeUrl;
        
        if (!string.IsNullOrEmpty(config.AssetType))
            body["asset_type"] = config.AssetType;
        
        if (!string.IsNullOrEmpty(config.MultiAssetType))
            body["multi_asset_type"] = config.MultiAssetType;
        
        if (!string.IsNullOrEmpty(config.MicroPromotionType))
            body["micro_promotion_type"] = config.MicroPromotionType;
        
        if (!string.IsNullOrEmpty(config.DpaAdtype))
            body["dpa_adtype"] = config.DpaAdtype;
        
        if (config.MicroAppInstanceId.HasValue)
            body["micro_app_instance_id"] = config.MicroAppInstanceId.Value;
        
        if (config.NativeSetting != null)
            body["native_setting"] = config.NativeSetting;
        
        // 优化目标
        if (config.OptimizeGoal != null)
            body["optimize_goal"] = config.OptimizeGoal;
        
        // 投放版位
        if (config.DeliveryRange != null)
            body["delivery_range"] = config.DeliveryRange;
        
        // 用户定向
        if (config.Audience != null)
            body["audience"] = config.Audience;
        
        // 投放设置（排期、预算、出价）
        var deliverySetting = config.DeliverySetting ?? new DeliverySettingConfig();
        
        // 如果请求中有基础预算信息，合并到delivery_setting中
        if (request.BudgetType != null)
        {
            deliverySetting.BudgetMode = request.BudgetType == "Daily" ? "BUDGET_MODE_DAY" : 
                                        request.BudgetType == "Lifetime" ? "BUDGET_MODE_TOTAL" : 
                                        deliverySetting.BudgetMode ?? "BUDGET_MODE_DAY";
        }
        
        if (request.Budget.HasValue)
        {
            deliverySetting.Budget = request.Budget.Value;
        }
        
        if (request.StartDate.HasValue || request.EndDate.HasValue)
        {
            deliverySetting.ScheduleType = request.StartDate.HasValue && request.EndDate.HasValue 
                ? "SCHEDULE_START_END" 
                : "SCHEDULE_FROM_NOW";
            
            // 确保日期格式为 yyyy-MM-dd（精确到天，不包含时间部分）
            if (request.StartDate.HasValue)
            {
                deliverySetting.StartTime = request.StartDate.Value.Date.ToString("yyyy-MM-dd");
            }
            if (request.EndDate.HasValue)
            {
                deliverySetting.EndTime = request.EndDate.Value.Date.ToString("yyyy-MM-dd");
            }
        }
        
        body["delivery_setting"] = deliverySetting;
        
        // 监测链接
        if (config.TrackUrlSetting != null)
            body["track_url_setting"] = config.TrackUrlSetting;
        
        // 将嵌套对象序列化后再反序列化，确保JsonPropertyName属性生效
        // 这样可以确保所有嵌套对象的字段名都正确
        var jsonString = JsonSerializer.Serialize(body, new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNamingPolicy = null // 不使用命名策略，尊重JsonPropertyName
        });
        
        // 反序列化为Dictionary，确保所有嵌套对象都正确序列化
        var finalBody = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonString);
        return finalBody ?? body;
    }
    
    /// <summary>
    /// 更新广告系列
    /// </summary>
    public async Task<AdCampaign> UpdateCampaignAsync(string campaignId, UpdateCampaignRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            var advertiserId = GetAdvertiserId(auth);
            var body = new Dictionary<string, object>
            {
                ["advertiser_id"] = long.Parse(advertiserId),
                ["campaign_id"] = long.Parse(campaignId)
            };
            
            if (!string.IsNullOrEmpty(request.CampaignName))
            {
                body["campaign_name"] = request.CampaignName;
            }
            
            if (!string.IsNullOrEmpty(request.Status))
            {
                body["operation_status"] = request.Status == "Active" ? "ENABLE" : "DISABLE";
            }
            
            if (request.Budget.HasValue)
            {
                body["budget"] = request.Budget.Value;
            }
            
            var httpRequest = await CreateRequestAsync(
                HttpMethod.Post,
                "campaign/update/",
                auth,
                body);
            
            await ExecuteRequestAsync<ByteDanceUpdateResponse>(httpRequest, cancellationToken);
            
            // 获取更新后的系列信息
            var campaigns = await GetCampaignsAsync(advertiserId, auth, cancellationToken);
            var updatedCampaign = campaigns.FirstOrDefault(c => c.CampaignId == campaignId);
            
            if (updatedCampaign == null)
            {
                throw new Exception("更新广告系列成功但无法获取系列信息");
            }
            
            return updatedCampaign;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "更新巨量引擎广告系列失败: CampaignId={CampaignId}", campaignId);
            throw;
        }
    }
    
    // ========== 广告组管理 ==========
    
    public async Task<List<FS.Falcon.Abstract.AdPlatform.AdGroup>> GetAdGroupsAsync(string campaignId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        // 巨量引擎平台没有广告组概念，返回空列表
        return new List<FS.Falcon.Abstract.AdPlatform.AdGroup>();
    }
    
    public async Task<FS.Falcon.Abstract.AdPlatform.AdGroup> CreateAdGroupAsync(string campaignId, CreateAdGroupRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("巨量引擎平台没有广告组概念");
    }
    
    public async Task<FS.Falcon.Abstract.AdPlatform.AdGroup> UpdateAdGroupAsync(string adGroupId, UpdateAdGroupRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("巨量引擎平台没有广告组概念");
    }
    
    // ========== 广告管理 ==========
    
    /// <summary>
    /// 获取广告列表
    /// </summary>
    public async Task<List<Ad>> GetAdsAsync(string campaignId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            var advertiserId = GetAdvertiserId(auth);
            var body = new
            {
                advertiser_id = long.Parse(advertiserId),
                campaign_id = long.Parse(campaignId),
                page = 1,
                page_size = 100
            };
            var request = await CreateRequestAsync(
                HttpMethod.Get,
                "ad/get/",
                auth,
                body);
            
            var response = await ExecuteRequestAsync<ByteDanceAdListResponse>(request, cancellationToken);
            
            var ads = new List<Ad>();
            foreach (var ad in response.List ?? new List<ByteDanceAdDetail>())
            {
                ads.Add(new Ad
                {
                    AdId = ad.AdId.ToString(),
                    AdName = ad.AdName ?? "",
                    AdType = ad.AdType ?? "IMAGE",
                    Status = MapAdStatus(ad.Status),
                    Headline = ad.Title,
                    Description = ad.Description,
                    ImageUrl = ad.ImageUrl,
                    VideoUrl = ad.VideoUrl,
                    Creative = new Dictionary<string, object>
                    {
                        ["creative_id"] = ad.CreativeId ?? 0,
                        ["creative_type"] = ad.CreativeType ?? ""
                    }
                });
            }
            
            return ads;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取巨量引擎广告列表失败: CampaignId={CampaignId}", campaignId);
            throw;
        }
    }
    
    /// <summary>
    /// 创建广告
    /// </summary>
    public async Task<Ad> CreateAdAsync(string campaignId, CreateAdRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("创建广告（通过CreateAdAsync）: CampaignId={CampaignId}, AdName={AdName}", 
                campaignId, request.AdName);
            
            // 将 CreateAdRequest 转换为 CreatePromotionAsync 需要的格式
            // 构建广告信息字典（与 CreatePromotionAsync 期望的格式一致）
            var adInfoDict = new Dictionary<string, object>
            {
                ["adName"] = request.AdName ?? "",
                ["adType"] = request.AdType ?? "IMAGE",
                ["headline"] = request.Headline ?? "",
                ["description"] = request.Description ?? "",
                ["imageUrl"] = request.ImageUrl ?? "",
                ["videoUrl"] = request.VideoUrl ?? "",
                ["displayUrl"] = request.DisplayUrl ?? "",
                ["finalUrl"] = request.FinalUrl ?? ""
            };
            
            // 如果有 Creative 信息，也添加到字典中
            if (request.Creative != null)
            {
                adInfoDict["creativeJson"] = JsonSerializer.Serialize(request.Creative);
            }
            
            // 确保 AdditionalParams 存在
            if (auth.AdditionalParams == null)
            {
                auth.AdditionalParams = new Dictionary<string, string>();
            }
            
            // 设置必要的参数
            var projectId = auth.AdditionalParams.GetValueOrDefault("project_id") ?? campaignId;
            auth.AdditionalParams["project_id"] = projectId;
            auth.AdditionalParams["ad_info"] = JsonSerializer.Serialize(adInfoDict);
            
            // 使用 CreatePromotionAsync 创建广告（使用 campaignId 作为 adId）
            var createResult = await CreatePromotionAsync(campaignId, auth, cancellationToken);
            
            if (!createResult.Success)
            {
                throw new Exception($"创建广告失败: {createResult.Message}");
            }
            
            // 获取创建的广告信息
            var platformAdId = createResult.PlatformItemId ?? campaignId;
            
            // 注意：CreatePromotionAsync 创建的是 promotion（基于 project_id），
            // 而 GetAdsAsync 使用 campaign_id 查询，可能查询不到 promotion。
            // 这里使用 project_id 作为参数尝试查询（如果 project_id 和 campaignId 不同）
            var queryId = projectId != campaignId ? projectId : campaignId;
            var ads = await GetAdsAsync(queryId, auth, cancellationToken);
            
            // 优先通过 PlatformItemId 查找
            var createdAd = ads.FirstOrDefault(a => a.AdId == platformAdId);
            if (createdAd == null)
            {
                // 如果找不到，尝试获取所有广告并返回第一个（可能是刚创建的）
                createdAd = ads.FirstOrDefault();
                if (createdAd == null)
                {
                    // 如果仍然找不到，创建一个基本的 Ad 对象返回
                    // 因为 promotion 可能不会立即出现在 ad 列表中
                    _logger.LogWarning("无法通过查询获取广告信息，返回基于创建结果的广告对象: PlatformAdId={PlatformAdId}", 
                        platformAdId);
                    return new Ad
                    {
                        AdId = platformAdId,
                        AdName = request.AdName ?? "",
                        AdType = request.AdType ?? "IMAGE",
                        Status = "Active",
                        Headline = request.Headline,
                        Description = request.Description,
                        ImageUrl = request.ImageUrl,
                        VideoUrl = request.VideoUrl,
                        Creative = request.Creative
                    };
                }
                _logger.LogWarning("无法通过PlatformAdId找到广告，返回第一个广告: PlatformAdId={PlatformAdId}, FoundAdId={FoundAdId}", 
                    platformAdId, createdAd.AdId);
            }
            
            _logger.LogInformation("广告创建成功: AdId={AdId}, PlatformAdId={PlatformAdId}", 
                createdAd.AdId, platformAdId);
            
            return createdAd;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "创建巨量引擎广告失败: CampaignId={CampaignId}", campaignId);
            throw;
        }
    }
    
    // ========== 数据报告 ==========
    
    /// <summary>
    /// 获取广告数据报告
    /// </summary>
    public async Task<AdReport> GetReportAsync(AdReportRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            var advertiserId = request.AccountId ?? GetAdvertiserId(auth);
            var defaultMetrics = new List<string> { "cost", "show", "click", "ctr", "cpc", "convert", "convert_rate" };
            var metrics = request.Metrics ?? defaultMetrics;
            
            object body;
            
            if (!string.IsNullOrEmpty(request.CampaignId))
            {
                body = new
                {
                    advertiser_id = long.Parse(advertiserId),
                    campaign_ids = new[] { long.Parse(request.CampaignId) },
                    start_date = request.StartDate.ToString("yyyy-MM-dd"),
                    end_date = request.EndDate.ToString("yyyy-MM-dd"),
                    group_by = request.GroupBy ?? "STAT",
                    metrics = metrics
                };
            }
            else
            {
                body = new
                {
                    advertiser_id = long.Parse(advertiserId),
                    start_date = request.StartDate.ToString("yyyy-MM-dd"),
                    end_date = request.EndDate.ToString("yyyy-MM-dd"),
                    group_by = request.GroupBy ?? "STAT",
                    metrics = metrics
                };
            }
            
            var httpRequest = await CreateRequestAsync(
                HttpMethod.Post,
                "report/campaign/get/",
                auth,
                body);
            
            var response = await ExecuteRequestAsync<ByteDanceReportResponse>(httpRequest, cancellationToken);
            
            var reportData = response.List?.FirstOrDefault();
            if (reportData == null)
            {
                return new AdReport
                {
                    Date = request.StartDate,
                    Impressions = 0,
                    Clicks = 0,
                    Cost = 0,
                    Conversions = 0,
                    ConversionValue = 0
                };
            }
            
            return new AdReport
            {
                Date = reportData.Date ?? request.StartDate,
                Impressions = reportData.Impressions,
                Clicks = reportData.Clicks,
                Cost = reportData.Cost,
                Conversions = reportData.Conversions,
                ConversionValue = reportData.ConversionValue,
                Ctr = reportData.Ctr,
                Cpc = reportData.Cpc,
                Cpa = reportData.Cpa,
                Roi = reportData.Roi,
                AdditionalMetrics = new Dictionary<string, object>
                {
                    ["convert_rate"] = reportData.ConvertRate ?? 0
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取巨量引擎报告失败");
            throw;
        }
    }
    
    /// <summary>
    /// 同步账户数据（全量同步）
    /// </summary>
    public async Task SyncAccountDataAsync(string accountId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            // 同步广告系列
            var campaigns = await GetCampaignsAsync(accountId, auth, cancellationToken);
            _logger.LogInformation("同步广告系列完成: AccountId={AccountId}, Count={Count}", accountId, campaigns.Count);
            
            // 同步每个系列的广告
            foreach (var campaign in campaigns)
            {
                var ads = await GetAdsAsync(campaign.CampaignId, auth, cancellationToken);
                _logger.LogInformation("同步广告完成: CampaignId={CampaignId}, Count={Count}", campaign.CampaignId, ads.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "同步账户数据失败: AccountId={AccountId}", accountId);
            throw;
        }
    }
    
    // ========== 辅助方法 ==========
    
    private string MapCampaignStatus(string? status)
    {
        return status switch
        {
            "CAMPAIGN_STATUS_ENABLE" => "Active",
            "CAMPAIGN_STATUS_DISABLE" => "Paused",
            "CAMPAIGN_STATUS_DELETE" => "Deleted",
            _ => "Active"
        };
    }
    
    private string MapAdStatus(string? status)
    {
        return status switch
        {
            "AD_STATUS_DELIVERY_OK" => "Active",
            "AD_STATUS_AUDIT" => "Pending",
            "AD_STATUS_REJECT" => "Rejected",
            "AD_STATUS_DISABLE" => "Paused",
            _ => "Active"
        };
    }
    
    // ========== OAuth 授权功能实现 ==========
    
    /// <summary>
    /// 获取授权URL（巨量引擎 OAuth 2.0 授权码模式）
    /// </summary>
    public async Task<string> GetAuthorizationUrlAsync(string redirectUri, string? state = null, string? scope = null, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync();
        
        // 巨量引擎授权 URL 格式
        // https://ad.oceanengine.com/openapi/audit/oauth.html?app_id={app_id}&redirect_uri={redirect_uri}&state={state}&scope={scope}
        var authUrl = "https://ad.oceanengine.com/openapi/audit/oauth.html";
        var queryParams = new List<string>
        {
            $"app_id={Uri.EscapeDataString(config.AppId)}",
            $"redirect_uri={Uri.EscapeDataString(redirectUri)}"
        };
        
        if (!string.IsNullOrEmpty(state))
        {
            queryParams.Add($"state={Uri.EscapeDataString(state)}");
        }
        
        // 默认 scope（巨量引擎需要的权限范围）
        var actualScope = scope ?? "ad:read ad:write";
        queryParams.Add($"scope={Uri.EscapeDataString(actualScope)}");
        
        return $"{authUrl}?{string.Join("&", queryParams)}";
    }
    
    /// <summary>
    /// 交换授权码获取Token（巨量引擎 OAuth 2.0）
    /// </summary>
    public async Task<AdPlatformAuth> ExchangeAuthorizationCodeAsync(string authorizationCode, string redirectUri, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync();
        
        // 巨量引擎 Token 获取接口
        // POST https://ad.oceanengine.com/open_api/oauth2/access_token/
        var tokenUrl = "https://ad.oceanengine.com/open_api/oauth2/access_token/";
        
        var requestBody = new
        {
            app_id = config.AppId,
            secret = config.AppSecret,
            grant_type = "authorization_code",
            auth_code = authorizationCode
        };
        
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, tokenUrl)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(requestBody),
                    Encoding.UTF8,
                    "application/json")
            };
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("巨量引擎Token交换失败，状态码: {StatusCode}, 响应: {Response}",
                    response.StatusCode, responseContent);
                throw new HttpRequestException($"巨量引擎Token交换失败: {response.StatusCode}");
            }
            
            var result = JsonSerializer.Deserialize<ByteDanceTokenResponse>(responseContent);
            
            if (result?.Code != 0 || result.Data == null)
            {
                throw new Exception($"巨量引擎Token交换失败: Code={result?.Code}, Message={result?.Message}");
            }
            
            var tokenData = result.Data;
            
            // 计算过期时间（通常有效期是24小时）
            var expiresAt = DateTime.UtcNow.AddSeconds(tokenData.ExpiresIn);
            
            // 解析Scope（巨量引擎Token响应中可能包含scope信息）
            var scopes = new List<string>();
            // 注意：巨量引擎的Token响应中可能没有scope字段，我们从请求的scope中获取
            // 或者从配置中获取默认scope
            if (!string.IsNullOrEmpty(tokenData.Scope))
            {
                scopes = tokenData.Scope.Split(' ').ToList();
            }
            else
            {
                // 如果没有返回scope，使用默认的
                scopes = new List<string> { "ad:read", "ad:write" };
            }
            
            var auth = new AdPlatformAuth
            {
                AccessToken = tokenData.AccessToken,
                RefreshToken = tokenData.RefreshToken,
                TokenExpiresAt = expiresAt,
                AppId = config.AppId,
                AppSecret = config.AppSecret,
                Scopes = scopes,
                AdditionalParams = new Dictionary<string, string>
                {
                    ["advertiser_id"] = tokenData.AdvertiserIds?.FirstOrDefault().ToString() ?? ""
                }
            };
            
            // 获取权限信息
            try
            {
                auth.Permissions = await GetPermissionsAsync(auth, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "获取权限信息失败，将在后续调用中重试");
            }
            
            return auth;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "交换巨量引擎授权码失败");
            throw;
        }
    }
    
    /// <summary>
    /// 刷新访问令牌（巨量引擎 OAuth 2.0）
    /// 参考文档：https://open.oceanengine.com/labels/7/docs/1696710506097679
    /// </summary>
    public async Task<AdPlatformAuth> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync();
        
        // 巨量引擎 Token 刷新接口（使用官方文档中的地址）
        // POST https://api.oceanengine.com/open_api/oauth2/refresh_token/
        var tokenUrl = "https://api.oceanengine.com/open_api/oauth2/refresh_token/";
        
        // 根据官方文档，请求参数需要：app_id, appid, secret, refresh_token
        // app_id 和 appid 通常是同一个值
        var requestBody = new
        {
            app_id = config.AppId,
            appid = config.AppId, // 根据文档示例，appid 和 app_id 是同一个值
            secret = config.AppSecret,
            refresh_token = refreshToken
        };
        
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, tokenUrl)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(requestBody),
                    Encoding.UTF8,
                    "application/json")
            };
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("巨量引擎Token刷新失败，状态码: {StatusCode}, 响应: {Response}",
                    response.StatusCode, responseContent);
                throw new HttpRequestException($"巨量引擎Token刷新失败: {response.StatusCode}");
            }
            
            var result = JsonSerializer.Deserialize<ByteDanceTokenResponse>(responseContent);
            
            if (result?.Code != 0 || result.Data == null)
            {
                // 如果refresh_token已过期（40103），抛出特殊异常，提示需要重新授权
                if (result?.Code == 40103 || (result?.Message?.Contains("refresh_token已过期") == true))
                {
                    throw new InvalidOperationException($"RefreshToken已过期，无法刷新AccessToken。请重新授权广告账户。错误信息: Code={result?.Code}, Message={result?.Message}");
                }
                throw new Exception($"巨量引擎Token刷新失败: Code={result?.Code}, Message={result?.Message}");
            }
            
            var tokenData = result.Data;
            
            // 计算过期时间
            var expiresAt = DateTime.UtcNow.AddSeconds(tokenData.ExpiresIn);
            
            return new AdPlatformAuth
            {
                AccessToken = tokenData.AccessToken,
                RefreshToken = tokenData.RefreshToken ?? refreshToken, // 使用新的refresh_token，如果返回为空则保持旧的
                TokenExpiresAt = expiresAt,
                AppId = config.AppId,
                AppSecret = config.AppSecret
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "刷新巨量引擎Token失败");
            throw;
        }
    }
    
    /// <summary>
    /// 验证令牌是否有效（通过调用一个简单的API来验证）
    /// </summary>
    public async Task<bool> ValidateTokenAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        try
        {
            // 使用获取广告主列表接口来验证Token
            // POST https://ad.oceanengine.com/open_api/v1.0/advertiser/select/
            var auth = new AdPlatformAuth
            {
                AccessToken = accessToken
            };
            
            var body = new Dictionary<string, object>(); // 空的 body
            
            var request = await CreateRequestAsync(
                HttpMethod.Post,
                "advertiser/select/",
                auth,
                body);
            
            var response = await ExecuteRequestAsync<ByteDanceAdvertiserListResponse>(request, cancellationToken);
            
            // 如果成功返回账户列表，Token有效
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "验证巨量引擎Token时发生异常");
            return false;
        }
    }
    
    /// <summary>
    /// 获取可用优化目标（升级版 v3.0）
    /// 接口地址：https://open.oceanengine.com/labels/7/docs/1740944984250381
    /// </summary>
    public async Task<ByteDanceOptimizeGoalListResponse> GetAvailableOptimizeGoalsAsync(
        string accountId,
        AdPlatformAuth auth,
        string landingType,  // 必填
        string adType,       // 必填
        string assetType,    // 必填（新增）
        string? deliveryMode = null,
        string? marketingGoal = null,
        string? appPromotionType = null,
        long? assetId = null,
        string? packageName = null,
        string? appType = null,
        string? multiAssetType = null,
        long? quickAppId = null,
        string? miniProgramId = null,
        string? dpaAdtype = null,
        string? microPromotionType = null,
        long? microAppInstanceId = null,
        string? deliveryType = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 升级版接口地址：https://api.oceanengine.com/open_api/v3.0/event_manager/optimized_goal/get_v2/
            var baseUrl = "https://api.oceanengine.com/open_api/v3.0/event_manager/optimized_goal/get_v2/";
            
            // 构建查询参数（GET请求使用查询参数）
            var queryParams = new List<string>
            {
                $"advertiser_id={Uri.EscapeDataString(accountId)}",
                $"landing_type={Uri.EscapeDataString(landingType)}",
                $"ad_type={Uri.EscapeDataString(adType)}",
                $"asset_type={Uri.EscapeDataString(assetType)}"
            };
            
            // 可选参数
            if (!string.IsNullOrEmpty(deliveryMode))
            {
                queryParams.Add($"delivery_mode={Uri.EscapeDataString(deliveryMode)}");
            }
            if (!string.IsNullOrEmpty(marketingGoal))
            {
                queryParams.Add($"marketing_goal={Uri.EscapeDataString(marketingGoal)}");
            }
            if (!string.IsNullOrEmpty(appPromotionType))
            {
                queryParams.Add($"app_promotion_type={Uri.EscapeDataString(appPromotionType)}");
            }
            if (assetId.HasValue)
            {
                queryParams.Add($"asset_id={assetId.Value}");
            }
            if (!string.IsNullOrEmpty(packageName))
            {
                queryParams.Add($"package_name={Uri.EscapeDataString(packageName)}");
            }
            if (!string.IsNullOrEmpty(appType))
            {
                queryParams.Add($"app_type={Uri.EscapeDataString(appType)}");
            }
            if (!string.IsNullOrEmpty(multiAssetType))
            {
                queryParams.Add($"multi_asset_type={Uri.EscapeDataString(multiAssetType)}");
            }
            if (quickAppId.HasValue)
            {
                queryParams.Add($"quick_app_id={quickAppId.Value}");
            }
            if (!string.IsNullOrEmpty(miniProgramId))
            {
                queryParams.Add($"mini_program_id={Uri.EscapeDataString(miniProgramId)}");
            }
            if (!string.IsNullOrEmpty(dpaAdtype))
            {
                queryParams.Add($"dpa_adtype={Uri.EscapeDataString(dpaAdtype)}");
            }
            if (!string.IsNullOrEmpty(microPromotionType))
            {
                queryParams.Add($"micro_promotion_type={Uri.EscapeDataString(microPromotionType)}");
            }
            if (microAppInstanceId.HasValue)
            {
                queryParams.Add($"micro_app_instance_id={microAppInstanceId.Value}");
            }
            if (!string.IsNullOrEmpty(deliveryType))
            {
                queryParams.Add($"delivery_type={Uri.EscapeDataString(deliveryType)}");
            }
            
            var fullUrl = $"{baseUrl}?{string.Join("&", queryParams)}";
            var httpRequest = new HttpRequestMessage(HttpMethod.Get, fullUrl);
            
            // 添加 Access-Token 请求头
            AddAccessTokenHeader(httpRequest, auth);
            
            _logger.LogInformation("获取优化目标（升级版），URL: {Url}, AdvertiserId: {AdvertiserId}, LandingType: {LandingType}, AssetType: {AssetType}, MarketingGoal: {MarketingGoal}, AdType: {AdType}",
                fullUrl, accountId, landingType, assetType, marketingGoal, adType);
            
            // 使用 ExecuteOAuthRequestAsync，因为 ByteDanceOptimizeGoalListResponse 本身已经是完整的 {code, message, data} 格式
            var result = await ExecuteOAuthRequestAsync<ByteDanceOptimizeGoalListResponse>(httpRequest, cancellationToken);
            
            // 检查响应码
            if (result.Code != 0)
            {
                _logger.LogError("获取优化目标返回错误，Code: {Code}, Message: {Message}",
                    result.Code, result.Message ?? "未知错误");
                throw new Exception($"获取优化目标失败: Code={result.Code}, Message={result.Message ?? "未知错误"}");
            }
            
            _logger.LogInformation("获取优化目标成功，Code: {Code}, Data是否为null: {IsDataNull}, Goals数量: {GoalsCount}",
                result.Code, result.Data == null, result.Data?.Goals?.Count ?? 0);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取可用优化目标失败");
            throw;
        }
    }
    /// <summary>
    /// 将JSON字符串中的驼峰命名属性转换为蛇形命名
    /// 例如：landingType -> landing_type, appPromotionType -> app_promotion_type
    /// </summary>
    private string ConvertCamelCaseToSnakeCase(string json)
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


