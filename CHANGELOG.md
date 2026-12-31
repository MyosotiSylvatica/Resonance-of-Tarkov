# Changelog / 更新日志

## 1.1.6 · Season controls / 赛季管理 / Управление сезонами

**Update the server and all clients, including the Fika host.** Back up profiles and keep start.txt and season-settings.json. Existing servers keep their current schedule. By default the server rotates S1 → S2 → S3 → S4 → S1 every 60 days. Completing the pass is optional.

- New servers can choose StartingSeason (1–4). Set SeasonDurationDays (1–365) or disable AutoRotation to keep one season open. Daily and weekly refreshes continue.
- To switch an existing server to S3, start 1.1.6 once, stop the server, edit only SwitchToSeason to 3 in SPT_Runtime/user/mods/SPTEcho.Seasons/season-settings.json and restart. Leave Anchor intact. The request clears automatically. Choosing the current season keeps its progress and timer.
- **A different season starts a new cycle for everyone.** The server backs up profiles and settings first. On sync, previous results are archived, seasonal XP and rank reset and permanent rewards carry over. Returning to a previous theme starts fresh.
- The menu banner, dashboard and web panel now reflect the server schedule. Operations and perks stay active during fixed seasons.

**服务端、Fika 房主和所有客户端都要更新。** 请先备份存档，保留 start.txt 和 season-settings.json。老服默认沿用原进度。每 60 天按 S1 → S2 → S3 → S4 → S1 轮换，无需打满通行证。

- 新服可指定起始赛季 StartingSeason（1–4）。每季时长 SeasonDurationDays 可设为 1–365 天。关闭 AutoRotation 可固定赛季，日常和周常照常刷新。
- 老服切换至 S3 时，先运行一次 1.1.6，再停服，将 SPT_Runtime/user/mods/SPTEcho.Seasons/season-settings.json 中的 SwitchToSeason 改为 3，保留 Anchor，重启即可。指令自动归零，指定当前赛季不会重置进度或倒计时。
- **切换到其他赛季会让全服开启新一轮。** 服务端先备份存档和配置。玩家同步时归档原赛季成绩，重置赛季经验和段位，继承永久奖励。切回同名赛季也会重新开始。
- 横幅、通行证和网页面板同步显示赛季状态。固定赛季超过 60 天后，特殊行动和词条仍可使用。

**Обновите сервер и все клиенты, включая хост Fika.** Сделайте резервную копию профилей и сохраните start.txt и season-settings.json. Текущий график сохранится. По умолчанию сезоны сменяются каждые 60 дней в порядке S1 → S2 → S3 → S4 → S1. Завершать пропуск не нужно.

- На новом сервере можно выбрать StartingSeason (1–4). Задайте SeasonDurationDays (1–365 дней) или отключите AutoRotation для бессрочного сезона. Ежедневные и еженедельные обновления продолжатся.
- Для перехода на S3 запустите 1.1.6 один раз, остановите сервер, измените только SwitchToSeason на 3 в SPT_Runtime/user/mods/SPTEcho.Seasons/season-settings.json и запустите сервер. Не меняйте Anchor. Команда сбросится автоматически. Выбор текущего сезона сохранит прогресс и таймер.
- **Смена сезона затронет всех игроков.** Сервер сначала сохранит копии профилей и настроек. При синхронизации результаты попадут в архив, сезонный опыт и ранг обнулятся, постоянные награды сохранятся. Возврат к прежнему сезону начнёт его заново.
- Баннер и обе панели учитывают график сервера. В бессрочном сезоне операции и перки продолжают работать.

## 1.1.5 · Season calendar fix / 赛季日期修复

Fixed “Season closed” on servers using the Thai Buddhist calendar. New installations now save the start date in the Gregorian calendar regardless of system locale.

At startup, the server backs up and repairs a far-future date if subtracting 543 years yields a valid date within the past ten years, including today. For example, 2569-12-30 becomes 2026-12-30. The original is saved as start.txt.*.bak in the same folder. Normal scheduled starts and the 60-day S1–S4 rotation are unchanged.

Upgrading from 1.1.4? Stop the server, update only the SPT_Runtime folder and restart. Keep your existing start.txt and profiles. No client update is needed.

修复了使用泰国佛历的服务器可能一直提示“赛季未开放”的问题。新安装的服务端统一使用公历保存开赛日期，不受系统地区设置影响。

启动时，若异常的未来日期减去 543 年后是过去十年内的有效日期（含今天），服务端会先备份再自动修正。例如，2569-12-30 会恢复为 2026-12-30。原文件保存在同目录的 start.txt.*.bak。正常的预定开赛日期和每 60 天一次的 S1 至 S4 循环保持不变。

从 1.1.4 升级时，先停服，仅覆盖 SPT_Runtime 目录，保留现有 start.txt 和存档，再重启服务端。客户端无需更新。

## 1.1.4 · Fika zombie loading / Fika 感染者模型加载修正

Fixed a loading-order issue that could leave infected characters stiff or in a T-pose, especially in regular Infection Zones. Fika could skip zombie model preparation and use the standard player model instead.

Both infection modes now prepare zombie models when Fika receives the raid map. Bot profile loading waits for pending pool setup, with a timeout to avoid blocking the raid. Existing native pools are reused. Regular zones still mix infected and other AI. Heavy zones keep their timed waves.

Upgrading from 1.1.3? Update the BepInEx folder on the host and each guest. Server logic is unchanged. Keep your profiles and settings. All 14 pool simulations passed. Host and guest animations still need in-game confirmation.

修复了 Fika 加载时可能跳过僵尸模型准备的问题。此前感染者可能误用普通人物模型，出现动作僵硬或 T-pose，尤其是在普通感染区。

普通和重度感染区现在都会在 Fika 收到战局地图数据后准备僵尸模型，已有的原生对象池会直接复用。若对象池仍在初始化，AI 档案加载会等待，并设有超时保护。普通区保留感染者与其他 AI 混合刷新，重度区保留定时波次。

从 1.1.3 升级时，房主和每位客机玩家请覆盖 BepInEx 目录。服务端逻辑未变，无需重置存档或修改配置。14 项对象池模拟测试已通过，主客机实际动作表现仍待游戏内验证。

## 1.1.3 · Stash performance / 仓库性能优化

Fixed a source of recurring frame-time spikes in the stash. While the main menu was hidden, the client could search the entire scene for a missing post-raid screen roughly every two seconds. It now reads the game's menu and results UI references directly.

On one local 1.1.0 installation, 28 logged results-screen searches averaged 23.8 ms and peaked at 30.1 ms. The same search was still in 1.1.2. These are timings of the old lookup. The improvement in gameplay has not yet been measured.

Upgrading from 1.1.2? Update the BepInEx folder on each affected client. The full package includes a matching server build with unchanged server logic. No profile reset or configuration changes are required.

修复了一处可能导致仓库规律性卡顿的问题。此前离开主菜单后，客户端可能每隔约两秒搜索整个场景，寻找尚未出现的战后结算界面。现在直接读取游戏提供的主菜单和结算界面引用。

本地 1.1.0 日志记录了 28 次耗时较长的结算界面搜索，平均耗时 23.8 毫秒，最高 30.1 毫秒。1.1.2 仍有同一段搜索逻辑。以上数据仅代表旧版搜索耗时，实际帧率改善幅度尚待游戏内验证。

从 1.1.2 升级时，受影响的玩家只需覆盖客户端 BepInEx 目录。完整包附带同版本服务端，服务端逻辑未变。无需重置存档或修改配置。

## 1.1.2 · Fika UAV & PiP / 无人机识别与瞄具角标

Fika guests now check the remote AI roster as well as the game’s player list. Recon, Infection and Black Fox keep their own target filters, ranges and timers. Scan logs now include recovered targets.

While aiming, head markers use separate projections inside and outside the scope. Markers fade near the lens rim and use eight colors to distinguish enemy types. Hip-fire outlines are unchanged.

Update the server and all clients together. Tested with simulated Fika guests and projection tests on SPT 5.0.0 and server regression tests on 5.0.1. Live co-op and scope alignment still need in-game confirmation.

Fika 客机扫描时会补查远端 AI，按目标去重，并记录补认数量。侦查手、感染区和黑狐猎杀各自的目标范围和扫描周期保持不变。

开镜时，镜内和镜外分别计算头顶角标的位置，靠近镜框时淡出。首领为红色，黑狐部队橙色，护卫黄色，邪教徒紫色，感染者黄绿色，AI PMC 青色，掠夺者和游荡者蓝色，普通 Scav 和其他目标灰白色。未开镜时保留原有轮廓。

请同步更新服务端和所有客户端，保留存档和配置。已通过客机模拟、投影测试和双版本服务端回归测试，Fika 联机及各类瞄具的实际效果待实测。

## 1.1.1 · SPT 5.0.0 / 5.0.1

客户端和服务端统一使用 SPT 5.0.0 依赖构建，修复旧版服务端找不到 SPTarkov.Server.Core 5.0.1.0 的问题。无需替换 SPT 核心文件。

Both plugins now target the SPT 5.0.0 assembly baseline so 5.0.0 servers can load the mod without 5.0.1 assemblies. Keep your existing SPT core files.

## 1.1.0 · 黑狐猎杀与每日黑市 / Black Fox Hunt & Daily Market

**请同步更新服务端和所有客户端，包括 Fika 独立主机。** 保留现有存档和配置。旧客户端无法显示完整的新货架。

### 每日黑市 / Daily Market

黑市有 3,351 种候选商品，服务端从中筛选可上跳蚤市场或黑商在售的商品，排除破片、测试物品和缺失模型的模板。六个货位中保留一个原黑市货位，另外五个从扩展池抽取。选择弹药、日用品、医疗或装备可让两个货位优先抽取该类。偏好在下次刷新时生效，缺货时回到随机抽取。

每天首次刷新免费，之后每次 5 TC。同款每天限购一次，刷新不会重置限购。最高段位达到老兵 III 后，货架有机会出现一件稀有商品，稀有商品合计每个赛季周限购三件。兑换后请在七天内领取邮件。

**Update the server and all clients, including Fika headless hosts.** Keep existing profiles and configuration. Older clients cannot display the full shelf.

The expanded pool has 3,351 candidates, filtered by flea eligibility or standalone Fence stock, model availability and preset validity. One slot retains the original selection. Two of the other five slots can favor ammo, household goods, medical supplies or gear on the next reroll. Unavailable categories fall back to random offers. The first reroll each day is free, then 5 TC each. Each offer can be bought once a day. Rare stock unlocks at peak rank III and shares a three-item limit per season week. Collect orders by mail within seven days.

### 特殊行动与战局卡牌 / Special Ops & Raid Cards

行动列表支持滚动，重度感染区和黑狐猎杀各有动态角标。战局卡牌更新了卡背和正面插画。预约黑狐后先进入其他地图会保留当天预约，不扣黑狐行动费。

The operation list now scrolls and shows animated badges. Raid cards have new artwork on both sides. Visiting another map before Labs keeps the Black Fox reservation for the day without charging its entry fee.

特殊行动列表可预约重度感染区或黑狐猎杀。两项共用每日首次免费，之后每次 15 TC，仅房主支付。一次预约一项，换项前先取消。黑狐猎杀只在普通实验室 PMC 生效。AllowBlackFoxSelection 可单独关闭预约。

侦查手每 60 秒独立扫描 50 米内所有敌对 AI。感染 UAV 只标记感染者。黑狐 UAV 只标记 Wedge、护卫和其他黑狐。个人强化黑狐 UAV 在下一次猎杀时扣 10 TC，每 15 秒标记 7 秒，侦查手每 12 秒标记 8 秒。余额不足时保留免费扫描。

Special Ops supports one reservation at a time. Heavy Infection and Black Fox share one free entry per day, then 15 TC per operation for the host. Recon independently scans all hostile AI within 50 m every 60 s. The optional personal Black Fox UAV costs 10 TC on the next hunt and marks the faction for 7 s every 15 s, or 8 s every 12 s for Recon.

普通实验室 PMC 战局在其他随机事件前独立抽取黑狐猎杀。服务端 events.json 的 BlackFoxPercent 默认为 15，设为 0 关闭，100 适合本地验证。缺少有效暗区实验室模板或可用区域时跳过。保留原生护卫和地图其他波次。免费 UAV 每 30 秒标记存活目标 5 秒。小队击杀 Wedge 后每名撤离或阵亡成员获得 60 TC，另外击杀全部三名护卫再得 40 TC。中途退出不计。

斩首行动筛选有效区域，在战局开始时请求指定原生小队。修正奖励提示。感染者受击折返仍在调查，参见[可选诊断](docs/INFECTED-AI.md)。待验证单机与 Fika 实际出生、瞄具标记和跨客户端结算。

Regular PMC Labs can roll Black Fox Hunt before other random events. Set BlackFoxPercent in events.json to 0 to disable or 100 for testing (default 15). The free UAV marks living Black Division targets for 5 seconds every 30 seconds. Each surviving or killed teammate earns 60 TC for Wedge and another 40 TC for clearing all three guards. Leavers are excluded. Decapitation checks native zones and requests a starting squad. Infected behavior remains under investigation. Solo and Fika live tests pending.

## 1.0.9 · 独立通行证入口与赛季武器

**本次请同时更新客户端和服务端。** 联机玩家更新 BepInEx，服主同步更新 SPT_Runtime。

### 主菜单

如果 UI Cleanup 将原版通行证移到了底栏，或其他模组的切换箭头与横幅重叠，可以在 **F12 → Resonance of Tarkov → Interface** 开启 **Standalone Battle Pass tile**。Resonance 会回到原来的独立位置。默认关闭，继续使用双横幅切换。

### 军火库

- 「赛季武器」首批上架丰和 20 式（120 TC）和北方工业 QBZ-191（150 TC）。两把枪均使用游戏默认预设，含一个随枪空弹匣，无通行证等级要求。往季武器会保留在商店中。
- 赛季武器和竞技场套件均为每款每周限购一次。雷电 Model 1 FA 仍需 40 级、220 TC。旧版的赛季购买记录不占用更新后的本周额度。

感染者中弹后跑开又折返的问题仍在排查中。

## 1.0.9 · Standalone pass tile and season weapons

**Update both the client and the server.** Players need the BepInEx folder. Server hosts also need to update SPT_Runtime.

### Main menu

If UI Cleanup moves the original pass to the bottom bar or another mod’s arrows overlap the banner, enable **Standalone Battle Pass tile** under **F12 → Resonance of Tarkov → Interface**. This restores Resonance to its own menu position. The shared banner remains the default.

### Armory

- Season Weapons debuts with the Howa Type 20 (120 TC) and Norinco QBZ-191 (150 TC). Both use the game’s default preset with one fitted empty magazine and no pass level requirement. Earlier weapons stay available in later seasons.
- Each season weapon and arena kit can be purchased once per week. The Radian Model 1 FA still costs 220 TC and requires level 40. Purchases under its previous seasonal limit do not count against this week’s allowance.

We’re still investigating reports of infected turning away after being hit and then returning to the chase.

## 1.0.2 — Maintenance update

No new gameplay features. Client patches now use SPT ModulePatch. This update also improves error handling and cleanup, reduces repeated lookups in health timers and UAV rendering, and adds optional CPU diagnostics in F12 (Pass CPU samples, off by default).

Existing 1.0.1 installations only need the BepInEx folder. The bundled server only changes its version number. Build and simulation checks passed. In-raid and Fika testing are still pending. Please report any issues with your logs and mod versions.

## 1.0.2 — 维护更新

本次以客户端补丁规范化为主，统一迁移至 SPT ModulePatch，改进异常处理和资源清理，减少健康栏计时与 UAV 绘制时的重复读取。F12 新增可选性能采样，默认关闭。没有新增玩法。

已有 1.0.1 只需更新 BepInEx，随包服务端仅同步版本号。编译和模拟测试已通过，实机战局及 Fika 联机仍待验证。欢迎附上日志和模组版本反馈问题。

## 1.0.1 — Carry limit and provision timers

**In-raid verification needed.** This client hotfix targets the carry limit switching between 77 and 107 kg with the weight perk. The simulated checks passed. Please test in solo or Fika raids and tell us if the limit still jumps or you notice any other issues.

Health panels now show remaining time for juice pain relief (4 min) and fish regeneration (10 min) using active game effects. Please report missing icons or overlapping timers with a screenshot, resolution and active perks.

Already on 1.0.0? Update only BepInEx. The bundled server only changes its version number.

## 1.0.1 负重与食品增益倒计时

**仍需实机验证。** 本次针对负重提升后上限在 77 和 107 kg 之间跳变的问题做了调整。模拟测试已通过，欢迎在单人或 Fika 战局中验证，遇到其他问题也请在评论区反馈。

健康栏新增好果汁镇痛（4 分钟）和水手情怀回血（10 分钟）的剩余时间，跟随游戏实际效果。若图标缺失或倒计时重叠，请附上截图、分辨率和所选词条。

已安装 1.0.0 的玩家只需更新 BepInEx，随包服务端仅同步版本号。

## 1.0.0 — Seasonal titles and pass navigation / 四季称号与通行证导航

- Fixed the Black Division bonus crate label overlapping the third choice at Elite levels 80 and 100.
- 修复精英轨道 80、100 级黑色军团装备箱赠品说明与第三个选项重叠的问题。
- Each season now has its own background and accent color. The full height of every top navigation tab responds to clicks, including its underline.
- Progress figures and counts use DIN Next LT Pro when installed. Pixel digits remain on the season banner. Adjusted Chinese, English and Russian text fitting.
- 顶部导航整块可点，含底部高亮线。四季分别使用独立的背景和主题色。
- 进度和数量优先使用本机 DIN Next LT Pro，赛季入口保留像素数字。调整中英俄文字排版。

- Claim five campaign crates in a season to unlock its legend title. Each season has its own unlock, and earned titles carry over into future seasons.
- Open the archive collection to compare seasonal titles and try three badge styles. The style selection lasts for the current session.
- Scroll over the reward track to turn pages in game or on the web panel. The central model retains wheel zoom in game.
- The three bars in the RESONANCE logo move in sequence, followed by a highlight across the lettering.

Update the client and server together. In-game and Fika testing is pending. Please share feedback in the comments, including your resolution and the steps to reproduce any issue.

- 当季领取 5 个战役箱即可解锁对应的传奇称号。春夏秋冬分别解锁，已获得的称号跨季保留。
- 在档案的典藏页查看四季称号，试用三种徽章风格。样式选择在本次游戏期间有效。
- 游戏内和网页面板都可以把鼠标移到奖励轨道上滚轮翻页。游戏内中央模型仍支持滚轮缩放。
- 左上角 RESONANCE 三道杠依次起伏，随后渐变高光扫过字母。

请同步更新客户端和服务端。游戏内效果及 Fika 联机仍待验证，欢迎在评论区留下建议。遇到显示问题时，请附上分辨率和复现步骤。

## 0.36.0 — Raid tracking, supply orders and infection zones

- Fixed missed raid and kill credit when an old ticket remained or a Fika room was reused. Matching PMC start records now also support custom raid IDs. Duplicate reports still count once.
- Supply orders now count found-in-raid items inside stash containers. Submission uses loose items first and takes only the required quantity from stacks. Equipped bags and non-FIR items are excluded. Relog after submitting to refresh your stash.
- Book a personal UAV in Special Ops. It costs 5 TC once when your next infection raid syncs. Regular raids keep the booking. Insufficient funds at activation cancel it.
- Heavy infection is now opt-in by default. Regular infection can occur on supported outdoor maps. Reinforcements use smaller batches and check distances to squad members. Idle infected pursue nearby players in regular zones and can pursue over longer distances in heavy zones.
- Update the server and all clients together, including headless hosts. Fika, AI navigation and third-party spawn mods still need live testing. Feedback is welcome. Please include your map, mod versions, host or guest role and redacted logs.

## 0.36.0 — 战局记录、物资兑换与感染区

- 修复旧战局记录残留、Fika 房间复用造成的战局与击杀漏记。兼容有对应 PMC 开局记录的自定义战局编号，重复上报只结算一次。
- 兑换支持仓库容器内的战局拾取物资，优先扣除外层物品，堆叠物资按需扣除。排除身上背包和非战局拾取物品。提交后请重新登录同步仓库。
- 在「特殊行动」预约个人 UAV，下一场感染局同步时扣 5 TC。普通局保留预约，激活时余额不足自动取消。
- 重度感染默认改为预约进入。普通感染在支持的室外地图随机触发。缩小单次补刷规模并检查队友距离，普通区空闲感染者追击附近玩家，重度区可远距离追击。
- 服务端、房主、队员及独立主机客户端需同步更新。Fika 联机、感染者寻路和其他刷怪模组共存仍需实测。欢迎在评论区反馈，请附地图、模组版本、房主或队员身份和脱敏日志。

## 0.35.5 — Sharper UAV outlines / UAV 轮廓清晰度优化

- Infected-zone UAV scans and the Recon specialization now draw outlines at full display resolution. Distant targets should look clearer, especially at 1440p and above.
- Kept the existing scan range, timing, target selection and fade. Full-resolution outlines may increase GPU load while a scan is visible.
- Update the server and all clients together. Automated viewport tests passed. Live DLSS and Fika checks are still pending.

感染区 UAV 与侦查手扫描改用屏幕原生分辨率绘制轮廓，改善远距离目标模糊。扫描范围、频率、目标和淡出时间不变。扫描期间显卡负载可能增加。请同步更新服务端及所有客户端。

Please share suggestions in the comments. If an outline looks blurry or offset, please include a screenshot, display resolution and upscaling settings.
欢迎在评论区提出建议。如遇轮廓模糊或偏移，请附截图、分辨率和超分辨率设置。

## 0.35.4 — Seasonal perk startup fix / 赛季词条启动修复

- Fixed a server startup crash when another mod replaces seasonal perks or leaves missing or duplicate IDs. Thanks to the player for reporting this with Seasonal Character.
- Resonance now reads stock SPT templates separately, preserves other mods’ entries and skips duplicate registrations. If a template is unavailable, the server logs a warning and skips the affected perk.

Update the server and all clients together. Automated tests covered modified perk tables. Seasonal Character and Fika have not been tested together in-game.

Please share your suggestions in the comments. If you still see a startup error, include your mod versions and the first exception from the server log.

- 修复其他模组替换赛季词条表、导致原始 ID 缺失或重复时的服务端启动崩溃。感谢玩家反馈 Seasonal Character 冲突。
- 独立读取 SPT 原始模板，保留其他模组的词条并避免重复注册。找不到模板时记录警告并跳过受影响的词条。

请同步更新服务端和所有客户端。已用模拟改表数据通过自动化测试，尚未进行 Seasonal Character 和 Fika 联机实测。

欢迎在评论区留下建议。如仍遇到启动报错，请附上模组版本及服务端日志中的首条异常。

## 0.35.3 — Weekly Global Events / 全服事件周更

- All players on the server share one primary and two secondary events. They rotate every seven days, even across season changes. The Global Events panel now shows the time until the next rotation. Upgrading keeps your current events until then.
- Campaign contribution bonuses now apply only to progress made while the event is active. You keep the extra contribution after the event ends.
- Summit, Global Events and Raid Cards now have matching shortcuts with distinct icons. Adjusted the dossier layout to keep the title filters clear of the shortcuts.

Update the server and all clients together. This build has not been tested in a live Fika session.

**What would you like to see next?** Please share your suggestions in the comments. I’d especially love to hear your ideas for new weekly events and raid cards.

- 全服共享 1 个主要事件和 2 个次要事件，每 7 天换一批，跨赛季也保持原有周期。全服事件面板新增倒计时，升级后保留当前事件至下次刷新。
- 战役贡献加成只计算事件生效期间新增的进度，事件结束后保留已获得的额外贡献。
- 统一巅峰、全服事件和战局卡牌入口的样式，新增独立图标。调整档案页间距，避免称号筛选按钮与顶部入口重叠。

请同步更新服务端和所有客户端。本版尚未进行 Fika 联机实测。

**下次更新你想看到什么？** 欢迎在评论区留下建议，尤其期待大家分享新全服事件和战局卡牌的创意！

## 0.35.2 — Daily Black Market & card sounds / 每日黑市与抽卡音效

- Rerolls now skip items purchased today and Twitch crates at their weekly limit. Buying an item leaves the other offers in place. Rerolling does not reset daily limits.
- The shelf shows fewer than six offers when stock runs low. If there is nothing new to offer, rerolling is disabled and costs no TC.
- Added soft paper sounds for shuffling, dealing and revealing cards. Cursed cards keep their chain sound.
- Update the server and all clients together.

- 每日黑市换批时排除当天已购商品及本周已达限购的 Twitch 物资箱。购买单件商品后其余货位不变，换批不会重置每日限购。
- 可用商品不足六件时按实际数量展示。没有新商品时禁用刷新，不扣 TC。
- 洗牌、发牌和翻牌新增轻柔纸牌声，保留诅咒卡的锁链声。
- 请同步更新服务端和所有客户端。

## 0.35.1 — UAV alignment / 扫描轮廓定位

- Map UAV and Recon outlines to the final display when the gameplay camera renders at a reduced resolution before upscaling. Keep offset viewports and the manual vertical flip option.
- 修正主相机低分辨率渲染后放大时，感染区 UAV 和侦查手轮廓偏左下、越靠边误差越大的问题。保留偏移视口及手动翻转选项。

## 0.35.0 — Black Fox Arcana / 黑狐命运牌组

- 30 cards in three lanes, with a high-tier draw by raid five and a legendary by raid twenty. Curses require confirmation. No curse blocks healing or secure containers.
- Devil's Pact trades protection and stamina for offense. Debt of Greed risks base pass XP and combat wages on death. Fool's Wager requires 12 AI kills and extraction for 100 TC, 3,000 XP and an epic Twitch crate. Failure forfeits positive RP.
- Field Medic sends a Combat Kit on extraction. Card crates and kits arrive by mail. Install matching versions on all clients and the server.
- 三类共 30 张牌，连续四局未出现史诗或传说时下局保底，连续十九局无传说时下局必出传说。诅咒牌需要二次确认，不限制治疗和安全箱。
- 恶魔契约增加承伤和耐力消耗。贪婪之债阵亡损失本局基础经验和战斗工资。愚者的赌局需击杀 12 名 AI 并撤离，失败不获正向段位分。战地医师撤离邮寄标准作战包。

## 0.34.3 — Skill tooltip names / 技能提示名称

- Fixed raw perk IDs in skill bonus tooltips, including Prodigy. No changes to XP multipliers or saved builds.
- 修复天才等词条在技能加成提示中显示内部编号的问题，不改变经验倍率和已有配点。

## 0.34.2 — Black Fox shuffle / 黑狐洗牌

- Added a skippable shuffle, three-card deal and reveal. Replay shows the same offer.
- 新增黑狐卡背、交错洗牌、三张发牌和翻面动画。可跳过或重播，不改变牌组。

## 0.34.1 — Infection treatment / 感染治疗

- Fixed Tap, Rack, Roll showing a repair prompt for a weapon with no malfunction.
- 修复「故障排除」让正常武器变红并提示修复 None 的问题。
- In raid, xTG-12 clears existing zombie infection. Perfotoran pauses it for 120 seconds. Repeat doses refresh the timer. The infection kit includes one extra xTG-12 at the same price.
- 战局内使用 xTG-12 清除已有的丧尸感染，蓝血暂停感染 120 秒，重复使用刷新计时。感染区生存包原价加送一支 xTG-12。

## 0.34.0 — Black Fox raid cards / 黑狐战局卡牌

- Open Raid cards beside Global events. Pick one tactical, bonus or challenge card for your next PMC deployment. Choosing is optional. Switching or cancelling is free before deployment. Refreshing keeps the offer. A failed deployment after server start can consume the card.
- Eight repeatable ribbons grant up to 300 pass XP and 6 TC per raid. Discover five secret titles and unlock Blood Pact by completing 50 raids with a partner.
- Squad bonds track shared raids, extractions and kills. Both surviving grants 3 TC from level 2. Level 3 adds 5% base pass XP. Level 4 grants 5 TC for 20 combined kills and joint survival. Each tier pays once per raid.
- 全服事件旁新增战局卡牌。战术、收益、挑战三选一，可跳过、免费改选或取消。服务器开始有效 PMC 战局后消耗，若此后加载中断也可能消耗。
- 八枚勋章每局最多奖励 300 通行证 XP 和 6 TC，新增五个隐藏称号和羁绊称号「血盟」。
- 默契等级按共同出战 1、3、10、25、50 局解锁。二级共同撤离 +3 TC，三级基础通行证经验 +5%，四级两人合计击杀 20 并共同撤离 +5 TC，五级解锁称号。每档每局最多结算一次。

## 0.33.0 — Presets, PMC stats and Summit / 预设、属性与巅峰

- Store three perk drafts. Pass levels 50 and 100 unlock permanent extra slots. Loading does not change active perks or specialization. Apply through the existing save flow and relog.
- Compare configured modifiers with first local PMC samples from the latest raid this session. Missing samples are explicitly marked.
- At pass level 100, open Summit from the XP bar. Every 5,000 excess XP grants one level worth 5 TC. Claim up to the next crate milestone at a time. Every 5 levels grants a random crate, every 10 a rare Twitch crate and every 25 a choice instead. Equip Ascendant at 50 and earn a season badge at 100. Claim before rollover. Existing daily overflow payouts remain unchanged.
- 词条页新增配装预设与属性总览。默认 3 槽，通行证达到 50、100 级各永久解锁一槽。预设仅载入草稿，保存配点后按原规则生效。实测列记录本次启动后最近一局本地 PMC 的首次触发值。
- 满级后点击经验栏的巅峰入口。每 5,000 超额经验升一级，每级 5 TC，每次最多领取到下个箱子节点。每 5 级随机箱、10 级 Twitch 稀有箱、25 级高级箱三选一，同级只给最高档。50 级解锁赛季称号，100 级获得纪念徽章。赛季结束前请领取奖励，原有每日超额经验收益不变。

## 0.32.0 — Medical supplies and Twitch crates

- Medical replaces Stims. Browse 6 first aid items, 9 trauma and pain relief items, and all 13 existing stimulants. IFAK moves here from Supplies at 5 TC with no weekly cap.
- Four new kits arrive by mail. Recruit costs 6 TC, Combat 16 TC, Rescue 38 TC and Infection 21 TC. Select individual kit items to preview them in game.
- In Cases, choose a tier and receive a random Twitch crate to open in your stash. Common unlocks at pass level 10 (35 TC, 5 per week), Rare at 30 (75 TC, 3 per week) and Epic at 60 (150 TC, 1 per week). The pools contain 8, 8 and 4 crate variants respectively.
- The daily black market can discount 15 medical items and all three crate tiers. Shop and market purchases share each player's weekly limits, including after rerolls. Updated the Chinese, English and Russian web shops.

### 0.31.8 — Infection zones

- Ordinary zones scale boss and AI wave chances once using infection intensity and SPT Halloween rules. Boss exemptions and zero chances are respected. Map hostility settings apply only to the current raid.
- In heavy infection zones, the Fika host retries disabling the regular non-wave AI spawner up to 12 times if it starts late.

### 0.31.7 — No Love From Fence

- Allocation increases from 4 to 6 points. Existing builds gain 2 spare points automatically. Risk stays at 2, keeping XP and TC bonuses unchanged.
- In-game and web descriptions explain the penalties at −7 Fence standing. Removing the trait restores the previous standing.

Back up your profiles, update the server and all Fika clients together, then restart. Offline tests passed. The new UI and Fika co-op have not been tested in a live raid.

### 中文更新说明

- **0.32.0** 「医疗」取代「针剂」，收录 6 种急救用品、9 种创伤与镇痛用品及原有 13 种针剂。IFAK 从补给移入医疗，仍为 5 TC，不限购。新增新兵、战斗、救援、感染四款组合包，分别为 6、16、38、21 TC，可逐件预览，邮件发放。
- **0.32.0** 「箱子」新增 20 款 Twitch 物资箱，按档随机发放，在仓库开启。普通、稀有、史诗分别在通行证 10、30、60 级解锁，售价 35、75、150 TC，每周限购 5、3、1 个。每日黑市可刷出三档箱子和 15 种医疗用品，刷新后仍与商店共享个人周限额。同步更新中英俄网页商店。
- **0.31.8** 普通感染区按感染强度和 SPT 万圣节规则调整首领及 AI 波次刷新概率，保留豁免和零概率规则，避免重复计算。地图敌对关系仅影响当前战局。重度感染区由 Fika 房主处理延迟初始化的常规非波次 AI 刷新器，最多重试 12 次。
- **0.31.7** 「失宠」配点由 4 提至 6，已有配置自动多出 2 点。风险值仍为 2，经验和 TC 加成不变。游戏和网页补充 Fence 声望 −7 的惩罚说明，卸下后恢复原声望。

请备份存档，服务端和所有 Fika 客户端同步更新并重启。离线测试已通过，新界面与 Fika 联机尚未实机验证。

## 0.31.6 — Juice and canned fish perk fixes

Both perks now check the item your PMC consumes in a raid directly. Existing selections carry over.

- With the juice perk, apple, grapefruit, Vita or Russian Army pineapple juice grants 240 seconds of pain relief.
- With the canned fish perk, humpback salmon, herring, Pacific saury or sprats restore 15 hydration immediately and regenerate 2 HP per second for 600 seconds.
- Effects apply only to the PMC consuming the item. Added protection against duplicate triggers in the same frame and diagnostic logs for both perks.

Back up your profile, update the server and all Fika clients, then restart both. Offline tests passed for all eight item mappings. Live raid and Fika testing are still pending.

### 中文更新说明

两项词条改为直接识别战局中本人 PMC 食用的物品，原有配点保留，无需重选。

- **好果汁**　饮用苹果汁、西柚汁、Vita 果汁或军用菠萝汁后，获得 240 秒镇痛。
- **水手情怀**　食用 Humpback 鲑鱼、鲱鱼、太平洋秋刀鱼或西鲱鱼罐头后，立即恢复 15 点水分，并每秒回复 2 HP，持续 600 秒。
- 增加同一帧重复触发保护和效果日志。加成仅作用于食用者。

请备份存档，同步更新服务端和所有 Fika 客户端并重启。8 种物品的离线匹配测试已通过，尚未进行实战和 Fika 联测。

## 0.31.5 — Perk points, carry limits and trader prices

- Eleven drawbacks now grant more points. Hemophilia and Osteoporosis each grant 3 points, while thirst and chronic fatigue each grant 2. Existing builds keep their selections and receive the extra points automatically.
- Risk rewards are calculated separately. The extra points do not increase XP or TC payouts. Reset costs are unchanged. The in-game and web panels show points and risk separately in Chinese, English and Russian.
- Breacher adds 20 kg to maximum carry weight in both the stash and raids. The combined bonus with Heavyweight caps at 35 kg before seasonal bonuses. Reopening the inventory no longer stacks the bonus.
- Fixed per-profile cash prices at the eight standard traders for the frozen Charisma penalty (+50%) and the Therapist discount (-5%). Barters and sale prices are unchanged.
- Fixed missing, stale or duplicate perk IDs outside raids.

**Updating from 0.31.3** — Includes the 0.31.4 fixes. Back up profiles, update the SPT 5.0.x server and every Fika client, then restart both. Offline regression tests passed. These changes have not yet been tested in a live Fika raid.

### 中文更新说明

- 11 个减益提高配点，血友病和骨质疏松各给 3 点，渴死鬼和慢性疲劳综合征各给 2 点。旧配装保留，自动补足差额。
- 配点与风险奖励分开计算。新增配点不额外增加经验和 TC，重置费用不变。游戏和网页面板同步显示。
- 破障手在仓库与战局均增加 20 公斤负重上限，防止重复叠加。与 Heavyweight 合计上限为 35 公斤，赛季加成另算。
- 修复八位常规商人的现金购买加价和医疗商折扣，按角色独立计算。修复局外词条 ID 缺失、残留或重复。
- 包含 0.31.4 修复。请备份存档，同步更新服务端及所有客户端并重启。已通过离线回归测试，尚未实机联测。

## 0.31.3 — Four seasons, global events and perk updates

**SPT 5.0.x · Fika compatible**
Back up profiles. Update SPT_Runtime on the server and BepInEx on every client, including the host. Restart both.

- Spring, summer, autumn and winter now rotate with shared seasonal modifiers. Automation cuts the time for new standard hideout crafts by 75% while active. Existing queues keep their timers.
- The merged perk pool offers 48 choices. Safecracker covers keys and keycards. Tap, Rack, Roll skips malfunction inspection. Three-Fingered adds a chance to drop the magazine on reload.
- The weekly stipend now includes 150,000 RUB, 1,000 USD, 1,000 EUR and 10 TC. Comeback trades lower extraction pay for higher pay on death.
- Updated Breacher carry limits, skill tooltips and infected loot modifiers. Clarified secure container restrictions and improved the pass banner, perk cards and medical kit previews.

Automated tests passed. The new reload and malfunction changes still need live Fika testing.

### 中文更新说明

- 春夏秋冬轮换，全服共享赛季事件。自动化生产期间，新开普通制作耗时降低 75%，已有队列保持原计时。
- 合并词条池开放 48 项，更新开锁大师、故障排除、三指、保护费与逆袭者。
- 调整破障手负重、技能提示与感染者掉落修正，明确安全箱限制，优化通行证入口、词条卡片和组合包预览。
- 更新前备份存档，服务端、房主和所有客户端同步更新并重启。新增换弹和排障机制仍待 Fika 实战验证。

## 0.30.2 — Specializations, skill perks and Tarcoin shop

**SPT 5.0.x · Fika compatible**
Back up your profiles. Install SPT_Runtime on the server and BepInEx on each client, including the host. Restart both.

- The pass banner and panel now step aside when the native Tarcoin shop opens. Closing the shop restores the banner.
- Moved Breacher and Assault movement modifiers and Assault recoil reduction to new game hooks. Added safeguards against repeated carry weight bonuses.
- PMC specialization sync now works independently of raid event sync. Optional F12 diagnostics log local effect samples.
- Added skill presets for Tarkov Shooter and Season 2 crafting, search and troubleshooting. Fixed progress rollback on refresh and added server-side Charisma freezing.

Offline regression tests passed. The new hooks and shop behavior still need live solo and Fika verification.

## 中文更新说明

- 打开原生 Tarcoin 商店时收起通行证并释放输入，关闭商店后恢复入口。
- 调整破障手和突击手移速、突击手后坐力的生效路径，防止负重重复叠加。
- 职业独立同步，新增 F12 职业诊断。
- 补齐塔科夫射手及 S2 制作、搜索、故障排除的技能预设，修复刷新后技能进度回退，补充魅力冻结。

更新前请备份存档，服务端和所有玩家客户端均需更新并重启。离线回归通过，职业和商店改动尚待实机及 Fika 联测。

## 0.30.1 — Russian localization and skill preset fixes

**SPT 5.0.x · Fika compatible.** Back up your profiles before updating. The ZIP contains both components. Install the SPT_Runtime folder on the server and the BepInEx folder on each client, including the host. Restart both.

### Skill perks
- Hercules now raises Strength and Endurance to at least level 15 in S1 or 20 in S2. Higher levels stay intact. Removing the perk keeps XP earned above the temporary starting level.
- The equalizer perk now fixes the listed skills at level 25 in S1 or 30 in S2. Crafting stops gaining XP without changing its level. Removing the perk restores the original progress.
- The two perks remain mutually exclusive. Existing users can refresh the pass in the main menu and restart the game. No paid reset is needed.

### Russian support
- Use **中 / EN / RU** to switch between Chinese, English and Russian. The game remembers your selection.
- Added Russian text for the pass, shop, tasks, ranks, specializations, raid reports, UAV notifications and web panel.
- Improved long labels, multi-line perk descriptions and TarCoin row spacing.

Fika compatibility is based on player feedback. Automated regression tests and offline layout checks passed. This build has not had a separate live co-op or in-game typography check.

---

### 中文更新说明

**兼容 SPT 5.0.x 和 Fika。** 更新前请备份存档。整合包中的 SPT_Runtime 放到服务端，BepInEx 放到房主及每位玩家的客户端，双端更新后重启。

- 修复「大力士」对已有角色不生效的问题。S1 力量、耐力保底 15 级，S2 保底 20 级。已有更高等级不降低，取消后保留期间正常获得的经验。
- 修复「平均主义」的等级锁定。指定技能在 S1 固定为 25 级，S2 固定为 30 级。制造只冻结成长。取消后恢复原始进度。
- 两个词条仍然互斥。已选玩家在主菜单刷新通行证后重登即可，无需付费重置。
- 新增俄语界面及语言记忆，覆盖通行证、商店、任务、段位、战术专精、结算、UAV 提示和网页面板。
- 优化俄语长文本、词条详情和结算页 TC 明细间距。

Fika 兼容性根据玩家反馈标注。自动化回归与离线排版检查已通过，本构建未单独进行联机实测和游戏内字体检查。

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
