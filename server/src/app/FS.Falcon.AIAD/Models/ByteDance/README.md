# 巨量引擎项目配置说明

## 概述

`ByteDanceProjectConfig` 是用于创建巨量引擎广告项目（对应广告系列）的配置类。所有平台特定的参数都通过这个配置类进行管理，并存储在 `AdCampaign.ConfigJson` 字段中。

## 使用方式

### 1. 在创建广告系列时传入配置

```csharp
var request = new CreateCampaignRequest
{
    CampaignName = "测试项目",
    Budget = 1000m,
    BudgetType = "Daily",
    Config = new Dictionary<string, object>
    {
        ["ByteDanceProjectConfig"] = new ByteDanceProjectConfig
        {
            LandingType = "APP",
            MarketingGoal = "VIDEO_AND_IMAGE",
            AdType = "ALL",
            AppPromotionType = "DOWNLOAD",
            OptimizeGoal = new OptimizeGoalConfig
            {
                ExternalAction = "AD_CONVERT_TYPE_ACTIVE",
                AssetIds = new List<long> { 123456 }
            },
            DeliveryRange = new DeliveryRangeConfig
            {
                InventoryCatalog = "MANUAL",
                InventoryType = new List<string> { "INVENTORY_AWEME_FEED" }
            },
            DeliverySetting = new DeliverySettingConfig
            {
                BudgetMode = "BUDGET_MODE_DAY",
                Budget = 1000m,
                Pricing = "PRICING_OCPM",
                CpaBid = 10.5f
            }
        }
    }
};
```

### 2. 配置验证

系统会自动验证以下必填参数：
- `landing_type`（推广目的）
- `marketing_goal`（营销场景）
- `ad_type`（广告类型）
- 当 `landing_type = APP` 时，`app_promotion_type` 必填
- `optimize_goal.external_action`（如果提供了优化目标）
- `delivery_range.inventory_catalog`（如果提供了投放版位）
- `delivery_setting.budget_mode` 和 `budget`（如果提供了投放设置）

### 3. 配置存储

配置会以JSON格式存储在 `AdCampaign.ConfigJson` 字段中，格式如下：

```json
{
  "ByteDanceProjectConfig": {
    "landing_type": "APP",
    "marketing_goal": "VIDEO_AND_IMAGE",
    "ad_type": "ALL",
    "app_promotion_type": "DOWNLOAD",
    "optimize_goal": {
      "external_action": "AD_CONVERT_TYPE_ACTIVE",
      "asset_ids": [123456]
    },
    "delivery_range": {
      "inventory_catalog": "MANUAL",
      "inventory_type": ["INVENTORY_AWEME_FEED"]
    },
    "delivery_setting": {
      "budget_mode": "BUDGET_MODE_DAY",
      "budget": 1000,
      "pricing": "PRICING_OCPM",
      "cpa_bid": 10.5
    }
  }
}
```

## 配置类结构

### 主要配置类

- `ByteDanceProjectConfig` - 主配置类，包含所有项目参数
- `OptimizeGoalConfig` - 优化目标配置
- `DeliveryRangeConfig` - 投放版位配置
- `DeliverySettingConfig` - 投放设置配置（排期、预算、出价）
- `AudienceConfig` - 用户定向配置
- `TrackUrlSettingConfig` - 监测链接设置配置
- `RelatedProductConfig` - 关联产品投放配置
- `KeywordConfig` - 搜索关键词配置
- `BlueFlowPackageConfig` - 搜索蓝海流量投放配置
- `NativeSettingConfig` - 抖音号配置

## 注意事项

1. **必填参数**：根据不同的 `landing_type` 和 `marketing_goal` 组合，某些参数是必填的。请参考巨量引擎API文档。

2. **参数验证**：系统会进行基础验证，但复杂的业务规则验证需要在调用API时由平台返回错误信息。

3. **扩展性**：如果需要支持其他广告平台（如Google Ads），可以创建类似的配置类，例如 `GoogleAdsCampaignConfig`，并存储在同一个 `Config` 字典中，使用不同的key。

4. **序列化**：配置类使用了 `JsonPropertyName` 属性，确保序列化后的字段名符合API要求（snake_case）。

