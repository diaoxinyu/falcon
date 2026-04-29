using FS.Falcon.Abstract.AdPlatform;
using FS.Falcon.Abstract.ConfigSchema;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.Models;
using FS.Falcon.AIAD.Services.AdPlatform;
using Microsoft.Extensions.Logging;
using EmbedIO;
using System;
using System.Text;
using System.Linq;
using Entities = FS.Falcon.AIAD.Entities;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 广告平台API
/// </summary>
[ApiRoute("/ad-platform")]
[PublicApi("/api/ad-platform/callback")] // 回调接口不需要认证
public class AdPlatformApi : IWebApi
{
    private readonly AdPlatformManager _platformManager;
    private readonly IDbEntityOperater<Entities.AdAccount> _adAccountOperater;
    private readonly IDbEntityOperater<Entities.AdPlatform> _adPlatformOperater;
    private readonly IDbEntityOperater<Entities.AdPlatformAuthorization> _authorizationOperater;
    private readonly IDatabaseService _db;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly IConfigManager _configManager;
    private readonly ILogger<AdPlatformApi> _logger;
    private readonly AdPlatformAuthService _authService;
    
    // 权限级别映射（静态字段，避免每次调用都创建）
    private static readonly Dictionary<string, int> PermissionLevels = new()
    {
        { "View", 1 },
        { "Edit", 2 },
        { "Admin", 3 },
        { "Owner", 4 }
    };
    
    public AdPlatformApi(
        AdPlatformManager platformManager,
        IDbEntityOperater<Entities.AdAccount> adAccountOperater,
        IDbEntityOperater<Entities.AdPlatform> adPlatformOperater,
        IDbEntityOperater<Entities.AdPlatformAuthorization> authorizationOperater,
        IDatabaseServiceFactory databaseServiceFactory,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        IConfigManager configManager,
        ILogger<AdPlatformApi> logger,
        AdPlatformAuthService authService,
        Microsoft.Extensions.Options.IOptions<DatabaseOptions> databaseOptions)
    {
        _platformManager = platformManager;
        _adAccountOperater = adAccountOperater;
        _adPlatformOperater = adPlatformOperater;
        _authorizationOperater = authorizationOperater;
        var dbOptions = databaseOptions.Value;
        _db = databaseServiceFactory.Create(dbOptions.DatabaseType, dbOptions.ConnectionString);
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _configManager = configManager;
        _logger = logger;
        _authService = authService;
    }
    
    /// <summary>
    /// GET /api/ad-platform/platforms - 获取可用广告平台列表
    /// </summary>
    [HttpGet("platforms")]
    public async Task<object> GetPlatforms()
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        // 从数据库查询已配置的平台（启用的）
        var platforms = await _db.QueryAsync<Entities.AdPlatform>(
            "SELECT * FROM AdPlatforms WHERE IsEnabled = 1 ORDER BY Id",
            null);
        
        // 获取代码中已注册的平台类型
        var registeredTypes = AdPlatformManager.GetAvailablePlatformTypes().ToHashSet();
        
        // 合并数据库中的平台信息和代码中的平台类型
        var result = platforms.Select(p => new
        {
            id = p.Id,
            platformType = p.PlatformType,
            platformName = p.PlatformName,
            description = p.Description,
            isEnabled = p.IsEnabled,
            isSupported = registeredTypes.Contains(p.PlatformType)
        }).ToList();
        
        // 如果数据库中没有某些已注册的平台，添加它们（用于初始化场景）
        foreach (var platformType in registeredTypes)
        {
            if (!result.Any(p => p.platformType == platformType))
            {
                // 尝试从代码中获取平台服务以获取显示名称
                try
                {
                    var platformService = _platformManager.Create(platformType);
                    var displayName = platformType switch
                    {
                        "ByteDanceAds" => "巨量引擎",
                        _ => platformType
                    };
                    
                    result.Add(new
                    {
                        id = 0,
                        platformType = platformType,
                        platformName = displayName,
                        description = (string?)$"通过代码注册的平台：{platformType}",
                        isEnabled = true,
                        isSupported = true
                    });
                }
                catch
                {
                    // 如果创建服务失败，跳过
                }
            }
        }
        
        return new
        {
            data = result,
            total = result.Count
        };
    }
    
    /// <summary>
    /// POST /api/ad-platform/connect - 获取授权URL并启动OAuth流程
    /// </summary>
    [HttpPost("connect")]
    public async Task<object> Connect([FromBody] ConnectPlatformRequest request, EmbedIO.IHttpContext? httpContext = null)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        // 验证平台类型是否支持
        var registeredTypes = AdPlatformManager.GetAvailablePlatformTypes();
        if (!registeredTypes.Contains(request.PlatformType))
        {
            throw new ArgumentException($"不支持的广告平台类型: {request.PlatformType}");
        }
        
        // 创建平台服务实例
        var platformService = _platformManager.Create(request.PlatformType);
        
        // 自动生成回调地址（所有平台统一使用）
        // 注意：回调地址不应包含查询参数，platformType 和 tenantId 通过 state 参数传递
        var baseUrl = GetBaseUrl(httpContext);
        
        var redirectUri = request.RedirectUri ?? $"{baseUrl}/api/ad-platform/callback";
        
        // 生成 state 参数（用于防CSRF攻击和关联用户）
        // 将租户ID也编码到state中，确保回调时能获取到
        var state = request.State ?? GenerateState(_currentUser.AccountId.Value, request.PlatformType, _currentTenant.TenantId);
        
        // 获取授权URL（这里会触发配置校验，确保 AppId 和 AppSecret 已配置）
        var authorizationUrl = await platformService.GetAuthorizationUrlAsync(
            redirectUri,
            state,
            request.Scope);
        
        _logger.LogInformation("生成授权URL: PlatformType={PlatformType}, AccountId={AccountId}, RedirectUri={RedirectUri}", 
            request.PlatformType, _currentUser.AccountId.Value, redirectUri);
        
        return new
        {
            authorizationUrl = authorizationUrl,
            state = state,
            redirectUri = redirectUri
        };
    }
    
    /// <summary>
    /// GET /api/ad-platform/callback - 处理OAuth回调
    /// </summary>
    [HttpGet("callback")]
    public async Task Callback([FromQuery] string platformType, [FromQuery] string? code, [FromQuery] string? auth_code, [FromQuery] string? state, [FromQuery] string? error, [FromQuery] string? tenantId, EmbedIO.IHttpContext httpContext)
    {
        // 调试：记录所有查询参数
        var queryString = httpContext.Request.QueryString?.ToString() ?? "";
        _logger.LogInformation("OAuth回调 - 查询字符串: {QueryString}", queryString);
        
        // 尝试从查询字符串中直接读取 tenantId（如果 FromQuery 绑定失败）
        if (string.IsNullOrEmpty(tenantId))
        {
            tenantId = httpContext.Request.QueryString?["tenantId"];
            _logger.LogInformation("从查询字符串直接读取 tenantId: {TenantId}", tenantId ?? "null");
        }
        else
        {
            _logger.LogInformation("从 FromQuery 参数获取 tenantId: {TenantId}", tenantId);
        }
        
        // 构建前端回调URL
        var baseUrl = GetBaseUrl(httpContext);
        var frontendUrl = $"{baseUrl}/ad-account-connect"; // 前端路由路径
        
        // 生成统一的错误页面HTML（支持新窗口场景）
        Func<string, string, string> GenerateErrorHtml = (errorCode, errorMessage) => $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>授权失败</title>
    <script>
        // 检查是否在新窗口中打开
        if (window.opener) {{
            // 在新窗口中打开，发送错误消息给父窗口并关闭
            try {{
                window.opener.postMessage({{
                    type: 'oauth_callback',
                    success: false,
                    error: '{errorCode}',
                    message: '{Uri.EscapeDataString(errorMessage)}',
                    platformType: '{Uri.EscapeDataString(platformType ?? "")}'
                }}, window.location.origin);
                
                // 延迟关闭，确保消息已发送
                setTimeout(function() {{
                    window.close();
                }}, 500);
            }} catch (e) {{
                console.error('发送消息失败:', e);
                // 如果发送消息失败，尝试直接跳转
                window.location.href = '{frontendUrl}?error={errorCode}&platformType={Uri.EscapeDataString(platformType ?? "")}';
            }}
        }} else {{
            // 不是在 new window 中打开，使用原有逻辑跳转
            window.location.href = '{frontendUrl}?error={errorCode}&platformType={Uri.EscapeDataString(platformType ?? "")}';
        }}
    </script>
</head>
<body>
    <div style=""text-align: center; padding: 50px;"">
        <h2>授权失败</h2>
        <p>{Uri.EscapeDataString(errorMessage)}</p>
        <p id=""status"">正在处理...</p>
    </div>
</body>
</html>";

        // 检查是否有错误
        if (!string.IsNullOrEmpty(error))
        {
            _logger.LogWarning("OAuth回调返回错误: PlatformType={PlatformType}, Error={Error}, State={State}", 
                platformType, error, state);
            
            var errorHtml = GenerateErrorHtml(error, $"错误信息: {error}");
            
            httpContext.Response.ContentType = "text/html; charset=utf-8";
            await httpContext.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(errorHtml), 0, Encoding.UTF8.GetByteCount(errorHtml));
            await httpContext.Response.OutputStream.FlushAsync();
            return;
        }
        
        // 支持标准的code参数和巨量引擎的auth_code参数
        var authorizationCode = code ?? auth_code;
        if (string.IsNullOrEmpty(authorizationCode))
        {
            var errorHtml = GenerateErrorHtml("missing_code", "缺少授权码");
            
            httpContext.Response.ContentType = "text/html; charset=utf-8";
            await httpContext.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(errorHtml), 0, Encoding.UTF8.GetByteCount(errorHtml));
            await httpContext.Response.OutputStream.FlushAsync();
            return;
        }
        
        // 注意：OAuth回调时，用户可能还没有session，需要从state中恢复用户信息
        // state参数格式：accountId_platformType_tenantId_timestamp（新格式）
        // 或：accountId_platformType_timestamp（旧格式，兼容）
        
        try
        {
            // 从state参数中解析用户ID、平台类型和租户ID
            // 新格式：accountId_platformType_tenantId_timestamp
            // 旧格式：accountId_platformType_timestamp（兼容）
            int? accountIdFromState = null;
            string? platformTypeFromState = null;
            Guid? tenantIdFromState = null;
            
            if (!string.IsNullOrEmpty(state))
            {
                var stateParts = state.Split('_');
                if (stateParts.Length >= 1 && int.TryParse(stateParts[0], out var parsedAccountId))
                {
                    accountIdFromState = parsedAccountId;
                }
                
                // 从state中解析platformType（在索引1的位置）
                if (stateParts.Length >= 2)
                {
                    platformTypeFromState = stateParts[1];
                    _logger.LogInformation("从state参数解析平台类型: PlatformType={PlatformType}", platformTypeFromState);
                }
                
                // 新格式有4部分，旧格式有3部分
                if (stateParts.Length >= 4)
                {
                    // 新格式：accountId_platformType_tenantId_timestamp
                    if (Guid.TryParse(stateParts[2], out var parsedTenantId))
                    {
                        tenantIdFromState = parsedTenantId;
                        _logger.LogInformation("从state参数解析租户ID: TenantId={TenantId}", tenantIdFromState);
                    }
                }
            }
            
            // 如果查询参数中没有platformType，从state中解析（符合OAuth 2.0规范，回调URI不应包含查询参数）
            if (string.IsNullOrEmpty(platformType) && !string.IsNullOrEmpty(platformTypeFromState))
            {
                platformType = platformTypeFromState;
                _logger.LogInformation("从state参数获取平台类型: PlatformType={PlatformType}", platformType);
            }
            
            // 验证平台类型是否存在
            if (string.IsNullOrEmpty(platformType))
            {
                var errorHtml = GenerateErrorHtml("missing_platform_type", "缺少平台类型");
                
                httpContext.Response.ContentType = "text/html; charset=utf-8";
                await httpContext.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(errorHtml), 0, Encoding.UTF8.GetByteCount(errorHtml));
                await httpContext.Response.OutputStream.FlushAsync();
                return;
            }
            
            // 验证平台类型是否支持
            var registeredTypes = AdPlatformManager.GetAvailablePlatformTypes();
            if (!registeredTypes.Contains(platformType))
            {
                var errorHtml = GenerateErrorHtml("unsupported_platform", $"不支持的平台类型: {platformType}");
                
                httpContext.Response.ContentType = "text/html; charset=utf-8";
                await httpContext.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(errorHtml), 0, Encoding.UTF8.GetByteCount(errorHtml));
                await httpContext.Response.OutputStream.FlushAsync();
                return;
            }
            
            // 如果无法从state中解析用户ID，尝试使用当前登录用户（兼容性处理）
            int accountId;
            if (accountIdFromState.HasValue)
            {
                accountId = accountIdFromState.Value;
                _logger.LogInformation("从state参数解析用户ID: AccountId={AccountId}, State={State}", accountId, state);
            }
            else if (_currentUser.IsSet && _currentUser.AccountId.HasValue)
            {
                accountId = _currentUser.AccountId.Value;
                _logger.LogInformation("使用当前登录用户ID: AccountId={AccountId}", accountId);
            }
            else
            {
                var errorHtml = GenerateErrorHtml("invalid_state", "无法从回调参数中识别用户信息，请重新授权");
                
                httpContext.Response.ContentType = "text/html; charset=utf-8";
                await httpContext.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(errorHtml), 0, Encoding.UTF8.GetByteCount(errorHtml));
                await httpContext.Response.OutputStream.FlushAsync();
                return;
            }
            
            // 创建平台服务实例
            var platformService = _platformManager.Create(platformType);
            
            // 自动生成回调地址（必须与授权时使用的一致，不包含查询参数）
            var redirectUri = $"{baseUrl}/api/ad-platform/callback";
            
            // 交换授权码获取Token（使用解析出的授权码，支持code和auth_code）
            var auth = await platformService.ExchangeAuthorizationCodeAsync(authorizationCode, redirectUri);
            
            // 获取租户ID（优先使用从state参数中解析的租户ID，其次使用URL参数，最后使用当前租户上下文）
            Guid? tenantIdGuid = null;
            if (tenantIdFromState.HasValue)
            {
                tenantIdGuid = tenantIdFromState.Value;
                _logger.LogInformation("使用从state参数解析的租户ID: TenantId={TenantId}", tenantIdGuid);
            }
            else if (!string.IsNullOrEmpty(tenantId) && Guid.TryParse(tenantId, out var parsedTenantId))
            {
                tenantIdGuid = parsedTenantId;
                _logger.LogInformation("从URL参数解析租户ID: TenantId={TenantId}", tenantIdGuid);
            }
            else if (_currentTenant.TenantId.HasValue)
            {
                tenantIdGuid = _currentTenant.TenantId;
                _logger.LogInformation("使用当前租户上下文: TenantId={TenantId}", tenantIdGuid);
            }
            else
            {
                _logger.LogWarning("无法获取租户ID，AdAccount将创建为无租户记录");
            }
            
            // 根据 PlatformType 查找或创建平台记录（确保外键约束满足）
            int? platformId = null;
            Entities.AdPlatform? platform = null;
            try
            {
                platform = await _db.QueryFirstOrDefaultAsync<Entities.AdPlatform>(
                    "SELECT * FROM AdPlatforms WHERE PlatformType = @PlatformType",
                    new { PlatformType = platformType });
                if (platform != null)
                {
                    platformId = platform.Id;
                }
                else
                {
                    // 如果平台不存在，尝试创建平台记录
                    _logger.LogInformation("平台不存在，尝试创建: PlatformType={PlatformType}", platformType);
                    var displayName = platformType switch
                    {
                        "ByteDanceAds" => "巨量引擎",
                        _ => platformType
                    };
                    
                    var newPlatform = new Entities.AdPlatform
                    {
                        PlatformType = platformType,
                        PlatformName = displayName,
                        Description = $"通过OAuth回调自动创建的平台：{platformType}",
                        IsEnabled = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    
                    await _adPlatformOperater.InsertAsync(newPlatform);
                    platformId = newPlatform.Id;
                    
                    // 再次查询确认平台记录已创建（确保外键约束满足）
                    platform = await _db.QueryFirstOrDefaultAsync<Entities.AdPlatform>(
                        "SELECT * FROM AdPlatforms WHERE PlatformType = @PlatformType",
                        new { PlatformType = platformType });
                    
                    if (platform == null)
                    {
                        throw new InvalidOperationException($"创建平台记录后无法查询到: {platformType}");
                    }
                    
                    _logger.LogInformation("成功创建平台记录: PlatformType={PlatformType}, PlatformId={PlatformId}", 
                        platformType, platformId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "查找或创建平台ID失败: PlatformType={PlatformType}", platformType);
                throw new InvalidOperationException($"无法创建或查找平台记录: {platformType}", ex);
            }
            
            // 最终验证：确保 PlatformType 存在于 AdPlatforms 表中（满足外键约束）
            if (platform == null)
            {
                throw new InvalidOperationException($"平台记录不存在，无法创建广告账户: {platformType}");
            }
            
            // 验证 accountId 是否存在（确保外键约束满足）
            int? validCreatedBy = null;
            try
            {
                var account = await _db.QueryFirstOrDefaultAsync<Entities.Account>(
                    "SELECT * FROM Accounts WHERE Id = @Id",
                    new { Id = accountId });
                if (account != null)
                {
                    validCreatedBy = accountId;
                }
                else
                {
                    _logger.LogWarning("AccountId 不存在于 Accounts 表中: AccountId={AccountId}", accountId);
                    // 如果 accountId 不存在，CreatedBy 设置为 NULL（外键约束允许 NULL）
                    // 但这样会丢失创建者信息，记录警告
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "验证 AccountId 失败: AccountId={AccountId}", accountId);
                // 验证失败，继续执行，CreatedBy 为 NULL
            }
            
            // 获取所有已授权的账户列表（使用oauth2/advertiser/get接口）
            _logger.LogInformation("开始获取已授权账户列表");
            var authorizedAccounts = await platformService.GetAccountsAsync(auth);
            _logger.LogInformation("获取到 {Count} 个已授权账户", authorizedAccounts.Count);
            
            if (authorizedAccounts.Count == 0)
            {
                _logger.LogWarning("未获取到任何已授权账户，可能授权失败或账户已被撤销");
                var errorHtml = GenerateErrorHtml("no_accounts", "未获取到任何已授权账户，请检查授权是否成功");
                
                httpContext.Response.ContentType = "text/html; charset=utf-8";
                await httpContext.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(errorHtml), 0, Encoding.UTF8.GetByteCount(errorHtml));
                await httpContext.Response.OutputStream.FlushAsync();
                return;
            }
            
            // 创建或更新授权记录
            // 检查是否已存在相同的授权（基于 AccessToken 或 PlatformType + TenantId + AuthorizedBy）
            Entities.AdPlatformAuthorization? authorization = null;
            var existingAuthorization = await _db.QueryFirstOrDefaultAsync<Entities.AdPlatformAuthorization>(
                @"SELECT * FROM AdPlatformAuthorizations 
                  WHERE PlatformType = @PlatformType 
                    AND AccessToken = @AccessToken
                    AND (@TenantId IS NULL OR TenantId = @TenantId)",
                new 
                { 
                    PlatformType = platformType,
                    AccessToken = auth.AccessToken,
                    TenantId = tenantIdGuid
                });
            
            if (existingAuthorization != null)
            {
                // 更新现有授权
                existingAuthorization.AccessToken = auth.AccessToken ?? "";
                existingAuthorization.RefreshToken = auth.RefreshToken;
                existingAuthorization.TokenExpiresAt = auth.TokenExpiresAt;
                existingAuthorization.AppId = auth.AppId;
                existingAuthorization.AppSecret = auth.AppSecret;
                existingAuthorization.Scopes = auth.Scopes != null ? System.Text.Json.JsonSerializer.Serialize(auth.Scopes) : null;
                existingAuthorization.Status = "Active";
                existingAuthorization.LastRefreshedAt = DateTime.UtcNow;
                existingAuthorization.UpdatedAt = DateTime.UtcNow;
                
                await _authorizationOperater.UpdateAsync(existingAuthorization);
                authorization = existingAuthorization;
                
                _logger.LogInformation("更新授权记录: Id={Id}, PlatformType={PlatformType}", 
                    authorization.Id, platformType);
            }
            else
            {
                // 创建新授权记录
                authorization = new Entities.AdPlatformAuthorization
                {
                    TenantId = tenantIdGuid,
                    PlatformType = platformType,
                    AccessToken = auth.AccessToken ?? "",
                    RefreshToken = auth.RefreshToken,
                    TokenExpiresAt = auth.TokenExpiresAt,
                    AppId = auth.AppId ?? "",
                    AppSecret = auth.AppSecret,
                    Scopes = auth.Scopes != null ? System.Text.Json.JsonSerializer.Serialize(auth.Scopes) : null,
                    Status = "Active",
                    AuthorizedBy = validCreatedBy,
                    AuthorizedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                
                await _authorizationOperater.InsertAsync(authorization);
                
                // 获取插入后的自增ID（如果ID仍为0，说明需要从数据库获取）
                if (authorization.Id == 0)
                {
                    var insertedId = await _db.ExecuteScalarAsync<long>("SELECT last_insert_rowid()");
                    authorization.Id = (int)insertedId;
                    _logger.LogInformation("从数据库获取插入的授权记录ID: {Id}", authorization.Id);
                }
                
                _logger.LogInformation("创建授权记录: Id={Id}, PlatformType={PlatformType}", 
                    authorization.Id, platformType);
            }
            
            // 确保授权记录已创建并且有有效的ID
            if (authorization == null || authorization.Id == 0)
            {
                _logger.LogError("授权记录创建失败，无法继续处理账户: Authorization={Authorization}, Id={Id}", 
                    authorization != null ? "存在" : "null", authorization?.Id ?? 0);
                throw new InvalidOperationException("授权记录创建失败，请重试");
            }
            
            // 先处理工作台：查找工作台账户并创建/更新工作台记录
            var workspaceAccount = authorizedAccounts.FirstOrDefault(a => 
                a.IsAuthorized && 
                (a.AccountRole == "CUSTOMER_ADMIN" || 
                 a.AccountRole == "CUSTOMER_OPERATOR" ||
                 a.AccountRole == "PLATFORM_ROLE_ENTERPRISE_BP_ADMIN" ||
                 a.AccountRole == "PLATFORM_ROLE_ENTERPRISE_BP_OPERATOR"));
            
            int? customerCenterId = null;
            if (workspaceAccount != null && !string.IsNullOrEmpty(workspaceAccount.CustomerCenterAccountId))
            {
                // 创建或更新工作台记录
                var existingWorkspace = await _db.QueryFirstOrDefaultAsync<Entities.CustomerCenter>(
                    @"SELECT * FROM CustomerCenters 
                      WHERE PlatformType = @PlatformType 
                        AND CcAccountId = @CcAccountId
                        AND (@TenantId IS NULL OR TenantId = @TenantId)",
                    new 
                    { 
                        PlatformType = platformType,
                        CcAccountId = workspaceAccount.CustomerCenterAccountId,
                        TenantId = tenantIdGuid
                    });
                
                if (existingWorkspace != null)
                {
                    // 更新现有工作台
                    existingWorkspace.WorkspaceName = workspaceAccount.AccountName;
                    existingWorkspace.AuthorizationId = authorization.Id;
                    existingWorkspace.Status = "Active";
                    existingWorkspace.UpdatedAt = DateTime.UtcNow;
                    await _db.ExecuteAsync(
                        @"UPDATE CustomerCenters 
                          SET WorkspaceName = @WorkspaceName, 
                              AuthorizationId = @AuthorizationId,
                              Status = @Status,
                              UpdatedAt = @UpdatedAt
                          WHERE Id = @Id",
                        new
                        {
                            WorkspaceName = existingWorkspace.WorkspaceName,
                            AuthorizationId = existingWorkspace.AuthorizationId,
                            Status = existingWorkspace.Status,
                            UpdatedAt = existingWorkspace.UpdatedAt,
                            Id = existingWorkspace.Id
                        });
                    customerCenterId = existingWorkspace.Id;
                    _logger.LogInformation("更新工作台: Id={Id}, CcAccountId={CcAccountId}, Name={Name}", 
                        existingWorkspace.Id, workspaceAccount.CustomerCenterAccountId, workspaceAccount.AccountName);
                }
                else
                {
                    // 创建新工作台
                    await _db.ExecuteAsync(
                        @"INSERT INTO CustomerCenters 
                          (TenantId, PlatformType, CcAccountId, WorkspaceName, AuthorizationId, Status, CreatedBy, CreatedAt)
                          VALUES 
                          (@TenantId, @PlatformType, @CcAccountId, @WorkspaceName, @AuthorizationId, @Status, @CreatedBy, @CreatedAt)",
                        new
                        {
                            TenantId = tenantIdGuid,
                            PlatformType = platformType,
                            CcAccountId = workspaceAccount.CustomerCenterAccountId,
                            WorkspaceName = workspaceAccount.AccountName,
                            AuthorizationId = authorization.Id,
                            Status = "Active",
                            CreatedBy = validCreatedBy,
                            CreatedAt = DateTime.UtcNow
                        });
                    
                    // 获取插入的ID
                    var insertedWorkspace = await _db.QueryFirstOrDefaultAsync<Entities.CustomerCenter>(
                        @"SELECT * FROM CustomerCenters 
                          WHERE PlatformType = @PlatformType 
                            AND CcAccountId = @CcAccountId
                            AND (@TenantId IS NULL OR TenantId = @TenantId)",
                        new 
                        { 
                            PlatformType = platformType,
                            CcAccountId = workspaceAccount.CustomerCenterAccountId,
                            TenantId = tenantIdGuid
                        });
                    customerCenterId = insertedWorkspace?.Id;
                    
                    _logger.LogInformation("创建工作台: Id={Id}, CcAccountId={CcAccountId}, Name={Name}", 
                        customerCenterId, workspaceAccount.CustomerCenterAccountId, workspaceAccount.AccountName);
                }
            }
            
            // 为每个已授权账户创建或更新记录
            var createdCount = 0;
            var updatedCount = 0;
            var accountIds = new List<int>();
            
            foreach (var accountInfo in authorizedAccounts)
            {
                try
                {
                    // 检查是否已存在该账户
                    var existingAccount = await _db.QueryFirstOrDefaultAsync<Entities.AdAccount>(
                        @"SELECT * FROM AdAccounts 
                          WHERE PlatformType = @PlatformType 
                            AND PlatformAccountId = @PlatformAccountId
                            AND (@TenantId IS NULL OR TenantId = @TenantId)",
                        new 
                        { 
                            PlatformType = platformType,
                            PlatformAccountId = accountInfo.AccountId,
                            TenantId = tenantIdGuid
                        });
                    
                    if (existingAccount != null)
                    {
                        // 记录更新前的 AuthorizationId
                        var oldAuthorizationId = existingAccount.AuthorizationId;
                        
                        // 确保租户ID一致（如果查询到的记录租户ID为NULL，需要更新）
                        if (existingAccount.TenantId != tenantIdGuid)
                        {
                            _logger.LogWarning("发现账户租户ID不匹配，将更新: AccountId={AccountId}, OldTenantId={OldTenantId}, NewTenantId={NewTenantId}", 
                                existingAccount.Id, existingAccount.TenantId, tenantIdGuid);
                            existingAccount.TenantId = tenantIdGuid;
                        }
                        
                        // 更新现有账户
                        existingAccount.AuthorizationId = authorization.Id; // 关联到授权记录
                        existingAccount.AccountName = accountInfo.AccountName; // 更新真实名称
                        existingAccount.AccountEmail = accountInfo.AccountEmail;
                        existingAccount.Currency = accountInfo.Currency;
                        existingAccount.Timezone = accountInfo.Timezone;
                        existingAccount.Status = accountInfo.Status;
                        // 更新账户信息字段
                        existingAccount.AdvertiserId = accountInfo.AdvertiserId;
                        existingAccount.CustomerCenterAccountId = accountInfo.CustomerCenterAccountId;
                        existingAccount.AccountRole = accountInfo.AccountRole;
                        existingAccount.AccountType = accountInfo.AccountType;
                        existingAccount.AccountStringId = accountInfo.AccountStringId;
                        // 如果是工作台账户或属于工作台的账户，关联到工作台
                        if (!string.IsNullOrEmpty(accountInfo.CustomerCenterAccountId) && customerCenterId.HasValue)
                        {
                            existingAccount.CustomerCenterId = customerCenterId;
                        }
                        existingAccount.UpdatedAt = DateTime.UtcNow;
                        
                        // 保留旧字段用于向后兼容（但标记为已废弃）
                        existingAccount.AccessToken = auth.AccessToken;
                        existingAccount.RefreshToken = auth.RefreshToken;
                        existingAccount.TokenExpiresAt = auth.TokenExpiresAt;
                        existingAccount.AppId = auth.AppId;
                        
                        // 使用直接 SQL 更新以确保 AuthorizationId 被正确更新（避免租户隔离导致的问题）
                        await _db.ExecuteAsync(
                            @"UPDATE AdAccounts 
                              SET AuthorizationId = @AuthorizationId,
                                  TenantId = @TenantId,
                                  AccountName = @AccountName,
                                  AccountEmail = @AccountEmail,
                                  Currency = @Currency,
                                  Timezone = @Timezone,
                                  Status = @Status,
                                  AdvertiserId = @AdvertiserId,
                                  CustomerCenterAccountId = @CustomerCenterAccountId,
                                  AccountRole = @AccountRole,
                                  AccountType = @AccountType,
                                  AccountStringId = @AccountStringId,
                                  CustomerCenterId = @CustomerCenterId,
                                  AccessToken = @AccessToken,
                                  RefreshToken = @RefreshToken,
                                  TokenExpiresAt = @TokenExpiresAt,
                                  AppId = @AppId,
                                  UpdatedAt = @UpdatedAt
                              WHERE Id = @Id",
                            new
                            {
                                Id = existingAccount.Id,
                                AuthorizationId = authorization.Id,
                                TenantId = tenantIdGuid,
                                AccountName = existingAccount.AccountName,
                                AccountEmail = existingAccount.AccountEmail,
                                Currency = existingAccount.Currency,
                                Timezone = existingAccount.Timezone,
                                Status = existingAccount.Status,
                                AdvertiserId = existingAccount.AdvertiserId,
                                CustomerCenterAccountId = existingAccount.CustomerCenterAccountId,
                                AccountRole = existingAccount.AccountRole,
                                AccountType = existingAccount.AccountType,
                                AccountStringId = existingAccount.AccountStringId,
                                CustomerCenterId = existingAccount.CustomerCenterId,
                                AccessToken = existingAccount.AccessToken,
                                RefreshToken = existingAccount.RefreshToken,
                                TokenExpiresAt = existingAccount.TokenExpiresAt,
                                AppId = existingAccount.AppId,
                                UpdatedAt = existingAccount.UpdatedAt
                            });
                        
                        accountIds.Add(existingAccount.Id);
                        updatedCount++;
                        
                        _logger.LogInformation("更新广告账户: Id={Id}, PlatformAccountId={PlatformAccountId}, Name={Name}, AuthorizationId: {OldAuthId} -> {NewAuthId}", 
                            existingAccount.Id, accountInfo.AccountId, accountInfo.AccountName, oldAuthorizationId, authorization.Id);
                    }
                    else
                    {
                        // 创建新账户
                        var newAccount = new Entities.AdAccount
                        {
                            TenantId = tenantIdGuid,
                            PlatformType = platformType,
                            PlatformId = platformId, // 兼容旧数据库结构
                            PlatformAccountId = accountInfo.AccountId,
                            AccountName = accountInfo.AccountName, // 使用真实名称
                            AccountEmail = accountInfo.AccountEmail,
                            Currency = accountInfo.Currency,
                            Timezone = accountInfo.Timezone,
                            AuthorizationId = authorization.Id, // 关联到授权记录
                            Status = accountInfo.Status,
                            // 保存账户信息字段
                            AdvertiserId = accountInfo.AdvertiserId,
                            CustomerCenterAccountId = accountInfo.CustomerCenterAccountId,
                            AccountRole = accountInfo.AccountRole,
                            AccountType = accountInfo.AccountType,
                            AccountStringId = accountInfo.AccountStringId,
                            // 如果是工作台账户或属于工作台的账户，关联到工作台
                            CustomerCenterId = (!string.IsNullOrEmpty(accountInfo.CustomerCenterAccountId) && customerCenterId.HasValue) 
                                ? customerCenterId 
                                : null,
                            CreatedBy = validCreatedBy,
                            CreatedAt = DateTime.UtcNow,
                            // 保留旧字段用于向后兼容（但标记为已废弃）
                            AccessToken = auth.AccessToken,
                            RefreshToken = auth.RefreshToken,
                            TokenExpiresAt = auth.TokenExpiresAt,
                            AppId = auth.AppId
                        };
                        
                        await _adAccountOperater.InsertAsync(newAccount);
                        accountIds.Add(newAccount.Id);
                        createdCount++;
                        
                        _logger.LogInformation("创建广告账户: Id={Id}, PlatformAccountId={PlatformAccountId}, Name={Name}, AuthorizationId={AuthorizationId}", 
                            newAccount.Id, accountInfo.AccountId, accountInfo.AccountName, authorization.Id);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "处理账户失败: PlatformAccountId={PlatformAccountId}, Name={Name}", 
                        accountInfo.AccountId, accountInfo.AccountName);
                    // 继续处理其他账户，不中断整个流程
                }
            }
            
            // 生成成功消息
            string message;
            int adAccountId;
            if (authorizedAccounts.Count == 1)
            {
                adAccountId = accountIds.FirstOrDefault();
                message = createdCount > 0 ? "广告账户授权成功" : "广告账户授权更新成功";
            }
            else
            {
                adAccountId = accountIds.FirstOrDefault(); // 返回第一个账户ID（用于前端跳转）
                message = $"成功处理 {authorizedAccounts.Count} 个已授权账户（创建 {createdCount} 个，更新 {updatedCount} 个）";
            }
            
            _logger.LogInformation("授权处理完成: {Message}, 账户数量={Count}", message, authorizedAccounts.Count);
            
            // 返回成功页面
            // 如果是在新窗口中打开，则发送消息给父窗口并关闭窗口
            // 否则跳转到前端页面
            var successHtml = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>授权成功</title>
    <script>
        // 检查是否在新窗口中打开（有 window.opener 说明是从父窗口打开的）
        if (window.opener) {{
            // 在新窗口中打开，发送消息给父窗口并关闭
            try {{
                    window.opener.postMessage({{
                    type: 'oauth_callback',
                    success: true,
                    platformType: '{Uri.EscapeDataString(platformType)}',
                    adAccountId: {adAccountId},
                    accountCount: {authorizedAccounts.Count},
                    accountIds: [{string.Join(", ", accountIds)}]
                }}, window.location.origin);
                
                // 延迟关闭，确保消息已发送
                setTimeout(function() {{
                    window.close();
                }}, 500);
            }} catch (e) {{
                console.error('发送消息失败:', e);
                // 如果发送消息失败，尝试直接跳转
                window.location.href = '{frontendUrl}?success=true&platformType={Uri.EscapeDataString(platformType)}&adAccountId={adAccountId}&accountCount={authorizedAccounts.Count}';
            }}
        }} else {{
            // 不是在 new window 中打开，使用原有逻辑跳转
            window.location.href = '{frontendUrl}?success=true&platformType={Uri.EscapeDataString(platformType)}&adAccountId={adAccountId}&accountCount={authorizedAccounts.Count}';
        }}
    </script>
</head>
<body>
    <div style=""text-align: center; padding: 50px;"">
        <h2 style=""color: green;"">✓ 授权成功</h2>
        <p>{message}</p>
        <p id=""status"">正在处理...</p>
    </div>
</body>
</html>";
            
            httpContext.Response.ContentType = "text/html; charset=utf-8";
            await httpContext.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(successHtml), 0, Encoding.UTF8.GetByteCount(successHtml));
            await httpContext.Response.OutputStream.FlushAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理OAuth回调时发生错误: PlatformType={PlatformType}, Error={Error}, InnerException={InnerException}", 
                platformType, ex.Message, ex.InnerException?.Message);
            
            // 提取更友好的错误信息
            string errorCode = "server_error";
            string errorMessage = ex.Message;
            string errorDetails = "";
            
            // 检查是否是 HttpRequestException（来自 Google API 调用）
            if (ex is HttpRequestException httpEx)
            {
                errorCode = "api_error";
                errorMessage = httpEx.Message;
                
                // 如果是 invalid_client 错误，提供更详细的提示
                if (errorMessage.Contains("invalid_client") || errorMessage.Contains("Unauthorized"))
                {
                    errorCode = "invalid_client";
                    errorDetails = @"
                    <div style=""margin-top: 20px; padding: 15px; background-color: #fff3cd; border: 1px solid #ffc107; border-radius: 5px;"">
                        <h3 style=""margin-top: 0; color: #856404;"">配置检查清单：</h3>
                        <ol style=""text-align: left; max-width: 600px; margin: 0 auto;"">
                            <li>检查系统配置中的 <strong>AdPlatform.Google.ClientId</strong> 是否正确</li>
                            <li>检查系统配置中的 <strong>AdPlatform.Google.ClientSecret</strong> 是否正确</li>
                            <li>确认 ClientId 和 ClientSecret 与 Google Cloud Console 中配置的完全一致</li>
                            <li>确认在 Google Cloud Console 中已添加重定向 URI：<br>
                                <code style=""background: #f5f5f5; padding: 2px 6px; border-radius: 3px;"">https://fuyaoxingkong.com/api/ad-platform/callback</code>
                            </li>
                            <li>确认 OAuth 客户端在 Google Cloud Console 中已启用</li>
                        </ol>
                    </div>";
                }
            }
            else if (ex is InvalidOperationException)
            {
                errorCode = "config_error";
            }
            
            var errorHtml = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>授权失败</title>
    <script>
        // 检查是否在新窗口中打开
        if (window.opener) {{
            // 在新窗口中打开，发送错误消息给父窗口并关闭
            try {{
                window.opener.postMessage({{
                    type: 'oauth_callback',
                    success: false,
                    error: '{Uri.EscapeDataString(errorCode)}',
                    message: '{Uri.EscapeDataString(errorMessage)}',
                    platformType: '{Uri.EscapeDataString(platformType ?? "")}'
                }}, window.location.origin);
                
                // 延迟关闭，确保消息已发送
                setTimeout(function() {{
                    window.close();
                }}, 500);
            }} catch (e) {{
                console.error('发送消息失败:', e);
                // 如果发送消息失败，尝试直接跳转
                window.location.href = '{frontendUrl}?error={Uri.EscapeDataString(errorCode)}&platformType={Uri.EscapeDataString(platformType ?? "")}';
            }}
        }} else {{
            // 不是在 new window 中打开，使用原有逻辑跳转
            window.location.href = '{frontendUrl}?error={Uri.EscapeDataString(errorCode)}&platformType={Uri.EscapeDataString(platformType ?? "")}';
        }}
    </script>
</head>
<body>
    <div style=""text-align: center; padding: 50px; max-width: 800px; margin: 0 auto;"">
        <h2 style=""color: #dc3545;"">授权失败</h2>
        <div style=""margin: 20px 0; padding: 15px; background-color: #f8d7da; border: 1px solid #f5c6cb; border-radius: 5px;"">
            <p style=""margin: 0; color: #721c24; font-weight: bold;"">{Uri.EscapeDataString(errorMessage)}</p>
        </div>
        {errorDetails}
        <p id=""status"" style=""margin-top: 20px; color: #6c757d;"">正在处理...</p>
    </div>
</body>
</html>";
            
            httpContext.Response.ContentType = "text/html; charset=utf-8";
            await httpContext.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(errorHtml), 0, Encoding.UTF8.GetByteCount(errorHtml));
            await httpContext.Response.OutputStream.FlushAsync();
        }
    }
    
    /// <summary>
    /// 从广告账户获取授权信息（从授权表获取）
    /// </summary>
    private async Task<AdPlatformAuth> GetAuthFromAccountAsync(Entities.AdAccount account)
    {
        return await _authService.GetAuthFromAccountAsync(account);
    }
    
    /// <summary>
    /// 获取基础URL（用于构建回调地址）
    /// </summary>
    private string GetBaseUrl(EmbedIO.IHttpContext? httpContext)
    {
        if (httpContext != null)
        {
            // 从请求中获取
            var scheme = httpContext.Request.IsSecureConnection ? "https" : "http";
            var host = httpContext.Request.Headers["Host"] ?? httpContext.Request.LocalEndPoint?.ToString() ?? "localhost:9696";
            return $"{scheme}://{host}";
        }
        
        // 如果无法从请求获取，返回默认值（从配置中读取）
        // TODO: 从配置中读取服务器地址
        return "http://localhost:9696";
    }
    
    /// <summary>
    /// 生成 state 参数（用于防CSRF攻击）
    /// 格式：accountId_platformType_tenantId_timestamp
    /// </summary>
    private string GenerateState(int accountId, string platformType, Guid? tenantId = null)
    {
        // 生成一个包含账户ID、平台类型、租户ID和时间戳的 state
        // 实际应用中可以使用加密的 state
        var timestamp = DateTime.UtcNow.Ticks;
        var tenantIdStr = tenantId.HasValue ? tenantId.Value.ToString() : "null";
        return $"{accountId}_{platformType}_{tenantIdStr}_{timestamp}";
    }
    
    /// <summary>
    /// POST /api/ad-platform/permissions - 授予权限
    /// </summary>
    [HttpPost("permissions")]
    public async Task<object> GrantPermission([FromBody] GrantPermissionRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        if (!_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        var grantedBy = _currentUser.AccountId.Value;

        // 获取广告账户
        var adAccount = await _adAccountOperater.GetByIdAsync(request.AdAccountId);
        if (adAccount == null)
        {
            throw new ArgumentException("广告账户不存在");
        }

        // 检查是否有权限授予权限（必须是所有者或Admin）
        var hasPermission = await CheckPermissionAsync(request.AdAccountId, "Admin");
        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("无权限授予此广告账户的权限");
        }

        // 检查是否已存在权限记录
        var existingPermission = await _db.QueryFirstOrDefaultAsync<Entities.AdAccountPermission>(
            @"SELECT * FROM AdAccountPermissions 
              WHERE AdAccountId = @AdAccountId 
                AND AccountId = @AccountId",
            new { AdAccountId = request.AdAccountId, AccountId = request.AccountId });

        // 序列化细粒度权限
        string? specificPermissionsJson = null;
        if (request.SpecificPermissions != null && request.SpecificPermissions.Any())
        {
            specificPermissionsJson = System.Text.Json.JsonSerializer.Serialize(request.SpecificPermissions);
        }

        if (existingPermission != null)
        {
            // 更新现有权限
            existingPermission.PermissionType = request.PermissionType;
            existingPermission.SpecificPermissions = specificPermissionsJson;
            existingPermission.GrantedBy = grantedBy;
            existingPermission.GrantedAt = DateTime.UtcNow;
            existingPermission.ExpiresAt = request.ExpiresAt;
            existingPermission.Status = "Active";
            existingPermission.UpdatedAt = DateTime.UtcNow;

            await _db.ExecuteAsync(
                @"UPDATE AdAccountPermissions 
                  SET PermissionType = @PermissionType,
                      SpecificPermissions = @SpecificPermissions,
                      GrantedBy = @GrantedBy,
                      GrantedAt = @GrantedAt,
                      ExpiresAt = @ExpiresAt,
                      Status = @Status,
                      UpdatedAt = @UpdatedAt
                  WHERE Id = @Id",
                new
                {
                    existingPermission.PermissionType,
                    existingPermission.SpecificPermissions,
                    existingPermission.GrantedBy,
                    existingPermission.GrantedAt,
                    existingPermission.ExpiresAt,
                    existingPermission.Status,
                    existingPermission.UpdatedAt,
                    existingPermission.Id
                });
        }
        else
        {
            // 创建新权限
            var permission = new Entities.AdAccountPermission
            {
                TenantId = _currentTenant.TenantId,
                AdAccountId = request.AdAccountId,
                AccountId = request.AccountId,
                PermissionType = request.PermissionType,
                SpecificPermissions = specificPermissionsJson,
                GrantedBy = grantedBy,
                GrantedAt = DateTime.UtcNow,
                ExpiresAt = request.ExpiresAt,
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            };

            await _db.ExecuteAsync(
                @"INSERT INTO AdAccountPermissions 
                  (TenantId, AdAccountId, AccountId, PermissionType, SpecificPermissions, GrantedBy, GrantedAt, ExpiresAt, Status, CreatedAt)
                  VALUES (@TenantId, @AdAccountId, @AccountId, @PermissionType, @SpecificPermissions, @GrantedBy, @GrantedAt, @ExpiresAt, @Status, @CreatedAt)",
                new
                {
                    permission.TenantId,
                    permission.AdAccountId,
                    permission.AccountId,
                    permission.PermissionType,
                    permission.SpecificPermissions,
                    permission.GrantedBy,
                    permission.GrantedAt,
                    permission.ExpiresAt,
                    permission.Status,
                    permission.CreatedAt
                });
        }

        _logger.LogInformation("授予广告账户权限: AdAccountId={AdAccountId}, AccountId={AccountId}, PermissionType={PermissionType}, GrantedBy={GrantedBy}",
            request.AdAccountId, request.AccountId, request.PermissionType, grantedBy);

        return new
        {
            success = true,
            message = "权限授予成功"
        };
    }

    /// <summary>
    /// DELETE /api/ad-platform/permissions/{id} - 撤销权限
    /// </summary>
    [HttpDelete("permissions/{id}")]
    public async Task<object> RevokePermission(int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        // 获取权限记录
        var permission = await _db.QueryFirstOrDefaultAsync<Entities.AdAccountPermission>(
            "SELECT * FROM AdAccountPermissions WHERE Id = @Id",
            new { Id = id });

        if (permission == null)
        {
            throw new ArgumentException("权限记录不存在");
        }

        // 检查是否有权限撤销权限（必须是所有者或Admin）
        var hasPermission = await CheckPermissionAsync(permission.AdAccountId, "Admin");
        if (!hasPermission)
        {
            throw new UnauthorizedAccessException("无权限撤销此广告账户的权限");
        }

        // 更新状态为Revoked
        await _db.ExecuteAsync(
            @"UPDATE AdAccountPermissions 
              SET Status = 'Revoked', UpdatedAt = @UpdatedAt
              WHERE Id = @Id",
            new { Id = id, UpdatedAt = DateTime.UtcNow });

        _logger.LogInformation("撤销广告账户权限: PermissionId={PermissionId}, AdAccountId={AdAccountId}, AccountId={AccountId}",
            id, permission.AdAccountId, permission.AccountId);

        return new
        {
            success = true,
            message = "权限撤销成功"
        };
    }

    /// <summary>
    /// GET /api/ad-platform/permissions - 获取权限列表
    /// </summary>
    [HttpGet("permissions")]
    public async Task<object> GetPermissions([FromQuery] int? adAccountId = null)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        var conditions = new List<string>();
        var parameters = new Dictionary<string, object>();

        if (adAccountId.HasValue)
        {
            conditions.Add("p.AdAccountId = @AdAccountId");
            parameters["AdAccountId"] = adAccountId.Value;
            
            // 如果指定了广告账户，检查是否有权限查看
            var hasPermission = await CheckPermissionAsync(adAccountId.Value, "View");
            if (!hasPermission)
            {
                throw new UnauthorizedAccessException("无权限查看此广告账户的权限");
            }
        }

        var whereClause = conditions.Any() ? "WHERE " + string.Join(" AND ", conditions) : "";
        var sql = $@"SELECT p.*, 
                            a.Email as AccountEmail, 
                            a.Nickname as AccountNickname,
                            ad.AccountName as AdAccountName
                     FROM AdAccountPermissions p
                     LEFT JOIN Accounts a ON p.AccountId = a.Id
                     LEFT JOIN AdAccounts ad ON p.AdAccountId = ad.Id
                     {whereClause}
                     ORDER BY p.CreatedAt DESC";

        var permissions = await _db.QueryAsync<dynamic>(sql, parameters.Count > 0 ? parameters : null);

        var result = permissions.Select(p => new
        {
            id = (int)p.Id,
            adAccountId = (int)p.AdAccountId,
            adAccountName = p.AdAccountName?.ToString() ?? "",
            accountId = (int)p.AccountId,
            accountEmail = p.AccountEmail?.ToString() ?? "",
            accountNickname = p.AccountNickname?.ToString() ?? "",
            permissionType = p.PermissionType?.ToString() ?? "",
            grantedBy = p.GrantedBy != null ? (int?)p.GrantedBy : null,
            grantedAt = p.GrantedAt != null ? ((DateTime)p.GrantedAt).ToString("yyyy-MM-dd HH:mm:ss") : null,
            expiresAt = p.ExpiresAt != null ? ((DateTime?)p.ExpiresAt)?.ToString("yyyy-MM-dd HH:mm:ss") : null,
            status = p.Status?.ToString() ?? "",
            createdAt = p.CreatedAt != null ? ((DateTime)p.CreatedAt).ToString("yyyy-MM-dd HH:mm:ss") : null
        }).ToArray();

        return new
        {
            data = result,
            total = result.Length
        };
    }

    /// <summary>
    /// GET /api/ad-platform/accounts - 获取可授权的账户列表（租户内）
    /// </summary>
    [HttpGet("accounts")]
    public async Task<object> GetAccountsForPermission([FromQuery] string? search = null)
    {
        if (!_currentUser.IsSet || !_currentTenant.TenantId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        var tenantId = _currentTenant.TenantId.Value;

        // 查询租户下的所有活跃用户
        var sql = @"SELECT DISTINCT a.Id, a.Email, a.Nickname, a.Avatar
                    FROM Accounts a
                    INNER JOIN Users u ON a.Id = u.AccountId
                    WHERE u.TenantId = @TenantId 
                      AND u.Status = 'Active'
                      AND a.IsActive = 1";

        var parameters = new Dictionary<string, object> { { "TenantId", tenantId } };

        if (!string.IsNullOrWhiteSpace(search))
        {
            sql += " AND (a.Email LIKE @Search OR a.Nickname LIKE @Search)";
            parameters["Search"] = $"%{search.Trim()}%";
        }

        sql += " ORDER BY a.Email";

        var accounts = await _db.QueryAsync<dynamic>(sql, parameters);

        var result = accounts.Select(a => new
        {
            id = (int)a.Id,
            email = a.Email?.ToString() ?? "",
            nickname = a.Nickname?.ToString() ?? "",
            avatar = a.Avatar?.ToString() ?? ""
        }).ToArray();

        return result;
    }
    
    /// <summary>
    /// 检查权限
    /// </summary>
    private async Task<bool> CheckPermissionAsync(int adAccountId, string permissionType)
    {
        if (!_currentUser.AccountId.HasValue)
        {
            return false;
        }
        
        var accountId = _currentUser.AccountId.Value;
        
        // 获取广告账户
        var adAccount = await _adAccountOperater.GetByIdAsync(adAccountId);
        if (adAccount == null)
        {
            return false;
        }
        
        // 检查是否是所有者（拥有所有权限）
        if (adAccount.GetOwnerAccountId() == accountId)
        {
            return true;
        }
        
        // 检查权限表
        var now = DateTime.UtcNow;
        var permission = await _db.QueryFirstOrDefaultAsync<Entities.AdAccountPermission>(
            @"SELECT * FROM AdAccountPermissions 
              WHERE AdAccountId = @AdAccountId 
                AND AccountId = @AccountId 
                AND Status = 'Active'
                AND (ExpiresAt IS NULL OR ExpiresAt > @Now)",
            new { AdAccountId = adAccountId, AccountId = accountId, Now = now });
        
        if (permission != null)
        {
            // 基础权限检查（使用静态字典）
            if (PermissionLevels.ContainsKey(permission.PermissionType) && 
                PermissionLevels.ContainsKey(permissionType))
            {
                return PermissionLevels[permission.PermissionType] >= PermissionLevels[permissionType];
            }
        }
        
        // 检查是否是创建者（默认有View权限）
        if (adAccount.CreatedBy == accountId && permissionType == "View")
        {
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// GET /api/ad-platform/check-permission - 检查是否有特定权限（用于前端权限检查）
    /// </summary>
    [HttpGet("check-permission")]
    public async Task<object> CheckPermission([FromQuery] int adAccountId, [FromQuery] string permissionType)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var hasPermission = await CheckPermissionAsync(adAccountId, permissionType);
        
        return new
        {
            hasPermission = hasPermission
        };
    }
    
    /// <summary>
    /// GET /api/ad-platform/ad-accounts - 获取广告账户列表（当前租户且有权限的）
    /// </summary>
    [HttpGet("ad-accounts")]
    public async Task<object> GetAdAccounts()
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
            conditions.Add("a.TenantId = @TenantId");
            parameters["TenantId"] = _currentTenant.TenantId.Value;
        }
        else
        {
            conditions.Add("a.TenantId IS NULL");
        }
        
        // 只返回活跃的账户
        conditions.Add("a.Status = 'Active'");
        
        var whereClause = conditions.Any() ? "WHERE " + string.Join(" AND ", conditions) : "";
        
        var sql = $@"SELECT a.Id, a.PlatformType, a.PlatformAccountId, a.AccountName, a.AccountEmail, a.Status, 
                            a.AdvertiserId, a.CustomerCenterAccountId, a.AccountRole, a.AccountType, a.AccountStringId,
                            a.CustomerCenterId, cc.WorkspaceName
                     FROM AdAccounts a
                     LEFT JOIN CustomerCenters cc ON a.CustomerCenterId = cc.Id
                     {whereClause}
                     ORDER BY cc.WorkspaceName, a.AccountName";
        
        var adAccounts = await _db.QueryAsync<dynamic>(sql, parameters.Count > 0 ? parameters : null);
        
        // 过滤：只返回广告主账户（AdvertiserId 不为空的账号）
        var result = adAccounts
            .Where(a => 
            {
                var advertiserId = a.AdvertiserId?.ToString();
                // 只返回广告主账户，排除工作台账户、代理商账户等授权账户（这些账户没有 AdvertiserId）
                return !string.IsNullOrEmpty(advertiserId);
            })
            .Select(a => new
            {
                id = (int)a.Id,
                platformType = a.PlatformType ?? "", // PlatformType 是 string 类型，直接使用
                platformAccountId = a.PlatformAccountId ?? "",
                accountName = a.AccountName ?? "",
                accountEmail = a.AccountEmail,
                status = a.Status ?? "Active",
                advertiserId = a.AdvertiserId,
                customerCenterAccountId = a.CustomerCenterAccountId,
                accountRole = a.AccountRole,
                accountType = a.AccountType,
                accountStringId = a.AccountStringId,
                customerCenterId = a.CustomerCenterId != null ? (int?)a.CustomerCenterId : null,
                workspaceName = a.WorkspaceName
            }).ToArray();
        
        return new
        {
            data = result,
            total = result.Length
        };
    }
    
    /// <summary>
    /// GET /api/ad-platform/projects - 获取项目列表（巨量引擎）
    /// </summary>
    [HttpGet("projects")]
    public async Task<object> GetProjects([FromQuery] int adAccountId)
    {
        _logger.LogInformation("获取项目列表请求开始: AdAccountId={AdAccountId}, UserId={UserId}", 
            adAccountId, _currentUser.UserId);
        
        try
        {
            if (!_currentUser.IsSet)
            {
                _logger.LogWarning("获取项目列表失败: 用户未授权, AdAccountId={AdAccountId}", adAccountId);
                throw new UnauthorizedAccessException("未授权");
            }
            
            var adAccount = await _adAccountOperater.GetByIdAsync(adAccountId);
            if (adAccount == null)
            {
                _logger.LogWarning("获取项目列表失败: 广告账户不存在, AdAccountId={AdAccountId}", adAccountId);
                throw new ArgumentException("广告账户不存在");
            }
            
            _logger.LogInformation("获取项目列表: 找到广告账户, AdAccountId={AdAccountId}, PlatformType={PlatformType}, AccountName={AccountName}", 
                adAccountId, adAccount.PlatformType, adAccount.AccountName);
            
            // 创建平台服务实例
            var platformService = _platformManager.Create(adAccount.PlatformType);
            
            // 检查是否是巨量引擎平台
            if (adAccount.PlatformType != "ByteDanceAds")
            {
                _logger.LogWarning("获取项目列表失败: 平台类型不支持, AdAccountId={AdAccountId}, PlatformType={PlatformType}", 
                    adAccountId, adAccount.PlatformType);
                throw new ArgumentException("此接口仅支持巨量引擎平台");
            }
            
            // 获取授权信息（优先从授权表获取）
            var auth = await GetAuthFromAccountAsync(adAccount);
            
            // 优先使用 AdvertiserId，如果没有则使用 PlatformAccountId（向后兼容）
            var advertiserId = !string.IsNullOrEmpty(adAccount.AdvertiserId) 
                ? adAccount.AdvertiserId 
                : adAccount.PlatformAccountId ?? "";
            
            if (string.IsNullOrEmpty(advertiserId))
            {
                _logger.LogWarning("获取项目列表失败: 广告账户缺少广告主ID, AdAccountId={AdAccountId}", adAccountId);
                throw new ArgumentException("广告账户缺少广告主ID");
            }
            
            _logger.LogInformation("获取项目列表: 准备调用平台服务, AdAccountId={AdAccountId}, AdvertiserId={AdvertiserId}", 
                adAccountId, advertiserId);
            
            // 调用平台服务获取项目列表（带 token 刷新重试）
            var byteDanceService = platformService as Services.AdPlatform.ByteDanceAdsService;
            if (byteDanceService == null)
            {
                _logger.LogError("获取项目列表失败: 平台服务类型错误, AdAccountId={AdAccountId}, PlatformType={PlatformType}", 
                    adAccountId, adAccount.PlatformType);
                throw new InvalidOperationException("平台服务类型错误");
            }
            
            // 调用平台服务获取项目列表（带 token 刷新重试）
            var projects = await _authService.ExecuteWithTokenRefreshAsync(
                async (auth) => await byteDanceService.GetProjectsAsync(advertiserId, auth),
                auth,
                adAccount,
                platformService
            );
            
            _logger.LogInformation("获取项目列表: 平台服务调用成功, AdAccountId={AdAccountId}, AdvertiserId={AdvertiserId}, ProjectCount={ProjectCount}", 
                adAccountId, advertiserId, projects.Count);
            
            var result = projects.Select(p => new
            {
                id = p.CampaignId,
                name = p.CampaignName,
                type = p.CampaignType,
                status = p.Status,
                budget = p.Budget,
                budgetType = p.BudgetType,
                startDate = p.StartDate,
                endDate = p.EndDate,
                landingType = p.Config?.GetValueOrDefault("landing_type")?.ToString(),
                marketingGoal = p.Config?.GetValueOrDefault("marketing_goal")?.ToString(),
                adType = p.Config?.GetValueOrDefault("ad_type")?.ToString()
            }).ToArray();
            
            _logger.LogInformation("获取项目列表请求完成: AdAccountId={AdAccountId}, Total={Total}", 
                adAccountId, result.Length);
            
            return new
            {
                data = result,
                total = result.Length
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取项目列表异常: AdAccountId={AdAccountId}", adAccountId);
            throw;
        }
    }
    
    /// <summary>
    /// POST /api/ad-platform/sync-accounts - 同步平台账户列表
    /// </summary>
    [HttpPost("sync-accounts")]
    public async Task<object> SyncAccounts([FromBody] SyncAccountsRequest request)
    {
        if (!_currentUser.IsSet || !_currentUser.AccountId.HasValue)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var adAccount = await _adAccountOperater.GetByIdAsync(request.AdAccountId);
        if (adAccount == null)
        {
            throw new ArgumentException("广告账户不存在");
        }
        
        // 创建平台服务实例
        var platformService = _platformManager.Create(adAccount.PlatformType);
        
        // 获取授权信息（优先从授权表获取）
        var auth = await GetAuthFromAccountAsync(adAccount);
        auth.AdditionalParams = new Dictionary<string, string>
        {
            ["advertiser_id"] = adAccount.PlatformAccountId ?? ""
        };
        
        // 获取平台账户列表
        var platformAccounts = await platformService.GetAccountsAsync(auth);
        
        // 查找工作台记录（如果当前账户是工作台账户）
        int? customerCenterId = null;
        if (!string.IsNullOrEmpty(adAccount.CustomerCenterAccountId))
        {
            var workspace = await _db.QueryFirstOrDefaultAsync<Entities.CustomerCenter>(
                @"SELECT * FROM CustomerCenters 
                  WHERE PlatformType = @PlatformType 
                    AND CcAccountId = @CcAccountId
                    AND (@TenantId IS NULL OR TenantId = @TenantId)",
                new 
                { 
                    PlatformType = adAccount.PlatformType,
                    CcAccountId = adAccount.CustomerCenterAccountId,
                    TenantId = _currentTenant.TenantId
                });
            customerCenterId = workspace?.Id;
        }
        
        // 更新或创建账户记录
        var syncedCount = 0;
        foreach (var platformAccount in platformAccounts)
        {
            // 检查是否已存在
            var existing = await _db.QueryFirstOrDefaultAsync<Entities.AdAccount>(
                "SELECT * FROM AdAccounts WHERE PlatformType = @PlatformType AND PlatformAccountId = @PlatformAccountId AND TenantId = @TenantId",
                new 
                { 
                    PlatformType = adAccount.PlatformType,
                    PlatformAccountId = platformAccount.AccountId,
                    TenantId = _currentTenant.TenantId
                });
            
            if (existing != null)
            {
                // 更新
                existing.AccountName = platformAccount.AccountName;
                existing.AccountEmail = platformAccount.AccountEmail;
                existing.Currency = platformAccount.Currency;
                existing.Timezone = platformAccount.Timezone;
                existing.Status = platformAccount.Status;
                // 更新账户信息字段
                existing.AdvertiserId = platformAccount.AdvertiserId;
                existing.CustomerCenterAccountId = platformAccount.CustomerCenterAccountId;
                existing.AccountRole = platformAccount.AccountRole;
                existing.AccountType = platformAccount.AccountType;
                existing.AccountStringId = platformAccount.AccountStringId;
                // 更新 AuthorizationId，使用源账户的授权ID（确保同步的账户使用相同的授权）
                existing.AuthorizationId = adAccount.AuthorizationId;
                // 如果账户属于工作台，关联到工作台
                if (!string.IsNullOrEmpty(platformAccount.CustomerCenterAccountId) && customerCenterId.HasValue)
                {
                    existing.CustomerCenterId = customerCenterId;
                }
                existing.LastSyncAt = DateTime.UtcNow;
                existing.SyncStatus = "Success";
                existing.UpdatedAt = DateTime.UtcNow;
                
                await _adAccountOperater.UpdateAsync(existing);
            }
            else
            {
                // 创建新账户（使用相同的授权信息）
                var newAccount = new Entities.AdAccount
                {
                    TenantId = _currentTenant.TenantId,
                    PlatformType = adAccount.PlatformType,
                    PlatformAccountId = platformAccount.AccountId,
                    AccountName = platformAccount.AccountName,
                    AccountEmail = platformAccount.AccountEmail,
                    Currency = platformAccount.Currency,
                    Timezone = platformAccount.Timezone,
                    AuthorizationId = adAccount.AuthorizationId, // 共享授权记录
                    Status = platformAccount.Status,
                    // 保存账户信息字段
                    AdvertiserId = platformAccount.AdvertiserId,
                    CustomerCenterAccountId = platformAccount.CustomerCenterAccountId,
                    AccountRole = platformAccount.AccountRole,
                    AccountType = platformAccount.AccountType,
                    AccountStringId = platformAccount.AccountStringId,
                    // 如果账户属于工作台，关联到工作台
                    CustomerCenterId = (!string.IsNullOrEmpty(platformAccount.CustomerCenterAccountId) && customerCenterId.HasValue) 
                        ? customerCenterId 
                        : null,
                    OwnerAccountId = _currentUser.AccountId,
                    CreatedBy = _currentUser.AccountId,
                    LastSyncAt = DateTime.UtcNow,
                    SyncStatus = "Success",
                    CreatedAt = DateTime.UtcNow,
                    // 保留旧字段用于向后兼容
                    AccessToken = adAccount.AccessToken,
                    RefreshToken = adAccount.RefreshToken,
                    TokenExpiresAt = adAccount.TokenExpiresAt,
                    AppId = adAccount.AppId
                };
                
                await _adAccountOperater.InsertAsync(newAccount);
            }
            
            syncedCount++;
        }
        
        _logger.LogInformation("同步平台账户完成: AdAccountId={AdAccountId}, SyncedCount={SyncedCount}",
            request.AdAccountId, syncedCount);
        
        return new
        {
            success = true,
            syncedCount = syncedCount,
            message = $"成功同步 {syncedCount} 个账户"
        };
    }
    
    /// <summary>
    /// GET /api/ad-platform/accounts/{adAccountId}/platform-accounts - 获取平台账户列表
    /// </summary>
    [HttpGet("accounts/{adAccountId}/platform-accounts")]
    public async Task<object> GetPlatformAccounts(int adAccountId)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var adAccount = await _adAccountOperater.GetByIdAsync(adAccountId);
        if (adAccount == null)
        {
            throw new ArgumentException("广告账户不存在");
        }
        
        // 创建平台服务实例
        var platformService = _platformManager.Create(adAccount.PlatformType);
        
        // 获取授权信息（优先从授权表获取）
        var auth = await GetAuthFromAccountAsync(adAccount);
        
        // 优先使用 AdvertiserId，如果没有则使用 PlatformAccountId（向后兼容）
        var advertiserId = !string.IsNullOrEmpty(adAccount.AdvertiserId) 
            ? adAccount.AdvertiserId 
            : adAccount.PlatformAccountId ?? "";
        
        auth.AdditionalParams = new Dictionary<string, string>
        {
            ["advertiser_id"] = advertiserId
        };
        
        // 获取平台账户列表
        var platformAccounts = await platformService.GetAccountsAsync(auth);
        
        // 获取所有工作台信息，用于匹配账户的工作台名称
        var workspaces = new Dictionary<string, string>();
        if (_currentTenant.TenantId.HasValue)
        {
            var workspaceList = await _db.QueryAsync<Entities.CustomerCenter>(
                @"SELECT * FROM CustomerCenters 
                  WHERE PlatformType = @PlatformType 
                    AND TenantId = @TenantId",
                new 
                { 
                    PlatformType = adAccount.PlatformType,
                    TenantId = _currentTenant.TenantId
                });
            foreach (var ws in workspaceList)
            {
                workspaces[ws.CcAccountId] = ws.WorkspaceName;
            }
        }
        
        return new
        {
            data = platformAccounts.Select(a => new
            {
                accountId = a.AccountId,
                accountName = a.AccountName,
                advertiserId = a.AdvertiserId, // 广告主ID（如果账户类型为广告主）
                customerCenterAccountId = a.CustomerCenterAccountId, // 工作台账户ID（如果账户类型为工作台账户）
                accountEmail = a.AccountEmail,
                currency = a.Currency,
                timezone = a.Timezone,
                status = a.Status,
                balance = a.Balance,
                accountRole = a.AccountRole, // 账户角色
                accountType = a.AccountType, // 账户类型
                accountStringId = a.AccountStringId, // 账户字符串ID（如抖音号的aweme_sec_uid）
                isAuthorized = a.IsAuthorized, // 是否已授权
                workspaceName = !string.IsNullOrEmpty(a.CustomerCenterAccountId) && workspaces.ContainsKey(a.CustomerCenterAccountId)
                    ? workspaces[a.CustomerCenterAccountId]
                    : (string?)null // 工作台名称
            }).ToList(),
            total = platformAccounts.Count
        };
    }
    
    /// <summary>
    /// GET /api/ad-platform/{platformType}/publish-fields - 获取平台发布字段配置
    /// </summary>
    [HttpGet("{platformType}/publish-fields")]
    public async Task<object> GetPublishFields(string platformType)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var fields = new List<PlatformPublishField>();
        
        // 根据平台类型返回不同的字段配置
        switch (platformType)
        {
            case "ByteDanceAds":
                fields = GetByteDancePublishFields();
                break;
            // 可以添加其他平台的配置
            default:
                // 返回空列表或默认字段
                break;
        }
        
        return new { fields };
    }
    
    /// <summary>
    /// 获取巨量引擎发布字段配置
    /// </summary>
    private List<PlatformPublishField> GetByteDancePublishFields()
    {
        return new List<PlatformPublishField>
        {
            // ========== 基础参数 ==========
            new PlatformPublishField
            {
                Key = "operation",
                Label = "广告状态",
                Type = "select",
                DefaultValue = "ENABLE",
                Options = new List<FieldOption>
                {
                    new FieldOption { Value = "ENABLE", Label = "开启" },
                    new FieldOption { Value = "DISABLE", Label = "关闭" }
                },
                Description = "广告状态，默认开启",
                Group = "基础参数",
                Order = 0
            },
            
            // ========== 原生广告设置 ==========
            new PlatformPublishField
            {
                Key = "native_setting.aweme_id",
                Label = "抖音号ID",
                Type = "text",
                Description = "单个授权抖音号id（抖音号推广身份）",
                Group = "原生广告设置",
                Order = 1
            },
            new PlatformPublishField
            {
                Key = "native_setting.anchor_related_type",
                Label = "原生锚点启用开关",
                Type = "select",
                DefaultValue = "OFF",
                Options = new List<FieldOption>
                {
                    new FieldOption { Value = "OFF", Label = "不启用" },
                    new FieldOption { Value = "AUTO", Label = "自动生成" },
                    new FieldOption { Value = "SELECT", Label = "手动选择" }
                },
                Group = "原生广告设置",
                Order = 2
            },
            new PlatformPublishField
            {
                Key = "native_setting.anchor_id",
                Label = "原生锚点ID",
                Type = "text",
                Description = "当anchor_related_type为SELECT时必填",
                DependsOn = "native_setting.anchor_related_type",
                DependsOnValue = "SELECT",
                Group = "原生广告设置",
                Order = 3
            },
            
            // ========== 广告预算与出价 ==========
            new PlatformPublishField
            {
                Key = "budget_mode",
                Label = "预算类型",
                Type = "select",
                DefaultValue = "BUDGET_MODE_DAY",
                Options = new List<FieldOption>
                {
                    new FieldOption { Value = "BUDGET_MODE_DAY", Label = "日预算" },
                    new FieldOption { Value = "BUDGET_MODE_TOTAL", Label = "总预算" }
                },
                Description = "创建后不可修改",
                Group = "广告预算与出价",
                Order = 40
            },
            new PlatformPublishField
            {
                Key = "budget",
                Label = "预算（元）",
                Type = "number",
                Description = "日预算：CPM/CPC时≥100，OCPM/OCPC时≥300；总预算：300-9999999",
                Min = 100,
                Max = 9999999,
                Required = true,
                Group = "广告预算与出价",
                Order = 41
            },
            new PlatformPublishField
            {
                Key = "bid",
                Label = "点击出价/展示出价",
                Type = "number",
                Description = "当pricing为CPC、CPM出价方式时必填。CPM时：4-100；CPC时：0.1-100",
                Min = 0.1,
                Max = 100,
                Group = "广告预算与出价",
                Order = 42
            },
            new PlatformPublishField
            {
                Key = "cpa_bid",
                Label = "目标转化出价/预期成本",
                Type = "number",
                Description = "当pricing为OCPM、OCPC出价方式时必填，取值范围：0.01-10000",
                Min = 0.01,
                Max = 10000,
                Group = "广告预算与出价",
                Order = 43
            },
            new PlatformPublishField
            {
                Key = "deep_cpabid",
                Label = "深度优化出价",
                Type = "number",
                Description = "deep_bid_type = DEEP_BID_MIN 时必填，取值范围：0.1~10000元",
                Min = 0.1,
                Max = 10000,
                Group = "广告预算与出价",
                Order = 44
            },
            new PlatformPublishField
            {
                Key = "first_roi_goal",
                Label = "首日ROI系数",
                Type = "number",
                Description = "范围(0,5]，精度：保留小数点后四位",
                Min = 0.0001,
                Max = 5.0,
                Group = "广告预算与出价",
                Order = 45
            },
            new PlatformPublishField
            {
                Key = "union_bid_ratio",
                Label = "穿山甲系数",
                Type = "number",
                Description = "为投放到穿山甲的广告设置出价系数，范围[0.3，3]，精度：小数点后2位",
                Min = 0.3,
                Max = 3.0,
                Placeholder = "1.0",
                Group = "广告预算与出价",
                Order = 46
            },
            new PlatformPublishField
            {
                Key = "roi_goal",
                Label = "深度转化ROI系数",
                Type = "number",
                Description = "范围(0,5]，精度：保留小数点后四位。当deep_bid_type = ROI_COEFFICIENT时必填",
                Min = 0.0001,
                Max = 5.0,
                Group = "广告预算与出价",
                Order = 47
            },
            new PlatformPublishField
            {
                Key = "shop_multi_roi_goals",
                Label = "电商平台多ROI系数",
                Type = "array",
                Description = "电商平台多ROI系数，指引流电商多平台投放ROI系数及平台信息，list长度最长为4",
                MaxItems = 4,
                Fields = new List<PlatformPublishField>
                {
                    new PlatformPublishField
                    {
                        Key = "roi_goal",
                        Label = "ROI系数",
                        Type = "number",
                        Required = true,
                        Min = 0.01,
                        Max = 100,
                        Description = "范围[0.01,100]，精度：最多保留小数点后四位"
                    },
                    new PlatformPublishField
                    {
                        Key = "shop_platform",
                        Label = "ROI系数所属平台",
                        Type = "select",
                        Required = true,
                        Options = new List<FieldOption>
                        {
                            new FieldOption { Value = "PDD", Label = "拼多多" },
                            new FieldOption { Value = "TB", Label = "淘宝" },
                            new FieldOption { Value = "JD", Label = "京东" },
                            new FieldOption { Value = "OTHER", Label = "其他" }
                        }
                    }
                },
                Group = "广告预算与出价",
                Order = 48
            },
            
            // ========== 搜索流量 ==========
            new PlatformPublishField
            {
                Key = "auto_extend_traffic",
                Label = "智能拓流",
                Type = "select",
                DefaultValue = "ON",
                Options = new List<FieldOption>
                {
                    new FieldOption { Value = "ON", Label = "开启" },
                    new FieldOption { Value = "OFF", Label = "关闭" }
                },
                Description = "关键词和智能拓流二者必须开启一个",
                Group = "搜索流量",
                Order = 10
            },
            new PlatformPublishField
            {
                Key = "keywords",
                Label = "关键词列表",
                Type = "array",
                Description = "关键词和智能拓流二者必须开启一个，一个广告最多可添加1000个",
                MinItems = 1,
                MaxItems = 1000,
                Fields = new List<PlatformPublishField>
                {
                    new PlatformPublishField
                    {
                        Key = "word",
                        Label = "关键词",
                        Type = "text",
                        Required = true,
                        MaxLength = 30,
                        Description = "关键词长度不超过30，一个汉字长度计为1，一个英文字符长度计为0.5"
                    },
                    new PlatformPublishField
                    {
                        Key = "match_type",
                        Label = "匹配类型",
                        Type = "select",
                        Required = true,
                        Options = new List<FieldOption>
                        {
                            new FieldOption { Value = "PHRASE", Label = "短语匹配" },
                            new FieldOption { Value = "EXTENSIVE", Label = "广泛匹配" },
                            new FieldOption { Value = "PRECISION", Label = "精准匹配" }
                        }
                    },
                    new PlatformPublishField
                    {
                        Key = "bid",
                        Label = "出价",
                        Type = "number",
                        Description = "取值范围：0.2至999.0。当pricing为OCPC/OCPM时，不支持出价",
                        Min = 0.2,
                        Max = 999.0
                    }
                },
                Group = "搜索流量",
                Order = 11
            },
            
            // ========== 创意设置 ==========
            new PlatformPublishField
            {
                Key = "source",
                Label = "广告来源",
                Type = "text",
                Description = "当landing_type = LINK、MICRO_GAME、SHOP、QUICK_APP、DPA时必填。字数限制：[2-10]（英文字符限制：[4-20]）",
                MinLength = 2,
                MaxLength = 10,
                Group = "创意设置",
                Order = 20
            },
            new PlatformPublishField
            {
                Key = "is_comment_disable",
                Label = "广告评论",
                Type = "select",
                DefaultValue = "ON",
                Options = new List<FieldOption>
                {
                    new FieldOption { Value = "ON", Label = "启用" },
                    new FieldOption { Value = "OFF", Label = "不启用" }
                },
                Description = "ON为启用，OFF为不启用，默认值：ON",
                Group = "创意设置",
                Order = 21
            },
            new PlatformPublishField
            {
                Key = "ad_download_status",
                Label = "客户端下载视频功能",
                Type = "select",
                DefaultValue = "OFF",
                Options = new List<FieldOption>
                {
                    new FieldOption { Value = "ON", Label = "启用" },
                    new FieldOption { Value = "OFF", Label = "不启用" }
                },
                Description = "ON为启用，OFF为不启用，默认值：OFF。若关闭，用户则无法下载您本地上传的视频，该设置在广告投放后无法修改",
                Group = "创意设置",
                Order = 22
            },
            new PlatformPublishField
            {
                Key = "dynamic_creative_switch",
                Label = "动态创意开关",
                Type = "select",
                DefaultValue = "ON",
                Options = new List<FieldOption>
                {
                    new FieldOption { Value = "ON", Label = "开启" },
                    new FieldOption { Value = "OFF", Label = "关闭" }
                },
                Description = "当ad_type=SEARCH时有效，但对搜索周期稳投广告不生效",
                Group = "创意设置",
                Order = 23
            },
            new PlatformPublishField
            {
                Key = "advanced_dc_settings",
                Label = "动态创意高级设置",
                Type = "array",
                Description = "仅搜索广告下可设置，当动态创意开关开启时有效",
                Options = new List<FieldOption>
                {
                    new FieldOption { Value = "OPTIMIZE_SEARCH_RESULTS_PAGE", Label = "优化搜索结果页内容" },
                    new FieldOption { Value = "OPTIMIZE_LANDING_PAGE", Label = "优化落地页" }
                },
                DependsOn = "dynamic_creative_switch",
                DependsOnValue = "ON",
                Group = "创意设置",
                Order = 24
            },
            new PlatformPublishField
            {
                Key = "call_to_action_buttons",
                Label = "行动号召文案",
                Type = "array",
                Description = "字数限制：[2-6]，数组上限为10",
                Required = true,
                MinItems = 1,
                MaxItems = 10,
                MaxLength = 6,
                MinLength = 2,
                Group = "创意设置",
                Order = 25
            },
            new PlatformPublishField
            {
                Key = "brand_info",
                Label = "品牌信息",
                Type = "object",
                Description = "仅关联云图和cdp的广告主可以按需填写品牌及所属类别信息",
                Fields = new List<PlatformPublishField>
                {
                    new PlatformPublishField
                    {
                        Key = "yuntu_category_id",
                        Label = "品牌分类id",
                        Type = "number"
                    },
                    new PlatformPublishField
                    {
                        Key = "cdp_brand_id",
                        Label = "cdp品牌id",
                        Type = "number"
                    },
                    new PlatformPublishField
                    {
                        Key = "ecom_brand_id",
                        Label = "电商品牌id",
                        Type = "number"
                    },
                    new PlatformPublishField
                    {
                        Key = "brand_name_id",
                        Label = "云图品牌id",
                        Type = "number"
                    },
                    new PlatformPublishField
                    {
                        Key = "cdp_brand_name",
                        Label = "cdp品牌名称",
                        Type = "text"
                    },
                    new PlatformPublishField
                    {
                        Key = "sub_brand_names",
                        Label = "子品牌名称",
                        Type = "array"
                    },
                    new PlatformPublishField
                    {
                        Key = "sub_brand_name_ids",
                        Label = "子品牌id",
                        Type = "array"
                    }
                },
                Group = "创意设置",
                Order = 26
            },
            
            // ========== 直播素材与广告素材组合 ==========
            new PlatformPublishField
            {
                Key = "materials_type",
                Label = "素材类型",
                Type = "select",
                Description = "直播场景必填，当auth_type为【抖音号授权】时，广告素材和直播素材两选一；当auth_type为【直播授权】时，仅支持直播素材",
                Options = new List<FieldOption>
                {
                    new FieldOption { Value = "LIVE_MATERIALS", Label = "直播素材" },
                    new FieldOption { Value = "PROMOTION_MATERIALS", Label = "广告素材" }
                },
                Group = "素材设置",
                Order = 50
            },
            new PlatformPublishField
            {
                Key = "promotion_related_product",
                Label = "UBP多品广告素材组合",
                Type = "array",
                Description = "若创建项目为UBP多品项目，广告层级支持设置该参数结构。多个商品总共设置视频素材<=60个，图片素材<=50个，标题素材<=30个，落地页素材<=30个",
                Fields = new List<PlatformPublishField>
                {
                    new PlatformPublishField
                    {
                        Key = "unique_product_id",
                        Label = "商品ID",
                        Type = "number",
                        Description = "UBP多品支持在广告层级设置项目层级已关联&&状态为可投状态的商品"
                    },
                    new PlatformPublishField
                    {
                        Key = "video_material_list",
                        Label = "视频素材信息",
                        Type = "array",
                        Description = "单商品最多设置视频素材30个",
                        MaxItems = 30,
                        Fields = new List<PlatformPublishField>
                        {
                            new PlatformPublishField
                            {
                                Key = "image_mode",
                                Label = "素材类型",
                                Type = "select",
                                Required = true,
                                Options = new List<FieldOption>
                                {
                                    new FieldOption { Value = "CREATIVE_IMAGE_MODE_VIDEO", Label = "横版视频" },
                                    new FieldOption { Value = "CREATIVE_IMAGE_MODE_VIDEO_VERTICAL", Label = "竖版视频" },
                                    new FieldOption { Value = "CREATIVE_IMAGE_MODE_UNION_SPLASH_VIDEO", Label = "穿山甲开屏视频" }
                                }
                            },
                            new PlatformPublishField
                            {
                                Key = "video_id",
                                Label = "视频ID",
                                Type = "text",
                                Required = true
                            },
                            new PlatformPublishField
                            {
                                Key = "video_cover_id",
                                Label = "视频封面图片ID",
                                Type = "text",
                                Required = true
                            }
                        }
                    },
                    new PlatformPublishField
                    {
                        Key = "image_material_list",
                        Label = "创意图片素材",
                        Type = "array",
                        MaxItems = 50,
                        Fields = new List<PlatformPublishField>
                        {
                            new PlatformPublishField
                            {
                                Key = "image_mode",
                                Label = "素材类型",
                                Type = "select",
                                Required = true,
                                Options = new List<FieldOption>
                                {
                                    new FieldOption { Value = "CREATIVE_IMAGE_MODE_SMALL", Label = "小图" },
                                    new FieldOption { Value = "CREATIVE_IMAGE_MODE_LARGE", Label = "大图横图" },
                                    new FieldOption { Value = "CREATIVE_IMAGE_MODE_LARGE_VERTICAL", Label = "大图竖图" },
                                    new FieldOption { Value = "CREATIVE_IMAGE_MODE_UNION_SPLASH", Label = "穿山甲开屏图片" }
                                }
                            },
                            new PlatformPublishField
                            {
                                Key = "image_id",
                                Label = "图片ID",
                                Type = "text",
                                Required = true
                            }
                        }
                    },
                    new PlatformPublishField
                    {
                        Key = "title_material_list",
                        Label = "标题素材",
                        Type = "array",
                        MaxItems = 30,
                        Fields = new List<PlatformPublishField>
                        {
                            new PlatformPublishField
                            {
                                Key = "title",
                                Label = "创意标题",
                                Type = "text",
                                Required = true,
                                MinLength = 5,
                                MaxLength = 30,
                                Description = "长度为5-30个字, 两个英文字符占1位"
                            }
                        }
                    }
                },
                Group = "素材设置",
                Order = 51
            }
        };
    }
    
    /// <summary>
    /// GET /api/ad-platform/campaigns - 从平台获取广告系列列表
    /// </summary>
    [HttpGet("campaigns")]
    public async Task<object> GetPlatformCampaigns([FromQuery] int adAccountId)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var adAccount = await _adAccountOperater.GetByIdAsync(adAccountId);
        if (adAccount == null)
        {
            throw new ArgumentException("广告账户不存在");
        }
        
        // 创建平台服务实例
        var platformService = _platformManager.Create(adAccount.PlatformType);
        
        // 获取授权信息
        var auth = await GetAuthFromAccountAsync(adAccount);
        
        // 优先使用 AdvertiserId，如果没有则使用 PlatformAccountId
        var accountId = !string.IsNullOrEmpty(adAccount.AdvertiserId) 
            ? adAccount.AdvertiserId 
            : adAccount.PlatformAccountId ?? "";
        
        auth.AdditionalParams = new Dictionary<string, string>
        {
            ["advertiser_id"] = accountId,
            ["account_id"] = accountId
        };
        
        // 调用平台服务获取广告系列列表
        var campaigns = await _authService.ExecuteWithTokenRefreshAsync(
            async (auth) => await platformService.GetCampaignsAsync(accountId, auth),
            auth,
            adAccount,
            platformService
        );
        
        return new
        {
            data = campaigns.Select(c => new
            {
                campaignId = c.CampaignId,
                campaignName = c.CampaignName,
                campaignType = c.CampaignType,
                status = c.Status,
                budget = c.Budget,
                budgetType = c.BudgetType,
                startDate = c.StartDate,
                endDate = c.EndDate
            }).ToList(),
            total = campaigns.Count
        };
    }
    
    /// <summary>
    /// POST /api/ad-platform/campaigns - 在平台创建广告系列
    /// </summary>
    [HttpPost("campaigns")]
    public async Task<object> CreatePlatformCampaign([FromBody] CreatePlatformCampaignRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var adAccount = await _adAccountOperater.GetByIdAsync(request.AdAccountId);
        if (adAccount == null)
        {
            throw new ArgumentException("广告账户不存在");
        }
        
        // 创建平台服务实例
        var platformService = _platformManager.Create(adAccount.PlatformType);
        
        // 获取授权信息
        var auth = await GetAuthFromAccountAsync(adAccount);
        
        // 优先使用 AdvertiserId，如果没有则使用 PlatformAccountId
        var accountId = !string.IsNullOrEmpty(adAccount.AdvertiserId) 
            ? adAccount.AdvertiserId 
            : adAccount.PlatformAccountId ?? "";
        
        auth.AdditionalParams = new Dictionary<string, string>
        {
            ["advertiser_id"] = accountId,
            ["account_id"] = accountId
        };
        
        // 构建创建请求
        var createRequest = new FS.Falcon.Abstract.AdPlatform.CreateCampaignRequest
        {
            CampaignName = request.CampaignName,
            CampaignType = request.CampaignType ?? "Search",
            Budget = request.Budget,
            BudgetType = request.BudgetType ?? "Daily",
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Config = request.Config
        };
        
        // 调用平台服务创建广告系列
        var campaign = await _authService.ExecuteWithTokenRefreshAsync(
            async (auth) => await platformService.CreateCampaignAsync(accountId, createRequest, auth),
            auth,
            adAccount,
            platformService
        );
        
        return new
        {
            success = true,
            message = "广告系列创建成功",
            data = new
            {
                campaignId = campaign.CampaignId,
                campaignName = campaign.CampaignName,
                campaignType = campaign.CampaignType,
                status = campaign.Status,
                budget = campaign.Budget,
                budgetType = campaign.BudgetType
            }
        };
    }
    
    /// <summary>
    /// GET /api/ad-platform/ad-groups - 从平台获取广告组列表
    /// </summary>
    [HttpGet("ad-groups")]
    public async Task<object> GetPlatformAdGroups([FromQuery] int adAccountId, [FromQuery] string campaignId)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        if (string.IsNullOrEmpty(campaignId))
        {
            throw new ArgumentException("campaignId 参数不能为空");
        }
        
        var adAccount = await _adAccountOperater.GetByIdAsync(adAccountId);
        if (adAccount == null)
        {
            throw new ArgumentException("广告账户不存在");
        }
        
        // 创建平台服务实例
        var platformService = _platformManager.Create(adAccount.PlatformType);
        
        // 获取授权信息
        var auth = await GetAuthFromAccountAsync(adAccount);
        
        // 优先使用 AdvertiserId，如果没有则使用 PlatformAccountId
        var accountId = !string.IsNullOrEmpty(adAccount.AdvertiserId) 
            ? adAccount.AdvertiserId 
            : adAccount.PlatformAccountId ?? "";
        
        auth.AdditionalParams = new Dictionary<string, string>
        {
            ["advertiser_id"] = accountId,
            ["account_id"] = accountId
        };
        
        // 调用平台服务获取广告组列表
        var adGroups = await _authService.ExecuteWithTokenRefreshAsync(
            async (auth) => await platformService.GetAdGroupsAsync(campaignId, auth),
            auth,
            adAccount,
            platformService
        );
        
        return new
        {
            data = adGroups.Select(g => new
            {
                adGroupId = g.AdGroupId,
                adGroupName = g.AdGroupName,
                status = g.Status,
                bidAmount = g.BidAmount,
                bidStrategy = g.BidStrategy
            }).ToList(),
            total = adGroups.Count
        };
    }
    
    /// <summary>
    /// POST /api/ad-platform/ad-groups - 在平台创建广告组
    /// </summary>
    [HttpPost("ad-groups")]
    public async Task<object> CreatePlatformAdGroup([FromBody] CreatePlatformAdGroupRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        if (string.IsNullOrEmpty(request.CampaignId))
        {
            throw new ArgumentException("campaignId 不能为空");
        }
        
        var adAccount = await _adAccountOperater.GetByIdAsync(request.AdAccountId);
        if (adAccount == null)
        {
            throw new ArgumentException("广告账户不存在");
        }
        
        // 创建平台服务实例
        var platformService = _platformManager.Create(adAccount.PlatformType);
        
        // 获取授权信息
        var auth = await GetAuthFromAccountAsync(adAccount);
        
        // 优先使用 AdvertiserId，如果没有则使用 PlatformAccountId
        var accountId = !string.IsNullOrEmpty(adAccount.AdvertiserId) 
            ? adAccount.AdvertiserId 
            : adAccount.PlatformAccountId ?? "";
        
        auth.AdditionalParams = new Dictionary<string, string>
        {
            ["advertiser_id"] = accountId,
            ["account_id"] = accountId
        };
        
        // 构建创建请求
        var createRequest = new FS.Falcon.Abstract.AdPlatform.CreateAdGroupRequest
        {
            AdGroupName = request.AdGroupName,
            BidAmount = request.BidAmount,
            BidStrategy = request.BidStrategy ?? "CPC",
            Config = request.Config
        };
        
        // 调用平台服务创建广告组
        var adGroup = await _authService.ExecuteWithTokenRefreshAsync(
            async (auth) => await platformService.CreateAdGroupAsync(request.CampaignId, createRequest, auth),
            auth,
            adAccount,
            platformService
        );
        
        return new
        {
            success = true,
            message = "广告组创建成功",
            data = new
            {
                adGroupId = adGroup.AdGroupId,
                adGroupName = adGroup.AdGroupName,
                status = adGroup.Status,
                bidAmount = adGroup.BidAmount,
                bidStrategy = adGroup.BidStrategy
            }
        };
    }
    
}

/// <summary>
/// 授予权限请求
/// </summary>
public class GrantPermissionRequest
{
    public int AdAccountId { get; set; }
    public int AccountId { get; set; }
    public string PermissionType { get; set; } = "View"; // View, Edit, Admin, Owner
    public List<string>? SpecificPermissions { get; set; } // 保留字段，用于未来扩展
    public DateTime? ExpiresAt { get; set; }
}

/// <summary>
/// 连接平台请求
/// </summary>
public class ConnectPlatformRequest
{
    public string PlatformType { get; set; } = string.Empty; // ByteDanceAds等
    public string? RedirectUri { get; set; } // 自定义回调地址（可选）
    public string? State { get; set; } // 状态参数（可选）
    public string? Scope { get; set; } // 授权范围（可选，平台特定）
}

/// <summary>
/// 同步账户请求
/// </summary>
public class SyncAccountsRequest
{
    public int AdAccountId { get; set; }
}

/// <summary>
/// 在平台创建广告系列请求
/// </summary>
public class CreatePlatformCampaignRequest
{
    public int AdAccountId { get; set; }
    public string CampaignName { get; set; } = string.Empty;
    public string? CampaignType { get; set; }
    public decimal? Budget { get; set; }
    public string? BudgetType { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Dictionary<string, object>? Config { get; set; }
}

/// <summary>
/// 在平台创建广告组请求
/// </summary>
public class CreatePlatformAdGroupRequest
{
    public int AdAccountId { get; set; }
    public string CampaignId { get; set; } = string.Empty;
    public string AdGroupName { get; set; } = string.Empty;
    public decimal? BidAmount { get; set; }
    public string? BidStrategy { get; set; }
    public Dictionary<string, object>? Config { get; set; }
}

