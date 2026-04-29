using FS.Falcon.Abstract.AdPlatform;
using FS.Falcon.AIAD.Models.ByteDance;
using FS.Falcon.AIAD.Models.ByteDance.Responses;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text.Json;

namespace FS.Falcon.AIAD.Services.AdPlatform.ByteDance;

/// <summary>
/// 巨量引擎素材服务（图片/视频上传）
/// </summary>
public class ByteDanceMaterialService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ByteDanceMaterialService> _logger;
    
    public ByteDanceMaterialService(
        HttpClient httpClient,
        ILogger<ByteDanceMaterialService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }
    
    /// <summary>
    /// 通过URL上传图片到巨量引擎并获取图片ID
    /// 参考文档：https://open.oceanengine.com/labels/7/docs/1696710600176640
    /// </summary>
    public async Task<string> UploadImageByUrlAsync(
        string advertiserId,
        string imageUrl,
        AdPlatformAuth auth,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 上传图片接口使用不同的基础URL
            var url = ByteDanceConstants.ImageUploadUrl;
            
            // 使用multipart/form-data格式
            var formData = new MultipartFormDataContent();
            formData.Add(new StringContent(advertiserId), "advertiser_id");
            formData.Add(new StringContent("UPLOAD_BY_URL"), "upload_type");
            formData.Add(new StringContent(imageUrl), "image_url");
            
            var request = new HttpRequestMessage(HttpMethod.Post, url);
            
            // 添加 Access-Token 请求头
            if (!string.IsNullOrEmpty(auth.AccessToken))
            {
                request.Headers.Add("Access-Token", auth.AccessToken);
            }
            
            request.Content = formData;
            
            _logger.LogInformation("上传图片到巨量引擎: AdvertiserId={AdvertiserId}, ImageUrl={ImageUrl}", 
                advertiserId, imageUrl);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            
            _logger.LogInformation("巨量引擎图片上传响应，状态码: {StatusCode}, 响应长度: {Length}", 
                response.StatusCode, responseContent.Length);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("巨量引擎图片上传失败，状态码: {StatusCode}, URL: {Url}, 响应: {Response}",
                    response.StatusCode, url, responseContent);
                throw new HttpRequestException($"巨量引擎图片上传失败: {response.StatusCode}");
            }
            
            var result = JsonSerializer.Deserialize<ByteDanceApiResponse<ByteDanceImageUploadResponse>>(responseContent);
            
            if (result?.Code != 0)
            {
                _logger.LogError("巨量引擎图片上传返回错误，Code: {Code}, Message: {Message}, 响应: {Response}",
                    result?.Code ?? -1, result?.Message ?? "未知错误", responseContent);
                throw new Exception($"巨量引擎图片上传返回错误: Code={result?.Code ?? -1}, Message={result?.Message ?? "未知错误"}");
            }
            
            if (string.IsNullOrEmpty(result.Data?.Id))
            {
                throw new Exception("图片上传成功但未返回图片ID");
            }
            
            return result.Data.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "上传图片到巨量引擎时发生异常: ImageUrl={ImageUrl}", imageUrl);
            throw;
        }
    }
}

