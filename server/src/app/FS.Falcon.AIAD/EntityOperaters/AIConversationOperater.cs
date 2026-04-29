using FS.Falcon.Abstract.Db;
using FS.Falcon.Abstract.MultiTenancy;
using FS.Falcon.AIAD.Entities;
using FS.Falcon.Core.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FS.Falcon.AIAD.EntityOperaters;

/// <summary>
/// AI对话会话实体操作器
/// </summary>
public class AIConversationOperater : DbEntityOperater<AIConversation>
{
    public AIConversationOperater(
        IDatabaseServiceFactory databaseServiceFactory,
        IOptions<DatabaseOptions> options,
        ILogger<DbEntityOperater<AIConversation>> logger,
        ICurrentTenant? currentTenant = null)
        : base(databaseServiceFactory, options, logger, currentTenant)
    {
    }
}

