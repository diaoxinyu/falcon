namespace FS.Falcon.Abstract.Domain;

/// <summary>
/// 中间件执行顺序特性
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class MiddlewareOrderAttribute : Attribute
{
    /// <summary>
    /// 执行顺序（数字越小越先执行）
    /// </summary>
    public int Order { get; }
    
    public MiddlewareOrderAttribute(int order)
    {
        Order = order;
    }
}

