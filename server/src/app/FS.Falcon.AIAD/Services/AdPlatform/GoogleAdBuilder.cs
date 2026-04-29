using Google.Ads.GoogleAds.V22.Common;
using Google.Ads.GoogleAds.V22.Enums;
using Google.Ads.GoogleAds.V22.Resources;
using Microsoft.Extensions.Logging;
using GAd = Google.Ads.GoogleAds.V22.Resources;

namespace FS.Falcon.AIAD.Services.AdPlatform;

/// <summary>
/// Google Ads 广告构建器
/// 用于创建各种类型的 Google Ads 广告对象
/// </summary>
public class GoogleAdBuilder
{
    private readonly ILogger? _logger;

    public GoogleAdBuilder(ILogger? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// 构建响应式搜索广告
    /// </summary>
    /// <param name="headlines">标题列表（至少3个，最多15个）</param>
    /// <param name="descriptions">描述列表（至少2个，最多4个）</param>
    /// <param name="finalUrl">最终URL</param>
    /// <param name="path1">路径1（可选，用于显示URL）</param>
    /// <param name="path2">路径2（可选，用于显示URL）</param>
    /// <returns>广告对象</returns>
    public GAd.Ad BuildResponsiveSearchAd(
        List<string> headlines,
        List<string> descriptions,
        string finalUrl,
        string? path1 = null,
        string? path2 = null)
    {
        // 验证标题数量（响应式搜索广告要求至少3个，最多15个）
        if (headlines == null || headlines.Count < 3)
        {
            throw new ArgumentException("响应式搜索广告需要至少3个标题", nameof(headlines));
        }
        if (headlines.Count > 15)
        {
            throw new ArgumentException("响应式搜索广告最多支持15个标题", nameof(headlines));
        }

        // 验证描述数量（响应式搜索广告要求至少2个，最多4个）
        if (descriptions == null || descriptions.Count < 2)
        {
            throw new ArgumentException("响应式搜索广告需要至少2个描述", nameof(descriptions));
        }
        if (descriptions.Count > 4)
        {
            throw new ArgumentException("响应式搜索广告最多支持4个描述", nameof(descriptions));
        }

        // 验证最终URL
        if (string.IsNullOrWhiteSpace(finalUrl))
        {
            throw new ArgumentException("最终URL不能为空", nameof(finalUrl));
        }

        // 验证标题和描述的长度
        foreach (var headline in headlines)
        {
            if (string.IsNullOrWhiteSpace(headline))
            {
                throw new ArgumentException("标题不能为空", nameof(headlines));
            }
            if (headline.Length > 30)
            {
                _logger?.LogWarning("标题长度超过30个字符，可能会被截断: {Headline}", headline);
            }
        }

        foreach (var description in descriptions)
        {
            if (string.IsNullOrWhiteSpace(description))
            {
                throw new ArgumentException("描述不能为空", nameof(descriptions));
            }
            if (description.Length > 90)
            {
                _logger?.LogWarning("描述长度超过90个字符，可能会被截断: {Description}", description);
            }
        }

        // 创建响应式搜索广告信息
        var responsiveSearchAd = new ResponsiveSearchAdInfo();

        // 添加标题
        foreach (var headline in headlines)
        {
            responsiveSearchAd.Headlines.Add(new AdTextAsset
            {
                Text = headline.Trim()
            });
        }

        // 添加描述
        foreach (var description in descriptions)
        {
            responsiveSearchAd.Descriptions.Add(new AdTextAsset
            {
                Text = description.Trim()
            });
        }

        // 设置路径（如果提供）
        if (!string.IsNullOrWhiteSpace(path1))
        {
            responsiveSearchAd.Path1 = path1.Trim();
        }
        if (!string.IsNullOrWhiteSpace(path2))
        {
            responsiveSearchAd.Path2 = path2.Trim();
        }

        // 创建广告对象
        var ad = new GAd.Ad
        {
            Type = AdTypeEnum.Types.AdType.ResponsiveSearchAd,
            ResponsiveSearchAd = responsiveSearchAd,
            FinalUrls = { finalUrl.Trim() }
        };

        _logger?.LogDebug("构建响应式搜索广告成功: Headlines={HeadlineCount}, Descriptions={DescriptionCount}, FinalUrl={FinalUrl}",
            headlines.Count, descriptions.Count, finalUrl);

        return ad;
    }

    /// <summary>
    /// 从单个标题和描述创建响应式搜索广告（自动生成多个变体）
    /// 如果只提供了一个标题，会基于该标题生成3个变体
    /// 如果只提供了一个描述，会基于该描述生成2个变体
    /// </summary>
    /// <param name="headline">单个标题</param>
    /// <param name="description">单个描述</param>
    /// <param name="finalUrl">最终URL</param>
    /// <param name="displayUrl">显示URL（可选，用于提取路径）</param>
    /// <returns>广告对象</returns>
    public GAd.Ad BuildResponsiveSearchAdFromSingle(
        string headline,
        string description,
        string finalUrl,
        string? displayUrl = null)
    {
        if (string.IsNullOrWhiteSpace(headline))
        {
            throw new ArgumentException("标题不能为空", nameof(headline));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("描述不能为空", nameof(description));
        }

        // 生成多个标题变体（至少3个）
        var headlines = GenerateHeadlineVariants(headline, 3);
        
        // 生成多个描述变体（至少2个）
        var descriptions = GenerateDescriptionVariants(description, 2);

        // 从显示URL提取路径
        string? path1 = null;
        string? path2 = null;
        if (!string.IsNullOrWhiteSpace(displayUrl))
        {
            var urlParts = displayUrl.Trim().Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (urlParts.Length > 0)
            {
                path1 = urlParts[0];
            }
            if (urlParts.Length > 1)
            {
                path2 = string.Join("/", urlParts.Skip(1));
            }
        }

        return BuildResponsiveSearchAd(headlines, descriptions, finalUrl, path1, path2);
    }

    /// <summary>
    /// 生成标题变体
    /// </summary>
    private List<string> GenerateHeadlineVariants(string headline, int minCount)
    {
        var variants = new List<string>();
        var trimmedHeadline = headline.Trim();

        // 如果标题长度足够，尝试分割成多个变体
        if (trimmedHeadline.Length > 30)
        {
            // 标题太长，尝试在合适的位置分割
            var parts = SplitText(trimmedHeadline, 30);
            variants.AddRange(parts);
        }
        else
        {
            variants.Add(trimmedHeadline);
        }

        // 如果变体数量不足，通过添加序号或重复来补充
        while (variants.Count < minCount)
        {
            if (variants.Count == 0)
            {
                variants.Add(trimmedHeadline);
            }
            else
            {
                // 基于第一个变体创建新变体
                var baseVariant = variants[0];
                var newVariant = $"{baseVariant} {variants.Count + 1}";
                if (newVariant.Length > 30)
                {
                    newVariant = baseVariant.Substring(0, Math.Min(27, baseVariant.Length)) + "...";
                }
                variants.Add(newVariant);
            }
        }

        // 确保不超过15个
        if (variants.Count > 15)
        {
            variants = variants.Take(15).ToList();
        }

        return variants;
    }

    /// <summary>
    /// 生成描述变体
    /// </summary>
    private List<string> GenerateDescriptionVariants(string description, int minCount)
    {
        var variants = new List<string>();
        var trimmedDescription = description.Trim();

        // 如果描述长度足够，尝试分割成多个变体
        if (trimmedDescription.Length > 90)
        {
            // 描述太长，尝试在合适的位置分割
            var parts = SplitText(trimmedDescription, 90);
            variants.AddRange(parts);
        }
        else
        {
            variants.Add(trimmedDescription);
        }

        // 如果变体数量不足，通过添加序号或重复来补充
        while (variants.Count < minCount)
        {
            if (variants.Count == 0)
            {
                variants.Add(trimmedDescription);
            }
            else
            {
                // 基于第一个变体创建新变体
                var baseVariant = variants[0];
                var newVariant = $"{baseVariant} - 变体 {variants.Count + 1}";
                if (newVariant.Length > 90)
                {
                    newVariant = baseVariant.Substring(0, Math.Min(87, baseVariant.Length)) + "...";
                }
                variants.Add(newVariant);
            }
        }

        // 确保不超过4个
        if (variants.Count > 4)
        {
            variants = variants.Take(4).ToList();
        }

        return variants;
    }

    /// <summary>
    /// 在合适的位置分割文本
    /// </summary>
    private List<string> SplitText(string text, int maxLength)
    {
        var parts = new List<string>();
        var remaining = text;

        while (remaining.Length > maxLength)
        {
            // 尝试在句号、逗号或空格处分割
            var splitIndex = -1;
            for (int i = maxLength - 1; i >= maxLength / 2; i--)
            {
                if (i < remaining.Length)
                {
                    var ch = remaining[i];
                    if (ch == '。' || ch == '.' || ch == '，' || ch == ',' || ch == ' ')
                    {
                        splitIndex = i + 1;
                        break;
                    }
                }
            }

            // 如果找不到合适的分割点，强制在最大长度处分割
            if (splitIndex == -1)
            {
                splitIndex = maxLength;
            }

            parts.Add(remaining.Substring(0, splitIndex).Trim());
            remaining = remaining.Substring(splitIndex).Trim();
        }

        if (!string.IsNullOrWhiteSpace(remaining))
        {
            parts.Add(remaining);
        }

        return parts;
    }
}

