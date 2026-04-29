using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.AIAD.EntityOperaters;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Entities = FS.Falcon.AIAD.Entities;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 广告归因数据API
/// </summary>
[ApiRoute("/admin/attribution")]
public class AdAttributionApi : IWebApi
{
    private readonly IDbEntityOperater<Entities.AdAttributionData> _attributionOperater;
    private readonly IDbEntityOperater<Entities.Ad> _adOperater;
    private readonly IDatabaseService _db;
    private readonly IDbEntityOperater<Entities.AdPublishRecord> _publishRecordOperater;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<AdAttributionApi> _logger;
    
    public AdAttributionApi(
        IDbEntityOperater<Entities.AdAttributionData> attributionOperater,
        IDbEntityOperater<Entities.Ad> adOperater,
        IDbEntityOperater<Entities.AdPublishRecord> publishRecordOperater,
        IDatabaseServiceFactory databaseServiceFactory,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        ILogger<AdAttributionApi> logger,
        Microsoft.Extensions.Options.IOptions<DatabaseOptions> databaseOptions)
    {
        _attributionOperater = attributionOperater;
        _adOperater = adOperater;
        _publishRecordOperater = publishRecordOperater;
        var dbOptions = databaseOptions.Value;
        _db = databaseServiceFactory.Create(dbOptions.DatabaseType, dbOptions.ConnectionString);
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _logger = logger;
    }
    
    /// <summary>
    /// POST /api/admin/attribution/import - 导入CSV归因数据
    /// </summary>
    [HttpPost("import")]
    public async Task<object> ImportAttributionData([FromBody] ImportAttributionRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        if (string.IsNullOrEmpty(request.CsvData))
        {
            throw new ArgumentException("CSV数据不能为空");
        }
        
        if (string.IsNullOrEmpty(request.TenantId))
        {
            throw new ArgumentException("租户ID不能为空");
        }
        
        if (!Guid.TryParse(request.TenantId, out var tenantId))
        {
            throw new ArgumentException("租户ID格式无效");
        }

        // 权限控制：
        // - 平台管理员：允许导入任意租户（由界面选择）
        // - 非平台管理员：只能导入自己租户的数据（避免越权写入）
        if (!_currentUser.IsPlatformAdmin)
        {
            if (!_currentTenant.TenantId.HasValue || _currentTenant.TenantId.Value != tenantId)
            {
                throw new UnauthorizedAccessException("无权限导入该租户的数据");
            }
        }
        
        // 记录导入数据日志
        _logger.LogInformation(
            "开始导入归因数据，租户ID(请求): {TenantId}, 当前租户(上下文/Token): {CurrentTenantId}, CSV数据长度: {CsvDataLength}",
            tenantId, _currentTenant.TenantId, request.CsvData.Length);
        _logger.LogDebug("导入的CSV数据: {CsvData}", request.CsvData);
        
        var result = new ImportResult
        {
            TotalRows = 0,
            SuccessCount = 0,
            ErrorCount = 0,
            Errors = new List<string>(),
            CreatedAds = new List<int>()
        };

        var importBatchId = !string.IsNullOrWhiteSpace(request.ImportBatchId)
            ? request.ImportBatchId.Trim()
            : Guid.NewGuid().ToString("N");
        
        try
        {
            // 将当前租户上下文切换到“界面选择的租户”
            // 这样底层 DbEntityOperater 的多租户过滤/补全逻辑会稳定使用该 tenantId（而不是 Token 里携带的 tenantId）
            using (_currentTenant.Change(tenantId))
            {
                // 解析CSV数据
                var rows = ParseCsv(request.CsvData);
                if (rows.Count == 0)
                {
                    throw new ArgumentException("CSV数据为空或格式不正确");
                }
                
                result.TotalRows = rows.Count;
                
                // 获取表头 / 数据行：
                // - SkipHeader=true（默认）：第一行视为表头并跳过
                // - SkipHeader=false：不跳过第一行，使用内置默认表头（按列顺序映射）
                var defaultHeaders = GetDefaultHeaders();
                List<string> headers;
                List<List<string>> dataRows;

                if (request.SkipHeader)
                {
                    headers = rows[0].Select(NormalizeHeader).ToList();
                    EnsureHeaderLooksValid(headers);
                    dataRows = rows.Skip(1).ToList();
                }
                else
                {
                    headers = defaultHeaders;
                    dataRows = rows;
                }
                
                // 处理每一行数据
                foreach (var row in dataRows)
                {
                    try
                    {
                        // 列数校验：
                        // - 行列数少于表头：认为不合法
                        // - 行列数多于表头：忽略多余列
                        if (row.Count < headers.Count && request.SkipHeader)
                        {
                            result.ErrorCount++;
                            result.Errors.Add($"第 {dataRows.IndexOf(row) + 2} 行列数不足（期望 >= {headers.Count}，实际 {row.Count}）");
                            continue;
                        }
                        
                        var rowData = new Dictionary<string, string>();

                        // 无表头模式：按当前行的列数截取默认表头，避免默认表头比实际列多导致无法导入
                        var effectiveHeaders = request.SkipHeader
                            ? headers
                            : defaultHeaders.Take(row.Count).ToList();

                        var max = Math.Min(effectiveHeaders.Count, row.Count);
                        for (int i = 0; i < max; i++)
                        {
                            rowData[effectiveHeaders[i]] = row[i];
                        }
                        
                        // 创建或获取广告（在当前租户上下文中执行）
                        var adId = await GetOrCreateAdAsync(rowData, tenantId, request.PlatformType, request.AdAccountId);
                        if (adId.HasValue && !result.CreatedAds.Contains(adId.Value))
                        {
                            result.CreatedAds.Add(adId.Value);
                        }
                        
                        // 创建归因数据记录
                        var attributionData = CreateAttributionDataFromRow(rowData, tenantId, adId, request.PlatformType, request.AdAccountId, importBatchId);
                        await _attributionOperater.InsertAsync(attributionData);
                        
                        result.SuccessCount++;
                    }
                    catch (Exception ex)
                    {
                        result.ErrorCount++;
                        result.Errors.Add($"第 {dataRows.IndexOf(row) + 2} 行处理失败: {ex.Message}");
                        _logger.LogError(ex, "处理CSV行数据失败");
                    }
                }
                
                return new { success = true, data = result };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "导入归因数据失败");
            throw;
        }
    }
    
    /// <summary>
    /// 解析CSV数据
    /// </summary>
    private List<List<string>> ParseCsv(string csvData)
    {
        var rows = new List<List<string>>();
        var lines = csvData.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            
            var row = new List<string>();
            var currentField = new StringBuilder();
            var inQuotes = false;
            
            foreach (var ch in line)
            {
                if (ch == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (ch == ',' && !inQuotes)
                {
                    row.Add(currentField.ToString().Trim());
                    currentField.Clear();
                }
                else
                {
                    currentField.Append(ch);
                }
            }
            
            row.Add(currentField.ToString().Trim());
            rows.Add(row);
        }
        
        return rows;
    }

    /// <summary>
    /// 规范化表头（去除空白与 UTF-8 BOM）
    /// </summary>
    private static string NormalizeHeader(string header)
    {
        if (header == null) return string.Empty;
        // U+FEFF: UTF-8 BOM 解析到字符串时的零宽字符
        return header.Trim().TrimStart('\uFEFF');
    }

    /// <summary>
    /// 校验表头是否符合预期，避免“无表头文件导致第一行数据被当表头”从而导入异常
    /// </summary>
    private static void EnsureHeaderLooksValid(List<string> headers)
    {
        if (headers == null || headers.Count == 0)
            throw new ArgumentException("CSV表头为空");

        // 目前导入映射使用中文列名；至少应包含关键列
        var required = new[] { "日期", "广告" };
        var missing = required.Where(r => !headers.Any(h => string.Equals(h, r, StringComparison.OrdinalIgnoreCase))).ToList();
        if (missing.Count > 0)
        {
            throw new ArgumentException($"CSV第一行必须为表头，且至少包含列：{string.Join("、", required)}。当前缺少：{string.Join("、", missing)}。如你的CSV没有表头，请在导入时关闭“跳过第一行”。");
        }
    }

    /// <summary>
    /// 无表头导入时使用的默认表头顺序（需与CSV列顺序一致）
    /// 注意：这里的列名需与 CreateAttributionDataFromRow / GetOrCreateAdAsync 的取值键一致
    /// </summary>
    private static List<string> GetDefaultHeaders()
    {
        return new List<string>
        {
            "日期",
            "广告",
            "广告文案",
            "广告系列",
            "广告系列ID",
            "广告组",
            "广告组ID",
            "广告ID",
            "状态",
            "广告类型",
            "广告系列类型",
            "展示次数",
            "点击次数",
            "点击率",
            "互动次数",
            "互动率",
            "费用(USD)",
            "平均每次点击费用",
            "深度互动次数",
            "深度互动率",
            "平均每次深度互动费用",
            "平均每千次展示费用",
            "不可见展示次数",
            "可衡量展示次数",
            "不可衡量展示次数",
            "每次会话浏览页数(UA)",
            "平均会话时长(秒)",
            "新会话占比",
            "感兴趣的会话占比",
            "每个会话事件数",
            "每次会话平均互动时长(秒)",
            "可见展示的点击",
            "平均每千次可见展示费用",
            "可见展示次数",
            "转化率",
            "转化次数",
            "每次转化费用",
        };
    }
    
    /// <summary>
    /// 获取或创建广告
    /// </summary>
    private async Task<int?> GetOrCreateAdAsync(Dictionary<string, string> rowData, Guid tenantId)
    {
        // 归因数据如果提供了平台维度，优先通过发布记录映射到本地广告（避免 PlatformAdId 撞库）
        var platformType = GetValue(rowData, "__platformType__"); // 兼容：可从调用方注入（见下方重载）
        var adAccountIdStr = GetValue(rowData, "__adAccountId__");

        var platformAdId = GetValue(rowData, "广告ID");
        if (!string.IsNullOrEmpty(platformAdId) && !string.IsNullOrEmpty(platformType))
        {
            int? adAccountId = null;
            if (!string.IsNullOrWhiteSpace(adAccountIdStr) && int.TryParse(adAccountIdStr, out var parsed))
            {
                adAccountId = parsed;
            }

            var mapped = await TryResolveAdIdFromPublishRecordAsync(platformType, adAccountId, platformAdId);
            if (mapped.HasValue)
            {
                return mapped.Value;
            }
        }

        // 尝试通过平台广告ID查找
        if (!string.IsNullOrEmpty(platformAdId))
        {
            var existing = await _adOperater.QueryFirstOrDefaultAsync(
                "PlatformAdId = @PlatformAdId ORDER BY Id DESC",
                new { PlatformAdId = platformAdId });
            if (existing != null) return existing.Id;
        }
        
        // 尝试通过广告名称查找
        var adName = GetValue(rowData, "广告");
        if (!string.IsNullOrEmpty(adName))
        {
            var existing = await _adOperater.QueryFirstOrDefaultAsync(
                "AdName = @AdName ORDER BY Id DESC",
                new { AdName = adName });
            if (existing != null) return existing.Id;
        }
        
        // 创建新广告
        if (!string.IsNullOrEmpty(adName))
        {
            var ad = new Entities.Ad
            {
                TenantId = tenantId,
                AdName = adName,
                AdType = MapAdType(GetValue(rowData, "广告类型")),
                Headline = GetValue(rowData, "广告文案"),
                Description = GetValue(rowData, "广告文案"),
                Status = MapStatus(GetValue(rowData, "状态")),
                PlatformAdId = platformAdId,
                CreatedAt = DateTime.UtcNow
            };
            
            // 注意：当前 DbEntityOperater.InsertAsync 的返回值是“受影响行数”，不是自增主键。
            // 为了拿到真实 AdId，这里插入后再按唯一字段查回。
            await _adOperater.InsertAsync(ad);

            if (!string.IsNullOrEmpty(platformAdId))
            {
                var inserted = await _adOperater.QueryFirstOrDefaultAsync(
                    "PlatformAdId = @PlatformAdId ORDER BY Id DESC",
                    new { PlatformAdId = platformAdId });
                if (inserted != null) return inserted.Id;
            }

            var insertedByName = await _adOperater.QueryFirstOrDefaultAsync(
                "AdName = @AdName ORDER BY Id DESC",
                new { AdName = adName });

            return insertedByName?.Id;
        }
        
        return null;
    }

    /// <summary>
    /// 重载：允许调用方传入平台维度（用于更稳定的归因对齐）
    /// </summary>
    private Task<int?> GetOrCreateAdAsync(Dictionary<string, string> rowData, Guid tenantId, string? platformType, int? adAccountId)
    {
        // 通过“内部保留键”注入到 rowData 中，避免大范围改动原有解析流程
        if (!string.IsNullOrWhiteSpace(platformType))
        {
            rowData["__platformType__"] = platformType.Trim();
        }
        if (adAccountId.HasValue)
        {
            rowData["__adAccountId__"] = adAccountId.Value.ToString();
        }
        return GetOrCreateAdAsync(rowData, tenantId);
    }

    /// <summary>
    /// 尝试通过发布记录把平台广告ID映射为本地 Ads.Id
    /// </summary>
    private async Task<int?> TryResolveAdIdFromPublishRecordAsync(string platformType, int? adAccountId, string platformAdId)
    {
        // 注意：Tenant 过滤由调用方保证（ImportAttributionData 已切换 currentTenant）
        var parameters = new Dictionary<string, object>
        {
            ["ItemType"] = "Ad",
            ["PlatformType"] = platformType,
            ["PlatformItemId"] = platformAdId
        };

        var conditions = new List<string>
        {
            "ItemType = @ItemType",
            "PlatformType = @PlatformType",
            "PlatformItemId = @PlatformItemId"
        };

        if (adAccountId.HasValue)
        {
            conditions.Add("AdAccountId = @AdAccountId");
            parameters["AdAccountId"] = adAccountId.Value;
        }

        // 多租户过滤（导入时已 using (_currentTenant.Change(tenantId))，这里按上下文 tenant 来）
        if (_currentTenant.TenantId.HasValue)
        {
            conditions.Add("TenantId = @TenantId");
            parameters["TenantId"] = _currentTenant.TenantId.Value;
        }
        else
        {
            conditions.Add("TenantId IS NULL");
        }

        var whereClause = string.Join(" AND ", conditions);
        var sql = $"SELECT ItemId FROM AdPublishRecords WHERE {whereClause} ORDER BY Id DESC LIMIT 1";

        var ids = await _db.QueryAsync<int>(sql, parameters);
        var id = ids?.FirstOrDefault();
        return id.HasValue && id.Value > 0 ? id.Value : null;
    }
    
    /// <summary>
    /// 从CSV行数据创建归因数据实体
    /// </summary>
    private Entities.AdAttributionData CreateAttributionDataFromRow(
        Dictionary<string, string> rowData,
        Guid tenantId,
        int? adId,
        string? platformType,
        int? adAccountId,
        string importBatchId)
    {
        var data = new Entities.AdAttributionData
        {
            TenantId = tenantId,
            AdId = adId,
            DataDate = ParseDate(GetValue(rowData, "日期")),
            AdName = GetValue(rowData, "广告"),
            AdDescription = GetValue(rowData, "广告文案"),
            CampaignName = GetValue(rowData, "广告系列"),
            CampaignId = GetValue(rowData, "广告系列ID"),
            AdGroupName = GetValue(rowData, "广告组"),
            AdGroupId = GetValue(rowData, "广告组ID"),
            PlatformAdId = GetValue(rowData, "广告ID"),
            PlatformType = string.IsNullOrWhiteSpace(platformType) ? null : platformType.Trim(),
            AdAccountId = adAccountId,
            ImportBatchId = importBatchId,
            Status = GetValue(rowData, "状态"),
            AdType = GetValue(rowData, "广告类型"),
            CampaignType = GetValue(rowData, "广告系列类型"),
            CreatedAt = DateTime.UtcNow
        };
        
        // 解析数值字段
        data.Impressions = ParseLong(GetValue(rowData, "展示次数"));
        data.Clicks = ParseLong(GetValue(rowData, "点击次数"));
        data.ClickThroughRate = ParsePercentage(GetValue(rowData, "点击率"));
        data.Interactions = ParseLong(GetValue(rowData, "互动次数"));
        data.InteractionRate = ParsePercentage(GetValue(rowData, "互动率"));
        data.Cost = ParseDecimal(GetValue(rowData, "费用(USD)"));
        data.AverageCpc = ParseDecimal(GetValue(rowData, "平均每次点击费用"));
        data.DeepInteractions = ParseLong(GetValue(rowData, "深度互动次数"));
        data.DeepInteractionRate = ParsePercentage(GetValue(rowData, "深度互动率"));
        data.AverageDeepInteractionCost = ParseDecimal(GetValue(rowData, "平均每次深度互动费用"));
        data.AverageCpm = ParseDecimal(GetValue(rowData, "平均每千次展示费用"));
        data.InvisibleImpressions = ParseLong(GetValue(rowData, "不可见展示次数"));
        data.MeasurableImpressions = ParseLong(GetValue(rowData, "可衡量展示次数"));
        data.UnmeasurableImpressions = ParseLong(GetValue(rowData, "不可衡量展示次数"));
        data.PagesPerSession = ParseDecimal(GetValue(rowData, "每次会话浏览页数(UA)"));
        data.AverageSessionDuration = ParseLong(GetValue(rowData, "平均会话时长(秒)"));
        data.NewSessionRate = ParsePercentage(GetValue(rowData, "新会话占比"));
        data.EngagedSessionRate = ParsePercentage(GetValue(rowData, "感兴趣的会话占比"));
        data.EventsPerSession = ParseDecimal(GetValue(rowData, "每个会话事件数"));
        data.AverageEngagementTime = ParseLong(GetValue(rowData, "每次会话平均互动时长(秒)"));
        data.VisibleClicks = ParseLong(GetValue(rowData, "可见展示的点击"));
        data.AverageVisibleCpm = ParseDecimal(GetValue(rowData, "平均每千次可见展示费用"));
        data.VisibleImpressions = ParseLong(GetValue(rowData, "可见展示次数"));
        data.ConversionRate = ParsePercentage(GetValue(rowData, "转化率"));
        data.Conversions = ParseLong(GetValue(rowData, "转化次数"));
        data.CostPerConversion = ParseDecimal(GetValue(rowData, "每次转化费用"));
        
        return data;
    }
    
    /// <summary>
    /// 获取字典值（忽略大小写）
    /// </summary>
    private string GetValue(Dictionary<string, string> dict, string key)
    {
        var kvp = dict.FirstOrDefault(k => string.Equals(k.Key, key, StringComparison.OrdinalIgnoreCase));
        return kvp.Value ?? string.Empty;
    }
    
    /// <summary>
    /// 解析日期
    /// </summary>
    private DateTime ParseDate(string dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr))
            return DateTime.UtcNow.Date;
        
        // 尝试多种日期格式
        var formats = new[] { "yyyy/M/d", "yyyy/MM/dd", "yyyy-MM-dd", "M/d/yyyy", "MM/dd/yyyy" };
        foreach (var format in formats)
        {
            if (DateTime.TryParseExact(dateStr, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return date;
            }
        }
        
        // 如果都失败，尝试通用解析
        if (DateTime.TryParse(dateStr, out var parsedDate))
        {
            return parsedDate;
        }
        
        return DateTime.UtcNow.Date;
    }
    
    /// <summary>
    /// 解析长整型
    /// </summary>
    private long? ParseLong(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        
        // 移除千位分隔符
        value = value.Replace(",", "").Trim();
        
        if (long.TryParse(value, out var result))
            return result;
        
        return null;
    }
    
    /// <summary>
    /// 解析小数
    /// </summary>
    private decimal? ParseDecimal(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        
        // 移除千位分隔符
        value = value.Replace(",", "").Trim();
        
        if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
            return result;
        
        return null;
    }
    
    /// <summary>
    /// 解析百分比（如 "2.50%" -> 2.50）
    /// </summary>
    private decimal? ParsePercentage(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        
        value = value.Replace("%", "").Trim();
        
        if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
            return result;
        
        return null;
    }
    
    /// <summary>
    /// 映射广告类型
    /// </summary>
    private string MapAdType(string adType)
    {
        if (string.IsNullOrWhiteSpace(adType))
            return "IMAGE";
        
        if (adType.Contains("视频"))
            return "VIDEO";
        if (adType.Contains("图片"))
            return "IMAGE";
        if (adType.Contains("HTML5") || adType.Contains("富媒体"))
            return "RICH_MEDIA";
        
        return "IMAGE";
    }
    
    /// <summary>
    /// 映射状态
    /// </summary>
    private string MapStatus(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
            return "Draft";
        
        if (status.Contains("投放中") || status.Contains("Active"))
            return "Published";
        if (status.Contains("暂停") || status.Contains("Paused"))
            return "Paused";
        
        return "Draft";
    }
    
    /// <summary>
    /// GET /api/admin/attribution - 获取归因数据列表
    /// </summary>
    [HttpGet("")]
    public async Task<object> GetAttributionData(
        [FromQuery] string? tenantId = null,
        [FromQuery] int? adId = null,
        [FromQuery] string? startDate = null,
        [FromQuery] string? endDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var tenantIdTrimmed = tenantId?.Trim();
        Guid? tenantGuid = null;
        if (!string.IsNullOrWhiteSpace(tenantIdTrimmed))
        {
            if (!Guid.TryParse(tenantIdTrimmed, out var parsed) || parsed == Guid.Empty)
            {
                throw new ArgumentException($"租户ID格式无效: {tenantIdTrimmed}");
            }
            tenantGuid = parsed;
        }

        // 关键排障日志：记录“传入 tenantId”与“当前上下文租户（通常来自 Token/请求头）”
        _logger.LogInformation(
            "查询归因数据: tenantId(raw)={TenantIdRaw}, tenantId(parsed)={TenantIdParsed}, currentTenant(context)={CurrentTenantId}, isPlatformAdmin={IsPlatformAdmin}, accountId={AccountId}, adId={AdId}, startDate={StartDate}, endDate={EndDate}, page={Page}, pageSize={PageSize}",
            tenantId,
            tenantGuid,
            _currentTenant.TenantId,
            _currentUser.IsPlatformAdmin,
            _currentUser.AccountId,
            adId,
            startDate,
            endDate,
            page,
            pageSize);

        var conditions = new List<string>();
        var parameters = new Dictionary<string, object>();

        void AddTenantFilter(Guid tid)
        {
            // 兼容 TenantId 的多种历史存储形态：
            // - TEXT: 可能是小写/大写、带 {}、不带短横线等
            // - BLOB: 可能直接存 Guid 的 16 bytes
            var dLower = tid.ToString("D");                 // xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx (lower)
            var dUpper = dLower.ToUpperInvariant();
            var bLower = tid.ToString("B");                 // {xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx}
            var bUpper = bLower.ToUpperInvariant();
            var nLower = tid.ToString("N");                 // xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx
            var nUpper = nLower.ToUpperInvariant();

            conditions.Add("(" +
                           "TenantId = @TenantIdDLower OR " +
                           "TenantId = @TenantIdDUpper OR " +
                           "TenantId = @TenantIdBLower OR " +
                           "TenantId = @TenantIdBUpper OR " +
                           "TenantId = @TenantIdNLower OR " +
                           "TenantId = @TenantIdNUpper OR " +
                           "TenantId = @TenantIdBlob" +
                           ")");

            parameters["TenantIdDLower"] = dLower;
            parameters["TenantIdDUpper"] = dUpper;
            parameters["TenantIdBLower"] = bLower;
            parameters["TenantIdBUpper"] = bUpper;
            parameters["TenantIdNLower"] = nLower;
            parameters["TenantIdNUpper"] = nUpper;
            parameters["TenantIdBlob"] = tid.ToByteArray();
        }
        
        // 租户过滤规则：
        // - 平台管理员：tenantId 为空 => 查询全量；tenantId 有值 => 按指定租户过滤
        // - 非平台管理员：tenantId 为空 => 默认按当前租户过滤；tenantId 有值 => 必须等于当前租户（否则越权）
        if (_currentUser.IsPlatformAdmin)
        {
            if (tenantGuid.HasValue)
            {
                AddTenantFilter(tenantGuid.Value);
            }
            // else: 不加租户过滤 => 全量
        }
        else
        {
            // 非平台管理员必须具备当前租户
            if (!_currentTenant.TenantId.HasValue || _currentTenant.TenantId.Value == Guid.Empty)
            {
                throw new UnauthorizedAccessException("未设置租户，无法访问归因数据");
            }

            // 如果显式传了 tenantId，则必须与当前租户一致
            if (tenantGuid.HasValue && tenantGuid.Value != _currentTenant.TenantId.Value)
            {
                throw new UnauthorizedAccessException("无权限访问该租户的数据");
            }

            var effectiveTenantId = tenantGuid ?? _currentTenant.TenantId.Value;
            AddTenantFilter(effectiveTenantId);
        }
        
        // 广告ID过滤
        if (adId.HasValue)
        {
            conditions.Add("AdId = @AdId");
            parameters["AdId"] = adId.Value;
        }
        
        // 日期范围过滤
        if (!string.IsNullOrEmpty(startDate) && DateTime.TryParse(startDate, out var start))
        {
            conditions.Add("DataDate >= @StartDate");
            parameters["StartDate"] = start;
        }
        
        if (!string.IsNullOrEmpty(endDate) && DateTime.TryParse(endDate, out var end))
        {
            conditions.Add("DataDate <= @EndDate");
            parameters["EndDate"] = end;
        }
        
        // 构建WHERE子句
        var whereClause = conditions.Any() ? string.Join(" AND ", conditions) : "1=1";
        
        // 查询总数
        var countSql = $"SELECT COUNT(*) FROM AdAttributionData WHERE {whereClause}";
        var totalResult = await _db.QueryAsync<int>(countSql, parameters.Count > 0 ? parameters : null);
        var total = totalResult?.FirstOrDefault() ?? 0;
        
        // 查询数据（包含ORDER BY和分页）
        var orderByClause = "ORDER BY DataDate DESC, Id DESC";
        var limitClause = $"LIMIT {pageSize} OFFSET {(page - 1) * pageSize}";
        var sql = $"SELECT * FROM AdAttributionData WHERE {whereClause} {orderByClause} {limitClause}";
        var data = await _db.QueryAsync<Entities.AdAttributionData>(sql, parameters.Count > 0 ? parameters : null);
        
        return new
        {
            data = data ?? new List<Entities.AdAttributionData>(),
            total = total,
            page = page,
            pageSize = pageSize
        };
    }
    
    /// <summary>
    /// GET /api/admin/attribution/{id} - 获取单个归因数据
    /// </summary>
    [HttpGet("{id}")]
    public async Task<object> GetAttributionDataById(int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var data = await _attributionOperater.GetByIdAsync(id);
        if (data == null)
        {
            throw new KeyNotFoundException("归因数据不存在");
        }
        
        return data;
    }
    
    /// <summary>
    /// PUT /api/admin/attribution/{id} - 更新归因数据
    /// </summary>
    [HttpPut("{id}")]
    public async Task<object> UpdateAttributionData(int id, [FromBody] UpdateAttributionRequest request)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var existing = await _attributionOperater.GetByIdAsync(id);
        if (existing == null)
        {
            throw new KeyNotFoundException("归因数据不存在");
        }
        
        // 更新字段
        if (request.DataDate.HasValue)
            existing.DataDate = request.DataDate.Value;
        if (request.AdId.HasValue)
            existing.AdId = request.AdId.Value;
        
        // 基础信息（string：null 代表不更新；允许空字符串用于清空）
        if (request.AdName != null) existing.AdName = request.AdName;
        if (request.AdDescription != null) existing.AdDescription = request.AdDescription;
        if (request.CampaignName != null) existing.CampaignName = request.CampaignName;
        if (request.CampaignId != null) existing.CampaignId = request.CampaignId;
        if (request.AdGroupName != null) existing.AdGroupName = request.AdGroupName;
        if (request.AdGroupId != null) existing.AdGroupId = request.AdGroupId;
        if (request.PlatformAdId != null) existing.PlatformAdId = request.PlatformAdId;
        if (request.Status != null) existing.Status = request.Status;
        if (request.AdType != null) existing.AdType = request.AdType;
        if (request.CampaignType != null) existing.CampaignType = request.CampaignType;

        // 展示和点击
        if (request.Impressions.HasValue) existing.Impressions = request.Impressions.Value;
        if (request.Clicks.HasValue) existing.Clicks = request.Clicks.Value;
        if (request.ClickThroughRate.HasValue) existing.ClickThroughRate = request.ClickThroughRate.Value;
        if (request.Interactions.HasValue) existing.Interactions = request.Interactions.Value;
        if (request.InteractionRate.HasValue) existing.InteractionRate = request.InteractionRate.Value;

        // 费用
        if (request.Cost.HasValue) existing.Cost = request.Cost.Value;
        if (request.AverageCpc.HasValue) existing.AverageCpc = request.AverageCpc.Value;
        if (request.AverageCpm.HasValue) existing.AverageCpm = request.AverageCpm.Value;

        // 深度互动
        if (request.DeepInteractions.HasValue) existing.DeepInteractions = request.DeepInteractions.Value;
        if (request.DeepInteractionRate.HasValue) existing.DeepInteractionRate = request.DeepInteractionRate.Value;
        if (request.AverageDeepInteractionCost.HasValue) existing.AverageDeepInteractionCost = request.AverageDeepInteractionCost.Value;

        // 展示相关
        if (request.InvisibleImpressions.HasValue) existing.InvisibleImpressions = request.InvisibleImpressions.Value;
        if (request.MeasurableImpressions.HasValue) existing.MeasurableImpressions = request.MeasurableImpressions.Value;
        if (request.UnmeasurableImpressions.HasValue) existing.UnmeasurableImpressions = request.UnmeasurableImpressions.Value;
        if (request.VisibleImpressions.HasValue) existing.VisibleImpressions = request.VisibleImpressions.Value;
        if (request.VisibleClicks.HasValue) existing.VisibleClicks = request.VisibleClicks.Value;
        if (request.AverageVisibleCpm.HasValue) existing.AverageVisibleCpm = request.AverageVisibleCpm.Value;

        // 会话
        if (request.PagesPerSession.HasValue) existing.PagesPerSession = request.PagesPerSession.Value;
        if (request.AverageSessionDuration.HasValue) existing.AverageSessionDuration = request.AverageSessionDuration.Value;
        if (request.NewSessionRate.HasValue) existing.NewSessionRate = request.NewSessionRate.Value;
        if (request.EngagedSessionRate.HasValue) existing.EngagedSessionRate = request.EngagedSessionRate.Value;
        if (request.EventsPerSession.HasValue) existing.EventsPerSession = request.EventsPerSession.Value;
        if (request.AverageEngagementTime.HasValue) existing.AverageEngagementTime = request.AverageEngagementTime.Value;

        // 转化
        if (request.ConversionRate.HasValue) existing.ConversionRate = request.ConversionRate.Value;
        if (request.Conversions.HasValue) existing.Conversions = request.Conversions.Value;
        if (request.CostPerConversion.HasValue) existing.CostPerConversion = request.CostPerConversion.Value;
        
        existing.UpdatedAt = DateTime.UtcNow;
        
        await _attributionOperater.UpdateAsync(existing);
        
        return new { success = true, message = "更新成功" };
    }
    
    /// <summary>
    /// DELETE /api/admin/attribution/{id} - 删除归因数据
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<object> DeleteAttributionData(int id)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }
        
        var existing = await _attributionOperater.GetByIdAsync(id);
        if (existing == null)
        {
            throw new KeyNotFoundException("归因数据不存在");
        }
        
        await _attributionOperater.DeleteAsync(id);
        
        return new { success = true, message = "删除成功" };
    }

    /// <summary>
    /// DELETE /api/admin/attribution/all[?tenantId=xxx] - 删除全部归因数据（可选：仅删除指定租户）（管理员后门功能）
    /// </summary>
    [HttpDelete("all")]
    public async Task<object> DeleteAllAttributionData([FromQuery] Guid? tenantId = null)
    {
        if (!_currentUser.IsSet)
        {
            throw new UnauthorizedAccessException("未授权");
        }

        // 该接口为 admin 后门能力：仅平台管理员可用
        if (!_currentUser.IsPlatformAdmin)
        {
            throw new UnauthorizedAccessException("您没有权限访问此接口");
        }

        int affected;
        if (tenantId.HasValue)
        {
            // 兼容 TenantId TEXT/BLOB 两种存储形态
            var sql = "DELETE FROM AdAttributionData WHERE (TenantId = @TenantIdStr OR TenantId = @TenantIdBlob)";
            var parameters = new Dictionary<string, object>
            {
                ["TenantIdStr"] = tenantId.Value.ToString(),
                ["TenantIdBlob"] = tenantId.Value.ToByteArray()
            };
            affected = await _db.ExecuteAsync(sql, parameters);

            _logger.LogInformation("已删除归因数据（按租户）：TenantId={TenantId}, DeletedRows={DeletedRows}, ByAccountId={AccountId}",
                tenantId, affected, _currentUser.AccountId);
        }
        else
        {
            affected = await _db.ExecuteAsync("DELETE FROM AdAttributionData");
            _logger.LogInformation("已删除归因数据（全量）：DeletedRows={DeletedRows}, ByAccountId={AccountId}",
                affected, _currentUser.AccountId);
        }

        return new { success = true, deleted = affected };
    }
}

/// <summary>
/// 导入归因数据请求
/// </summary>
public class ImportAttributionRequest
{
    public string CsvData { get; set; } = string.Empty;
    public string? TenantId { get; set; }

    /// <summary>
    /// 平台类型（可选）。用于归因对齐发布记录（AdPublishRecords），避免平台 AdId 撞库。
    /// 例如：ByteDanceAds / GoogleAds
    /// </summary>
    public string? PlatformType { get; set; }

    /// <summary>
    /// 本地广告账户ID（可选，关联 AdAccounts.Id）。用于进一步收敛归因映射范围。
    /// </summary>
    public int? AdAccountId { get; set; }

    /// <summary>
    /// 导入批次ID（可选）。不传则后端自动生成，用于追溯同一次导入的记录。
    /// </summary>
    public string? ImportBatchId { get; set; }

    /// <summary>
    /// 是否跳过第一行（第一行是表头/title）
    /// 默认 true：跳过第一行并将其作为表头解析
    /// </summary>
    public bool SkipHeader { get; set; } = true;
}

/// <summary>
/// 导入结果
/// </summary>
public class ImportResult
{
    public int TotalRows { get; set; }
    public int SuccessCount { get; set; }
    public int ErrorCount { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<int> CreatedAds { get; set; } = new();
}

/// <summary>
/// 更新归因数据请求
/// </summary>
public class UpdateAttributionRequest
{
    public DateTime? DataDate { get; set; }
    public int? AdId { get; set; }
    
    // 基础信息
    public string? AdName { get; set; }
    public string? AdDescription { get; set; }
    public string? CampaignName { get; set; }
    public string? CampaignId { get; set; }
    public string? AdGroupName { get; set; }
    public string? AdGroupId { get; set; }
    public string? PlatformAdId { get; set; }
    public string? Status { get; set; }
    public string? AdType { get; set; }
    public string? CampaignType { get; set; }

    // 展示和点击
    public long? Impressions { get; set; }
    public long? Clicks { get; set; }
    public decimal? ClickThroughRate { get; set; }
    public long? Interactions { get; set; }
    public decimal? InteractionRate { get; set; }

    // 费用
    public decimal? Cost { get; set; }
    public decimal? AverageCpc { get; set; }
    public decimal? AverageCpm { get; set; }

    // 深度互动
    public long? DeepInteractions { get; set; }
    public decimal? DeepInteractionRate { get; set; }
    public decimal? AverageDeepInteractionCost { get; set; }

    // 展示相关
    public long? InvisibleImpressions { get; set; }
    public long? MeasurableImpressions { get; set; }
    public long? UnmeasurableImpressions { get; set; }
    public long? VisibleImpressions { get; set; }
    public long? VisibleClicks { get; set; }
    public decimal? AverageVisibleCpm { get; set; }

    // 会话
    public decimal? PagesPerSession { get; set; }
    public long? AverageSessionDuration { get; set; }
    public decimal? NewSessionRate { get; set; }
    public decimal? EngagedSessionRate { get; set; }
    public decimal? EventsPerSession { get; set; }
    public long? AverageEngagementTime { get; set; }

    // 转化
    public decimal? ConversionRate { get; set; }
    public long? Conversions { get; set; }
    public decimal? CostPerConversion { get; set; }
}
