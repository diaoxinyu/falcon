using FS.Falcon.AIAD.Models.ByteDance;

namespace FS.Falcon.AIAD.Services.AdPlatform.ByteDance;

/// <summary>
/// 巨量引擎广告验证器
/// </summary>
public class ByteDanceAdValidator
{
    /// <summary>
    /// 验证广告名称
    /// </summary>
    public ValidationResult ValidateAdName(string adName)
    {
        if (string.IsNullOrWhiteSpace(adName))
        {
            return ValidationResult.Fail("广告名称不能为空");
        }
        
        var trimmedName = adName.Trim();
        var charCount = CountChineseChars(trimmedName);
        
        if (charCount < ByteDanceConstants.MinAdNameLength || charCount > ByteDanceConstants.MaxAdNameLength)
        {
            return ValidationResult.Fail($"广告名称长度不符合要求：应为{ByteDanceConstants.MinAdNameLength}-{ByteDanceConstants.MaxAdNameLength}个字（当前{charCount}个字）");
        }
        
        return ValidationResult.Success();
    }
    
    /// <summary>
    /// 验证标题
    /// </summary>
    public ValidationResult ValidateHeadline(string headline)
    {
        if (string.IsNullOrWhiteSpace(headline))
        {
            return ValidationResult.Fail("标题不能为空");
        }
        
        var trimmedHeadline = headline.Trim();
        var charCount = CountChineseChars(trimmedHeadline);
        
        if (charCount < ByteDanceConstants.MinHeadlineLength)
        {
            return ValidationResult.Fail($"标题长度不符合要求：应为{ByteDanceConstants.MinHeadlineLength}-{ByteDanceConstants.MaxHeadlineLength}个字（当前{charCount}个字），请修改标题内容");
        }
        
        if (charCount > ByteDanceConstants.MaxHeadlineLength)
        {
            return ValidationResult.Fail($"标题长度超过{ByteDanceConstants.MaxHeadlineLength}个字，需要截取");
        }
        
        return ValidationResult.Success();
    }
    
    /// <summary>
    /// 验证预算
    /// </summary>
    public ValidationResult ValidateBudget(decimal budget, string budgetMode, string? bidType = null)
    {
        if (budget <= 0)
        {
            return ValidationResult.Fail("预算必须大于0");
        }
        
        if (budgetMode == ByteDanceConstants.BudgetModes.Day)
        {
            // 日预算验证
            if (bidType == ByteDanceConstants.BidTypes.Ocpm || bidType == ByteDanceConstants.BidTypes.Ocpc)
            {
                if (budget < ByteDanceConstants.MinOcpmDayBudget)
                {
                    return ValidationResult.Fail($"oCPM/oCPC出价方式下，日预算最低为{ByteDanceConstants.MinOcpmDayBudget}元");
                }
            }
            else
            {
                if (budget < ByteDanceConstants.MinDayBudget)
                {
                    return ValidationResult.Fail($"CPM/CPC出价方式下，日预算最低为{ByteDanceConstants.MinDayBudget}元");
                }
            }
        }
        else if (budgetMode == ByteDanceConstants.BudgetModes.Total)
        {
            // 总预算验证
            if (budget < ByteDanceConstants.MinTotalBudget || budget > ByteDanceConstants.MaxTotalBudget)
            {
                return ValidationResult.Fail($"总预算范围应为{ByteDanceConstants.MinTotalBudget}-{ByteDanceConstants.MaxTotalBudget}元");
            }
        }
        
        return ValidationResult.Success();
    }
    
    /// <summary>
    /// 验证出价
    /// </summary>
    public ValidationResult ValidateBid(decimal bid, string bidType)
    {
        if (bidType == ByteDanceConstants.BidTypes.Cpm)
        {
            if (bid < ByteDanceConstants.MinCpmBid || bid > ByteDanceConstants.MaxCpmBid)
            {
                return ValidationResult.Fail($"CPM出价范围应为{ByteDanceConstants.MinCpmBid}-{ByteDanceConstants.MaxCpmBid}元");
            }
        }
        else if (bidType == ByteDanceConstants.BidTypes.Cpc)
        {
            if (bid < ByteDanceConstants.MinCpcBid || bid > ByteDanceConstants.MaxCpcBid)
            {
                return ValidationResult.Fail($"CPC出价范围应为{ByteDanceConstants.MinCpcBid}-{ByteDanceConstants.MaxCpcBid}元");
            }
        }
        else if (bidType == ByteDanceConstants.BidTypes.Cpa || 
                 bidType == ByteDanceConstants.BidTypes.Ocpm || 
                 bidType == ByteDanceConstants.BidTypes.Ocpc)
        {
            if (bid < ByteDanceConstants.MinCpaBid || bid > ByteDanceConstants.MaxCpaBid)
            {
                return ValidationResult.Fail($"目标转化出价范围应为{ByteDanceConstants.MinCpaBid}-{ByteDanceConstants.MaxCpaBid}元");
            }
        }
        
        return ValidationResult.Success();
    }
    
    /// <summary>
    /// 验证行动号召文案
    /// </summary>
    public ValidationResult ValidateCallToAction(string callToAction)
    {
        if (string.IsNullOrWhiteSpace(callToAction))
        {
            return ValidationResult.Fail("行动号召文案不能为空");
        }
        
        var charCount = CountChineseChars(callToAction);
        if (charCount < ByteDanceConstants.MinCallToActionLength || charCount > ByteDanceConstants.MaxCallToActionLength)
        {
            return ValidationResult.Fail($"行动号召文案长度应为{ByteDanceConstants.MinCallToActionLength}-{ByteDanceConstants.MaxCallToActionLength}个字");
        }
        
        return ValidationResult.Success();
    }
    
    /// <summary>
    /// 计算字符数（两个英文字符占1个字，一个中文字符占1个字）
    /// </summary>
    public int CountChineseChars(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;
        
        int chineseCount = 0; // 中文字符数（每个算1个字）
        int englishCount = 0; // 英文字符数（两个算1个字）
        
        foreach (char c in text)
        {
            // 判断是否为中文字符（包括中文标点、全角字符等）
            if (IsChineseChar(c))
            {
                chineseCount++;
            }
            else if (!char.IsWhiteSpace(c))
            {
                // 非空白字符（英文字母、数字、标点等）
                englishCount++;
            }
        }
        
        // 中文字符每个算1个字，英文字符两个算1个字（向上取整）
        return chineseCount + (int)Math.Ceiling(englishCount / 2.0);
    }
    
    /// <summary>
    /// 截取字符串到指定字符数（两个英文字符占1个字）
    /// </summary>
    public string TruncateToCharCount(string text, int maxCharCount)
    {
        if (string.IsNullOrEmpty(text))
            return text;
        
        // 如果当前字符数已经符合要求，直接返回
        if (CountChineseChars(text) <= maxCharCount)
            return text;
        
        // 逐步截取，直到字符数符合要求
        var result = new System.Text.StringBuilder();
        int currentCharCount = 0;
        
        foreach (char c in text)
        {
            int charWeight = IsChineseChar(c) ? 1 : (char.IsWhiteSpace(c) ? 0 : 1);
            
            if (charWeight == 0)
            {
                result.Append(c);
                continue;
            }
            
            // 对于英文字符，需要两个才算1个字
            if (!IsChineseChar(c))
            {
                // 检查是否已经有半个字符
                var remaining = (currentCharCount * 2) % 2;
                if (remaining == 0)
                {
                    // 当前是偶数个英文字符，可以添加
                    if (currentCharCount + 1 <= maxCharCount)
                    {
                        result.Append(c);
                        currentCharCount++;
                    }
                    else
                    {
                        break;
                    }
                }
                else
                {
                    // 当前是奇数个英文字符，添加这个字符会凑成1个字
                    if (currentCharCount + 1 <= maxCharCount)
                    {
                        result.Append(c);
                        currentCharCount++;
                    }
                    else
                    {
                        break;
                    }
                }
            }
            else
            {
                // 中文字符直接添加
                if (currentCharCount + 1 <= maxCharCount)
                {
                    result.Append(c);
                    currentCharCount++;
                }
                else
                {
                    break;
                }
            }
        }
        
        return result.ToString();
    }
    
    /// <summary>
    /// 判断是否为中文字符
    /// </summary>
    private bool IsChineseChar(char c)
    {
        // 中文字符范围
        if (c >= 0x4E00 && c <= 0x9FFF) return true; // CJK统一汉字
        if (c >= 0x3400 && c <= 0x4DBF) return true; // CJK扩展A
        if (c >= 0x20000 && c <= 0x2A6DF) return true; // CJK扩展B
        if (c >= 0x2A700 && c <= 0x2B73F) return true; // CJK扩展C
        if (c >= 0x2B740 && c <= 0x2B81F) return true; // CJK扩展D
        if (c >= 0xF900 && c <= 0xFAFF) return true; // CJK兼容汉字
        if (c >= 0x3000 && c <= 0x303F) return true; // CJK符号和标点
        if (c >= 0xFF00 && c <= 0xFFEF) return true; // 全角字符
        if (c >= 0x2000 && c <= 0x206F) return true; // 一般标点符号
        
        return false;
    }
}

/// <summary>
/// 验证结果
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    
    public static ValidationResult Success() => new ValidationResult { IsValid = true };
    public static ValidationResult Fail(string message) => new ValidationResult { IsValid = false, ErrorMessage = message };
}

