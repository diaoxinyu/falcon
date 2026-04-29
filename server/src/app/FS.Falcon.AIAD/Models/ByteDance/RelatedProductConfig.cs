using System.Text.Json.Serialization;

namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 关联产品投放配置
/// </summary>
public class RelatedProductConfig
{
    /// <summary>
    /// 商品库设置
    /// 允许值：SINGLE 启用sDPA、NO_MAP 不启用（默认值）、MULTI_PRODUCTS 多品投放
    /// </summary>
    [JsonPropertyName("product_setting")]
    public string? ProductSetting { get; set; }
    
    /// <summary>
    /// 商品库ID，当启用商品库时必填
    /// </summary>
    [JsonPropertyName("product_platform_id")]
    public long? ProductPlatformId { get; set; }
    
    /// <summary>
    /// 产品ID，当启用商品库时必填（通用版商品）
    /// </summary>
    [JsonPropertyName("product_id")]
    public string? ProductId { get; set; }
    
    /// <summary>
    /// 升级版商品库产品ID
    /// </summary>
    [JsonPropertyName("unique_product_id")]
    public long? UniqueProductId { get; set; }
    
    /// <summary>
    /// 产品ID列表，上限为10
    /// </summary>
    [JsonPropertyName("products")]
    public List<ProductItemConfig>? Products { get; set; }
    
    /// <summary>
    /// 投放条件ID
    /// </summary>
    [JsonPropertyName("asset_id")]
    public long? AssetId { get; set; }
}

/// <summary>
/// 产品项配置
/// </summary>
public class ProductItemConfig
{
    /// <summary>
    /// 产品ID（通用版商品）
    /// </summary>
    [JsonPropertyName("product_id")]
    public string? ProductId { get; set; }
    
    /// <summary>
    /// 产品库ID
    /// </summary>
    [JsonPropertyName("product_platform_id")]
    public long? ProductPlatformId { get; set; }
    
    /// <summary>
    /// 升级版商品库产品ID
    /// </summary>
    [JsonPropertyName("unique_product_id")]
    public long? UniqueProductId { get; set; }
    
    /// <summary>
    /// 投放条件ID
    /// </summary>
    [JsonPropertyName("asset_id")]
    public long? AssetId { get; set; }
}

