using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Reflection;
using System.Text;
using System.Linq;

namespace FS.Falcon.Core.Domain
{
    /// <summary>
    /// 数据库实体操作基类（抽象类）
    /// 提供通用的 CRUD 操作，子类可以重写特定方法以实现定制化逻辑
    /// </summary>
    public abstract class DbEntityOperater<T> : IDbEntityOperater<T> where T : IDbEntity
    {
        protected readonly IDatabaseService _databaseService;
        protected readonly ILogger<DbEntityOperater<T>> _logger;
        protected readonly string _tableName;
        protected readonly PropertyInfo? _keyProperty;
        protected readonly bool _keyIsAutoIncrement;
        protected readonly List<PropertyInfo> _properties;
        protected readonly DatabaseType _databaseType;
        protected readonly bool _isMultiTenant;
        protected readonly ICurrentTenant? _currentTenant;
        protected readonly PropertyInfo? _tenantIdProperty;

        protected DbEntityOperater(
            IDatabaseServiceFactory databaseServiceFactory,
            IOptions<DatabaseOptions> options,
            ILogger<DbEntityOperater<T>> logger,
            ICurrentTenant? currentTenant = null)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            
            if (databaseServiceFactory == null)
                throw new ArgumentNullException(nameof(databaseServiceFactory));

            if (options == null || options.Value == null)
                throw new ArgumentNullException(nameof(options));

            var databaseOptions = options.Value;
            databaseOptions.Validate();
            
            _databaseType = databaseOptions.DatabaseType;

            // 通过 Factory 创建数据库服务（参数传入方式）
            _databaseService = databaseServiceFactory.Create(databaseOptions.DatabaseType, databaseOptions.ConnectionString);

            // 获取表名
            var tableAttr = typeof(T).GetCustomAttribute<TableAttribute>();
            _tableName = tableAttr?.Name ?? typeof(T).Name;

            // 获取实体属性
            _properties = typeof(T)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetCustomAttribute<IgnoreAttribute>(false) == null)
                .ToList();

            // 查找主键属性
            _keyProperty = _properties.FirstOrDefault(p => p.GetCustomAttribute<KeyAttribute>(false) != null)
                ?? _properties.FirstOrDefault(p => p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase));

            // 检查主键是否自增
            _keyIsAutoIncrement = _keyProperty?.GetCustomAttribute<AutoIncrementAttribute>(false) != null;

            // 检测实体是否支持多租户
            _isMultiTenant = typeof(ITenant).IsAssignableFrom(typeof(T));
            _currentTenant = currentTenant;
            
            if (_isMultiTenant)
            {
                // 查找 TenantId 属性
                _tenantIdProperty = _properties.FirstOrDefault(p => 
                    p.Name.Equals("TenantId", StringComparison.OrdinalIgnoreCase));
                
                if (_tenantIdProperty == null)
                {
                    _logger.LogWarning("实体 {EntityType} 实现了 ITenant 接口，但未找到 TenantId 属性", typeof(T).Name);
                }
                else
                {
                    _logger.LogDebug("实体 {EntityType} 支持多租户，TenantId 属性: {PropertyName}", 
                        typeof(T).Name, _tenantIdProperty.Name);
                }
            }
        }

        public virtual async Task InitializeTableAsync(CancellationToken cancellationToken = default)
        {
            if (await TableExistsAsync(cancellationToken))
            {
                _logger.LogDebug("表 {TableName} 已存在，跳过创建", _tableName);
                return;
            }

            var createTableSql = GenerateCreateTableSql();
            await _databaseService.ExecuteAsync(createTableSql, null, cancellationToken);
            _logger.LogInformation("成功创建表: {TableName}", _tableName);
        }

        public virtual async Task<bool> TableExistsAsync(CancellationToken cancellationToken = default)
        {
            // 默认实现：尝试查询表，如果失败则认为不存在
            // 子类可以重写此方法以实现特定数据库的表存在检查
            try
            {
                var sql = GetTableExistsSql();
                var result = await _databaseService.QueryFirstOrDefaultAsync<int>(sql, null, cancellationToken);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public virtual async Task<int> InsertAsync(T entity, CancellationToken cancellationToken = default)
        {
            // 如果是多租户实体，自动设置租户ID
            if (_isMultiTenant && _currentTenant?.TenantId != null && _tenantIdProperty != null)
            {
                var tenantEntity = entity as ITenant;
                if (tenantEntity != null && (!tenantEntity.TenantId.HasValue || tenantEntity.TenantId.Value == Guid.Empty))
                {
                    tenantEntity.TenantId = _currentTenant.TenantId;
                }
            }

            var columns = _properties.Where(p => p != _keyProperty || !_keyIsAutoIncrement).ToList();
            var columnNames = string.Join(", ", columns.Select(p => GetColumnName(p)));
            var parameterNames = string.Join(", ", columns.Select(p => "@" + p.Name));

            var parameters = new Dictionary<string, object?>();
            foreach (var prop in columns)
            {
                parameters[prop.Name] = prop.GetValue(entity);
            }

            // 根据数据库类型构建获取最后插入ID的SQL语句
            string sql;
            switch (_databaseType)
            {
                case DatabaseType.Sqlite:
                    sql = $"INSERT INTO {_tableName} ({columnNames}) VALUES ({parameterNames}); SELECT last_insert_rowid();";
                    break;
                case DatabaseType.MySql:
                    sql = $"INSERT INTO {_tableName} ({columnNames}) VALUES ({parameterNames}); SELECT LAST_INSERT_ID();";
                    break;
                case DatabaseType.SqlServer:
                    sql = $"INSERT INTO {_tableName} ({columnNames}) OUTPUT INSERTED.{GetColumnName(_keyProperty!)} VALUES ({parameterNames});";
                    break;
                case DatabaseType.PostgreSql:
                    sql = $"INSERT INTO {_tableName} ({columnNames}) VALUES ({parameterNames}) RETURNING {GetColumnName(_keyProperty!)};";
                    break;
                default:
                    // 对于不支持的数据库类型，执行INSERT并返回受影响的行数
                    sql = $"INSERT INTO {_tableName} ({columnNames}) VALUES ({parameterNames})";
                    await _databaseService.ExecuteAsync(sql, parameters, cancellationToken);
                    return 1;
            }

            // 执行INSERT并获取最后插入的ID
            var insertedId = await _databaseService.ExecuteScalarAsync<long>(sql, parameters, cancellationToken);
            
            // 将ID设置到实体中
            if (_keyProperty != null && _keyIsAutoIncrement)
            {
                _keyProperty.SetValue(entity, Convert.ChangeType(insertedId, _keyProperty.PropertyType));
            }
            
            return (int)insertedId;
        }

        public virtual async Task<int> InsertBatchAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        {
            var entitiesList = entities.ToList();
            if (!entitiesList.Any())
                return 0;

            var columns = _properties.Where(p => p != _keyProperty || !_keyIsAutoIncrement).ToList();
            var columnNames = string.Join(", ", columns.Select(p => GetColumnName(p)));

            var sqlBuilder = new StringBuilder();
            sqlBuilder.Append($"INSERT INTO {_tableName} ({columnNames}) VALUES ");

            var parameters = new Dictionary<string, object?>();
            var valueParts = new List<string>();

            for (int i = 0; i < entitiesList.Count; i++)
            {
                var entity = entitiesList[i];
                var paramNames = columns.Select((p, idx) => $"@p{i}_{idx}").ToList();
                valueParts.Add($"({string.Join(", ", paramNames)})");

                for (int j = 0; j < columns.Count; j++)
                {
                    parameters[$"p{i}_{j}"] = columns[j].GetValue(entity);
                }
            }

            sqlBuilder.Append(string.Join(", ", valueParts));
            var sql = sqlBuilder.ToString();

            return await _databaseService.ExecuteAsync(sql, parameters, cancellationToken);
        }

        public virtual async Task<int> UpdateAsync(T entity, CancellationToken cancellationToken = default)
        {
            if (_keyProperty == null)
                throw new InvalidOperationException($"实体 {typeof(T).Name} 没有定义主键，无法执行更新操作");

            // 如果是多租户实体，验证租户ID匹配
            if (_isMultiTenant && _currentTenant?.TenantId != null && _tenantIdProperty != null)
            {
                var tenantEntity = entity as ITenant;
                if (tenantEntity != null && tenantEntity.TenantId != _currentTenant.TenantId)
                {
                    throw new UnauthorizedAccessException(
                        $"不能更新其他租户的数据。当前租户: {_currentTenant.TenantId}, 实体租户: {tenantEntity.TenantId}");
                }
            }

            var keyValue = _keyProperty.GetValue(entity);
            // 检查主键值是否有效（null）
            // 注意：对于值类型，0 可能是有效的 ID（虽然不常见），所以只检查 null
            if (keyValue == null)
                throw new ArgumentException("主键值不能为空", nameof(entity));

            var columns = _properties.Where(p => p != _keyProperty).ToList();
            var keyColumn = GetColumnName(_keyProperty);
            var setClause = string.Join(", ", columns.Select(p => $"{GetColumnName(p)} = @{p.Name}"));

            var sql = $"UPDATE {_tableName} SET {setClause} WHERE {keyColumn} = @Key";
            
            // 如果是多租户实体，添加租户过滤（确保只能更新当前租户的数据）
            if (_isMultiTenant && _currentTenant?.TenantId != null && _tenantIdProperty != null)
            {
                var tenantIdColumn = GetColumnName(_tenantIdProperty);
                sql += $" AND {tenantIdColumn} = @TenantId";
            }

            var parameters = new Dictionary<string, object?>
            {
                ["Key"] = keyValue
            };
            foreach (var prop in columns)
            {
                parameters[prop.Name] = prop.GetValue(entity);
            }
            
            if (_isMultiTenant && _currentTenant?.TenantId != null && _tenantIdProperty != null)
            {
                parameters["TenantId"] = _currentTenant.TenantId;
            }

            return await _databaseService.ExecuteAsync(sql, parameters, cancellationToken);
        }

        public virtual async Task<int> DeleteAsync(object key, CancellationToken cancellationToken = default)
        {
            if (_keyProperty == null)
                throw new InvalidOperationException($"实体 {typeof(T).Name} 没有定义主键，无法执行删除操作");

            var keyColumn = GetColumnName(_keyProperty);
            var sql = $"DELETE FROM {_tableName} WHERE {keyColumn} = @Key";
            
            // 如果是多租户实体，添加租户过滤
            if (_isMultiTenant && _currentTenant?.TenantId != null && _tenantIdProperty != null)
            {
                var tenantIdColumn = GetColumnName(_tenantIdProperty);
                sql += $" AND {tenantIdColumn} = @TenantId";
                return await _databaseService.ExecuteAsync(sql, 
                    new { Key = key, TenantId = _currentTenant.TenantId }, cancellationToken);
            }
            
            return await _databaseService.ExecuteAsync(sql, new { Key = key }, cancellationToken);
        }

        public virtual async Task<T?> GetByIdAsync(object key, CancellationToken cancellationToken = default)
        {
            if (_keyProperty == null)
                throw new InvalidOperationException($"实体 {typeof(T).Name} 没有定义主键，无法执行查询操作");

            var selectClause = GenerateSelectClause();
            var keyColumn = GetColumnName(_keyProperty);
            var sql = $"SELECT {selectClause} FROM {_tableName} WHERE {keyColumn} = @Key";
            
            // 如果是多租户实体，添加租户过滤
            if (_isMultiTenant && _currentTenant?.TenantId != null && _tenantIdProperty != null)
            {
                var tenantIdColumn = GetColumnName(_tenantIdProperty);
                sql += $" AND {tenantIdColumn} = @TenantId";
                return await _databaseService.QueryFirstOrDefaultAsync<T>(sql, 
                    new { Key = key, TenantId = _currentTenant.TenantId }, cancellationToken);
            }
            
            return await _databaseService.QueryFirstOrDefaultAsync<T>(sql, new { Key = key }, cancellationToken);
        }

        public virtual async Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var selectClause = GenerateSelectClause();
            var sql = $"SELECT {selectClause} FROM {_tableName}";
            
            // 如果是多租户实体且当前有租户上下文，自动添加租户过滤
            if (_isMultiTenant && _currentTenant?.TenantId != null && _tenantIdProperty != null)
            {
                var tenantIdColumn = GetColumnName(_tenantIdProperty);
                sql += $" WHERE {tenantIdColumn} = @TenantId";
                return await _databaseService.QueryAsync<T>(sql, new { TenantId = _currentTenant.TenantId }, cancellationToken);
            }
            
            return await _databaseService.QueryAsync<T>(sql, null, cancellationToken);
        }

        public virtual async Task<IEnumerable<T>> QueryAsync(string whereClause, object? parameters = null, CancellationToken cancellationToken = default)
        {
            var selectClause = GenerateSelectClause();
            
            // 分离 WHERE 子句和 ORDER BY 子句
            string wherePart = whereClause;
            string? orderByPart = null;
            
            // 检查是否包含 ORDER BY（不区分大小写）
            var orderByIndex = whereClause.IndexOf("ORDER BY", StringComparison.OrdinalIgnoreCase);
            if (orderByIndex >= 0)
            {
                wherePart = whereClause.Substring(0, orderByIndex).Trim();
                orderByPart = whereClause.Substring(orderByIndex).Trim();
            }
            
            var sql = $"SELECT {selectClause} FROM {_tableName} WHERE {wherePart}";
            
            // 如果是多租户实体，添加租户过滤
            if (_isMultiTenant && _currentTenant?.TenantId != null && _tenantIdProperty != null)
            {
                var tenantIdColumn = GetColumnName(_tenantIdProperty);
                sql += $" AND {tenantIdColumn} = @TenantId";
                
                // 合并参数（兼容所有数据库的参数化查询）
                var paramDict = new Dictionary<string, object?>();
                if (parameters != null)
                {
                    // 如果 parameters 是 Dictionary<string, object>，直接使用
                    if (parameters is Dictionary<string, object> dict)
                    {
                        foreach (var kvp in dict)
                        {
                            paramDict[kvp.Key] = kvp.Value;
                        }
                    }
                    else
                    {
                        // 否则使用反射获取属性
                        foreach (var prop in parameters.GetType().GetProperties())
                        {
                            paramDict[prop.Name] = prop.GetValue(parameters);
                        }
                    }
                }
                paramDict["TenantId"] = _currentTenant.TenantId;
                
                // 如果有 ORDER BY，追加到 SQL 末尾
                if (!string.IsNullOrEmpty(orderByPart))
                {
                    sql += $" {orderByPart}";
                }
                
                return await _databaseService.QueryAsync<T>(sql, paramDict, cancellationToken);
            }
            
            // 如果没有租户过滤，直接使用原始 whereClause（可能包含 ORDER BY）
            sql = $"SELECT {selectClause} FROM {_tableName} WHERE {whereClause}";
            return await _databaseService.QueryAsync<T>(sql, parameters, cancellationToken);
        }

        public virtual async Task<T?> QueryFirstOrDefaultAsync(string whereClause, object? parameters = null, CancellationToken cancellationToken = default)
        {
            var selectClause = GenerateSelectClause();
            
            // 分离 WHERE 子句和 ORDER BY 子句
            string wherePart = whereClause;
            string? orderByPart = null;
            
            // 检查是否包含 ORDER BY（不区分大小写）
            var orderByIndex = whereClause.IndexOf("ORDER BY", StringComparison.OrdinalIgnoreCase);
            if (orderByIndex >= 0)
            {
                wherePart = whereClause.Substring(0, orderByIndex).Trim();
                orderByPart = whereClause.Substring(orderByIndex).Trim();
            }
            
            var sql = $"SELECT {selectClause} FROM {_tableName} WHERE {wherePart}";
            
            // 如果是多租户实体，添加租户过滤
            if (_isMultiTenant && _currentTenant?.TenantId != null && _tenantIdProperty != null)
            {
                var tenantIdColumn = GetColumnName(_tenantIdProperty);
                sql += $" AND {tenantIdColumn} = @TenantId";
                
                // 合并参数
                var paramDict = new Dictionary<string, object?>();
                if (parameters != null)
                {
                    // 如果 parameters 是 Dictionary<string, object>，直接使用
                    if (parameters is Dictionary<string, object> dict)
                    {
                        foreach (var kvp in dict)
                        {
                            paramDict[kvp.Key] = kvp.Value;
                        }
                    }
                    else
                    {
                        // 否则使用反射获取属性
                        foreach (var prop in parameters.GetType().GetProperties())
                        {
                            paramDict[prop.Name] = prop.GetValue(parameters);
                        }
                    }
                }
                paramDict["TenantId"] = _currentTenant.TenantId;
                
                // 如果有 ORDER BY，追加到 SQL 末尾
                if (!string.IsNullOrEmpty(orderByPart))
                {
                    sql += $" {orderByPart}";
                }
                
                return await _databaseService.QueryFirstOrDefaultAsync<T>(sql, paramDict, cancellationToken);
            }
            
            // 如果没有租户过滤，直接使用原始 whereClause（可能包含 ORDER BY）
            sql = $"SELECT {selectClause} FROM {_tableName} WHERE {whereClause}";
            return await _databaseService.QueryFirstOrDefaultAsync<T>(sql, parameters, cancellationToken);
        }

        public virtual async Task<IEnumerable<T>> QueryBySqlAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default)
        {
            return await _databaseService.QueryAsync<T>(sql, parameters, cancellationToken);
        }

        #region 受保护的虚方法（子类可以重写）

        /// <summary>
        /// 生成创建表的 SQL（子类可以重写以定制 SQL 生成逻辑）
        /// </summary>
        protected virtual string GenerateCreateTableSql()
        {
            var sqlBuilder = new StringBuilder();
            
            // 根据数据库类型选择不同的 CREATE TABLE 语法
            var createTablePrefix = GetCreateTablePrefix();
            sqlBuilder.Append(createTablePrefix);
            sqlBuilder.Append(" (");

            var columnDefinitions = new List<string>();

            foreach (var prop in _properties)
            {
                var columnName = GetColumnName(prop);
                var columnType = GetColumnType(prop);
                var isKey = prop == _keyProperty;
                var isAutoIncrement = isKey && _keyIsAutoIncrement;
                var isRequired = prop.GetCustomAttribute<RequiredAttribute>(false) != null
                    || (prop.PropertyType.IsValueType && Nullable.GetUnderlyingType(prop.PropertyType) == null) && !isKey;

                // 特殊处理 TenantId：如果是多租户实体，确保类型正确
                if (_isMultiTenant && prop == _tenantIdProperty)
                {
                    // TenantId 应该是可空的 Guid，根据数据库类型选择正确的类型
                    columnType = GetTenantIdColumnType();
                    // TenantId 通常不需要 NOT NULL（支持宿主租户）
                    isRequired = false;
                }

                var definition = $"{columnName} {columnType}";

                if (isKey)
                {
                    definition += " PRIMARY KEY";
                }

                if (isAutoIncrement)
                {
                    definition += GetAutoIncrementKeyword();
                }

                if (isRequired && !isKey)
                {
                    definition += " NOT NULL";
                }

                columnDefinitions.Add(definition);
            }

            sqlBuilder.Append(string.Join(", ", columnDefinitions));
            sqlBuilder.Append(")");

            // SQL Server 需要额外的结束语句
            if (_databaseType == DatabaseType.SqlServer && createTablePrefix.Contains("IF NOT EXISTS"))
            {
                sqlBuilder.Append(" END");
            }

            return sqlBuilder.ToString();
        }

        /// <summary>
        /// 获取 CREATE TABLE 前缀（根据数据库类型）
        /// </summary>
        protected virtual string GetCreateTablePrefix()
        {
            return _databaseType switch
            {
                DatabaseType.Sqlite => $"CREATE TABLE IF NOT EXISTS {_tableName}",
                DatabaseType.MySql => $"CREATE TABLE IF NOT EXISTS {_tableName}",
                DatabaseType.SqlServer => $"IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = '{_tableName}') BEGIN CREATE TABLE {_tableName}",
                DatabaseType.PostgreSql => $"CREATE TABLE IF NOT EXISTS {_tableName}",
                DatabaseType.Oracle => $"BEGIN EXECUTE IMMEDIATE 'CREATE TABLE {_tableName}",
                _ => $"CREATE TABLE IF NOT EXISTS {_tableName}"
            };
        }

        /// <summary>
        /// 获取表存在检查的 SQL（子类可以重写以适配不同数据库）
        /// </summary>
        protected virtual string GetTableExistsSql()
        {
            return _databaseType switch
            {
                DatabaseType.Sqlite => $"SELECT 1 FROM sqlite_master WHERE type='table' AND name='{_tableName}'",
                DatabaseType.MySql => $"SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = '{_tableName}'",
                DatabaseType.SqlServer => $"SELECT 1 FROM sys.tables WHERE name = '{_tableName}'",
                DatabaseType.PostgreSql => $"SELECT 1 FROM pg_tables WHERE tablename = '{_tableName}'",
                DatabaseType.Oracle => $"SELECT 1 FROM user_tables WHERE table_name = UPPER('{_tableName}')",
                _ => $"SELECT 1 FROM {_tableName} LIMIT 1" // 默认尝试查询
            };
        }

        /// <summary>
        /// 获取列名（子类可以重写以定制列名生成逻辑）
        /// </summary>
        protected virtual string GetColumnName(PropertyInfo property)
        {
            var columnAttr = property.GetCustomAttribute<ColumnAttribute>(false);
            return columnAttr?.Name ?? property.Name;
        }

        /// <summary>
        /// 生成 SELECT 子句，使用列别名确保 Dapper 能正确映射
        /// </summary>
        protected virtual string GenerateSelectClause()
        {
            var columns = _properties.Select(p =>
            {
                var columnName = GetColumnName(p);
                var propertyName = p.Name;
                // 如果列名和属性名不同，使用别名
                if (columnName != propertyName)
                {
                    return $"{columnName} AS {propertyName}";
                }
                return columnName;
            });
            return string.Join(", ", columns);
        }

        /// <summary>
        /// 获取列类型（子类可以重写以适配不同数据库）
        /// </summary>
        protected virtual string GetColumnType(PropertyInfo property)
        {
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            
            return _databaseType switch
            {
                DatabaseType.Sqlite => GetSqliteColumnType(type),
                DatabaseType.MySql => GetMySqlColumnType(type),
                DatabaseType.SqlServer => GetSqlServerColumnType(type),
                DatabaseType.PostgreSql => GetPostgreSqlColumnType(type),
                DatabaseType.Oracle => GetOracleColumnType(type),
                _ => GetSqliteColumnType(type) // 默认使用 SQLite
            };
        }

        /// <summary>
        /// 获取 SQLite 列类型
        /// </summary>
        protected virtual string GetSqliteColumnType(Type type)
        {
            return type.Name switch
            {
                nameof(Int32) => "INTEGER",
                nameof(Int64) => "INTEGER",
                nameof(String) => "TEXT",
                nameof(Boolean) => "INTEGER",
                nameof(DateTime) => "TEXT",
                nameof(Decimal) => "REAL",
                nameof(Double) => "REAL",
                nameof(Single) => "REAL",
                nameof(Byte) => "INTEGER",
                nameof(Guid) => "TEXT",
                _ => "TEXT"
            };
        }

        /// <summary>
        /// 获取 MySQL 列类型
        /// </summary>
        protected virtual string GetMySqlColumnType(Type type)
        {
            return type.Name switch
            {
                nameof(Int32) => "INT",
                nameof(Int64) => "BIGINT",
                nameof(String) => "TEXT",
                nameof(Boolean) => "TINYINT(1)",
                nameof(DateTime) => "DATETIME",
                nameof(Decimal) => "DECIMAL(18,2)",
                nameof(Double) => "DOUBLE",
                nameof(Single) => "FLOAT",
                nameof(Byte) => "TINYINT",
                nameof(Guid) => "CHAR(36)",
                _ => "TEXT"
            };
        }

        /// <summary>
        /// 获取 SQL Server 列类型
        /// </summary>
        protected virtual string GetSqlServerColumnType(Type type)
        {
            return type.Name switch
            {
                nameof(Int32) => "INT",
                nameof(Int64) => "BIGINT",
                nameof(String) => "NVARCHAR(MAX)",
                nameof(Boolean) => "BIT",
                nameof(DateTime) => "DATETIME2",
                nameof(Decimal) => "DECIMAL(18,2)",
                nameof(Double) => "FLOAT",
                nameof(Single) => "REAL",
                nameof(Byte) => "TINYINT",
                nameof(Guid) => "UNIQUEIDENTIFIER",
                _ => "NVARCHAR(MAX)"
            };
        }

        /// <summary>
        /// 获取 PostgreSQL 列类型
        /// </summary>
        protected virtual string GetPostgreSqlColumnType(Type type)
        {
            return type.Name switch
            {
                nameof(Int32) => "INTEGER",
                nameof(Int64) => "BIGINT",
                nameof(String) => "TEXT",
                nameof(Boolean) => "BOOLEAN",
                nameof(DateTime) => "TIMESTAMP",
                nameof(Decimal) => "NUMERIC(18,2)",
                nameof(Double) => "DOUBLE PRECISION",
                nameof(Single) => "REAL",
                nameof(Byte) => "SMALLINT",
                nameof(Guid) => "UUID",
                _ => "TEXT"
            };
        }

        /// <summary>
        /// 获取 Oracle 列类型
        /// </summary>
        protected virtual string GetOracleColumnType(Type type)
        {
            return type.Name switch
            {
                nameof(Int32) => "NUMBER(10)",
                nameof(Int64) => "NUMBER(19)",
                nameof(String) => "VARCHAR2(4000)",
                nameof(Boolean) => "NUMBER(1)",
                nameof(DateTime) => "TIMESTAMP",
                nameof(Decimal) => "NUMBER(18,2)",
                nameof(Double) => "BINARY_DOUBLE",
                nameof(Single) => "BINARY_FLOAT",
                nameof(Byte) => "NUMBER(3)",
                nameof(Guid) => "VARCHAR2(36)",
                _ => "VARCHAR2(4000)"
            };
        }

        /// <summary>
        /// 获取自增关键字（子类可以重写以适配不同数据库）
        /// </summary>
        protected virtual string GetAutoIncrementKeyword()
        {
            return _databaseType switch
            {
                DatabaseType.Sqlite => " AUTOINCREMENT",
                DatabaseType.MySql => " AUTO_INCREMENT",
                DatabaseType.SqlServer => " IDENTITY(1,1)",
                DatabaseType.PostgreSql => "", // PostgreSQL 使用 SERIAL 类型
                DatabaseType.Oracle => "", // Oracle 使用序列
                _ => " AUTOINCREMENT"
            };
        }

        /// <summary>
        /// 获取 TenantId 列类型（兼容多数据库）
        /// </summary>
        protected virtual string GetTenantIdColumnType()
        {
            return _databaseType switch
            {
                DatabaseType.Sqlite => "TEXT", // SQLite 使用 TEXT 存储 GUID
                DatabaseType.MySql => "CHAR(36)", // MySQL 使用 CHAR(36) 存储 GUID
                DatabaseType.SqlServer => "UNIQUEIDENTIFIER", // SQL Server 原生 GUID 类型
                DatabaseType.PostgreSql => "UUID", // PostgreSQL 原生 UUID 类型
                DatabaseType.Oracle => "VARCHAR2(36)", // Oracle 使用 VARCHAR2 存储 GUID
                _ => "TEXT" // 默认使用 TEXT
            };
        }

        #endregion
    }
}
