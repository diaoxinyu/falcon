using System;
using System.Threading;
using FS.Falcon.Abstract.MultiTenancy;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Core.MultiTenancy
{
    /// <summary>
    /// 当前租户上下文实现（基于 AsyncLocal，支持异步操作）
    /// </summary>
    public class CurrentTenant : ICurrentTenant, ISingletonDependency
    {
        private static readonly AsyncLocal<Guid?> _currentTenant = new();
        
        public Guid? TenantId => _currentTenant.Value;
        public bool IsSet => _currentTenant.Value.HasValue;
        
        public IDisposable Change(Guid? tenantId)
        {
            var previous = _currentTenant.Value;
            _currentTenant.Value = tenantId;
            return new TenantChangeDisposable(previous);
        }
        
        private class TenantChangeDisposable : IDisposable
        {
            private readonly Guid? _previous;
            
            public TenantChangeDisposable(Guid? previous) => _previous = previous;
            public void Dispose() => _currentTenant.Value = _previous;
        }
    }
}

