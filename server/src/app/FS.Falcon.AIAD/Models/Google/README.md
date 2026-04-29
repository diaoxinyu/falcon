# Google 广告平台对接说明

## 概述

本模块实现了 Google Ads（Google 广告）平台的 OAuth 2.0 授权和基础对接功能。

## 配置步骤

### 1. 在 Google Cloud Console 中创建 OAuth 2.0 凭据

1. 访问 [Google Cloud Console](https://console.cloud.google.com/)
2. 创建或选择项目
3. 启用 **Google Ads API**
   - 在 API 库中搜索 "Google Ads API"
   - 点击"启用"
4. 创建 OAuth 2.0 客户端 ID
   - 进入"凭据"页面
   - 点击"创建凭据" > "OAuth 客户端 ID"
   - 选择"Web 应用"类型
   - 添加授权重定向 URI：
     ```
     https://your-domain.com/api/ad-platform/callback?platformType=GoogleAds
     ```
   - 保存后获取 **客户端 ID** 和 **客户端密钥**

### 2. 申请 Google Ads Developer Token

1. 访问 [Google Ads API Center](https://ads.google.com/aw/apicenter)
2. 申请 Developer Token（开发者令牌）
   - 需要 Google Ads 账户
   - 申请可能需要审核时间
3. 获取 Developer Token 后，在配置中填入

### 3. 配置系统参数

在系统配置中设置以下参数：

- `AdPlatform.Google.ClientId`: Google OAuth 2.0 客户端 ID
- `AdPlatform.Google.ClientSecret`: Google OAuth 2.0 客户端密钥
- `AdPlatform.Google.DeveloperToken`: Google Ads 开发者令牌（可选，但调用 API 时需要）

## OAuth 2.0 授权流程

### 授权范围

默认使用以下授权范围：
- `https://www.googleapis.com/auth/adwords` - 访问 Google Ads API

### 授权流程

1. **获取授权 URL**
   - 调用 `GetAuthorizationUrlAsync()` 方法
   - 用户被重定向到 Google 授权页面

2. **用户授权**
   - 用户在 Google 授权页面同意授权
   - Google 重定向回配置的回调地址，携带授权码

3. **交换 Token**
   - 系统调用 `ExchangeAuthorizationCodeAsync()` 方法
   - 使用授权码换取 Access Token 和 Refresh Token

4. **刷新 Token**
   - Access Token 有效期通常为 1 小时
   - 使用 `RefreshTokenAsync()` 方法刷新 Access Token

## 注意事项

### 刷新令牌（Refresh Token）

- **重要**：只有在首次授权时才会返回 Refresh Token
- 如果用户之前已经授权过，需要设置 `prompt=consent` 参数强制重新授权
- 本实现已自动设置 `prompt=consent` 和 `access_type=offline` 以确保获取刷新令牌

### 开发者令牌（Developer Token）

- Developer Token 是调用 Google Ads API 的必需参数
- 每个 Google Ads 账户都需要单独申请
- 测试环境可以使用测试 Developer Token

### 授权重定向 URI

- 必须与 Google Cloud Console 中配置的完全一致
- 包括协议（https）、域名、路径和查询参数
- 本地开发可以使用 `http://localhost:port/api/ad-platform/callback?platformType=GoogleAds`

## 后续开发

当前实现已完成 OAuth 2.0 授权流程，业务功能（账户管理、广告系列、广告等）需要进一步集成 Google Ads API 客户端库。

### 推荐的 Google Ads API 客户端库

- **.NET**: `Google.Ads.GoogleAds` NuGet 包
- 使用 gRPC 协议，性能更好
- 支持完整的 Google Ads API 功能

### 实现示例

```csharp
// 使用 Google Ads API 客户端库的示例
var client = new GoogleAdsClient.Builder
{
    DeveloperToken = developerToken,
    OAuth2Mode = OAuth2Flow.Application,
    OAuth2ClientId = clientId,
    OAuth2ClientSecret = clientSecret,
    OAuth2RefreshToken = refreshToken
}.Build();

var customerService = client.GetService<GoogleAdsService>();
// 调用 API...
```

## 相关文档

- [Google Ads API 文档](https://developers.google.com/google-ads/api/docs/start)
- [Google OAuth 2.0 文档](https://developers.google.com/identity/protocols/oauth2)
- [Google Ads API .NET 客户端库](https://github.com/googleads/google-ads-dotnet)

