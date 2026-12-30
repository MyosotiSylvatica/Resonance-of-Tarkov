# 每日黑市 / Daily Market

达到幸存者 II 后，在商店打开每日黑市。偏好可选随机、弹药、日用品、医疗或装备，换偏好不会立即改变当前货架。每日首次换货免费，以后每次 5 TC。达到老兵 III 后，每次生成货架有 65% 的机会抽取一个稀有货位。稀有商品全品类共享每个赛季周三件的额度。原黑市的箱子继续和商城共享原有周限购。

The daily market opens at Survivor II. Changing the preferred category affects the next reroll only. The first daily reroll is free and subsequent rerolls cost 5 TC. Starting at Hardened III, a shelf has a 65% chance to include one rare slot while quota remains. Rare purchases share a cap of three per season week. Original crates keep their shared shop limits.

## 源码与数据 / Source and data

- [Bazaar.json](../assets/data/Bazaar.json) contains the 3,351 candidate entries embedded in EchoServer.dll. Rebuild after editing. Back up live profiles before switching catalog revisions.
- [Bazaar.cs](../src/Server/Bazaar.cs) selects the shelf and validates each order against the account, season day and reroll counter. The first slot uses the original pool when available. The next two favor the selected group. The remaining three are random. Missing groups fall back to other eligible stock.
- [Rules.cs](../src/Server/Rules.cs) stores purchases and resets the counters. [Server.cs](../src/Server/Server.cs) checks local templates and preset trees, spends TC and sends mail. Clients receive metadata only for the current shelf.
- [Dashboard.cs](../src/Client/Dashboard.cs) displays the shelf. The reroll request uses negative choices from -1 through -5 for random, ammo, goods, medicine and gear. Purchases use the positive SKU. The server calculates the charge.

| Field | Meaning |
| --- | --- |
| Sku | Stable unique integer ≥ 100000. Never recycle a retired SKU. |
| Tpl | SPT item template ID. Use one entry per template. |
| Group | 1 ammo, 2 goods, 3 medicine, 4 gear, 5 weapons, 6 keys, 7 accessories. Groups 5–7 are random only. |
| Tc | Positive base price before the ordinary 10–40% or rare 0–15% discount. |
| Qty | Quantity per order. Stay within the template stack limit. Use 1 for presets. |
| Rare | Whether the expanded rare quota applies. |
| Preset | Native preset ID for a complete item tree. Leave empty for a standalone item. |
| Zh, En, Ru | Localized display names. |

这是编译时白名单。新增物品时请核对模板、堆叠上限、预设及商城已有门槛。货币、安全箱、任务凭证和系统物件不加入扩展池。保留已有商品编号，避免档案中的购买记录指向别的商品。修改后按[发布核验说明](RELEASE.md)运行测试。

## 可售范围 / Eligibility

运行 node tools/Check-Bazaar.cjs --game-root D:\SPT 检查本地候选表。追加 --prune 只会移除未达标的条目，操作前请检查工作区并保留备份。弹药必须在有效枪膛或弹匣的装填列表中，破片即使有价格也不出售。

At first use per server process, the expanded pool accepts eligible flea listings or standalone items in Fence’s main stock. This snapshot keeps trader restocks from rearranging a paid shelf. A restart can change the selection. The original dedicated slot keeps its existing rules. The offline check removes invalid templates before packaging and requires an actual chamber or magazine reference for ammo.
