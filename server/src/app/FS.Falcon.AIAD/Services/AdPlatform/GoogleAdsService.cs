using FS.Falcon.Abstract.AdPlatform;
using FS.Falcon.Abstract.ConfigSchema;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Models.Google;
using FS.Falcon.AIAD.Models.Google.Responses;
using Google.Ads.GoogleAds.Lib;
using Google.Ads.GoogleAds.Config;
using Google.Ads.GoogleAds.V22.Services;
using Google.Ads.GoogleAds.V22.Resources;
using Google.Ads.GoogleAds.V22.Errors;
using Google.Ads.GoogleAds.V22.Enums;
using Google.Ads.GoogleAds.V22.Common;
using GAd = Google.Ads.GoogleAds.V22.Resources;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Volo.Abp.DependencyInjection;


namespace FS.Falcon.AIAD.Services.AdPlatform;

/// <summary>
/// Google 广告平台服务实现
/// </summary>
[ConfigItemAttribute(
    "AdPlatform.Google.ClientId",
    ConfigValueType.String,
    "Google OAuth 2.0 客户端ID",
    "从 Google Cloud Console 获取的 OAuth 2.0 客户端ID",
    true,
    null,
    0,
    false,
    false,
    groupKey: "AdPlatform.Google",
    groupDisplayName: "Google 广告配置",
    groupIndex: 4,
    inGroupIndex: 0)]
[ConfigItemAttribute(
    "AdPlatform.Google.ClientSecret",
    ConfigValueType.String,
    "Google OAuth 2.0 客户端密钥",
    "从 Google Cloud Console 获取的 OAuth 2.0 客户端密钥",
    true,
    null,
    0,
    false,
    false,
    groupKey: "AdPlatform.Google",
    groupDisplayName: "Google 广告配置",
    groupIndex: 4,
    inGroupIndex: 1)]
[ConfigItemAttribute(
    "AdPlatform.Google.DeveloperToken",
    ConfigValueType.String,
    "Google Ads 开发者令牌",
    "Google Ads API 的开发者令牌（Developer Token），需要在 Google Ads 中申请",
    false,
    null,
    0,
    false,
    false,
    groupKey: "AdPlatform.Google",
    groupDisplayName: "Google 广告配置",
    groupIndex: 4,
    inGroupIndex: 2)]
public class GoogleAdsService : IAdPlatformService, INeedConfig, ISingletonDependency
{
    public string PlatformType => "GoogleAds";
    
    private readonly IConfigManager _configManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<GoogleAdsService> _logger;
    private readonly HttpClient _httpClient;
    
    public GoogleAdsService(
        IConfigManager configManager,
        ICurrentTenant currentTenant,
        ILogger<GoogleAdsService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _configManager = configManager;
        _currentTenant = currentTenant;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("GoogleAds") ?? new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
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
    
    private async Task<GoogleConfig> GetConfigAsync()
    {
        var clientId = await _configManager.GetValueWithoutPermissionCheckAsync<string>("AdPlatform.Google.ClientId");
        var clientSecret = await _configManager.GetValueWithoutPermissionCheckAsync<string>("AdPlatform.Google.ClientSecret");
        var developerToken = await _configManager.GetValueWithoutPermissionCheckAsync<string>("AdPlatform.Google.DeveloperToken");
        
        // 去除所有空白字符（包括前后空格、换行符、制表符等）
        // 这可以防止配置时误输入隐藏字符
        clientId = clientId?.Trim()?.Replace("\r", "").Replace("\n", "").Replace("\t", "");
        clientSecret = clientSecret?.Trim()?.Replace("\r", "").Replace("\n", "").Replace("\t", "");
        developerToken = developerToken?.Trim()?.Replace("\r", "").Replace("\n", "").Replace("\t", "");
        
        if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret))
        {
            throw new InvalidOperationException("Google 广告配置不完整：缺少 ClientId 或 ClientSecret");
        }
        
        // 验证 ClientId 格式
        if (!clientId.Contains(".apps.googleusercontent.com"))
        {
            _logger.LogWarning("ClientId 格式可能不正确，Google OAuth ClientId 通常以 .apps.googleusercontent.com 结尾: {ClientId}", clientId);
        }
        
        // 验证 ClientSecret 格式（Google OAuth ClientSecret 通常以 GOCSPX- 开头）
        if (!string.IsNullOrEmpty(clientSecret) && !clientSecret.StartsWith("GOCSPX-", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("ClientSecret 格式可能不正确，Google OAuth ClientSecret 通常以 GOCSPX- 开头: {ClientSecretPrefix}...", 
                clientSecret.Substring(0, Math.Min(10, clientSecret.Length)));
        }
        
        // 记录配置摘要（用于诊断，不记录完整值）
        _logger.LogDebug("加载 Google 配置 - ClientId长度: {ClientIdLength}, ClientSecret长度: {ClientSecretLength}, ClientId格式: {ClientIdValid}, ClientSecret格式: {ClientSecretValid}",
            clientId.Length,
            clientSecret.Length,
            clientId.Contains(".apps.googleusercontent.com") ? "正确" : "可能不正确",
            clientSecret.StartsWith("GOCSPX-", StringComparison.OrdinalIgnoreCase) ? "正确" : "可能不正确");
        
        return new GoogleConfig
        {
            ClientId = clientId,
            ClientSecret = clientSecret,
            DeveloperToken = developerToken
        };
    }
    
    // ========== OAuth 授权功能实现 ==========
    
    /// <summary>
    /// 获取授权URL（Google OAuth 2.0 授权码模式）- 使用 Google.Apis.Auth SDK
    /// </summary>
    public async Task<string> GetAuthorizationUrlAsync(string redirectUri, string? state = null, string? scope = null, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync();
        
        // 使用 Google.Apis.Auth SDK 创建客户端凭据
        var clientSecrets = new ClientSecrets
        {
            ClientId = config.ClientId,
            ClientSecret = config.ClientSecret
        };
        
        // 创建授权码流
        var codeFlow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = clientSecrets,
            Scopes = new[] { scope ?? GoogleConstants.DefaultScope }
        });
        
        // 使用 SDK 创建授权请求
        var authRequest = codeFlow.CreateAuthorizationCodeRequest(redirectUri);
        
        // 设置额外的查询参数（通过修改 URI 查询字符串）
        var baseUri = authRequest.Build();
        var uriBuilder = new UriBuilder(baseUri);
        
        // 手动构建查询字符串
        var queryParams = new List<string>();
        if (!string.IsNullOrEmpty(uriBuilder.Query))
        {
            // 解析现有查询参数
            var existingParams = uriBuilder.Query.TrimStart('?').Split('&');
            foreach (var param in existingParams)
            {
                if (!string.IsNullOrEmpty(param))
                {
                    var parts = param.Split('=', 2);
                    var key = parts[0];
                    // 跳过我们要覆盖的参数
                    if (key != "access_type" && key != "prompt" && key != "include_granted_scopes" && key != "state")
                    {
                        queryParams.Add(param);
                    }
                }
            }
        }
        
        // 添加或覆盖参数
        queryParams.Add($"access_type={Uri.EscapeDataString("offline")}"); // 获取刷新令牌
        queryParams.Add($"prompt={Uri.EscapeDataString("consent")}"); // 强制显示同意页面，确保获取刷新令牌
        queryParams.Add($"include_granted_scopes={Uri.EscapeDataString("true")}"); // 增量授权
        
        if (!string.IsNullOrEmpty(state))
        {
            queryParams.Add($"state={Uri.EscapeDataString(state)}");
        }
        
        uriBuilder.Query = string.Join("&", queryParams);
        var authUrl = uriBuilder.ToString();
        
        _logger.LogInformation("生成 Google 授权URL: RedirectUri={RedirectUri}, State={State}", redirectUri, state);
        
        return authUrl;
    }
    
    /// <summary>
    /// 交换授权码获取Token（Google OAuth 2.0）- 使用 Google.Apis.Auth SDK
    /// </summary>
    public async Task<AdPlatformAuth> ExchangeAuthorizationCodeAsync(string authorizationCode, string redirectUri, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync();
        
        // 验证配置
        if (string.IsNullOrEmpty(config.ClientId))
        {
            throw new InvalidOperationException("Google OAuth ClientId 未配置，请在系统配置中设置 AdPlatform.Google.ClientId");
        }
        
        if (string.IsNullOrEmpty(config.ClientSecret))
        {
            throw new InvalidOperationException("Google OAuth ClientSecret 未配置，请在系统配置中设置 AdPlatform.Google.ClientSecret");
        }
        
        // 记录诊断信息（不记录完整的 ClientSecret 以保护安全）
        var clientSecretMasked = string.IsNullOrEmpty(config.ClientSecret) 
            ? "未配置" 
            : $"{config.ClientSecret.Substring(0, Math.Min(8, config.ClientSecret.Length))}...";
        
        // 验证 ClientId 格式（Google OAuth ClientId 通常以 .apps.googleusercontent.com 结尾）
        if (!string.IsNullOrEmpty(config.ClientId) && !config.ClientId.Contains(".apps.googleusercontent.com"))
        {
            _logger.LogWarning("ClientId 格式可能不正确，Google OAuth ClientId 通常以 .apps.googleusercontent.com 结尾: {ClientId}", config.ClientId);
        }
        
        // 验证 redirect_uri 格式
        if (string.IsNullOrEmpty(redirectUri) || !Uri.TryCreate(redirectUri, UriKind.Absolute, out _))
        {
            _logger.LogError("RedirectUri 格式无效: {RedirectUri}", redirectUri);
            throw new ArgumentException($"无效的 redirect_uri: {redirectUri}");
        }
        
        // 验证授权码格式
        if (string.IsNullOrEmpty(authorizationCode))
        {
            throw new ArgumentException("授权码不能为空");
        }
        
        _logger.LogInformation("开始交换 Google Token - ClientId: {ClientId}, ClientSecret: {ClientSecretMasked}, RedirectUri: {RedirectUri}, CodeLength: {CodeLength}",
            config.ClientId, clientSecretMasked, redirectUri, authorizationCode?.Length ?? 0);
        
        // 详细记录配置信息（用于诊断，隐藏敏感信息）
        _logger.LogDebug("Token交换配置详情 - ClientId长度: {ClientIdLength}, ClientSecret长度: {ClientSecretLength}, ClientId格式: {ClientIdFormat}, ClientSecret格式: {ClientSecretFormat}",
            config.ClientId?.Length ?? 0,
            config.ClientSecret?.Length ?? 0,
            config.ClientId?.Contains(".apps.googleusercontent.com") == true ? "正确" : "可能不正确",
            config.ClientSecret?.StartsWith("GOCSPX-", StringComparison.OrdinalIgnoreCase) == true ? "正确" : "可能不正确");
        
        try
        {
            // 再次验证配置（确保没有空值或空白字符）
            if (string.IsNullOrWhiteSpace(config.ClientId))
            {
                throw new InvalidOperationException("ClientId 不能为空或仅包含空白字符");
            }
            
            if (string.IsNullOrWhiteSpace(config.ClientSecret))
            {
                throw new InvalidOperationException("ClientSecret 不能为空或仅包含空白字符");
            }
            
            // 使用 Google.Apis.Auth SDK 创建客户端凭据
            var clientSecrets = new ClientSecrets
            {
                ClientId = config.ClientId.Trim(), // 再次去除空格
                ClientSecret = config.ClientSecret.Trim() // 再次去除空格
            };
            
            // 验证 ClientSecrets 是否正确设置
            if (string.IsNullOrEmpty(clientSecrets.ClientId) || string.IsNullOrEmpty(clientSecrets.ClientSecret))
            {
                throw new InvalidOperationException("ClientSecrets 配置无效：ClientId 或 ClientSecret 为空");
            }
            
            _logger.LogDebug("创建 GoogleAuthorizationCodeFlow - ClientId: {ClientId}, Scopes: {Scopes}",
                clientSecrets.ClientId, string.Join(", ", new[] { GoogleConstants.DefaultScope }));
            
            // 创建授权码流
            var codeFlow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = clientSecrets,
                Scopes = new[] { GoogleConstants.DefaultScope }
            });
            
            _logger.LogDebug("调用 ExchangeCodeForTokenAsync - RedirectUri: {RedirectUri}, CodeLength: {CodeLength}",
                redirectUri, authorizationCode?.Length ?? 0);
            
            // 使用 SDK 交换授权码
            var tokenResponse = await codeFlow.ExchangeCodeForTokenAsync(
                userId: null, // 对于服务端应用，可以为 null
                code: authorizationCode,
                redirectUri: redirectUri,
                taskCancellationToken: cancellationToken
            );
            
            // 解析 Scope
            var scopes = new List<string>();
            if (!string.IsNullOrEmpty(tokenResponse.Scope))
            {
                scopes = tokenResponse.Scope.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            }
            else
            {
                scopes = new List<string> { GoogleConstants.DefaultScope };
            }
            
            // 计算过期时间
            var expiresAt = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresInSeconds ?? 3600);
            
            var auth = new AdPlatformAuth
            {
                AccessToken = tokenResponse.AccessToken,
                RefreshToken = tokenResponse.RefreshToken, // SDK 会自动处理刷新令牌
                TokenExpiresAt = expiresAt,
                AppId = config.ClientId,
                AppSecret = config.ClientSecret,
                Scopes = scopes,
                AdditionalParams = new Dictionary<string, string>
                {
                    ["developer_token"] = config.DeveloperToken ?? ""
                }
            };
            
            _logger.LogInformation("Google Token交换成功: AccessToken长度={Length}, HasRefreshToken={HasRefresh}, ExpiresIn={ExpiresIn}秒",
                tokenResponse.AccessToken?.Length ?? 0, !string.IsNullOrEmpty(tokenResponse.RefreshToken), tokenResponse.ExpiresInSeconds ?? 0);
            
            return auth;
        }
        catch (TokenResponseException ex)
        {
            // SDK 会抛出 TokenResponseException，包含详细的错误信息
            var errorCode = ex.Error?.Error ?? "unknown_error";
            var errorDescription = ex.Error?.ErrorDescription ?? ex.Message;
            
            // 详细记录错误信息（用于诊断）
            _logger.LogError(ex, "Google Token交换失败 - Error: {Error}, ErrorDescription: {ErrorDescription}, ClientId: {ClientId}, RedirectUri: {RedirectUri}, ClientId长度: {ClientIdLength}, ClientSecret长度: {ClientSecretLength}",
                errorCode, errorDescription, config.ClientId, redirectUri, config.ClientId?.Length ?? 0, config.ClientSecret?.Length ?? 0);
            
            // 记录实际使用的 ClientId 和 ClientSecret 的前几个字符（用于验证）
            var clientIdPrefix = config.ClientId?.Length > 20 ? config.ClientId.Substring(0, 20) + "..." : config.ClientId;
            var clientSecretPrefix = config.ClientSecret?.Length > 10 ? config.ClientSecret.Substring(0, 10) + "..." : "***";
            _logger.LogError("实际使用的凭据 - ClientId前缀: {ClientIdPrefix}, ClientSecret前缀: {ClientSecretPrefix}",
                clientIdPrefix, clientSecretPrefix);
            
            string errorMessage;
            string errorSuggestion = "";
            
            switch (errorCode)
            {
                case "invalid_client":
                    errorMessage = "Google OAuth 客户端验证失败";
                    var clientIdForLog = config.ClientId ?? "未配置";
                    var clientSecretPrefixForLog = string.IsNullOrEmpty(config.ClientSecret) 
                        ? "未配置" 
                        : config.ClientSecret.Substring(0, Math.Min(10, config.ClientSecret.Length)) + "...";
                    
                    _logger.LogError("invalid_client 错误详情 - 使用的 ClientId: {ClientId}, ClientSecret 前缀: {ClientSecretPrefix}, RedirectUri: {RedirectUri}",
                        clientIdForLog, clientSecretPrefixForLog, redirectUri);
                    
                    errorSuggestion = $"请检查以下配置：\n" +
                        $"1. 当前使用的 ClientId: {clientIdForLog}\n" +
                        $"2. 确认系统配置中的 AdPlatform.Google.ClientId 是否与 Google Cloud Console 中的完全一致（包括大小写和特殊字符）\n" +
                        $"3. 确认系统配置中的 AdPlatform.Google.ClientSecret 是否与 Google Cloud Console 中的完全一致（注意：不能有多余的空格、换行符或特殊字符）\n" +
                        $"4. 确认 ClientId 和 ClientSecret 来自同一个 OAuth 客户端（不能混用不同客户端的凭据）\n" +
                        $"5. 确认 OAuth 客户端在 Google Cloud Console 中已启用且未被删除\n" +
                        $"6. 如果 ClientSecret 最近被重置，请使用新的 ClientSecret";
                    break;
                case "invalid_grant":
                    errorMessage = "授权码无效或已过期";
                    errorSuggestion = "授权码可能已过期或被使用过，请重新发起授权流程。授权码通常只能使用一次，且有效期很短（约10分钟）。";
                    break;
                case "redirect_uri_mismatch":
                    errorMessage = "重定向 URI 不匹配";
                    errorSuggestion = $"当前使用的 redirect_uri ({redirectUri}) 与 Google Cloud Console 中配置的不一致。\n" +
                        "请在 Google Cloud Console 中添加以下重定向 URI：\n" + redirectUri + "\n" +
                        "注意：redirect_uri 必须完全匹配，包括协议（http/https）、域名、端口和路径。";
                    break;
                default:
                    errorMessage = $"Google Token交换失败: {errorCode}";
                    errorSuggestion = errorDescription ?? "请检查 ClientId、ClientSecret 和 redirect_uri 配置是否正确";
                    break;
            }
            
            var fullErrorMessage = $"{errorMessage}";
            if (!string.IsNullOrEmpty(errorDescription))
            {
                fullErrorMessage += $" - {errorDescription}";
            }
            if (!string.IsNullOrEmpty(errorSuggestion))
            {
                fullErrorMessage += $"\n\n建议：\n{errorSuggestion}";
            }
            
            throw new HttpRequestException(fullErrorMessage, ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Google Token交换异常: AuthorizationCode={Code}", authorizationCode);
            throw;
        }
    }
    
    /// <summary>
    /// 刷新访问令牌 - 使用 Google.Apis.Auth SDK
    /// </summary>
    public async Task<AdPlatformAuth> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync();
        
        try
        {
            // 使用 Google.Apis.Auth SDK 创建客户端凭据
            var clientSecrets = new ClientSecrets
            {
                ClientId = config.ClientId,
                ClientSecret = config.ClientSecret
            };
            
            // 创建授权码流
            var codeFlow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = clientSecrets,
                Scopes = new[] { GoogleConstants.DefaultScope }
            });
            
            // 使用 SDK 刷新令牌
            var tokenResponse = await codeFlow.RefreshTokenAsync(
                userId: null,
                refreshToken: refreshToken,
                taskCancellationToken: cancellationToken
            );
            
            // 解析 Scope
            var scopes = new List<string>();
            if (!string.IsNullOrEmpty(tokenResponse.Scope))
            {
                scopes = tokenResponse.Scope.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            }
            else
            {
                // 如果没有返回 scope，使用默认的
                scopes = new List<string> { GoogleConstants.DefaultScope };
            }
            
            var expiresAt = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresInSeconds ?? 3600);
            
            var auth = new AdPlatformAuth
            {
                AccessToken = tokenResponse.AccessToken,
                RefreshToken = refreshToken, // 刷新令牌通常不变（除非被撤销）
                TokenExpiresAt = expiresAt,
                AppId = config.ClientId,
                AppSecret = config.ClientSecret,
                Scopes = scopes,
                AdditionalParams = new Dictionary<string, string>
                {
                    ["developer_token"] = config.DeveloperToken ?? ""
                }
            };
            
            _logger.LogInformation("Google Token刷新成功: ExpiresIn={ExpiresIn}秒", tokenResponse.ExpiresInSeconds ?? 0);
            return auth;
        }
        catch (TokenResponseException ex)
        {
            var errorCode = ex.Error?.Error ?? "unknown_error";
            var errorDescription = ex.Error?.ErrorDescription ?? ex.Message;
            
            _logger.LogError(ex, "Google Token刷新失败 - Error: {Error}, ErrorDescription: {ErrorDescription}",
                errorCode, errorDescription);
            
            string errorMessage = $"Google Token刷新失败: {errorCode}";
            string errorSuggestion = "";
            
            switch (errorCode)
            {
                case "invalid_grant":
                    errorMessage = "刷新令牌无效或已过期";
                    errorSuggestion = "刷新令牌可能已被撤销或过期，请重新发起授权流程获取新的刷新令牌。";
                    break;
                case "invalid_client":
                    errorMessage = "Google OAuth 客户端验证失败";
                    errorSuggestion = "请检查 ClientId 和 ClientSecret 配置是否正确。";
                    break;
            }
            
            var fullErrorMessage = errorMessage;
            if (!string.IsNullOrEmpty(errorDescription))
            {
                fullErrorMessage += $" - {errorDescription}";
            }
            if (!string.IsNullOrEmpty(errorSuggestion))
            {
                fullErrorMessage += $"\n\n建议：\n{errorSuggestion}";
            }
            
            throw new HttpRequestException(fullErrorMessage, ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Google Token刷新异常");
            throw;
        }
    }
    
    /// <summary>
    /// 验证令牌是否有效
    /// </summary>
    public async Task<bool> ValidateTokenAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        try
        {
            // 使用 Google Token Info API 验证令牌
            var tokenInfoUrl = $"{GoogleConstants.TokenInfoEndpoint}?access_token={Uri.EscapeDataString(accessToken)}";
            
            var response = await _httpClient.GetAsync(tokenInfoUrl, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                var tokenInfo = JsonSerializer.Deserialize<GoogleTokenInfo>(content);
                
                // 检查令牌是否过期
                if (tokenInfo != null && tokenInfo.ExpiresIn > 0)
                {
                    _logger.LogInformation("Google Token验证成功: ExpiresIn={ExpiresIn}秒", tokenInfo.ExpiresIn);
                    return true;
                }
            }
            
            _logger.LogWarning("Google Token验证失败: StatusCode={StatusCode}", response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Google Token验证异常");
            return false;
        }
    }
    
    // ========== 账户管理 ==========
    
    /// <summary>
    /// 创建 Google Ads 客户端（使用 SDK）
    /// </summary>
    private async Task<GoogleAdsClient> CreateGoogleAdsClientAsync(AdPlatformAuth auth, GoogleConfig config)
    {
        if (string.IsNullOrEmpty(auth.AccessToken))
        {
            throw new ArgumentException("AccessToken 不能为空");
        }
        
        if (string.IsNullOrEmpty(config.DeveloperToken))
        {
            throw new InvalidOperationException("DeveloperToken 未配置");
        }
        
        // 如果 AccessToken 已过期，尝试刷新
        if (auth.TokenExpiresAt.HasValue && auth.TokenExpiresAt.Value <= DateTime.UtcNow.AddMinutes(5))
        {
            if (!string.IsNullOrEmpty(auth.RefreshToken))
            {
                _logger.LogInformation("AccessToken 即将过期，尝试刷新");
                try
                {
                    var refreshedAuth = await RefreshTokenAsync(auth.RefreshToken);
                    auth = refreshedAuth;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "刷新 Token 失败，继续使用当前 AccessToken");
                }
            }
        }
        
        // 创建 Google Ads 配置
        var googleAdsConfig = new GoogleAdsConfig
        {
            DeveloperToken = config.DeveloperToken,
            OAuth2ClientId = config.ClientId,
            OAuth2ClientSecret = config.ClientSecret,
            OAuth2RefreshToken = auth.RefreshToken ?? string.Empty
        };
        
        return new GoogleAdsClient(googleAdsConfig);
    }
    
    public async Task<AdAccountInfo> GetAccountInfoAsync(string accountId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            var config = await GetConfigAsync();
            
            if (string.IsNullOrEmpty(auth.AccessToken))
            {
                throw new ArgumentException("AccessToken 不能为空");
            }
            
            if (string.IsNullOrEmpty(config.DeveloperToken))
            {
                throw new InvalidOperationException("DeveloperToken 未配置，请在系统配置中设置 AdPlatform.Google.DeveloperToken");
            }
            
            _logger.LogInformation("开始获取 Google Ads 账户信息 - AccountId: {AccountId}", accountId);
            
            // 创建 Google Ads 客户端
            var client = await CreateGoogleAdsClientAsync(auth, config);
            
            // 处理 customerId 格式
            var customerId = accountId;
            if (customerId.StartsWith("customers/"))
            {
                customerId = customerId.Replace("customers/", "");
            }
            
            // 使用 SDK 查询客户信息
            var query = $@"
                SELECT 
                    customer.id,
                    customer.descriptive_name,
                    customer.currency_code,
                    customer.time_zone,
                    customer.status
                FROM customer
                WHERE customer.id = {customerId}";
            
            // 使用 SDK 的 GoogleAdsServiceClient 执行查询
            GoogleAdsServiceClient googleAdsService = client.GetService(Google.Ads.GoogleAds.Services.V22.GoogleAdsService);
            
            // 执行查询并遍历结果
            await foreach (GoogleAdsRow row in googleAdsService.SearchAsync(customerId, query))
            {
                if (row.Customer != null)
                {
                    var customer = row.Customer;
                    var accountInfo = new AdAccountInfo
                    {
                        AccountId = customer.Id.ToString(),
                        AccountName = customer.DescriptiveName ?? $"账户_{customerId}",
                        Currency = customer.CurrencyCode,
                        Timezone = customer.TimeZone,
                        Status = customer.Status.ToString() == "Enabled" ? "Active" : "Inactive",
                        IsAuthorized = true,
                        // Google Ads 中，AccountId 就是广告主ID
                        AdvertiserId = customer.Id.ToString(),
                        AccountRole = "ADVERTISER", // Google Ads 账户默认是广告主角色
                        AccountType = "AD" // 广告主账户类型
                    };
                    
                    _logger.LogInformation("成功获取 Google Ads 账户信息 - AccountId: {AccountId}, Name: {Name}", 
                        accountInfo.AccountId, accountInfo.AccountName);
                    
                    return accountInfo;
                }
            }
            
            throw new Exception($"未找到账户信息: {accountId}");
        }
        catch (GoogleAdsException ex)
        {
            _logger.LogError(ex, "获取 Google Ads 账户信息失败 - RequestId: {RequestId}", ex.RequestId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取 Google Ads 账户信息异常 - AccountId: {AccountId}", accountId);
            throw;
        }
    }
    
    public async Task<List<AdAccountInfo>> GetAccountsAsync(AdPlatformAuth auth, string? parentAccountId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var config = await GetConfigAsync();
            
            if (string.IsNullOrEmpty(auth.AccessToken))
            {
                throw new ArgumentException("AccessToken 不能为空");
            }
            
            if (string.IsNullOrEmpty(config.DeveloperToken))
            {
                throw new InvalidOperationException("DeveloperToken 未配置，请在系统配置中设置 AdPlatform.Google.DeveloperToken");
            }
            
            _logger.LogInformation("开始获取 Google Ads 账户列表 - ParentAccountId: {ParentAccountId}", parentAccountId);
            
            // 创建 Google Ads 客户端
            var client = await CreateGoogleAdsClientAsync(auth, config);
            
            var accounts = new List<AdAccountInfo>();
            
            // 如果没有指定父账户，使用 ListAccessibleCustomers 获取可访问的客户列表
            if (string.IsNullOrEmpty(parentAccountId))
            {
                try
                {
                    // 使用 SDK 的 CustomerService 获取可访问的客户列表
                    CustomerServiceClient customerService = client.GetService(Google.Ads.GoogleAds.Services.V22.CustomerService);
                    
                    // 获取可访问的客户资源名称列表
                    string[] customerResourceNames = customerService.ListAccessibleCustomers();
                    
                    // 遍历每个客户资源名称，获取详细信息
                    foreach (string customerResourceName in customerResourceNames)
                    {
                        var customerId = customerResourceName.Replace("customers/", "");
                        if (!string.IsNullOrEmpty(customerId))
                        {
                            try
                            {
                                var accountInfo = await GetAccountInfoAsync(customerId, auth, cancellationToken);
                                accounts.Add(accountInfo);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "获取客户 {CustomerId} 详细信息失败", customerId);
                            }
                        }
                    }
                    
                    if (accounts.Count > 0)
                    {
                        _logger.LogInformation("成功获取 Google Ads 账户列表，账户数量: {Count}", accounts.Count);
                        return accounts;
                    }
                }
                catch (GoogleAdsException ex)
                {
                    _logger.LogWarning(ex, "使用 SDK 获取可访问客户列表失败 - RequestId: {RequestId}", ex.RequestId);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "使用 SDK 获取可访问客户列表失败: {Error}", ex.Message);
                }
            }
            else
            {
                // 使用指定的父账户ID查询子账户
                var parentCustomerId = parentAccountId;
                if (parentCustomerId.StartsWith("customers/"))
                {
                    parentCustomerId = parentCustomerId.Replace("customers/", "");
                }
                
                try
                {
                    // 使用 SDK 查询客户下的所有子账户
                    var query = @"
                        SELECT 
                            customer_client.client_customer,
                            customer_client.descriptive_name,
                            customer_client.currency_code,
                            customer_client.time_zone,
                            customer_client.status
                        FROM customer_client
                        WHERE customer_client.status = 'ENABLED'
                    ";
                    
                    // 使用 SDK 的 GoogleAdsServiceClient 执行查询
                    GoogleAdsServiceClient googleAdsService = client.GetService(Google.Ads.GoogleAds.Services.V22.GoogleAdsService);
                    
                    // 执行查询并遍历结果
                    await foreach (GoogleAdsRow row in googleAdsService.SearchAsync(parentCustomerId, query))
                    {
                        if (row.CustomerClient != null)
                        {
                            var customerClient = row.CustomerClient;
                            var clientCustomer = customerClient.ClientCustomer?.Replace("customers/", "") ?? "";
                            
                            if (!string.IsNullOrEmpty(clientCustomer))
                            {
                                var accountInfo = new AdAccountInfo
                                {
                                    AccountId = clientCustomer,
                                    AccountName = customerClient.DescriptiveName ?? $"账户_{clientCustomer}",
                                    Currency = customerClient.CurrencyCode,
                                    Timezone = customerClient.TimeZone,
                                    Status = customerClient.Status.ToString() == "Enabled" ? "Active" : "Inactive",
                                    IsAuthorized = true,
                                    // Google Ads 中，AccountId 就是广告主ID
                                    AdvertiserId = clientCustomer,
                                    AccountRole = "ADVERTISER", // Google Ads 子账户也是广告主角色
                                    AccountType = "AD" // 广告主账户类型
                                };
                                
                                accounts.Add(accountInfo);
                                
                                _logger.LogDebug("找到账户: AccountId={AccountId}, Name={Name}", 
                                    accountInfo.AccountId, accountInfo.AccountName);
                            }
                        }
                    }
                }
                catch (GoogleAdsException ex)
                {
                    _logger.LogWarning(ex, "使用 SDK 查询子账户失败 - RequestId: {RequestId}", ex.RequestId);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "使用 SDK 查询子账户失败: {Error}", ex.Message);
                }
            }
            
            _logger.LogInformation("成功获取 Google Ads 账户列表，账户数量: {Count}", accounts.Count);
            
            return accounts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取 Google Ads 账户列表异常");
            throw;
        }
    }
    
    public async Task<AdPlatformPermissions> GetPermissionsAsync(AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        return new AdPlatformPermissions
        {
            RetrievedAt = DateTime.UtcNow,
            PlatformScopes = auth.Scopes ?? new List<string>(),
            HasFullAccess = true,
            PlatformSpecificPermissions = new Dictionary<string, object>
            {
                ["developer_token"] = auth.AdditionalParams?.GetValueOrDefault("developer_token") ?? ""
            }
        };
    }
    
    // ========== 广告系列管理 ==========
    
    public async Task<List<AdCampaign>> GetCampaignsAsync(string accountId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            var config = await GetConfigAsync();
            var client = await CreateGoogleAdsClientAsync(auth, config);
            
            // 处理 customerId 格式
            var customerId = accountId;
            if (customerId.StartsWith("customers/"))
            {
                customerId = customerId.Replace("customers/", "");
            }
            
            _logger.LogInformation("开始获取 Google Ads 广告系列列表 - AccountId: {AccountId}", accountId);
            
            // 使用 GAQL 查询广告系列
            var query = @"
                SELECT 
                    campaign.id,
                    campaign.name,
                    campaign.status,
                    campaign.advertising_channel_type,
                    campaign_budget.amount_micros,
                    campaign.start_date,
                    campaign.end_date
                FROM campaign
                WHERE campaign.status != 'REMOVED'
                ORDER BY campaign.name";
            
            GoogleAdsServiceClient googleAdsService = client.GetService(Google.Ads.GoogleAds.Services.V22.GoogleAdsService);
            
            var campaigns = new List<AdCampaign>();
            await foreach (GoogleAdsRow row in googleAdsService.SearchAsync(customerId, query))
            {
                if (row.Campaign != null)
                {
                    var campaign = row.Campaign;
                    var budgetAmount = row.CampaignBudget?.AmountMicros / 1_000_000m ?? 0m;
                    
                    var adCampaign = new AdCampaign
                    {
                        CampaignId = campaign.Id.ToString(),
                        CampaignName = campaign.Name ?? "",
                        CampaignType = campaign.AdvertisingChannelType.ToString(),
                        Status = campaign.Status.ToString() == "Enabled" ? "Active" : 
                                 campaign.Status.ToString() == "Paused" ? "Paused" : "Inactive",
                        Budget = budgetAmount,
                        BudgetType = "Daily", // Google Ads 默认是日预算
                        StartDate = !string.IsNullOrEmpty(campaign.StartDate) 
                            ? DateTime.ParseExact(campaign.StartDate, "yyyyMMdd", null) 
                            : null,
                        EndDate = !string.IsNullOrEmpty(campaign.EndDate) 
                            ? DateTime.ParseExact(campaign.EndDate, "yyyyMMdd", null) 
                            : null
                    };
                    
                    campaigns.Add(adCampaign);
                }
            }
            
            _logger.LogInformation("成功获取 Google Ads 广告系列列表，数量: {Count}", campaigns.Count);
            return campaigns;
        }
        catch (GoogleAdsException ex)
        {
            _logger.LogError(ex, "获取 Google Ads 广告系列列表失败 - RequestId: {RequestId}", ex.RequestId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取 Google Ads 广告系列列表异常 - AccountId: {AccountId}", accountId);
            throw;
        }
    }
    
    public async Task<AdCampaign> CreateCampaignAsync(string accountId, CreateCampaignRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            var config = await GetConfigAsync();
            var client = await CreateGoogleAdsClientAsync(auth, config);
            
            // 处理 customerId 格式
            var customerId = accountId;
            if (customerId.StartsWith("customers/"))
            {
                customerId = customerId.Replace("customers/", "");
            }
            
            _logger.LogInformation("开始创建 Google Ads 广告系列 - AccountId: {AccountId}, CampaignName: {CampaignName}", 
                accountId, request.CampaignName);
            
            // 首先创建 CampaignBudget
            var campaignBudgetService = client.GetService(Google.Ads.GoogleAds.Services.V22.CampaignBudgetService);
            
            var budgetAmountMicros = (long)((request.Budget ?? 50m) * 1_000_000); // 默认预算 50.00
            
            var campaignBudget = new GAd.CampaignBudget
            {
                Name = $"{request.CampaignName}_Budget",
                AmountMicros = budgetAmountMicros,
                DeliveryMethod = BudgetDeliveryMethodEnum.Types.BudgetDeliveryMethod.Standard
            };
            
            var budgetOperation = new CampaignBudgetOperation
            {
                Create = campaignBudget
            };
            
            var budgetMutateRequest = new MutateCampaignBudgetsRequest
            {
                CustomerId = customerId,
                Operations = { budgetOperation }
            };
            
            var budgetResponse = await campaignBudgetService.MutateCampaignBudgetsAsync(budgetMutateRequest);
            
            if (budgetResponse.Results.Count == 0)
            {
                throw new InvalidOperationException("创建 CampaignBudget 失败：未返回结果");
            }
            
            var budgetResourceName = budgetResponse.Results[0].ResourceName;
            if (string.IsNullOrEmpty(budgetResourceName))
            {
                throw new InvalidOperationException("创建 CampaignBudget 失败：无法解析 Budget 资源名称");
            }
            
            _logger.LogInformation("CampaignBudget 创建成功: ResourceName={ResourceName}", budgetResourceName);
            
            // 创建 Campaign
            var campaignService = client.GetService(Google.Ads.GoogleAds.Services.V22.CampaignService);
            
            // 清理广告系列名称，确保符合 Google Ads 命名要求
            var campaignName = request.CampaignName.Trim();
            if (campaignName.Length > 255)
            {
                campaignName = campaignName.Substring(0, 252) + "...";
            }
            
            var campaign = new GAd.Campaign
            {
                Name = campaignName,
                AdvertisingChannelType = AdvertisingChannelTypeEnum.Types.AdvertisingChannelType.Search,
                Status = CampaignStatusEnum.Types.CampaignStatus.Paused, // 默认创建为暂停状态
                CampaignBudget = budgetResourceName,
                ManualCpc = new ManualCpc(),
                ContainsEuPoliticalAdvertising = EuPoliticalAdvertisingStatusEnum.Types.EuPoliticalAdvertisingStatus.DoesNotContainEuPoliticalAdvertising, // 必填字段：标识是否包含欧盟政治广告，默认为不包含
                NetworkSettings = new Campaign.Types.NetworkSettings
                {
                    TargetGoogleSearch = true,
                    TargetSearchNetwork = true,
                    TargetContentNetwork = false, // 默认不启用展示广告网络扩展
                    TargetPartnerSearchNetwork = false
                }
            };
            
            // 设置开始和结束日期（如果提供）
            if (request.StartDate.HasValue)
            {
                campaign.StartDate = request.StartDate.Value.ToString("yyyyMMdd");
            }
            if (request.EndDate.HasValue)
            {
                campaign.EndDate = request.EndDate.Value.ToString("yyyyMMdd");
            }
            
            var campaignOperation = new CampaignOperation
            {
                Create = campaign
            };
            
            var campaignMutateRequest = new MutateCampaignsRequest
            {
                CustomerId = customerId,
                Operations = { campaignOperation }
            };
            
            var campaignResponse = await campaignService.MutateCampaignsAsync(campaignMutateRequest);
            
            if (campaignResponse.Results.Count == 0)
            {
                throw new InvalidOperationException("创建 Campaign 失败：未返回结果");
            }
            
            var createdCampaignId = campaignResponse.Results[0].ResourceName?.Replace($"customers/{customerId}/campaigns/", "");
            if (string.IsNullOrEmpty(createdCampaignId))
            {
                throw new InvalidOperationException("创建 Campaign 失败：无法解析 Campaign ID");
            }
            
            _logger.LogInformation("Campaign 创建成功: CampaignId={CampaignId}, ResourceName={ResourceName}", 
                createdCampaignId, campaignResponse.Results[0].ResourceName);
            
            // 返回创建的广告系列信息
            return new AdCampaign
            {
                CampaignId = createdCampaignId,
                CampaignName = campaignName,
                CampaignType = "Search",
                Status = "Paused",
                Budget = request.Budget ?? 50m,
                BudgetType = request.BudgetType ?? "Daily",
                StartDate = request.StartDate,
                EndDate = request.EndDate
            };
        }
        catch (GoogleAdsException ex)
        {
            _logger.LogError(ex, "创建 Google Ads 广告系列失败 - RequestId: {RequestId}", ex.RequestId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "创建 Google Ads 广告系列异常 - AccountId: {AccountId}, CampaignName: {CampaignName}", 
                accountId, request.CampaignName);
            throw;
        }
    }
    
    public async Task<AdCampaign> UpdateCampaignAsync(string campaignId, UpdateCampaignRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("待实现：需要集成 Google Ads API 客户端库");
    }
    
    // ========== 广告组管理 ==========
    
    public async Task<List<FS.Falcon.Abstract.AdPlatform.AdGroup>> GetAdGroupsAsync(string campaignId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            var config = await GetConfigAsync();
            var client = await CreateGoogleAdsClientAsync(auth, config);
            
            // 从 campaignId 中提取 customerId
            // campaignId 可能是 "customers/{customerId}/campaigns/{campaignId}" 格式或只是 campaignId
            string customerId;
            string actualCampaignId;
            
            if (campaignId.StartsWith("customers/"))
            {
                var parts = campaignId.Split('/');
                if (parts.Length >= 4 && parts[0] == "customers" && parts[2] == "campaigns")
                {
                    customerId = parts[1];
                    actualCampaignId = parts[3];
                }
                else
                {
                    throw new ArgumentException($"无效的 campaignId 格式: {campaignId}");
                }
            }
            else
            {
                // 需要从 auth 中获取 customerId
                customerId = auth.AdditionalParams?.GetValueOrDefault("account_id") 
                    ?? auth.AdditionalParams?.GetValueOrDefault("advertiser_id") 
                    ?? throw new ArgumentException("缺少账户ID（account_id 或 advertiser_id）");
                
                if (customerId.StartsWith("customers/"))
                {
                    customerId = customerId.Replace("customers/", "");
                }
                
                actualCampaignId = campaignId;
            }
            
            _logger.LogInformation("开始获取 Google Ads 广告组列表 - CampaignId: {CampaignId}", campaignId);
            
            // 使用 GAQL 查询广告组
            var query = $@"
                SELECT 
                    ad_group.id,
                    ad_group.name,
                    ad_group.status,
                    ad_group.cpc_bid_micros,
                    ad_group.campaign
                FROM ad_group
                WHERE ad_group.campaign = 'customers/{customerId}/campaigns/{actualCampaignId}'
                  AND ad_group.status != 'REMOVED'
                ORDER BY ad_group.name";
            
            GoogleAdsServiceClient googleAdsService = client.GetService(Google.Ads.GoogleAds.Services.V22.GoogleAdsService);
            
            var adGroups = new List<FS.Falcon.Abstract.AdPlatform.AdGroup>();
            await foreach (GoogleAdsRow row in googleAdsService.SearchAsync(customerId, query))
            {
                if (row.AdGroup != null)
                {
                    var adGroup = row.AdGroup;
                    decimal? bidAmount = null;
                    if (adGroup.CpcBidMicros != null && adGroup.CpcBidMicros > 0)
                    {
                        bidAmount = (decimal)adGroup.CpcBidMicros / 1_000_000m;
                    }
                    
                    var group = new FS.Falcon.Abstract.AdPlatform.AdGroup
                    {
                        AdGroupId = adGroup.Id.ToString(),
                        AdGroupName = adGroup.Name ?? "",
                        Status = adGroup.Status.ToString() == "Enabled" ? "Active" : 
                                adGroup.Status.ToString() == "Paused" ? "Paused" : "Inactive",
                        BidAmount = bidAmount,
                        BidStrategy = "CPC" // Google Ads 默认使用 CPC
                    };
                    
                    adGroups.Add(group);
                }
            }
            
            _logger.LogInformation("成功获取 Google Ads 广告组列表，数量: {Count}", adGroups.Count);
            return adGroups;
        }
        catch (GoogleAdsException ex)
        {
            _logger.LogError(ex, "获取 Google Ads 广告组列表失败 - RequestId: {RequestId}", ex.RequestId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取 Google Ads 广告组列表异常 - CampaignId: {CampaignId}", campaignId);
            throw;
        }
    }
    
    public async Task<FS.Falcon.Abstract.AdPlatform.AdGroup> CreateAdGroupAsync(string campaignId, CreateAdGroupRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        try
        {
            var config = await GetConfigAsync();
            var client = await CreateGoogleAdsClientAsync(auth, config);
            
            // 从 campaignId 中提取 customerId
            string customerId;
            string actualCampaignId;
            
            if (campaignId.StartsWith("customers/"))
            {
                var parts = campaignId.Split('/');
                if (parts.Length >= 4 && parts[0] == "customers" && parts[2] == "campaigns")
                {
                    customerId = parts[1];
                    actualCampaignId = parts[3];
                }
                else
                {
                    throw new ArgumentException($"无效的 campaignId 格式: {campaignId}");
                }
            }
            else
            {
                // 需要从 auth 中获取 customerId
                customerId = auth.AdditionalParams?.GetValueOrDefault("account_id") 
                    ?? auth.AdditionalParams?.GetValueOrDefault("advertiser_id") 
                    ?? throw new ArgumentException("缺少账户ID（account_id 或 advertiser_id）");
                
                if (customerId.StartsWith("customers/"))
                {
                    customerId = customerId.Replace("customers/", "");
                }
                
                actualCampaignId = campaignId;
            }
            
            _logger.LogInformation("开始创建 Google Ads 广告组 - CampaignId: {CampaignId}, AdGroupName: {AdGroupName}", 
                campaignId, request.AdGroupName);
            
            // 创建 AdGroup
            var adGroupService = client.GetService(Google.Ads.GoogleAds.Services.V22.AdGroupService);
            
            // 清理广告组名称，确保符合 Google Ads 命名要求
            var adGroupName = request.AdGroupName.Trim();
            if (adGroupName.Length > 255)
            {
                adGroupName = adGroupName.Substring(0, 252) + "...";
            }
            
            var adGroup = new GAd.AdGroup
            {
                Name = adGroupName,
                Campaign = $"customers/{customerId}/campaigns/{actualCampaignId}",
                Status = AdGroupStatusEnum.Types.AdGroupStatus.Enabled,
                CpcBidMicros = request.BidAmount.HasValue 
                    ? (long)(request.BidAmount.Value * 1_000_000) 
                    : 1_000_000 // 默认出价 1.00（以微单位表示）
            };
            
            var adGroupOperation = new AdGroupOperation
            {
                Create = adGroup
            };
            
            var adGroupMutateRequest = new MutateAdGroupsRequest
            {
                CustomerId = customerId,
                Operations = { adGroupOperation }
            };
            
            var adGroupResponse = await adGroupService.MutateAdGroupsAsync(adGroupMutateRequest);
            
            if (adGroupResponse.Results.Count == 0)
            {
                throw new InvalidOperationException("创建 AdGroup 失败：未返回结果");
            }
            
            var createdAdGroupId = adGroupResponse.Results[0].ResourceName?.Replace($"customers/{customerId}/adGroups/", "");
            if (string.IsNullOrEmpty(createdAdGroupId))
            {
                throw new InvalidOperationException("创建 AdGroup 失败：无法解析 AdGroup ID");
            }
            
            _logger.LogInformation("AdGroup 创建成功: AdGroupId={AdGroupId}, ResourceName={ResourceName}", 
                createdAdGroupId, adGroupResponse.Results[0].ResourceName);
            
            // 返回创建的广告组信息
            return new FS.Falcon.Abstract.AdPlatform.AdGroup
            {
                AdGroupId = createdAdGroupId,
                AdGroupName = adGroupName,
                Status = "Active",
                BidAmount = request.BidAmount ?? 1.00m,
                BidStrategy = request.BidStrategy ?? "CPC"
            };
        }
        catch (GoogleAdsException ex)
        {
            _logger.LogError(ex, "创建 Google Ads 广告组失败 - RequestId: {RequestId}", ex.RequestId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "创建 Google Ads 广告组异常 - CampaignId: {CampaignId}, AdGroupName: {AdGroupName}", 
                campaignId, request.AdGroupName);
            throw;
        }
    }
    
    public async Task<FS.Falcon.Abstract.AdPlatform.AdGroup> UpdateAdGroupAsync(string adGroupId, UpdateAdGroupRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("待实现：需要集成 Google Ads API 客户端库");
    }
    
    // ========== 广告管理 ==========
    
    public async Task<List<FS.Falcon.Abstract.AdPlatform.Ad>> GetAdsAsync(string campaignId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("待实现：需要集成 Google Ads API 客户端库");
    }
    
    public async Task<FS.Falcon.Abstract.AdPlatform.Ad> CreateAdAsync(string campaignId, CreateAdRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("待实现：需要集成 Google Ads API 客户端库");
    }
    
    // ========== 广告发布功能 ==========
    
    public async Task<PublishResult> PublishCampaignAsync(string campaignId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("发布 Google Ads 广告系列: {CampaignId}", campaignId);
        
        try
        {
            var config = await GetConfigAsync();
            var client = await CreateGoogleAdsClientAsync(auth, config);
            
            // 获取账户ID
            var customerId = auth.AdditionalParams?.GetValueOrDefault("account_id") 
                ?? auth.AdditionalParams?.GetValueOrDefault("advertiser_id") 
                ?? throw new ArgumentException("缺少账户ID（account_id 或 advertiser_id）");
            
            // 移除 customers/ 前缀（如果有）
            if (customerId.StartsWith("customers/"))
            {
                customerId = customerId.Replace("customers/", "");
            }
            
            // 使用 CampaignService 启用广告系列
            CampaignServiceClient campaignService = client.GetService(Google.Ads.GoogleAds.Services.V22.CampaignService);
            
            // 构建更新操作
            var campaignResourceName = $"customers/{customerId}/campaigns/{campaignId}";
            
            var campaignOperation = new CampaignOperation
            {
                Update = new GAd.Campaign
                {
                    ResourceName = campaignResourceName,
                    Status = CampaignStatusEnum.Types.CampaignStatus.Enabled
                },
                UpdateMask = new Google.Protobuf.WellKnownTypes.FieldMask
                {
                    Paths = { "status" }
                }
            };
            
            // 执行更新
            var mutateRequest = new MutateCampaignsRequest
            {
                CustomerId = customerId,
                Operations = { campaignOperation }
            };
            
            var response = await campaignService.MutateCampaignsAsync(mutateRequest);
            
            if (response.Results.Count > 0)
            {
                var result = response.Results[0];
                _logger.LogInformation("广告系列发布成功: CampaignId={CampaignId}, ResourceName={ResourceName}", 
                    campaignId, result.ResourceName);
                
                return new PublishResult
                {
                    ItemId = campaignId,
                    Success = true,
                    PlatformItemId = campaignId,
                    Message = "广告系列发布成功"
                };
            }
            
            return new PublishResult
            {
                ItemId = campaignId,
                Success = false,
                Message = "广告系列发布失败：未返回结果"
            };
        }
        catch (GoogleAdsException ex)
        {
            _logger.LogError(ex, "发布 Google Ads 广告系列失败 - RequestId: {RequestId}", ex.RequestId);
            return new PublishResult
            {
                ItemId = campaignId,
                Success = false,
                Message = $"发布失败: {ex.Message}",
                ErrorCode = ex.Failure?.Errors?.FirstOrDefault()?.ErrorCode?.ToString()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "发布 Google Ads 广告系列异常: {CampaignId}", campaignId);
            return new PublishResult
            {
                ItemId = campaignId,
                Success = false,
                Message = $"发布异常: {ex.Message}"
            };
        }
    }
    
    public async Task<PublishResult> PublishAdAsync(string adId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("发布 Google Ads 广告: {AdId}", adId);
        
        try
        {
            var config = await GetConfigAsync();
            var client = await CreateGoogleAdsClientAsync(auth, config);
            
            // 获取账户ID
            var customerId = auth.AdditionalParams?.GetValueOrDefault("account_id") 
                ?? auth.AdditionalParams?.GetValueOrDefault("advertiser_id") 
                ?? throw new ArgumentException("缺少账户ID（account_id 或 advertiser_id）");
            
            // 移除 customers/ 前缀（如果有）
            if (customerId.StartsWith("customers/"))
            {
                customerId = customerId.Replace("customers/", "");
            }
            
            // 从 AdditionalParams 获取广告信息
            var adInfoJson = auth.AdditionalParams?.GetValueOrDefault("ad_info");
            if (string.IsNullOrEmpty(adInfoJson))
            {
                return new PublishResult
                {
                    ItemId = adId,
                    Success = false,
                    Message = "缺少广告信息（ad_info），无法发布广告"
                };
            }
            
            // 解析广告信息
            var adInfo = JsonSerializer.Deserialize<Dictionary<string, object>>(adInfoJson);
            if (adInfo == null)
            {
                return new PublishResult
                {
                    ItemId = adId,
                    Success = false,
                    Message = "广告信息格式错误"
                };
            }
            
            // 获取广告参数
            var adName = adInfo.GetValueOrDefault("adName")?.ToString() ?? $"广告_{adId}";
            var finalUrl = adInfo.GetValueOrDefault("finalUrl")?.ToString() ?? "";
            var displayUrl = adInfo.GetValueOrDefault("displayUrl")?.ToString() ?? "";
            
            // 验证必填字段
            if (string.IsNullOrWhiteSpace(finalUrl))
            {
                return new PublishResult
                {
                    ItemId = adId,
                    Success = false,
                    Message = "最终URL（finalUrl）不能为空"
                };
            }
            
            // 解析标题和描述（支持单个或多个）
            var headlines = ParseHeadlines(adInfo);
            var descriptions = ParseDescriptions(adInfo);
            
            // 验证标题和描述
            if (headlines == null || headlines.Count == 0)
            {
                return new PublishResult
                {
                    ItemId = adId,
                    Success = false,
                    Message = "广告标题（headline 或 headlines）不能为空"
                };
            }
            
            if (descriptions == null || descriptions.Count == 0)
            {
                return new PublishResult
                {
                    ItemId = adId,
                    Success = false,
                    Message = "广告描述（description 或 descriptions）不能为空"
                };
            }
            
            // 获取或创建 Campaign 和 AdGroup
            // 从 PlatformParams 获取，如果没有则创建默认的
            var campaignId = adInfo.GetValueOrDefault("campaignId")?.ToString();
            var adGroupId = adInfo.GetValueOrDefault("adGroupId")?.ToString();
            
            // 如果没有指定 Campaign 和 AdGroup，需要先创建
            if (string.IsNullOrEmpty(campaignId) || string.IsNullOrEmpty(adGroupId))
            {
                // 创建默认的 Campaign 和 AdGroup
                var createResult = await CreateDefaultCampaignAndAdGroupAsync(client, customerId, adName, cancellationToken);
                campaignId = createResult.CampaignId;
                adGroupId = createResult.AdGroupId;
            }
            
            // 使用 GoogleAdBuilder 构建响应式搜索广告
            var adBuilder = new GoogleAdBuilder(_logger);
            GAd.Ad ad;
            
            try
            {
                // 如果标题和描述数量满足要求，直接使用
                if (headlines.Count >= 3 && descriptions.Count >= 2)
                {
                    // 从显示URL提取路径
                    string? path1 = null;
                    string? path2 = null;
                    if (!string.IsNullOrWhiteSpace(displayUrl))
                    {
                        var urlParts = displayUrl.Trim().Split('/', StringSplitOptions.RemoveEmptyEntries);
                        if (urlParts.Length > 0)
                        {
                            path1 = urlParts[0];
                        }
                        if (urlParts.Length > 1)
                        {
                            path2 = string.Join("/", urlParts.Skip(1));
                        }
                    }
                    
                    ad = adBuilder.BuildResponsiveSearchAd(headlines, descriptions, finalUrl, path1, path2);
                }
                else
                {
                    // 如果标题或描述数量不足，使用单个标题/描述的方法（会自动生成变体）
                    var singleHeadline = headlines.FirstOrDefault() ?? throw new ArgumentException("至少需要一个标题");
                    var singleDescription = descriptions.FirstOrDefault() ?? throw new ArgumentException("至少需要一个描述");
                    
                    ad = adBuilder.BuildResponsiveSearchAdFromSingle(singleHeadline, singleDescription, finalUrl, displayUrl);
                }
            }
            catch (ArgumentException ex)
            {
                return new PublishResult
                {
                    ItemId = adId,
                    Success = false,
                    Message = $"构建广告失败: {ex.Message}"
                };
            }
            
            // 创建 AdGroupAd
            var adGroupAdService = client.GetService(Google.Ads.GoogleAds.Services.V22.AdGroupAdService);
            
            var adGroupAd = new GAd.AdGroupAd
            {
                AdGroup = $"customers/{customerId}/adGroups/{adGroupId}",
                Ad = ad,
                Status = AdGroupAdStatusEnum.Types.AdGroupAdStatus.Enabled
            };
            
            // 构建操作
            var adGroupAdOperation = new AdGroupAdOperation
            {
                Create = adGroupAd
            };
            
            // 执行创建
            var mutateRequest = new MutateAdGroupAdsRequest
            {
                CustomerId = customerId,
                Operations = { adGroupAdOperation }
            };
            
            var response = await adGroupAdService.MutateAdGroupAdsAsync(mutateRequest);
            
            if (response.Results.Count > 0)
            {
                var result = response.Results[0];
                var platformAdId = result.ResourceName?.Replace($"customers/{customerId}/adGroupAds/", "") ?? adId;
                
                _logger.LogInformation("广告发布成功: AdId={AdId}, PlatformAdId={PlatformAdId}, ResourceName={ResourceName}", 
                    adId, platformAdId, result.ResourceName);
                
                return new PublishResult
                {
                    ItemId = adId,
                    Success = true,
                    PlatformItemId = platformAdId,
                    Message = "广告发布成功",
                    AdditionalData = new Dictionary<string, object>
                    {
                        ["campaignId"] = campaignId,
                        ["adGroupId"] = adGroupId,
                        ["resourceName"] = result.ResourceName ?? ""
                    }
                };
            }
            
            return new PublishResult
            {
                ItemId = adId,
                Success = false,
                Message = "广告发布失败：未返回结果"
            };
        }
        catch (GoogleAdsException ex)
        {
            _logger.LogError(ex, "发布 Google Ads 广告失败 - RequestId: {RequestId}", ex.RequestId);
            return new PublishResult
            {
                ItemId = adId,
                Success = false,
                Message = $"发布失败: {ex.Message}",
                ErrorCode = ex.Failure?.Errors?.FirstOrDefault()?.ErrorCode?.ToString()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "发布 Google Ads 广告异常: {AdId}", adId);
            return new PublishResult
            {
                ItemId = adId,
                Success = false,
                Message = $"发布异常: {ex.Message}"
            };
        }
    }
    
    /// <summary>
    /// 解析标题列表（支持单个标题或多个标题）
    /// </summary>
    private List<string> ParseHeadlines(Dictionary<string, object> adInfo)
    {
        var headlines = new List<string>();
        
        // 优先检查是否有多个标题（headlines 数组）
        if (adInfo.TryGetValue("headlines", out var headlinesObj))
        {
            if (headlinesObj is JsonElement headlinesElement && headlinesElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in headlinesElement.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        var headline = item.GetString();
                        if (!string.IsNullOrWhiteSpace(headline))
                        {
                            headlines.Add(headline);
                        }
                    }
                }
            }
            else if (headlinesObj is System.Collections.IEnumerable enumerable && !(headlinesObj is string))
            {
                foreach (var item in enumerable)
                {
                    var headline = item?.ToString();
                    if (!string.IsNullOrWhiteSpace(headline))
                    {
                        headlines.Add(headline);
                    }
                }
            }
        }
        
        // 如果没有多个标题，检查单个标题（headline）
        if (headlines.Count == 0 && adInfo.TryGetValue("headline", out var headlineObj))
        {
            var headline = headlineObj?.ToString();
            if (!string.IsNullOrWhiteSpace(headline))
            {
                headlines.Add(headline);
            }
        }
        
        return headlines;
    }
    
    /// <summary>
    /// 解析描述列表（支持单个描述或多个描述）
    /// </summary>
    private List<string> ParseDescriptions(Dictionary<string, object> adInfo)
    {
        var descriptions = new List<string>();
        
        // 优先检查是否有多个描述（descriptions 数组）
        if (adInfo.TryGetValue("descriptions", out var descriptionsObj))
        {
            if (descriptionsObj is JsonElement descriptionsElement && descriptionsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in descriptionsElement.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        var description = item.GetString();
                        if (!string.IsNullOrWhiteSpace(description))
                        {
                            descriptions.Add(description);
                        }
                    }
                }
            }
            else if (descriptionsObj is System.Collections.IEnumerable enumerable && !(descriptionsObj is string))
            {
                foreach (var item in enumerable)
                {
                    var description = item?.ToString();
                    if (!string.IsNullOrWhiteSpace(description))
                    {
                        descriptions.Add(description);
                    }
                }
            }
        }
        
        // 如果没有多个描述，检查单个描述（description）
        if (descriptions.Count == 0 && adInfo.TryGetValue("description", out var descriptionObj))
        {
            var description = descriptionObj?.ToString();
            if (!string.IsNullOrWhiteSpace(description))
            {
                descriptions.Add(description);
            }
        }
        
        return descriptions;
    }
    
    /// <summary>
    /// 创建默认的 Campaign 和 AdGroup
    /// </summary>
    private async Task<(string CampaignId, string AdGroupId)> CreateDefaultCampaignAndAdGroupAsync(
        GoogleAdsClient client, 
        string customerId, 
        string adName, 
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("创建默认 Campaign 和 AdGroup: CustomerId={CustomerId}, AdName={AdName}", customerId, adName);
        
        try
        {
            // 验证输入参数
            if (string.IsNullOrWhiteSpace(customerId))
            {
                throw new ArgumentException("CustomerId 不能为空", nameof(customerId));
            }
            
            if (string.IsNullOrWhiteSpace(adName))
            {
                throw new ArgumentException("AdName 不能为空", nameof(adName));
            }
            
            // 创建 Campaign
            var campaignService = client.GetService(Google.Ads.GoogleAds.Services.V22.CampaignService);
            
            // 清理广告名称，确保符合 Google Ads 命名要求
            var campaignName = $"{adName.Trim()}_Campaign";
            if (campaignName.Length > 255)
            {
                campaignName = campaignName.Substring(0, 252) + "...";
            }
            
            var campaign = new GAd.Campaign
            {
                Name = campaignName,
                AdvertisingChannelType = AdvertisingChannelTypeEnum.Types.AdvertisingChannelType.Search,
                Status = CampaignStatusEnum.Types.CampaignStatus.Paused, // 先创建为暂停状态，需要手动启用
                CampaignBudget = $"customers/{customerId}/campaignBudgets/-1", // 使用默认预算
                ManualCpc = new ManualCpc(),
                ContainsEuPoliticalAdvertising = EuPoliticalAdvertisingStatusEnum.Types.EuPoliticalAdvertisingStatus.DoesNotContainEuPoliticalAdvertising, // 必填字段：标识是否包含欧盟政治广告，默认为不包含
                NetworkSettings = new Campaign.Types.NetworkSettings
                {
                    TargetGoogleSearch = true,
                    TargetSearchNetwork = true,
                    TargetContentNetwork = false, // 默认不启用展示广告网络扩展
                    TargetPartnerSearchNetwork = false
                }
            };
            
            var campaignOperation = new CampaignOperation
            {
                Create = campaign
            };
            
            var campaignMutateRequest = new MutateCampaignsRequest
            {
                CustomerId = customerId,
                Operations = { campaignOperation }
            };
            
            var campaignResponse = await campaignService.MutateCampaignsAsync(campaignMutateRequest);
            
            if (campaignResponse.Results.Count == 0)
            {
                throw new InvalidOperationException("创建 Campaign 失败：未返回结果");
            }
            
            var createdCampaignId = campaignResponse.Results[0].ResourceName?.Replace($"customers/{customerId}/campaigns/", "");
            if (string.IsNullOrEmpty(createdCampaignId))
            {
                throw new InvalidOperationException("创建 Campaign 失败：无法解析 Campaign ID");
            }
            
            _logger.LogInformation("Campaign 创建成功: CampaignId={CampaignId}, ResourceName={ResourceName}", 
                createdCampaignId, campaignResponse.Results[0].ResourceName);
            
            // 创建 AdGroup
            var adGroupService = client.GetService(Google.Ads.GoogleAds.Services.V22.AdGroupService);
            
            // 清理广告组名称
            var adGroupName = $"{adName.Trim()}_AdGroup";
            if (adGroupName.Length > 255)
            {
                adGroupName = adGroupName.Substring(0, 252) + "...";
            }
            
            var adGroup = new GAd.AdGroup
            {
                Name = adGroupName,
                Campaign = $"customers/{customerId}/campaigns/{createdCampaignId}",
                Status = AdGroupStatusEnum.Types.AdGroupStatus.Enabled,
                CpcBidMicros = 1000000 // 默认出价 1.00（以微单位表示）
            };
            
            var adGroupOperation = new AdGroupOperation
            {
                Create = adGroup
            };
            
            var adGroupMutateRequest = new MutateAdGroupsRequest
            {
                CustomerId = customerId,
                Operations = { adGroupOperation }
            };
            
            var adGroupResponse = await adGroupService.MutateAdGroupsAsync(adGroupMutateRequest);
            
            if (adGroupResponse.Results.Count == 0)
            {
                throw new InvalidOperationException("创建 AdGroup 失败：未返回结果");
            }
            
            var createdAdGroupId = adGroupResponse.Results[0].ResourceName?.Replace($"customers/{customerId}/adGroups/", "");
            if (string.IsNullOrEmpty(createdAdGroupId))
            {
                throw new InvalidOperationException("创建 AdGroup 失败：无法解析 AdGroup ID");
            }
            
            _logger.LogInformation("创建默认 Campaign 和 AdGroup 成功: CampaignId={CampaignId}, AdGroupId={AdGroupId}", 
                createdCampaignId, createdAdGroupId);
            
            return (createdCampaignId, createdAdGroupId);
        }
        catch (GoogleAdsException ex)
        {
            _logger.LogError(ex, "创建 Campaign 和 AdGroup 失败 - RequestId: {RequestId}", ex.RequestId);
            throw new InvalidOperationException($"创建 Campaign 和 AdGroup 失败: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "创建 Campaign 和 AdGroup 异常: CustomerId={CustomerId}, AdName={AdName}", customerId, adName);
            throw;
        }
    }
    
    public async Task<List<PublishResult>> PublishAdsAsync(List<string> adIds, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        var results = new List<PublishResult>();
        
        foreach (var adId in adIds)
        {
            var result = await PublishAdAsync(adId, auth, cancellationToken);
            results.Add(result);
        }
        
        return results;
    }
    
    public async Task<PublishStatus> GetPublishStatusAsync(string adId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("获取 Google Ads 广告发布状态: {AdId}", adId);
        
        try
        {
            var config = await GetConfigAsync();
            var client = await CreateGoogleAdsClientAsync(auth, config);
            
            // 获取账户ID
            var customerId = auth.AdditionalParams?.GetValueOrDefault("account_id") 
                ?? auth.AdditionalParams?.GetValueOrDefault("advertiser_id") 
                ?? throw new ArgumentException("缺少账户ID（account_id 或 advertiser_id）");
            
            // 移除 customers/ 前缀（如果有）
            if (customerId.StartsWith("customers/"))
            {
                customerId = customerId.Replace("customers/", "");
            }
            
            // 查询广告状态
            var query = $@"
                SELECT 
                    ad_group_ad.resource_name,
                    ad_group_ad.status,
                    ad_group_ad.ad.id
                FROM ad_group_ad
                WHERE ad_group_ad.ad.id = {adId}
                LIMIT 1";
            
            GoogleAdsServiceClient googleAdsService = client.GetService(Google.Ads.GoogleAds.Services.V22.GoogleAdsService);
            
            string? status = null;
            await foreach (GoogleAdsRow row in googleAdsService.SearchAsync(customerId, query))
            {
                if (row.AdGroupAd != null)
                {
                    status = row.AdGroupAd.Status.ToString();
                    break;
                }
            }
            
            if (status == null)
            {
                return new PublishStatus
                {
                    ItemId = adId,
                    Status = "NotFound",
                    AdditionalInfo = new Dictionary<string, object>
                    {
                        ["message"] = "广告未找到"
                    }
                };
            }
            
            // 转换状态
            var publishStatus = status switch
            {
                "ENABLED" => "Published",
                "PAUSED" => "Paused",
                "REMOVED" => "Deleted",
                _ => "Unknown"
            };
            
            return new PublishStatus
            {
                ItemId = adId,
                Status = publishStatus,
                AdditionalInfo = new Dictionary<string, object>
                {
                    ["platformStatus"] = status
                }
            };
        }
        catch (GoogleAdsException ex)
        {
            _logger.LogError(ex, "获取 Google Ads 广告发布状态失败 - RequestId: {RequestId}", ex.RequestId);
            return new PublishStatus
            {
                ItemId = adId,
                Status = "Error",
                RejectReason = ex.Message
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取 Google Ads 广告发布状态异常: {AdId}", adId);
            return new PublishStatus
            {
                ItemId = adId,
                Status = "Error",
                RejectReason = ex.Message
            };
        }
    }
    
    // ========== 归因数据获取功能 ==========
    
    public async Task<List<AdAttributionData>> GetAttributionDataAsync(AttributionDataRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("待实现：需要集成 Google Ads API 客户端库");
    }
    
    public async Task<int> SyncAttributionDataAsync(string accountId, DateTime startDate, DateTime endDate, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("待实现：需要集成 Google Ads API 客户端库");
    }
    
    // ========== 数据报告 ==========
    
    public async Task<AdReport> GetReportAsync(AdReportRequest request, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("待实现：需要集成 Google Ads API 客户端库");
    }
    
    public async Task SyncAccountDataAsync(string accountId, AdPlatformAuth auth, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("待实现：需要集成 Google Ads API 客户端库");
    }
}

/// <summary>
/// Google 配置
/// </summary>
internal class GoogleConfig
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string? DeveloperToken { get; set; }
}


