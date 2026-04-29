using System;

namespace FS.Falcon.Abstract.MultiTenancy
{
    /// <summary>
    /// 多租户实体接口
    /// 实现此接口的实体支持多租户隔离
    /// </summary>
    public interface ITenant
    {
        /// <summary>
        /// 租户ID（null 表示宿主租户）
        /// </summary>
        Guid? TenantId { get; set; }
    }
}
