using FS.Falcon.Abstract.AI;
using FS.Falcon.Abstract.ConfigSchema;
using FS.Falcon.Abstract.MultiTenancy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.AIAD.Services.AI;

/// <summary>
/// AI服务管理器
/// 标记AI服务类型选择配置，负责根据配置创建对应的AI服务实例
/// </summary>
[ConfigItemAttribute(
    "AI.ServiceType",
    "AI服务类型",
    ConfigValueType.Enum,
    new[] { "0:BaiduQianfan:百度千帆" },
    "BaiduQianfan",
    "选择使用的AI服务类型",
    true,
    true,
    groupKey: "AI",
    groupDisplayName: "AI配置",
    groupIndex: 1,
    inGroupIndex: 0)]
[ConfigItemAttribute(
    "AI.DefaultTemperature",
    ConfigValueType.Number,
    "默认温度参数",
    "AI对话的默认温度参数，用于控制生成文本的随机性和创造性。\n" +
    "• 取值范围：0.0 - 1.0（部分模型支持到 2.0）\n" +
    "• 较低值（0.1-0.3）：输出更确定、保守，适合技术问答、代码生成等需要准确答案的场景\n" +
    "• 中等值（0.5-0.8）：平衡确定性与创造性，适合大多数对话场景（推荐默认值 0.7）\n" +
    "• 较高值（0.9-1.0）：输出更随机、更有创意，适合创意写作、头脑风暴等场景\n" +
    "注意：如果API请求中指定了Temperature参数，将优先使用请求中的值，否则使用此默认值。",
    false,
    "0.7",
    0,
    false,
    true,
    groupKey: "AI",
    groupDisplayName: "AI配置",
    groupIndex: 1,
    inGroupIndex: 1)]
[ConfigItemAttribute(
    "AI.DefaultMaxTokens",
    ConfigValueType.Number,
    "默认最大Token数",
    "AI对话的默认最大Token数，用于限制单次对话生成文本的最大长度。\n" +
    "• Token是AI模型处理文本的基本单位，1个Token约等于0.75个中文字符或1个英文单词\n" +
    "• 此参数限制AI回复的最大长度，防止生成过长的回复\n" +
    "• 建议值：\n" +
    "  - 简短回复：500-1000（适合快速问答）\n" +
    "  - 标准对话：2000-4000（适合大多数场景，推荐默认值 2000）\n" +
    "  - 长文本生成：4000-8000（适合文档生成、长文章等）\n" +
    "• 注意：Token数包括输入和输出的总和，较大的值会增加API调用成本\n" +
    "• 如果API请求中指定了MaxTokens参数，将优先使用请求中的值，否则使用此默认值。",
    false,
    "2000",
    0,
    false,
    true,
    groupKey: "AI",
    groupDisplayName: "AI配置",
    groupIndex: 1,
    inGroupIndex: 2)]
public class AIManager : INeedConfig, ISingletonDependency
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfigManager _configManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<AIManager> _logger;
    
    // AI服务类型注册表（Key: AI服务类型名称, Value: 服务类型）
    private static readonly Dictionary<string, Type> _aiServiceTypes = new();
    
    static AIManager()
    {
        // 静态注册所有AI服务实现
        RegisterAIService("BaiduQianfan", typeof(BaiduQianfanAIService));
    }
    
    /// <summary>
    /// 注册AI服务实现
    /// </summary>
    public static void RegisterAIService(string aiServiceType, Type serviceType)
    {
        if (!typeof(IAIService).IsAssignableFrom(serviceType))
        {
            throw new ArgumentException($"类型 {serviceType.Name} 必须实现 IAIService 接口");
        }
        _aiServiceTypes[aiServiceType] = serviceType;
    }
    
    /// <summary>
    /// 获取所有已注册的AI服务类型
    /// </summary>
    public static IEnumerable<string> GetAvailableAIServiceTypes()
    {
        return _aiServiceTypes.Keys;
    }
    
    public AIManager(
        IServiceProvider serviceProvider,
        IConfigManager configManager,
        ICurrentTenant currentTenant,
        ILogger<AIManager> logger)
    {
        _serviceProvider = serviceProvider;
        _configManager = configManager;
        _currentTenant = currentTenant;
        _logger = logger;
    }
    
    /// <summary>
    /// 根据配置创建当前配置的AI服务实例
    /// </summary>
    public async Task<IAIService> CreateFromConfigAsync(CancellationToken cancellationToken = default)
    {
        var aiServiceType = await _configManager.GetValueAsync<string>("AI.ServiceType");
        
        if (string.IsNullOrEmpty(aiServiceType))
        {
            throw new InvalidOperationException("AI服务类型未配置，请先设置 AI.ServiceType 配置项");
        }
        
        if (!_aiServiceTypes.TryGetValue(aiServiceType, out var serviceType))
        {
            throw new InvalidOperationException($"不支持的AI服务类型: {aiServiceType}。可用类型: {string.Join(", ", _aiServiceTypes.Keys)}");
        }
        
        var service = (IAIService)_serviceProvider.GetRequiredService(serviceType);
        _logger.LogInformation("创建AI服务实例: {AIServiceType}", aiServiceType);
        
        return service;
    }
    
    /// <summary>
    /// 创建指定类型的AI服务实例
    /// </summary>
    public IAIService Create(string aiServiceType)
    {
        if (!_aiServiceTypes.TryGetValue(aiServiceType, out var serviceType))
        {
            throw new ArgumentException($"不支持的AI服务类型: {aiServiceType}");
        }
        
        return (IAIService)_serviceProvider.GetRequiredService(serviceType);
    }
}

