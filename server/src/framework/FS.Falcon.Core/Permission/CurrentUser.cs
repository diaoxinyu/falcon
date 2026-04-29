using FS.Falcon.Abstract.Permission;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Core.Permission;

/// <summary>
/// 当前用户上下文实现（基于 AsyncLocal，支持异步操作）
/// </summary>
public class CurrentUser : ICurrentUser, ISingletonDependency
{
    private static readonly AsyncLocal<int?> _currentAccountId = new();
    private static readonly AsyncLocal<string?> _currentUserId = new();
    private static readonly AsyncLocal<string?> _currentEmail = new();
    private static readonly AsyncLocal<bool> _isPlatformAdmin = new();
    private static readonly AsyncLocal<bool> _isTenantAdmin = new();
    
    /// <summary>
    /// 当前账号ID
    /// </summary>
    public int? AccountId => _currentAccountId.Value;
    
    /// <summary>
    /// 当前用户ID（User 表的 Id）
    /// </summary>
    public string? UserId => _currentUserId.Value;
    
    /// <summary>
    /// 当前用户邮箱
    /// </summary>
    public string? Email => _currentEmail.Value;
    
    /// <summary>
    /// 是否已设置用户
    /// </summary>
    public bool IsSet => _currentAccountId.Value.HasValue;
    
    /// <summary>
    /// 是否为平台管理员
    /// </summary>
    public bool IsPlatformAdmin => _isPlatformAdmin.Value;
    
    /// <summary>
    /// 是否为租户管理员
    /// </summary>
    public bool IsTenantAdmin => _isTenantAdmin.Value;
    
    /// <summary>
    /// 设置当前用户
    /// </summary>
    public IDisposable Change(int? accountId, string? userId = null, string? email = null, bool isPlatformAdmin = false, bool isTenantAdmin = false)
    {
        var previousAccountId = _currentAccountId.Value;
        var previousUserId = _currentUserId.Value;
        var previousEmail = _currentEmail.Value;
        var previousIsPlatformAdmin = _isPlatformAdmin.Value;
        var previousIsTenantAdmin = _isTenantAdmin.Value;
        
        _currentAccountId.Value = accountId;
        _currentUserId.Value = userId;
        _currentEmail.Value = email;
        _isPlatformAdmin.Value = isPlatformAdmin;
        _isTenantAdmin.Value = isTenantAdmin;
        
        return new UserChangeDisposable(previousAccountId, previousUserId, previousEmail, previousIsPlatformAdmin, previousIsTenantAdmin);
    }
    
    private class UserChangeDisposable : IDisposable
    {
        private readonly int? _previousAccountId;
        private readonly string? _previousUserId;
        private readonly string? _previousEmail;
        private readonly bool _previousIsPlatformAdmin;
        private readonly bool _previousIsTenantAdmin;
        
        public UserChangeDisposable(int? previousAccountId, string? previousUserId, string? previousEmail, bool previousIsPlatformAdmin, bool previousIsTenantAdmin)
        {
            _previousAccountId = previousAccountId;
            _previousUserId = previousUserId;
            _previousEmail = previousEmail;
            _previousIsPlatformAdmin = previousIsPlatformAdmin;
            _previousIsTenantAdmin = previousIsTenantAdmin;
        }
        
        public void Dispose()
        {
            _currentAccountId.Value = _previousAccountId;
            _currentUserId.Value = _previousUserId;
            _currentEmail.Value = _previousEmail;
            _isPlatformAdmin.Value = _previousIsPlatformAdmin;
            _isTenantAdmin.Value = _previousIsTenantAdmin;
        }
    }
}

