namespace FS.Falcon.AIAD.Models.ByteDance;

/// <summary>
/// 巨量引擎常量定义
/// </summary>
public static class ByteDanceConstants
{
    /// <summary>
    /// API基础URL
    /// </summary>
    public const string ApiBaseUrl = "https://ad.oceanengine.com/open_api/2";
    
    /// <summary>
    /// API v3.0基础URL
    /// </summary>
    public const string ApiV3BaseUrl = "https://api.oceanengine.com/open_api/v3.0";
    
    /// <summary>
    /// 图片上传URL
    /// </summary>
    public const string ImageUploadUrl = "https://api.oceanengine.com/open_api/2/file/image/ad/";
    
    /// <summary>
    /// OAuth授权URL
    /// </summary>
    public const string OAuthAuthorizeUrl = "https://ad.oceanengine.com/openapi/audit/oauth.html";
    
    /// <summary>
    /// OAuth Token URL
    /// </summary>
    public const string OAuthTokenUrl = "https://ad.oceanengine.com/open_api/oauth2/access_token/";
    
    /// <summary>
    /// OAuth刷新Token URL
    /// </summary>
    public const string OAuthRefreshTokenUrl = "https://ad.oceanengine.com/open_api/oauth2/refresh_token/";
    
    /// <summary>
    /// 广告名称长度限制
    /// </summary>
    public const int MinAdNameLength = 1;
    public const int MaxAdNameLength = 50;
    
    /// <summary>
    /// 标题长度限制
    /// </summary>
    public const int MinHeadlineLength = 5;
    public const int MaxHeadlineLength = 30;
    
    /// <summary>
    /// 行动号召文案长度限制
    /// </summary>
    public const int MinCallToActionLength = 2;
    public const int MaxCallToActionLength = 6;
    
    /// <summary>
    /// 默认预算和出价
    /// </summary>
    public const decimal DefaultBudget = 300m;
    public const decimal DefaultCpcBid = 0.5m;
    public const decimal DefaultCpaBid = 10m;
    
    /// <summary>
    /// 预算范围
    /// </summary>
    public const decimal MinDayBudget = 100m;  // CPM/CPC最低日预算
    public const decimal MinOcpmDayBudget = 300m;  // oCPM/oCPC最低日预算
    public const decimal MinTotalBudget = 300m;
    public const decimal MaxTotalBudget = 9999999m;
    
    /// <summary>
    /// 出价范围
    /// </summary>
    public const decimal MinCpmBid = 4m;
    public const decimal MaxCpmBid = 100m;
    public const decimal MinCpcBid = 0.1m;
    public const decimal MaxCpcBid = 100m;
    public const decimal MinCpaBid = 0.01m;
    public const decimal MaxCpaBid = 10000m;
    
    /// <summary>
    /// 推广目的类型
    /// </summary>
    public static class LandingTypes
    {
        public const string App = "APP";
        public const string Link = "LINK";
        public const string MicroGame = "MICRO_GAME";
        public const string Shop = "SHOP";
        public const string QuickApp = "QUICK_APP";
        public const string NativeAction = "NATIVE_ACTION";
        public const string Dpa = "DPA";
    }
    
    /// <summary>
    /// 营销场景
    /// </summary>
    public static class MarketingGoals
    {
        public const string VideoAndImage = "VIDEO_AND_IMAGE";
        public const string Live = "LIVE";
    }
    
    /// <summary>
    /// 广告类型
    /// </summary>
    public static class AdTypes
    {
        public const string All = "ALL";
        public const string Search = "SEARCH";
    }
    
    /// <summary>
    /// 预算模式
    /// </summary>
    public static class BudgetModes
    {
        public const string Day = "BUDGET_MODE_DAY";
        public const string Total = "BUDGET_MODE_TOTAL";
    }
    
    /// <summary>
    /// 出价类型
    /// </summary>
    public static class BidTypes
    {
        public const string Cpc = "CPC";
        public const string Cpm = "CPM";
        public const string Cpa = "CPA";
        public const string Ocpm = "OCPM";
        public const string Ocpc = "OCPC";
    }
    
    /// <summary>
    /// 操作类型
    /// </summary>
    public static class Operations
    {
        public const string Enable = "ENABLE";
        public const string Disable = "DISABLE";
    }
    
    /// <summary>
    /// 图片模式
    /// </summary>
    public static class ImageModes
    {
        public const string Small = "CREATIVE_IMAGE_MODE_SMALL";
        public const string Large = "CREATIVE_IMAGE_MODE_LARGE";
        public const string Group = "CREATIVE_IMAGE_MODE_GROUP";
        public const string Video = "CREATIVE_IMAGE_MODE_VIDEO";
        public const string VideoVertical = "CREATIVE_IMAGE_MODE_VIDEO_VERTICAL";
    }
}

