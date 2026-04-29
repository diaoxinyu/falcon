using FS.Falcon.Abstract.ConfigSchema;
using FS.Falcon.Abstract.Domain;
using FS.Falcon.Abstract.Permission;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace FS.Falcon.AIAD.Apis;

/// <summary>
/// 配置管理 API
/// </summary>
[ApiRoute("/config")]
public class ConfigApi : IWebApi
{
    private readonly IConfigManager _configManager;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<ConfigApi> _logger;
    
    public ConfigApi(
        IConfigManager configManager,
        ICurrentUser currentUser,
        ILogger<ConfigApi> logger)
    {
        _configManager = configManager;
        _currentUser = currentUser;
        _logger = logger;
    }
    
    /// <summary>
    /// GET /api/config/metadata - 获取所有配置元数据
    /// </summary>
    [HttpGet("metadata")]
    public async Task<object> GetAllMetadata()
    {
        var metadata = await _configManager.GetAllMetadataAsync();
        return metadata ?? new List<ConfigMeta>();
    }
    
    /// <summary>
    /// GET /api/config/value/{key} - 获取配置值
    /// </summary>
    [HttpGet("value/{key}")]
    public async Task<object> GetValue([FromRoute] string key)
    {
        try
        {
            var value = await _configManager.GetValueAsync(key);
            return new { key, value };
        }
        catch (KeyNotFoundException)
        {
            throw new KeyNotFoundException($"配置项 '{key}' 不存在");
        }
    }
    
    /// <summary>
    /// PUT /api/config/value/{key} - 设置配置值
    /// </summary>
    [HttpPut("value/{key}")]
    public async Task<object> SetValue([FromRoute] string key, [FromBody] SetConfigValueRequest request)
    {
        try
        {
            // 转换 JsonElement 为实际类型
            object? convertedValue = await ConvertJsonElementAsync(request.value, key);
            
            await _configManager.SetValueAsync(key, convertedValue);
            _logger.LogInformation("配置项 '{Key}' 已更新", key);
            return new { success = true, message = "配置已保存" };
        }
        catch (KeyNotFoundException ex)
        {
            throw new KeyNotFoundException(ex.Message);
        }
        catch (ArgumentException ex)
        {
            throw new ArgumentException(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new UnauthorizedAccessException(ex.Message);
        }
    }
    
    /// <summary>
    /// 将 JsonElement 转换为实际类型
    /// </summary>
    private async Task<object?> ConvertJsonElementAsync(object? value, string key)
    {
        if (value == null)
        {
            return null;
        }

        // 如果不是 JsonElement，直接返回
        if (value is not JsonElement jsonElement)
        {
            return value;
        }

        // 获取配置元数据以确定目标类型
        var metadata = await _configManager.GetAllMetadataAsync();
        if (metadata == null)
        {
            return value;
        }

        var meta = metadata.FirstOrDefault(m => m.Key == key);
        if (meta == null)
        {
            return value;
        }

        var valueType = meta.ValueType ?? ConfigValueType.String;

        // 处理数组类型
        if (meta.IsArray)
        {
            if (jsonElement.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException($"配置项 '{key}' 应为数组类型，但提供的值不是数组");
            }

            var list = new List<object?>();
            foreach (var element in jsonElement.EnumerateArray())
            {
                var convertedItem = ConvertJsonElementByType(element, valueType, key, isArrayElement: true);
                list.Add(convertedItem);
            }
            return list;
        }

        // 处理单个值
        return ConvertJsonElementByType(jsonElement, valueType, key, isArrayElement: false);
    }

    /// <summary>
    /// 根据类型转换 JsonElement
    /// </summary>
    private object? ConvertJsonElementByType(JsonElement jsonElement, ConfigValueType valueType, string key, bool isArrayElement)
    {
        try
        {
            return valueType switch
            {
                ConfigValueType.String => jsonElement.ValueKind == JsonValueKind.String 
                    ? jsonElement.GetString() 
                    : jsonElement.ToString(),
                ConfigValueType.Number => jsonElement.ValueKind == JsonValueKind.Number 
                    ? jsonElement.GetDouble() 
                    : (jsonElement.ValueKind == JsonValueKind.String && double.TryParse(jsonElement.GetString(), out var num)
                        ? num 
                        : throw new ArgumentException($"配置项 '{key}' 无法转换为数字类型{(isArrayElement ? "（数组元素）" : "")}")),
                ConfigValueType.Boolean => jsonElement.ValueKind == JsonValueKind.True || jsonElement.ValueKind == JsonValueKind.False 
                    ? jsonElement.GetBoolean() 
                    : (jsonElement.ValueKind == JsonValueKind.String && bool.TryParse(jsonElement.GetString(), out var boolVal)
                        ? boolVal
                        : throw new ArgumentException($"配置项 '{key}' 无法转换为布尔类型{(isArrayElement ? "（数组元素）" : "")}")),
                ConfigValueType.DateTime => jsonElement.ValueKind == JsonValueKind.String 
                    ? (DateTime.TryParse(jsonElement.GetString(), out var dt) 
                        ? dt 
                        : throw new ArgumentException($"配置项 '{key}' 无法转换为日期时间类型{(isArrayElement ? "（数组元素）" : "")}"))
                    : throw new ArgumentException($"配置项 '{key}' 无法转换为日期时间类型{(isArrayElement ? "（数组元素）" : "")}"),
                ConfigValueType.Enum => jsonElement.ValueKind == JsonValueKind.String 
                    ? jsonElement.GetString() 
                    : jsonElement.ToString(),
                _ => jsonElement.ValueKind == JsonValueKind.String 
                    ? jsonElement.GetString() 
                    : jsonElement.ToString()
            };
        }
        catch (Exception ex) when (ex is not ArgumentException)
        {
            // 如果转换失败，尝试直接转换为字符串
            _logger.LogWarning(ex, "配置项 '{Key}' 的 JsonElement 转换失败，尝试转换为字符串", key);
            return jsonElement.ValueKind == JsonValueKind.String 
                ? jsonElement.GetString() 
                : jsonElement.ToString();
        }
    }
    
    /// <summary>
    /// DELETE /api/config/value/{key} - 删除配置值
    /// </summary>
    [HttpDelete("value/{key}")]
    public async Task<object> DeleteValue([FromRoute] string key)
    {
        try
        {
            await _configManager.DeleteValueAsync(key);
            _logger.LogInformation("配置项 '{Key}' 已删除", key);
            return new { success = true, message = "配置已删除" };
        }
        catch (KeyNotFoundException ex)
        {
            throw new KeyNotFoundException(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new UnauthorizedAccessException(ex.Message);
        }
    }
    
    /// <summary>
    /// GET /api/config/values - 批量获取配置值（用于初始化表单）
    /// </summary>
    [HttpGet("values")]
    public async Task<object> GetValues([FromQuery] string? configType = null)
    {
        // configType: "platform" 或 "tenant"
        var isTenantConfig = configType == "tenant";
        
        var metadata = await _configManager.GetAllMetadataAsync();
        if (metadata == null || metadata.Count == 0)
        {
            return new Dictionary<string, object>();
        }
        
        // 过滤出对应类型的配置
        var filteredMetadata = metadata.Where(m => m.IsTenantConfig == isTenantConfig).ToList();
        
        var values = new Dictionary<string, object?>();
        foreach (var meta in filteredMetadata)
        {
            try
            {
                var value = await _configManager.GetValueAsync(meta.Key);
                values[meta.Key] = value ?? meta.DefaultValue;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "获取配置项 '{Key}' 的值失败，使用默认值", meta.Key);
                values[meta.Key] = meta.DefaultValue;
            }
        }
        
        return values;
    }
}

/// <summary>
/// 设置配置值请求
/// </summary>
public class SetConfigValueRequest
{
    public object? value { get; set; }
}

