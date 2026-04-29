using FS.Falcon.Abstract.ConfigSchema;
using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.Abstract.Permission;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Reflection;
using JW.Gazelle.Abstract.Extensions;
using Microsoft.Extensions.Options;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace FS.Falcon.AIAD.ConfigSchema
{
    public class ConfigManager : IConfigManager
    {

        private readonly Dictionary<string, ConfigMeta> _configMetas;

        private readonly Dictionary<string, ConfigValue> _platFormConfigValues;

        private readonly Dictionary<Guid, Dictionary<string, ConfigValue>> _tenantConfigValues;

        private readonly ICurrentTenant _currentTenant;
        private readonly IDbEntityOperater<ConfigValue> _entityOperater;
        private readonly ICurrentUser _currentUser;
        private readonly IDatabaseService _databaseService;
        
        // 用于线程安全的锁对象
        private readonly SemaphoreSlim _platformLock = new SemaphoreSlim(1, 1);
        private readonly Dictionary<Guid, SemaphoreSlim> _tenantLocks = new Dictionary<Guid, SemaphoreSlim>();

        public ConfigManager(ClassFinder classFinder, IDbEntityOperater<ConfigValue> entityOperater, ICurrentTenant currentTenant, ICurrentUser currentUser, IDatabaseServiceFactory databaseServiceFactory, Microsoft.Extensions.Options.IOptions<DatabaseOptions> databaseOptions) 
        {
            _currentTenant = currentTenant;
            _currentUser = currentUser;
            _configMetas = new Dictionary<string, ConfigMeta>();
            _platFormConfigValues = new Dictionary<string, ConfigValue>();
            _tenantConfigValues = new Dictionary<Guid, Dictionary<string, ConfigValue>>();

            var configTypes = classFinder.FindAllTypeWithAttribute<INeedConfig, ConfigItemAttribute>();

            foreach (var configType in configTypes) {
                var attrs = configType.GetCustomAttributes<ConfigItemAttribute>();

                foreach (var attr in attrs) {

                    _configMetas.Add(attr.Key, new ConfigMeta(attr));

                }


            }
            _entityOperater = entityOperater;
            
            // 创建数据库服务实例
            var dbOptions = databaseOptions.Value;
            _databaseService = databaseServiceFactory.Create(dbOptions.DatabaseType, dbOptions.ConnectionString);
        }

        /// <summary>
        /// 获取租户锁对象（线程安全）
        /// </summary>
        private SemaphoreSlim GetTenantLock(Guid tenantId)
        {
            lock (_tenantLocks)
            {
                if (!_tenantLocks.ContainsKey(tenantId))
                {
                    _tenantLocks[tenantId] = new SemaphoreSlim(1, 1);
                }
                return _tenantLocks[tenantId];
            }
        }

        /// <summary>
        /// 验证操作权限
        /// </summary>
        private void ValidatePermission(ConfigMeta meta, string operation)
        {
            // 如果是租户配置，检查租户ID是否存在
            if (meta.IsTenantConfig)
            {
                var tenantId = _currentTenant.TenantId;
                if (!tenantId.HasValue)
                {
                    throw new UnauthorizedAccessException(
                        $"操作配置项 '{meta.Key}' 失败：该配置项为租户配置，但当前上下文未指定租户ID");
                }
            }
            else
            {
                // 平台配置的权限检查
                if (!_currentUser.IsSet)
                {
                    throw new UnauthorizedAccessException(
                        $"操作配置项 '{meta.Key}' 失败：该配置项为平台配置，需要登录后才能操作");
                }

                // 读取操作只需要登录即可，设置/删除操作需要平台管理员权限
                if (operation != "读取" && !_currentUser.IsPlatformAdmin)
                {
                    throw new UnauthorizedAccessException(
                        $"操作配置项 '{meta.Key}' 失败：该配置项为平台配置，{operation}操作需要平台管理员权限");
                }
            }
        }

        /// <summary>
        /// 根据ConfigValueType和IsArray获取目标类型
        /// </summary>
        private Type GetTargetType(ConfigMeta meta)
        {
            if (meta.IsArray)
            {
                var elementType = GetElementType(meta.ValueType ?? ConfigValueType.String);
                return typeof(List<>).MakeGenericType(elementType);
            }
            else
            {
                return GetElementType(meta.ValueType ?? ConfigValueType.String);
            }
        }

        /// <summary>
        /// 根据ConfigValueType获取元素类型
        /// </summary>
        private Type GetElementType(ConfigValueType valueType)
        {
            return valueType switch
            {
                ConfigValueType.String => typeof(string),
                ConfigValueType.Number => typeof(double),
                ConfigValueType.Boolean => typeof(bool),
                ConfigValueType.DateTime => typeof(DateTime),
                ConfigValueType.Enum => typeof(string), // 枚举通常用字符串表示
                _ => typeof(string)
            };
        }

        /// <summary>
        /// 验证配置值是否符合元数据约束
        /// </summary>
        private void ValidateValue(object? value, ConfigMeta meta, string key)
        {
            // 必填验证
            if (meta.Required && value == null)
            {
                throw new ArgumentException($"配置项 '{key}' 是必填项，不能为 null", nameof(value));
            }

            // 如果值为 null 且不是必填，直接返回（允许 null）
            if (value == null)
            {
                return;
            }

            var valueType = meta.ValueType ?? ConfigValueType.String;

            // 数组类型验证
            if (meta.IsArray)
            {
                ValidateArrayValue(value, meta, key, valueType);
            }
            else
            {
                ValidateSingleValue(value, meta, key, valueType);
            }
        }

        /// <summary>
        /// 验证数组类型的值
        /// </summary>
        private void ValidateArrayValue(object value, ConfigMeta meta, string key, ConfigValueType valueType)
        {
            // 检查是否为集合类型
            if (!(value is IEnumerable enumerable))
            {
                throw new ArgumentException($"配置项 '{key}' 应为数组类型，但提供的值不是数组", nameof(value));
            }

            var list = enumerable.Cast<object>().ToList();
            var count = list.Count;

            // 验证数组元素数量
            if (meta.MinItems.HasValue && count < meta.MinItems.Value)
            {
                throw new ArgumentException(
                    $"配置项 '{key}' 的数组元素数量不能少于 {meta.MinItems.Value}，当前为 {count}", 
                    nameof(value));
            }

            if (meta.MaxItems.HasValue && count > meta.MaxItems.Value)
            {
                throw new ArgumentException(
                    $"配置项 '{key}' 的数组元素数量不能多于 {meta.MaxItems.Value}，当前为 {count}", 
                    nameof(value));
            }

            // 验证数组元素类型和值
            var elementType = GetElementType(valueType);
            foreach (var item in list)
            {
                if (item == null)
                {
                    throw new ArgumentException($"配置项 '{key}' 的数组元素不能为 null", nameof(value));
                }

                ValidateSingleValue(item, meta, key, valueType, isArrayElement: true);
            }
        }

        /// <summary>
        /// 验证单个值
        /// </summary>
        private void ValidateSingleValue(object value, ConfigMeta meta, string key, ConfigValueType valueType, bool isArrayElement = false)
        {
            switch (valueType)
            {
                case ConfigValueType.String:
                    ValidateStringValue(value, meta, key, isArrayElement);
                    break;

                case ConfigValueType.Number:
                    ValidateNumberValue(value, meta, key, isArrayElement);
                    break;

                case ConfigValueType.Boolean:
                    ValidateBooleanValue(value, key, isArrayElement);
                    break;

                case ConfigValueType.DateTime:
                    ValidateDateTimeValue(value, key, isArrayElement);
                    break;

                case ConfigValueType.Enum:
                    ValidateEnumValue(value, meta, key, isArrayElement);
                    break;

                default:
                    // 对于未知类型，只做基本类型检查
                    break;
            }
        }

        /// <summary>
        /// 验证字符串值
        /// </summary>
        private void ValidateStringValue(object value, ConfigMeta meta, string key, bool isArrayElement)
        {
            if (!(value is string strValue))
            {
                throw new ArgumentException(
                    $"配置项 '{key}' 应为字符串类型{(isArrayElement ? "（数组元素）" : "")}，但提供的值类型为 {value.GetType().Name}", 
                    nameof(value));
            }

            // 验证字符串长度
            if (meta.MinLength.HasValue && strValue.Length < meta.MinLength.Value)
            {
                throw new ArgumentException(
                    $"配置项 '{key}' 的字符串长度不能少于 {meta.MinLength.Value}，当前为 {strValue.Length}", 
                    nameof(value));
            }

            if (meta.MaxLength.HasValue && strValue.Length > meta.MaxLength.Value)
            {
                throw new ArgumentException(
                    $"配置项 '{key}' 的字符串长度不能多于 {meta.MaxLength.Value}，当前为 {strValue.Length}", 
                    nameof(value));
            }
        }

        /// <summary>
        /// 验证数字值
        /// </summary>
        private void ValidateNumberValue(object value, ConfigMeta meta, string key, bool isArrayElement)
        {
            double numValue;
            
            // 尝试转换为数字
            try
            {
                numValue = Convert.ToDouble(value);
            }
            catch
            {
                throw new ArgumentException(
                    $"配置项 '{key}' 应为数字类型{(isArrayElement ? "（数组元素）" : "")}，但提供的值类型为 {value.GetType().Name}", 
                    nameof(value));
            }

            // 验证数字范围
            if (meta.Minimum.HasValue && numValue < meta.Minimum.Value)
            {
                throw new ArgumentException(
                    $"配置项 '{key}' 的数值不能小于 {meta.Minimum.Value}，当前为 {numValue}", 
                    nameof(value));
            }

            if (meta.Maximum.HasValue && numValue > meta.Maximum.Value)
            {
                throw new ArgumentException(
                    $"配置项 '{key}' 的数值不能大于 {meta.Maximum.Value}，当前为 {numValue}", 
                    nameof(value));
            }
        }

        /// <summary>
        /// 验证布尔值
        /// </summary>
        private void ValidateBooleanValue(object value, string key, bool isArrayElement)
        {
            if (!(value is bool))
            {
                try
                {
                    Convert.ToBoolean(value);
                }
                catch
                {
                    throw new ArgumentException(
                        $"配置项 '{key}' 应为布尔类型{(isArrayElement ? "（数组元素）" : "")}，但提供的值类型为 {value.GetType().Name}", 
                        nameof(value));
                }
            }
        }

        /// <summary>
        /// 验证日期时间值
        /// </summary>
        private void ValidateDateTimeValue(object value, string key, bool isArrayElement)
        {
            if (!(value is DateTime))
            {
                try
                {
                    Convert.ToDateTime(value);
                }
                catch
                {
                    throw new ArgumentException(
                        $"配置项 '{key}' 应为日期时间类型{(isArrayElement ? "（数组元素）" : "")}，但提供的值类型为 {value.GetType().Name}", 
                        nameof(value));
                }
            }
        }

        /// <summary>
        /// 验证枚举值
        /// </summary>
        private void ValidateEnumValue(object value, ConfigMeta meta, string key, bool isArrayElement)
        {
            string enumValue;
            
            // 转换为字符串
            if (value is string str)
            {
                enumValue = str;
            }
            else
            {
                enumValue = value.ToString() ?? string.Empty;
            }

            // 检查枚举项是否存在
            if (meta.Enum == null || meta.Enum.Length == 0)
            {
                throw new InvalidOperationException($"配置项 '{key}' 定义为枚举类型，但未定义枚举项");
            }

            var isValid = meta.Enum.Any(e => 
                e.Value.Equals(enumValue, StringComparison.OrdinalIgnoreCase) ||
                e.Index.ToString() == enumValue ||
                e.DisplayName.Equals(enumValue, StringComparison.OrdinalIgnoreCase));

            if (!isValid)
            {
                var validValues = string.Join(", ", meta.Enum.Select(e => e.Value));
                throw new ArgumentException(
                    $"配置项 '{key}' 的枚举值 '{enumValue}' 无效{(isArrayElement ? "（数组元素）" : "")}。有效值：{validValues}", 
                    nameof(value));
            }
        }

        /// <summary>
        /// 从内存缓存获取配置值
        /// </summary>
        private ConfigValue? GetFromCache(string key, bool isTenantConfig, Guid? tenantId)
        {
            if (isTenantConfig && tenantId.HasValue)
            {
                if (_tenantConfigValues.TryGetValue(tenantId.Value, out var tenantDict))
                {
                    tenantDict.TryGetValue(key, out var value);
                    return value;
                }
            }
            else
            {
                _platFormConfigValues.TryGetValue(key, out var value);
                return value;
            }
            return null;
        }

        /// <summary>
        /// 将配置值添加到缓存
        /// </summary>
        private void AddToCache(ConfigValue configValue, bool isTenantConfig, Guid? tenantId)
        {
            if (isTenantConfig && tenantId.HasValue)
            {
                if (!_tenantConfigValues.ContainsKey(tenantId.Value))
                {
                    _tenantConfigValues[tenantId.Value] = new Dictionary<string, ConfigValue>();
                }
                _tenantConfigValues[tenantId.Value][configValue.Key] = configValue;
            }
            else
            {
                _platFormConfigValues[configValue.Key] = configValue;
            }
        }

        /// <summary>
        /// 将反序列化结果转换为目标类型（处理字符串到数字的转换）
        /// </summary>
        private object? ConvertResultToTargetType(object? result, ConfigMeta meta, Type targetType)
        {
            if (result == null)
            {
                return null;
            }

            // 如果结果已经是目标类型，直接返回
            if (targetType.IsAssignableFrom(result.GetType()))
            {
                return result;
            }

            // 如果结果是字符串，但目标类型是数字类型，尝试转换
            if (result is string strValue && meta.ValueType == ConfigValueType.Number)
            {
                try
                {
                    if (meta.IsArray)
                    {
                        // 数组类型：尝试解析为数字数组
                        // 这里假设数组元素都是数字字符串
                        return result; // 数组的转换比较复杂，暂时返回原值
                    }
                    else
                    {
                        // 单个数字：尝试转换为 double
                        if (double.TryParse(strValue, out var doubleValue))
                        {
                            return doubleValue;
                        }
                    }
                }
                catch
                {
                    // 转换失败，返回原值
                }
            }

            return result;
        }

        /// <summary>
        /// 从缓存移除配置值
        /// </summary>
        private void RemoveFromCache(string key, bool isTenantConfig, Guid? tenantId)
        {
            if (isTenantConfig && tenantId.HasValue)
            {
                if (_tenantConfigValues.TryGetValue(tenantId.Value, out var tenantDict))
                {
                    tenantDict.Remove(key);
                }
            }
            else
            {
                _platFormConfigValues.Remove(key);
            }
        }

        /// <summary>
        /// 从数据库查询配置值
        /// </summary>
        private async Task<ConfigValue?> QueryFromDatabaseAsync(string key, bool isTenantConfig, Guid? tenantId, CancellationToken cancellationToken)
        {
            // 对于平台配置（TenantId IS NULL），直接使用数据库服务查询，避免多租户自动过滤
            // 因为 ConfigValue 实现了 ITenant，entityOperater 会自动添加租户过滤，导致 TenantId IS NULL 查询失败
            
            if (isTenantConfig && tenantId.HasValue)
            {
                // 租户配置：使用 entityOperater，会自动添加租户过滤
                string whereClause = "Key = @Key AND TenantId = @TenantId";
                object parameters = new { Key = key, TenantId = tenantId.Value };
                return await _entityOperater.QueryFirstOrDefaultAsync(whereClause, parameters, cancellationToken);
            }
            else
            {
                // 平台配置：直接使用数据库服务，避免多租户自动过滤
                string sql = "SELECT * FROM ConfigValues WHERE Key = @Key AND TenantId IS NULL";
                var parameters = new { Key = key };
                
                // 使用原始数据库服务，避免多租户过滤干扰 TenantId IS NULL 的查询
                var results = await _databaseService.QueryAsync<ConfigValue>(sql, parameters, cancellationToken);
                return results.FirstOrDefault();
            }
        }

        public async Task DeleteValueAsync(string key, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("配置键不能为空", nameof(key));
            }

            if (!_configMetas.TryGetValue(key, out var meta))
            {
                throw new KeyNotFoundException($"配置项 '{key}' 不存在");
            }

            // 验证权限
            ValidatePermission(meta, "删除");

            var tenantId = _currentTenant.TenantId;
            var isTenantConfig = meta.IsTenantConfig;
            var lockObj = isTenantConfig && tenantId.HasValue 
                ? GetTenantLock(tenantId.Value) 
                : _platformLock;

            await lockObj.WaitAsync(cancellationToken);
            try
            {
                // 先从缓存获取，用于回滚
                var cachedValue = GetFromCache(key, isTenantConfig, tenantId);

                // 从数据库查询，确认存在
                var dbValue = await QueryFromDatabaseAsync(key, isTenantConfig, tenantId, cancellationToken);
                
                if (dbValue == null)
                {
                    // 如果数据库不存在，但缓存存在，清理缓存
                    if (cachedValue != null)
                    {
                        RemoveFromCache(key, isTenantConfig, tenantId);
                    }
                    return; // 已经不存在，直接返回
                }

                // 先删除数据库
                var deletedCount = await _entityOperater.DeleteAsync(dbValue.Id, cancellationToken);
                
                if (deletedCount <= 0)
                {
                    throw new InvalidOperationException($"删除配置项 '{key}' 失败：数据库删除操作未成功");
                }

                // 数据库删除成功，再删除缓存
                try
                {
                    RemoveFromCache(key, isTenantConfig, tenantId);
                }
                catch (Exception ex)
                {
                    // 缓存删除失败，尝试恢复数据库（回滚）
                    try
                    {
                        // 重新插入数据库记录
                        dbValue.Id = 0; // 重置ID以便重新插入
                        await _entityOperater.InsertAsync(dbValue, cancellationToken);
                    }
                    catch (Exception rollbackEx)
                    {
                        throw new InvalidOperationException(
                            $"删除配置项 '{key}' 时发生严重错误：缓存删除失败，且数据库回滚也失败。原始错误：{ex.Message}，回滚错误：{rollbackEx.Message}", 
                            ex);
                    }
                    throw new InvalidOperationException($"删除配置项 '{key}' 失败：缓存删除失败", ex);
                }
            }
            finally
            {
                lockObj.Release();
            }
        }

        public async Task<List<ConfigMeta>?> GetAllMetadataAsync(CancellationToken cancellationToken = default)
        {
            if (!_configMetas.Values.Any())
            {
                return null;
            
            }
            return _configMetas.Values.ToList();
        }

        public async Task<T?> GetValueAsync<T>(string key, CancellationToken cancellationToken = default)
        {
            var result = await GetValueAsync(key, cancellationToken);
            if (result == null)
            {
                return default(T);
            }

            if (result is T typedResult)
            {
                return typedResult;
            }

            // 尝试类型转换
            try
            {
                return (T)Convert.ChangeType(result, typeof(T));
            }
            catch
            {
                // 如果转换失败，检查目标类型是否为可空数字类型
                var targetType = typeof(T);
                var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;
                
                // 如果是数字类型且结果为字符串，尝试直接解析
                if (result is string strValue)
                {
                    if (underlyingType == typeof(double) || underlyingType == typeof(float) || 
                        underlyingType == typeof(decimal) || underlyingType == typeof(int) || 
                        underlyingType == typeof(long) || underlyingType == typeof(short) ||
                        underlyingType == typeof(byte) || underlyingType == typeof(uint) ||
                        underlyingType == typeof(ulong) || underlyingType == typeof(ushort))
                    {
                        try
                        {
                            var converted = Convert.ChangeType(strValue, underlyingType);
                            return (T)converted;
                        }
                        catch
                        {
                            // 解析失败，继续尝试JSON反序列化
                        }
                    }
                }
                
                // 如果转换失败，尝试JSON反序列化
                var json = result.ToJson();
                return json.FromJsonToObj<T>();
            }
        }

        public async Task<object?> GetValueAsync(string key, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("配置键不能为空", nameof(key));
            }

            if (!_configMetas.TryGetValue(key, out var meta))
            {
                throw new KeyNotFoundException($"配置项 '{key}' 不存在");
            }

            // 验证权限
            ValidatePermission(meta, "读取");

            var tenantId = _currentTenant.TenantId;
            var isTenantConfig = meta.IsTenantConfig;
            var lockObj = isTenantConfig && tenantId.HasValue 
                ? GetTenantLock(tenantId.Value) 
                : _platformLock;

            await lockObj.WaitAsync(cancellationToken);
            try
            {
                // 先从内存缓存获取
                var cachedValue = GetFromCache(key, isTenantConfig, tenantId);
                
                if (cachedValue != null && !string.IsNullOrWhiteSpace(cachedValue.ValueJson))
                {
                    // 缓存命中，直接返回
                    var targetType = GetTargetType(meta);
                    var result = cachedValue.ValueJson.FromJsonToObj(targetType);
                    // 如果反序列化结果为字符串，但目标类型是数字，尝试转换
                    return ConvertResultToTargetType(result, meta, targetType);
                }

                // 缓存未命中，从数据库查询
                var dbValue = await QueryFromDatabaseAsync(key, isTenantConfig, tenantId, cancellationToken);
                
                if (dbValue == null)
                {
                    // 数据库也没有，返回默认值
                    return meta.DefaultValue;
                }

                // 查询到数据，添加到缓存
                AddToCache(dbValue, isTenantConfig, tenantId);

                // 反序列化并返回
                if (string.IsNullOrWhiteSpace(dbValue.ValueJson))
                {
                    return meta.DefaultValue;
                }

                var targetType2 = GetTargetType(meta);
                var result2 = dbValue.ValueJson.FromJsonToObj(targetType2);
                // 如果反序列化结果为字符串，但目标类型是数字，尝试转换
                return ConvertResultToTargetType(result2, meta, targetType2);
            }
            finally
            {
                lockObj.Release();
            }
        }

        public async Task SetValueAsync(string key, object? value, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("配置键不能为空", nameof(key));
            }

            if (!_configMetas.TryGetValue(key, out var meta))
            {
                throw new KeyNotFoundException($"配置项 '{key}' 不存在");
            }

            // 验证权限
            ValidatePermission(meta, "设置");

            // 根据元数据验证值
            ValidateValue(value, meta, key);

            var tenantId = _currentTenant.TenantId;
            var isTenantConfig = meta.IsTenantConfig;
            var lockObj = isTenantConfig && tenantId.HasValue 
                ? GetTenantLock(tenantId.Value) 
                : _platformLock;

            await lockObj.WaitAsync(cancellationToken);
            try
            {
                // 序列化值
                string? valueJson = value?.ToJson();

                // 先根据条件删除现有配置（如果存在）
                string deleteSql;
                object deleteParameters;
                
                if (isTenantConfig && tenantId.HasValue)
                {
                    // 租户配置：根据 Key 和 TenantId 删除
                    deleteSql = "DELETE FROM ConfigValues WHERE Key = @Key AND TenantId = @TenantId";
                    deleteParameters = new { Key = key, TenantId = tenantId.Value };
                }
                else
                {
                    // 平台配置：根据 Key 和 TenantId IS NULL 删除
                    deleteSql = "DELETE FROM ConfigValues WHERE Key = @Key AND TenantId IS NULL";
                    deleteParameters = new { Key = key };
                }

                // 执行删除（无论是否存在都会执行，如果不存在则删除0条记录）
                await _databaseService.ExecuteAsync(deleteSql, deleteParameters, cancellationToken);
                
                // 删除缓存（如果存在）
                RemoveFromCache(key, isTenantConfig, tenantId);

                // 添加新配置
                var configValue = new ConfigValue
                {
                    Key = key,
                    ValueJson = valueJson,
                    TenantId = isTenantConfig ? tenantId : null,
                    MetadataId = 0, // 预留字段，当前配置元数据通过代码特性定义，未存储在数据库中
                    CreatedAt = DateTime.UtcNow
                };

                var insertedId = await _entityOperater.InsertAsync(configValue, cancellationToken);
                if (insertedId <= 0)
                {
                    throw new InvalidOperationException($"创建配置项 '{key}' 失败：数据库插入操作未成功");
                }

                // 数据库操作成功，更新缓存
                try
                {
                    AddToCache(configValue, isTenantConfig, tenantId);
                }
                catch (Exception)
                {
                    // 缓存更新失败，但不影响数据库操作（数据库已成功保存）
                }
            }
            finally
            {
                lockObj.Release();
            }
        }

        /// <summary>
        /// 获取配置值（系统内部调用，跳过权限检查）
        /// </summary>
        public async Task<object?> GetValueWithoutPermissionCheckAsync(string key, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("配置键不能为空", nameof(key));
            }

            if (!_configMetas.TryGetValue(key, out var meta))
            {
                throw new KeyNotFoundException($"配置项 '{key}' 不存在");
            }

            // 跳过权限验证，直接获取配置值
            var tenantId = _currentTenant.TenantId;
            var isTenantConfig = meta.IsTenantConfig;
            var lockObj = isTenantConfig && tenantId.HasValue 
                ? GetTenantLock(tenantId.Value) 
                : _platformLock;

            await lockObj.WaitAsync(cancellationToken);
            try
            {
                // 先从内存缓存获取
                var cachedValue = GetFromCache(key, isTenantConfig, tenantId);
                
                if (cachedValue != null && !string.IsNullOrWhiteSpace(cachedValue.ValueJson))
                {
                    // 缓存命中，直接返回
                    var targetType = GetTargetType(meta);
                    var result = cachedValue.ValueJson.FromJsonToObj(targetType);
                    // 如果反序列化结果为字符串，但目标类型是数字，尝试转换
                    return ConvertResultToTargetType(result, meta, targetType);
                }

                // 缓存未命中，从数据库查询
                var dbValue = await QueryFromDatabaseAsync(key, isTenantConfig, tenantId, cancellationToken);
                
                if (dbValue == null)
                {
                    // 数据库也没有，返回默认值
                    return meta.DefaultValue;
                }

                // 查询到数据，添加到缓存
                AddToCache(dbValue, isTenantConfig, tenantId);

                // 反序列化并返回
                if (string.IsNullOrWhiteSpace(dbValue.ValueJson))
                {
                    return meta.DefaultValue;
                }

                var targetType2 = GetTargetType(meta);
                var result2 = dbValue.ValueJson.FromJsonToObj(targetType2);
                // 如果反序列化结果为字符串，但目标类型是数字，尝试转换
                return ConvertResultToTargetType(result2, meta, targetType2);
            }
            finally
            {
                lockObj.Release();
            }
        }

        /// <summary>
        /// 获取配置值（系统内部调用，跳过权限检查）
        /// </summary>
        public async Task<T?> GetValueWithoutPermissionCheckAsync<T>(string key, CancellationToken cancellationToken = default)
        {
            var result = await GetValueWithoutPermissionCheckAsync(key, cancellationToken);
            if (result == null)
            {
                return default(T);
            }

            if (result is T typedResult)
            {
                return typedResult;
            }

            // 尝试类型转换
            try
            {
                return (T)Convert.ChangeType(result, typeof(T));
            }
            catch
            {
                // 如果转换失败，检查目标类型是否为可空数字类型
                var targetType = typeof(T);
                var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;
                
                // 如果是数字类型且结果为字符串，尝试直接解析
                if (result is string strValue)
                {
                    if (underlyingType == typeof(double) || underlyingType == typeof(float) || 
                        underlyingType == typeof(decimal) || underlyingType == typeof(int) || 
                        underlyingType == typeof(long) || underlyingType == typeof(short) ||
                        underlyingType == typeof(byte) || underlyingType == typeof(uint) ||
                        underlyingType == typeof(ulong) || underlyingType == typeof(ushort))
                    {
                        try
                        {
                            var converted = Convert.ChangeType(strValue, underlyingType);
                            return (T)converted;
                        }
                        catch
                        {
                            // 解析失败，继续尝试JSON反序列化
                        }
                    }
                }
                
                // 如果转换失败，尝试JSON反序列化
                var json = result.ToJson();
                return json.FromJsonToObj<T>();
            }
        }
    }
}
