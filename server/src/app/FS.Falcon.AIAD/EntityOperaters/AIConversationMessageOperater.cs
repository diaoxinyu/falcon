using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// AI对话消息实体操作器
/// </summary>
public class AIConversationMessageOperater : DbEntityOperater<AIConversationMessage>
{
    public AIConversationMessageOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<AIConversationMessage>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
}

