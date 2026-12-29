# 赛季武器上架说明

在 [Market.cs](src/Shared/Market.cs) 的 `Armory.Weapons` 中追加一行。保留往季条目，客户端和服务端都需要重新编译。

例如 S2 首次上架的武器可以这样填写。下面的编号和名称是示例，前三个 ID、物品数和口径需要按游戏数据库替换。

```csharp
new("预设ID","整枪模板ID","弹匣模板ID",
    parts:12, level:0, price:150, seasonal:false,
    sku:201, seasonNumber:2, zh:"中文名", en:"英文名", caliber:"5.56 × 45"),
```

- 从 SPT 数据库 `globals.json` 的 `ItemPresets` 选游戏默认预设。取预设 ID、根物品模板 ID、直接装在枪上且槽位为 `mod_magazine` 的模板 ID。`parts` 包含整枪根节点、随枪空弹匣和全部配件。不要使用装填了弹药的预设。
- `sku` 是稳定的商品编号，不可复用。每把枪只登记一次。限购记录按整枪模板区分，同一把枪换预设不会增加购买额度。
- `seasonNumber` 是首次上架的赛季，从 1 开始。填 2 表示从 S2 开始持续销售，赛季主题循环也不下架。
- `seasonal:false` 表示每款每周一把，按赛季开始日每 7 天刷新。填 `true` 则每赛季一把。雷电 Model 1 在独立的 `Armory.Kits` 中，也按周限购。
- 第四款开始自动分页。运行 `./build.ps1 -GameRoot <游戏目录> -Test` 核验预设和限购，再同步更新两端。
