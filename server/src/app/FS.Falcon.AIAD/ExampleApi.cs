using FS.Falcon.Abstract.Domain;

namespace FS.Falcon.AIAD;

/// <summary>
/// 示例 API - 演示如何使用自动注册的 WebAPI 机制
/// </summary>
[ApiRoute("/example")]
public class ExampleApi : IWebApi
{
    /// <summary>
    /// GET /api/example
    /// </summary>
    [HttpGet]
    public async Task<object> GetExamples()
    {
        return new
        {
            message = "获取所有示例",
            data = new[] { "example1", "example2", "example3" }
        };
    }

    /// <summary>
    /// GET /api/example/{id}
    /// </summary>
    [HttpGet("/{id}")]
    public async Task<object> GetExample([FromRoute] int id)
    {
        return new
        {
            message = $"获取示例 {id}",
            id = id,
            name = $"Example{id}"
        };
    }

    /// <summary>
    /// POST /api/example
    /// </summary>
    [HttpPost]
    public async Task<object> CreateExample([FromBody] CreateExampleRequest request)
    {
        return new
        {
            message = "创建示例成功",
            id = 1,
            name = request.Name
        };
    }

    /// <summary>
    /// GET /api/example/search?keyword=xxx
    /// </summary>
    [HttpGet("/search")]
    public async Task<object> SearchExamples([FromQuery] string keyword)
    {
        return new
        {
            message = $"搜索关键词: {keyword}",
            keyword = keyword,
            results = new[] { $"result1 for {keyword}", $"result2 for {keyword}" }
        };
    }
}

public class CreateExampleRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

