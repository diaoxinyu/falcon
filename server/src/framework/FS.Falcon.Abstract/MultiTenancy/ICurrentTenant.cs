using System;

namespace FS.Falcon.Abstract.MultiTenancy
{
    /// <summary>
    /// 当前租户上下文接口
    /// </summary>
    public interface ICurrentTenant
    {
        /// <summary>
        /// 当前租户ID（null 表示宿主租户或未指定租户）
        /// </summary>
        Guid? TenantId { get; }
        
        /// <summary>
        /// 是否已设置租户
        /// </summary>
        bool IsSet { get; }
        
        /// <summary>
        /// 设置当前租户（通常在中间件中调用）
        /// </summary>
        IDisposable Change(Guid? tenantId);
    }
}
