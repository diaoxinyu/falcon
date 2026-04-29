namespace FS.Falcon.Abstract.Permission
{
    /// <summary>
    /// 当前用户上下文接口
    /// </summary>
    public interface ICurrentUser
    {
        /// <summary>
        /// 当前账号ID
        /// </summary>
        int? AccountId { get; }
        
        /// <summary>
        /// 当前用户ID（User 表的 Id）
        /// </summary>
        string? UserId { get; }
        
        /// <summary>
        /// 当前用户邮箱
        /// </summary>
        string? Email { get; }
        
        /// <summary>
        /// 是否已设置用户
        /// </summary>
        bool IsSet { get; }
        
        /// <summary>
        /// 是否为平台管理员
        /// </summary>
        bool IsPlatformAdmin { get; }
        
        /// <summary>
        /// 是否为租户管理员
        /// </summary>
        bool IsTenantAdmin { get; }
        
        /// <summary>
        /// 设置当前用户（通常在中间件中调用）
        /// </summary>
        System.IDisposable Change(int? accountId, string? userId = null, string? email = null, bool isPlatformAdmin = false, bool isTenantAdmin = false);
    }
}
