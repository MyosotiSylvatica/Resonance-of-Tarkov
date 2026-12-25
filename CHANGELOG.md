# Changelog / 更新日志

## 0.30.0 — Black Fox specializations & infection controls

**Back up your profiles and update both server and clients.** Fika compatibility: Unknown. Build, automated regression tests and offline UI checks passed. Live raids and Fika co-op have not been verified.

### Disable infected events
Start the server once, stop it and edit `SPT_Runtime/user/mods/SPTEcho.Seasons/events.json`. Set **EnableInfectedZone** and **EnableHeavyInfectedZone** to **false** and restart. Both default to true. Existing configuration is upgraded automatically.

- Disabled rolls become ordinary raids. Double XP and co-op event chances stay unchanged.
- Disabling heavy infection also hides Special Ops and blocks reservations. To keep random heavy outbreaks but disable manual deployment, set **AllowHeavySelection** to false.
- External Halloween events are independent. Infected kill objectives, including Containment, still require kills and may stall without another source of infected.

### Black Fox
Choose one specialization under Perks at pass level 5. First pick is free, subsequent switches cost 30 TC. Changes apply on your next PMC raid and persist through prestige.
- Breacher — +20 kg carry limit, 15% less direct combat damage, −8% movement speed.
- Assault — +15% magazine packing and unpacking speed, −15% recoil, +8% movement speed.
- Recon — +20 ergonomics and a private 50 m AI scan every 60 seconds for 2 seconds. In infected zones the existing UAV instead reaches 125 m for 3 seconds.

### Interface
Redesigned daily market, ranks, tasks, campaign and orders. Supply orders now show item icons, available stash quantities and delivery progress. Achievement badges match the dossier.

### 中文更新说明
- 新增普通、重度感染区独立开关。关闭两类事件的方法见上方，修改后重启服务端。关闭重度会隐藏特殊行动并禁止预约。未调整感染者击杀目标，无感染者来源时战役「感染控制」可能停滞。
- 黑狐专精三选一，通行证 5 级解锁，首次免费，切换 30 TC，下局 PMC 生效，转生继承。破障手强化负重和防护，突击手提升压卸弹与机动能力并降低后座，侦查手增加人机功效并提供个人扫描。
- 重制黑市、段位、任务、战役与委托界面，新增回收物品图标、可交数量与交付进度，统一成就徽章。
- 请先备份存档，双端同步更新。尚未实战及 Fika 联机验证。

## 0.29.0 · Test build / 测试版

- Daily market at peak rank II. Six personal offers at 10–40% off, rounded to whole TC. Resets at 00:00 UTC+8. First reroll free, then 15 TC. Each item can be bought once per day across rerolls. Higher ranks expand the pool. Black Division also requires pass level 60.
- Ranks I–VI now show divisions. Existing RP thresholds remain unchanged. Above 3,000 RP, each full 2,000 earns a permanent season star. Claim 100 TC and one rare supplies crate per star under Rank → Honor & rewards. Equip special titles at 5 and 10 stars.
- UAV uses the gameplay camera and normalized output viewport. Live raid and Fika testing pending. Update both sides. Back up profiles first.
- 历史最高段位达到幸存者 II 后开放个人黑市，每日北京时间零点刷新六件商品，六至九折，价格取整。首次刷新免费，后续每次 15 TC，每种商品每天限购一次。段位越高，货池越大，黑色军团另需通行证 60 级。
- 前六个段位增加小段显示，保留原门槛。3000 RP 后每满 2000 RP 获得一颗赛季荣誉星，在段位 → 荣誉与权益逐颗领取 100 TC 和稀有物资箱。五星、十星可佩戴专属称号。
- UAV 改用游戏相机和归一化视口。尚待实战和 Fika 联机验证。请先备份存档，双端同步更新。

## 0.28.8 (client / 客户端)

- Updated UAV projection and silhouette rendering across LOD transitions. If outlines appear inverted, toggle Interface → Flip UAV vertically. Forge build uses sptecho.seasons and 0.28.8 on both sides.
- 调整 UAV 投影和模型细节切换时的轮廓绘制。若仍然上下颠倒，可切换 Interface → Flip UAV vertically。Forge 包双端统一为 sptecho.seasons 和 0.28.8。

## 0.28.7

- Added personal infected loot, stacking milestones, a 15-item cap, and post-raid mail. Squad objectives still use shared progress.
- Prioritized spawn zones near players. Distant idle infected attempt to move within UAV range.
- Update the server, hosts, guests, and headless instances together.

- 新增感染者个人战利品、叠加保底、单局 15 件上限与结算邮件。小队目标继续共享。
- 优先选择玩家附近的刷新区域，远处空闲感染者尝试进入扫描范围。
- 服务端、房主、队员与 Headless 实例需同步更新。

## 0.28.6

- Added automatic UAV sweeps every 30 seconds in infection zones.
- 感染区新增每 30 秒一次的自动 UAV 扫描。

## 0.28.5

- Added host-side idle patrols and stuck detection.
- 房主端新增空闲巡逻和卡墙检测。

## 0.28.4

- Added experimental visual compensation for stiff infected arms.
- 新增实验性感染者摆臂补偿。


