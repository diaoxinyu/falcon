using FS.Falcon.Abstract.Auth;
using FS.Falcon.Abstract.Cache;
using Microsoft.Extensions.Logging;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Core.Auth;

/// <summary>
/// 验证码服务实现
/// </summary>
public class CaptchaService : ICaptchaService, ITransientDependency
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<CaptchaService> _logger;
    private static readonly Font Font;
    private const int CaptchaExpireMinutes = 5; // 验证码5分钟过期
    private const int CaptchaLength = 4; // 验证码长度
    private const string CacheKeyPrefix = "captcha:";
    
    static CaptchaService()
    {
        // 初始化字体系统，尝试加载系统字体
        try
        {
            // 尝试加载系统字体（跨平台）
            Font = SystemFonts.CreateFont("Arial", 18, FontStyle.Bold);
        }
        catch
        {
            // 如果系统字体不可用，使用默认字体
            var families = SystemFonts.Families.ToList();
            if (families.Count == 0)
            {
                throw new InvalidOperationException("无法加载字体：系统中没有可用的字体");
            }
            
            Font? loadedFont = null;
            foreach (var family in families)
            {
                try
                {
                    loadedFont = family.CreateFont(18, FontStyle.Bold);
                    break;
                }
                catch
                {
                    // 继续尝试下一个字体
                }
            }
            
            if (loadedFont == null)
            {
                throw new InvalidOperationException("无法从任何系统字体创建字体");
            }
            
            Font = loadedFont;
        }
    }
    
    public CaptchaService(
        ICacheService cacheService,
        ILogger<CaptchaService> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
    }
    
    public async Task<CaptchaResult> GenerateCaptchaAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var captchaId = Guid.NewGuid().ToString("N");
            var code = GenerateRandomCode();
            var imageBase64 = GenerateCaptchaImage(code);
            
            // 将验证码存储到缓存中（使用缓存服务，后续可替换为 Redis）
            var cacheKey = GetCacheKey(captchaId);
            await _cacheService.SetAsync(cacheKey, code, TimeSpan.FromMinutes(CaptchaExpireMinutes), cancellationToken);
            
            _logger.LogDebug("生成验证码成功，CaptchaId: {CaptchaId}", captchaId);
            
            return new CaptchaResult
            {
                CaptchaId = captchaId,
                ImageBase64 = imageBase64
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "生成验证码时发生异常");
            throw new InvalidOperationException("生成验证码失败，请稍后重试", ex);
        }
    }
    
    public async Task<bool> ValidateCaptchaAsync(string captchaId, string captchaCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(captchaId) || string.IsNullOrEmpty(captchaCode))
            return false;
        
        var cacheKey = GetCacheKey(captchaId);
        var cachedCode = await _cacheService.GetAsync<string>(cacheKey, cancellationToken);
        
        if (cachedCode == null)
        {
            _logger.LogWarning("验证码ID不存在或已过期: {CaptchaId}", captchaId);
            return false;
        }
        
        // 验证码不区分大小写
        var isValid = cachedCode.Equals(captchaCode.Trim(), StringComparison.OrdinalIgnoreCase);
        
        // 验证后删除（一次性使用）
        if (isValid)
        {
            await _cacheService.RemoveAsync(cacheKey, cancellationToken);
        }
        
        return isValid;
    }
    
    private string GenerateRandomCode()
    {
        // 生成数字和字母混合的验证码（排除容易混淆的字符）
        const string chars = "0123456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        var random = new Random();
        return new string(Enumerable.Repeat(chars, CaptchaLength)
            .Select(s => s[random.Next(s.Length)]).ToArray());
    }
    
    private string GenerateCaptchaImage(string code)
    {
        try
        {
            // 使用 SixLabors.ImageSharp 生成验证码图片（跨平台）
            const int width = 120;
            const int height = 40;
            
            using var image = new Image<Rgba32>(width, height);
            
            // 设置背景为白色
            image.Mutate(ctx => ctx
                .Fill(Color.White)
            );
            
            // 使用静态字体
            var fontOptions = new RichTextOptions(Font)
            {
                Origin = new PointF(10, 8),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            
            // 绘制验证码文字
            image.Mutate(ctx => ctx
                .DrawText(fontOptions, code, Color.Black)
            );
            
            // 添加干扰线
            var random = new Random();
            for (int i = 0; i < 3; i++)
            {
                var startPoint = new PointF(random.Next(width), random.Next(height));
                var endPoint = new PointF(random.Next(width), random.Next(height));
                
                image.Mutate(ctx => ctx
                    .DrawLine(Color.Gray, 1, startPoint, endPoint)
                );
            }
            
            // 转换为 Base64
            using var ms = new MemoryStream();
            image.SaveAsPng(ms);
            var imageBytes = ms.ToArray();
            var base64String = Convert.ToBase64String(imageBytes);
            return "data:image/png;base64," + base64String;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "生成验证码图片时发生异常，Code: {Code}", code);
            throw;
        }
    }
    
    private string GetCacheKey(string captchaId) => $"{CacheKeyPrefix}{captchaId}";
}

