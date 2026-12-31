> 1.0.0的感染区、追击与 UAV 规则见 [README](README.md) 和 [更新日志](CHANGELOG.md)。下文保留旧版记录。

# Resonance of Tarkov 0.28.7 · S01 封锁线
本版同时更新服务端、房主、队员和独立主机客户端。普通 / 重度感染区按个人击杀独立抽取战利品，结算后合并邮寄，邮件有效期 7 天。普通、稀有、史诗、传说概率分别为 6/2/0.5/0.1% 和 10/4/1/0.3%，重度另有 0.05% 黑色军团箱。每 20/50/100 杀叠加普通/稀有/史诗保底，最多保留品质最高的 15 件。优先附近刷新区域，空闲远端感染者尝试进入附近 100 米，寻路失败时保留本地巡逻。未实机联机验证。
Update both server and clients including headless hosts. Personal infected loot is mailed after each raid (7 days, up to 15 items). Idle infected outside UAV range try to navigate closer.

## 历史版本说明 / Previous versions
0.28.6
客户端测试版，服务端沿用 0.28.1。普通及重度感染区同步完成后自动提示，每 30 秒扫描本机角色周围 100 米内的存活感染者。橙色轮廓持续 2 秒，随后 0.5 秒淡出。无需按键，队员独立扫描，仅限本地已加载的目标。未进行游戏内验证。
UAV scans run automatically every 30 seconds in infection zones. Range 100 m, outline 2 s, fade 0.5 s.

0.28.5 客户端测试版。感染区由房主或专服客户端为无敌情、长时间停滞的感染者尝试短距离巡逻。日志检索 infected patrol。服务端沿用 0.28.1，未实机验证。

上一版客户端 0.28.4 测试版，服务端沿用 0.28.1。房主和队友分别更新客户端。感染者移动 2 米且上臂持续静止时，近处可见模型启用视觉摆臂，原始骨骼和判定不变。日志关键词 [Rig] visual swing。未进行联机实测。回退请使用 0.28.3 客户端。

测试版，编译基线为 Windows SPT 5.0.0、Fika.Core 3.0.0、IL2CPP 和 .NET 10。SPT_Runtime 指实际存放 SPT.Server.exe 的目录。

## 0.28.3 · 感染者肩臂绑定测试版（仅客户端）
- 含 0.28.2 的分批补怪。服务端沿用 0.28.1，房主、队友和 Headless 关闭游戏后合并客户端 BepInEx。不要同时加载旧独立 InfectedRig。
- 感染者上衣在 ApplySkin 后约 0.35 秒开始检查，允许延迟初始化及最多四次尝试。按原生 PlayerBones 匹配双臂共用的根节点、锁骨、手肘、前臂和手掌。只有整套渲染骨骼匹配才更新。保留原生动作、命中判定、AI 和网络协议。
- BepInEx/LogOutput.log 搜索 [Rig] animated arms。observed=True 表示远端观察对象，corrected 是校正的引用数量，0 表示原引用已经一致。no complete animated arm chain 表示跳过。motion 记录短时移动距离及相对起始时的上臂局部旋转最大差值，不能单凭静止样本判断动画异常。
- 联机复测请比较同一只感染者站立、开阔地奔跑、挥击及远近切换。若持续僵直，保留双方日志和约 10 秒的连续画面。
## 0.28.2 · 海关补怪分散测试（仅客户端）
- 服务端沿用 0.28.1，房主、队友和 Headless 更新客户端，退出游戏后覆盖 BepInEx。
- 重度感染区每波按最多 3 只分批请求，批间目标 6 秒，上一批尚未完成或无安全区域时延后。每批轮换玩家、核对存活上限、减少重复选区和在已有感染者附近补怪。避开已知刷新点离玩家不足 25 米的区域。实际落点由游戏决定。
- 主机 BepInEx/LogOutput.log 搜索 infection scan，alive 为存活数，within100m 为离任一玩家不超过 100 米的感染者数量，closestM 为最近距离（-1 表示无感染者）。wave requested 是请求，不保证实际落点。不会传送或删除已存在的感染者。
## 0.28.1 · 感染者血量与骨骼修复测试
- 同步更新服务端、房主、Headless 和所有客机，重启后新生成的感染者生效。沿用 0.28.0 配置。不要同时使用旧版独立 InfectedRig 或替换模型的 InfectedFix。
- 服务端加载时修改五类感染者模板（assault、pmc、civil、laborant、screamer），头部最多 45 HP，胸部最多 120 HP，腹部和四肢不变。覆盖使用这些模板的所有战局，其他模组后续调整仍可能覆盖。普通 Scav、PMC 和感染塔吉拉不变。不修改原始数据库。
- 原版外观。优先检查完整锁骨及肩臂层级，仅存在唯一完整激活骨架时对渲染器校正。无匹配或多套匹配时保留原兼容处理。动作扭曲需要实战复测。
- 服务端日志搜索 health presets。客户端 BepInEx/LogOutput.log 搜索 [Rig] full hierarchy、rebound、no exact upper-body hierarchy 或 multiple complete。请用相同战局主客机对照肩臂、跑动、攻击和远近切换。

## 0.28.0 · 特殊行动 / Special Ops
- 服务端与所有客户端（含 Headless）同时升级，解压时合并目录，原存档和配置保留。未预约时按原概率随机触发，不收取费用。旧 events.json 缺省允许主动预约，在 user/mods/SPTEcho.Seasons/events.json 中加入 "AllowHeavySelection": false 并重启可单独关闭预约，随机概率由 HeavyInfectionPercent 控制。
- 进入通行证 → 特殊行动 → 免费预约或二次确认 15 TC。照常选择支持感染的室外 PMC 地图。每天首次主动开启免费，之后每场 15 TC。北京时间零点重置免费次数并清空未使用预约。可在创建战局前取消。有效战局由服务器创建时消耗，之后断线或退出不退费。余额不足时回到随机模式并保留预约。Scav、工厂、实验室、不支持感染或已有原生感染的地图不消耗。
- Fika 仅匹配当前房间的房主预约。房主操作后正常建房；队友无需预约，队友自己的预约保留。无法确认房间时保持随机，不扣费。独立托管需匹配实际房主身份，暂未验证代开。无论随机或主动，重度感染的收益均沿用 0.27.0。
- 首轮动态补怪在事件同步约 12 秒后开始。重度单人补至 6，之后每 35～55 秒 4～6 只，同时存活目标上限 10；多人补至 10，之后每 30～45 秒 6～9 只，目标上限 16。达成清剿目标后每 60～90 秒单人补 3 只，多人补 5 只。普通感染参数不变。上限仅控制模组补怪，原生刷新和初始波次另计。
- 房主在存活玩家之间轮换，按候选区域内刷新点到玩家的距离筛选，排除已知点距离任一玩家不足 25 米的区域，优先选择约 70 米的区域。没有合适区域时 12 秒后重试。最终位置及实际刷出数量仍由游戏决定。

## 0.27.0 · 重度感染区
- 同时更新服务端、房主、队友与 Headless。合并压缩包内目录，保留原配置和存档。已含 0.26.1 骨骼与视野修复，移出旧独立 Resonance.InfectedRig 插件后重启。未调整蛇形走位。默认概率 5%。
- 有效战局的通行证基础经验、减益与转生加成、撤离经验合计额外增加 50%，向下取整。任务和清剿阶段经验不重复放大。
- 单人每只 2 TC，组队每只每人 1 TC，击杀最多 60 TC。阵亡击杀收益减半向下取整，成功撤离另加 15 TC。跑离、失踪、主动退出无事件奖励。小队按有效成员战后确认的感染者击杀合计，先撤先结，后续补差。
- 单人 5 / 10 / 20 / 30 只，小队 10 / 20 / 40 / 60 只。各档依次追加 500 XP、1000 XP、Twitch 普通箱、Twitch 稀有箱。阵亡保留阶段奖励。物资箱随系统邮件发放，7 天内领取。
- 档案 → 感染。疫区幸存者要求成功撤离一次。清道夫·零号要求个人累计击杀 300 名重度感染者。末日行者要求满档并撤离 10 次。最后的生还者要求单人满档并撤离一次。新增统计从升级后开始，已关闭的战局不补发。

## 0.26.0 · 转生继承
- 适用于同账号正常 PMC 转生。保留模组通行证等级、经验、精英资格、领取及限购记录、段位、成就、赛季任务与战役贡献、小队记录和词条选择。沿用 SPT 钱包继承。尝试保留本模组未领邮件，沿用原有效期。仓库物品按原版转生规则处理。
- 每转提高每日战局薪酬上限 5 TC、增益预算 1 点、战局通行证基础经验 3%，五转封顶。与减益比例相加。满级额外 TC、事件和回收上限不变。档案 → 转生可查看加成，1、3、5 转解锁涅槃者、轮回老兵、不朽传奇。
- 赛季内正常转生后，回到菜单同步时每档转生等级发一次补偿，按转生前通行证等级计算。1～19 级为 5 万卢布和 IFAK，20～39 级为稀有物资箱 1 个，40～59 级为稀有物资箱 2 个，60～79 级为特等物资箱 1 个，80～99 级为特等物资箱和黑色军团箱各 1 个，100 级为特等物资箱 2 个及黑色军团箱 1 个。系统邮件 7 天内领取。
- 0 级、历史转生、强制设级、普通删档不补发。原版现有转生等级可解锁称号和加成。已丢失的旧档无法自动恢复。
- 停服备份 user/profiles 和模组配置，保留 start.txt、events.json、rooms-s01.json、perk-rules.json。服务端、房主和队员同步更新。先用测试档验证转生、邮件和联机结算。未进行真实转生或多人实机验证。

## 0.25.0 · 商店排版与通行证一键领取
- 游戏内商店改用单排分类导航，突出当前分类、每周特供和可用余额，分隔商品图标、价格与名称。
- 游戏内通行证奖励详情右上角新增一键领取，自动收取所有已解锁轨道中未领取的固定奖励。每 20 级自选奖励及其附赠内容保留到手动选择后发放。
- TC 直接入账，实物每封系统邮件最多 16 项，请在 7 天内取件。更新前备份存档并保留配置，服务端、房主和玩家客户端同步更新。

## 0.24.0 · 重度感染区（旧收益已由 0.27.0 替换）
- 新增独立 PMC 随机事件。默认概率 5%，支持海关、森林、储备站、海岸线、立交桥、灯塔、街区和两个等级的零号地带。工厂和实验室不参与。普通感染区沿用原有奖励。外部已开启的地图感染优先。
- 进图同步后开启浓雾，退出时恢复天气。战局地图配置移除常规 AI 和普通 Boss 波次，只安排感染者。继续沿用房主动态补刷和存活数控制。第三方独立生成器可能绕过地图配置。
- 每局按有效队员感染者击杀合计，每 2 只每人 1 TC，60 只封顶 30 TC 并记一次事件完成。阵亡减半向下取整，主动退出、失踪和跑离不计入、不发奖。未满 60 只也按实际数量结算。提前撤离按已结算人数先发，后续在小队结算窗口内补差。战局内显示预估，最终以服务端结算为准。
- 服务端 user/mods/SPTEcho.Seasons/events.json 增加可选字段 HeavyInfectionPercent，旧配置缺省 5，设 0 关闭。重度感染使用双倍、普通感染、合作事件分配后的剩余概率。测试档可将 DoubleXpPercent、InfectionPercent、CoopPercent 设为 0，HeavyInfectionPercent 设为 100，重启后进海关测试。测完恢复原配置。
- 备份存档和配置，保留 start.txt、events.json、rooms-s01.json。更新服务端、房主及全部队员客户端，房主开启 AI 和 Boss。检查服务端 heavy=True 和客户端 infection wave 日志。
- 已通过 9 张室外地图及结算模拟、编译和面板回归。实机雾效、Fika 出生点及其他 AI 模组兼容性待验证。

## 0.23.0 · 循环战役与收纳容器
- 五章全部达标后自动开启下一轮，无需全员领奖。各章同步累计，超额贡献顺延。第 1、2、3、4 轮起的目标为基础值的 100%、120%、140%、150%，TC 为基础值的 100%、110%、120%、125%，四舍五入到整数。第 4 轮之后倍率保持不变。
- 旧档贡献和章节领取记录沿用，原章节记为第 1 轮。完成过一局 PMC 的角色可在本赛季内用「战役 → 查找未领」回到历史轮次逐项领取。每人每轮另领一只特等物资箱，首轮已完成的也可补领。累计领取 1、3、5 次战役箱解锁破围者、战役骨干、封锁线传奇。实物发到系统邮件后请在 7 天内取件。
- 全服累计按服务端现存角色的赛季存档计算。删除或回滚角色可能使全服进度降低。切勿清空存档或重置 start.txt。升级前备份服务端存档和配置，主机、队员及服务端同步升级。战局结束后刷新游戏内面板查看进度，网页版没有战役和新容器页。
- 商店 → 补给 → 收纳容器。每角色每种每赛季限兑 1 次，按通行证等级解锁。

| 通行证等级 | 容器 | TC |
|---|---|---:|
| 15 | 弹匣箱 | 45 |
| 25 | 文件包 | 75 |
| 35 | 注射器收纳盒 | 95 |
| 45 | 钥匙卡收纳盒 | 110 |
| 60 | 防弹插板箱 | 160 |
| 80 | SICC 收纳包 | 250 |

已通过编译、前五轮模拟、旧档补领奖励、容器兑换、Fika 小队结算和面板交互模拟测试。未进行多人实机验证。

## 0.22.0 · 感染区动态补刷
- 普通 PMC 感染区保留原有地图波次。事件同步后约 12 秒由房主尝试补足初始存活数，单人 5 只，多人 8 只。优先使用靠近存活玩家的 AI 区域，实际出生点由游戏决定。
- 单人每 60～90 秒申请 3～5 只，多人每 45～75 秒申请 5～8 只。根据观察到的存活数量限制本模组的补刷，单人上限 8，多人 14。原生波次或其他模组可能另外生成。队友离场后按场内人数调整补刷，任务目标仍按原队伍人数计算。达标后按 150 秒、最多 2 只的节奏申请。
- 游戏内以原生提示显示共享击杀进度，约每 8 秒上报，提示存在延迟。最终结算以服务端战局记录为准。进度显示不作为发奖凭据。
- Fika 主机及队员和服务端请同步升级，保留原 start.txt 和存档。主机开启 AI 和 Boss。在主机 BepInEx/LogOutput.log 搜索 infection scheduler、infection wave、infection sample 分别检查调度权限、补刷申请、存活采样。
- 已通过编译及模拟测试。尚未实机确认 Fika 刷怪、生成位置、AI 性能和进度同步。全服战役仍为赛季内一轮。

## 0.21.1 · 感染区刷怪修正
- 本模组随机感染区优先安排 1 名普通感染者和 2 名同类随从，波次概率 100%，仍受 AI 上限、出生点和主机设置影响。默认第二波优先安排尖叫者。保留原生感染机制，未启用全局万圣节界面。其他模组已激活的感染地图沿用外部配置。
- 请更新双端，Fika 主机开启 AI 和 Boss。服务端搜索 [Resonance] infection map= 查看计划，主机 BepInEx/LogOutput.log 搜索 infection sample= 查看同步后约 30、75、120 秒的存活 AI 和感染者采样。采样为零不代表整局未生成。
- 已检查 11 张地图配置及 Fika 房间模拟，尚未验证实机生成、刷新位置及连续尸潮。

## 0.21.0 · 黑色军团与防具军需
精英 80、100 级保留原有自选和 TC，各附送一个黑色军团装备箱。旧档已有对应领取记录时，在战局外读取面板补发一次，系统邮件七天内领取。两种箱的基础奖池分别为 30 和 32 项，各抽 5 件。
商店 → 箱子 → 防具军需提供普通、特等上锁箱及普通、稀有、特等已解锁装备箱。装备箱包含多种装备，不保证出护甲。黑色军团箱 60 级可购，180 TC，每第三个赛季周进入特供，与原价共用每周一次额度。装备箱和针剂详情使用 SPT 5.0 基础配置快照，改表服务器以实际配置为准。
常规弹药、针剂一次最多兑换 5 份。请同时更新双端，升级前备份存档并保留原 start.txt。

## 0.20.0 · 针剂、组合包和每周特供
更新服务端、房主及全部玩家客户端。保留玩家档案、start.txt、perk-rules.json、events.json 和 rooms-s01.json。新分类位于游戏内商店第二行。
13 种针剂分两页。Obdolbos 2 常规每人每赛季周限 5 次，其余针剂和三种组合包不限购。组合包每种一支，点击预览下方名称切换。确认兑换后通过一封系统邮件发货，七天内取件。
每个赛季周轮换三种针剂、一个组合包、一款裁判配件、一个上锁箱。原价乘 0.75 后四舍五入。每人每款每周一次，独立于常规限购。按服务器 start.txt 每七天北京时间零点换周。跨周请刷新后重新确认。上锁箱仍需自行解锁。
Update both sides. Open Stims, Kits or Deals in the in-game shop. Kits deliver one of each injector in a single mail. Six offers rotate per season week at 75% rounded, one per player per offer, separate from normal stock.

## 0.19.1 · 头衔与余额
更新两端。恢复 Tarcoin 图标，余额独立显示。档案中佩戴的渐变头衔会在页首和模组段位榜的昵称前显示。其他玩家更换头衔后点击刷新。
Update both sides for title prefixes on the mod leaderboard. Refresh to see changes.

## 0.19.0 · 战地经济
停服备份 user/profiles 和 user/mods/SPTEcho.Seasons。保留 start.txt、events.json、perk-rules.json、rooms-s01.json。服务端包解压至 SPT_Runtime，玩家和房主客户端包解压至游戏根目录。建议先用测试档验证回收与多人结算。
游戏内「委托」页展示薪酬、两张悬赏图、六张订单和八项成就。旧成就可补领一次。网页版未加委托。
PMC 成功撤离 3 TC，满 20 分钟 2 TC，全队成功撤离再加 3 TC。有效成员共享 AI PMC 每人 1（最多 5）、Scav 每 5 人 1（最多 3）、首领每人 3（最多 6）。单局基础封顶 15，死亡减半取整，匆匆撤离和退出不发。每两点风险加 10%（奇数上取一档），最高 50%，津贴向下取整。每日薪酬含津贴最多 50 TC。队友晚交按本人的原结算日补差。地图首撤、事件、满级和成就另计。
北京时间零点刷新地图和薪酬。每个赛季周全服同步轮换订单，个人限额 100 TC。只收仓库最外层战局拾取单件，装备、嵌套容器内和堆叠物不收。按钮数量取可交数量和剩余需求的较小值。点击两次确认，按模板扣除，贵重物品请先移入容器。分批提交预留整单额度，交齐发奖，赛季周切换时未完成进度清零、已交物资不退。服务端扣物后请重新登录再操作仓库，避免旧客户端物品残影。
Update both sides. Open Orders in game. Loose single FIR stash items only. Confirm twice. Partial orders reserve the full payout and expire without refund on season week rollover. Relog after submitting before manipulating the stash. Raid pay including risk caps at 50 TC per day. Map bounties and achievements are separate.

## 0.18.1 · 三栏档案
更新服务端和全部客户端，保留 0.18.0 的配置、房间快照及档案。服务端新增本人昵称、阵营字段。游戏内打开档案，选中右栏称号后点击下方佩戴或卸下。左下角切换语言、刷新。其余页面沿用原功能布局，共用新背景和导航。
Update server and clients. Select a title in Dossier and use the bottom button to equip or remove it.

## 0.18.0 · 全服战役与个人档案
停服备份 user/profiles 和 user/mods/SPTEcho.Seasons，保留 start.txt、events.json、perk-rules.json 和 rooms-s01.json。服务端解压到 SPT_Runtime，所有 Fika 玩家将客户端解压到游戏根目录。旧版未保存的房间无法找回，升级前先让所有人结束战局。测试版未实测真实联机或帧率。
游戏内通行证新增「战役」「档案」，网页版不含新页。战役按当前服务端保存的角色档案合计，移除角色会降低合计值。目标固定，同步累计、顺序开放，无个人排名。完成过 PMC 战局即可在赛季开放期领取，每档每角色限一次。刷新查看最新进度。
1. 500 Scav，20 TC
2. 150 次成功撤离，稀有物资箱
3. 30 名首领，50 TC
4. 500 名感染者，稀有贵重物品箱
5. 200 人次完成事件目标，100 TC。按个人成功结算计数，单人也可推进。
档案中的八项成就达标可佩戴，显示在通行证与模组战报。已有撤离、首领、地图和总击杀等数据保留。细分击杀、时长、连续撤离和事件完成次数从更新后累计。
房间登记、绑定、人数与救援更新会写入服务端模组目录 rooms-s01.json。重启按快照和角色记录重新匹配，收到结算或主菜单刷新时补算。房间保留约 4 小时，大厅登记 5 分钟。此功能不恢复 Fika 游戏进程或未提交的战局结果。出现 room save 或 room recovery 日志时检查目录权限、磁盘及快照。
events.json 新增可选 InfectionCap（默认 22，范围 1–100）和 SpecialWaveLimit（默认 2，范围 1–8）。模组追加的特殊敌人遵守地图 AI 上限，感染强度取 InfectionIntensity 和 InfectionCap 较小值。低性能主机可试 15 和 1。不会限制其他模组或原生控制器生成的全部 AI。更新配置后重启。
Update both sides. Open Campaign and Dossier in game. Chapter rewards are personal. Preserve rooms-s01.json and profiles together. Recovery requires submitted raid results and does not restore the Fika process.

## 0.17.2 · 普通 PMC 赛季奖励
关闭游戏并停服，备份玩家档案和配置。同时更新服务端及所有 Fika 客户端。保留 start.txt、perk-rules.json 和 events.json。
原版通行证 → 赛季奖励。普通 PMC 完成任务且达到等级时自动开放额外交易，刷新对应商人查看，沿用 SPT 的价格计算和忠诚度。原有库存保留。无需创建赛季角色。
- 开倒车 → Specter，Peacekeeper I
- 禁忌知识 → M53A1，Peacekeeper II
- 数字拼图 + Lv30 → LV-119，Peacekeeper III
- 披着狼皮的羊 + Lv25 → 2 日突击包，Ragman III
- 历史展望 + Lv30 → Siege-R，Peacekeeper III

在模组领取段位奖励后，III 靶纸、IV 墙面、VI 狗牌、VII 上衣及短裤直接解锁。旧档在主菜单刷新时按领取记录补齐。原版段位页展示领取状态，排行榜不变。外观列表未刷新可重新登录。
战报首次绘制后确认。结算或主菜单按 F7 查看最近战报。服务端可查 [Resonance] Report saved。
Update both sides. Standard PMCs automatically unlock five KORD trader offers after meeting quest and level requirements. Trader loyalty applies. Refresh at the main menu to restore cosmetics for claimed ranks. F7 reopens the latest report.

## 0.17.0 · PVE 小队事件
协议 v17。关闭游戏并停服，备份玩家档案和配置，更新服务端、房主与所有玩家的客户端，保留 start.txt、perk-rules.json 和 events.json。旧配置缺少 CoopPercent 时默认 30。不要同时运行旧版 DLL。建议先用测试档。

事件 | 小队 / 单人 | 每人奖励
---|---|---
感染区 | 合计击杀 30 / 10 名感染者 | 15 TC
双倍经验 | 通行证基础、减益和撤离经验翻倍 | 任务不翻倍
联合清剿 | 合计击杀 10 / 4 名非玩家、非感染者 | 10 TC
斩首行动 | 任意队员击杀 1 名 Boss | 15 TC
全员撤离 | 所有登记成员均成功撤离 | 20 TC
战地救援 | 在队友 8 米内累计恢复 5 HP，单排自疗 | 10 TC
坚守阵地 | 累计生存 30 / 10 人分钟 | 500 通行证 XP
后勤补给 | 本人成功撤离 | 邮寄随机稀有物资或贵重物品箱

各人独立发奖。成功撤离全额，阵亡者贡献计入目标，达标后 TC 和合作 XP 减半向下取整。全员撤离需全部成功，箱子仅本人成功撤离发放。双倍事件仍按个人实际经验结算。匆匆撤离、失踪、主动退出不计入合作达标。队友有效击杀提供 3 RP 协助分，阵亡 1 RP，每人每局一次，总增幅仍限 60。战地救援使用客户端生命恢复与距离判定，可能包含持续回血。

队友的贡献在其提交结算后才计入。主菜单、战报或下一次有效结算可补领，F7 复查最近一局。组队依据 Fika 房主、房间码、地图、开局登记及人数，未同步可能误判。未收到结算的掉线成员不凭空发奖，已提交的个人进度保留。缺员约 4 小时后下次检查关闭等待。进入新战局的玩家待结算或回菜单后再检查补发。0.18.0 起支持从房间快照恢复。未实测真实 Fika 联机。

Update server and all clients together. Squad members share goals and receive individual rewards. Killed members earn half of eligible team currency and XP, rounded down. Extractions and crates require survival. Pending rewards are reconciled after teammates submit their results.

## 0.16.2 · 客户端结算动画
经验与段位分在 2.2 秒内显示至最终值，可按空格跳过。跨段时徽章切换，金色晋升提示保留到关闭。F7 重看只回放动画，不重复发奖。使用本机 SPT_Data 段位图标，缺失时回退到段位编号。Press Space to skip the animation.
## 0.16.0 · 原生事件通知与战局结算
停服备份，更新两端，保留配置和档案。新版本完成首局有效 PMC 战局后，原生结算界面或返回主菜单收到新战报时自动打开全屏结算页。点击继续或按 Esc 关闭。主菜单和结算界面按 F7 可复查最近一局。已有旧记录不会补造明细。独立页面覆盖原结算界面，关闭后恢复原流程。
Update both ends. After a new PMC raid, press F7 at the main menu or results screen to review the last report. Click Continue or press Esc to close.
## 历史更新 · 服务端 0.15.2
修复进房和战局事件请求使用未初始化实例的问题。保持 v15 协议。已用 0.15.1 客户端的玩家无需更新。停服，仅覆盖 user/mods/SPTEcho.Seasons/EchoServer.dll，保留原有配置和存档。重启后进入新战局测试。
## 0.15.1 · 普通地图事件与个人词条
关闭游戏和服务器，先备份 user/profiles、start.txt、events.json、perk-rules.json。保留配置，更新两端，重启服务端和所有 Fika 客户端。Season 设为 2。正常选 PMC 普通图，无需进入活动地图。若仍显示 HALLOWEEN，检查服务端 External Halloween 日志、其他活动配置及刷怪模组。未实测关闭全局入口后客户端原生感染控制器的行为，实际感染者生成需进图确认。

- 失宠在首次启用时按玩家档案记录 Fence 声望并设为 −7，取消、切回 S1 或赛季结束后在主菜单刷新时恢复原值。期间的声望变化不会保留。变更后重登。卸载前每位玩家都应先取消、保存并确认声望恢复，直接移除插件无法自动还原。
- 幻听每 45–100 秒在本机播放一次游戏装备声，口无遮拦每 60–120 秒调用角色喊话。队友是否听见取决于 Fika 的语音转发。
- 手抖持续瞄准 3 秒后触发颤抖、疼痛和视野收窄。独行在客户端选边页限制 Scav。凝血障碍拦截本机 DoBleed(bool, EBodyPart) 路径，其他插件直接添加的流血可能绕过。
- 重量级负重上限增加 30 kg，起始阈值增加 5 kg，冲刺速度降低 5%。六项客户端词条需真人联机验证。服务端按已选词条结算风险点数。建议先用测试档，组队双方核对右下角提示、实际刷怪和个人效果。

Use normal PMC locations. Update all clients and the server together. Set Season to 2. Remove No Love From Fence and refresh before uninstalling to restore original standing. Changes while active are discarded. Test on a separate profile first.

## 0.15.1 · 进图同步修复
协议仍为 v15。从 0.14 升级需同步更新服务器及所有客户端。进图事件请求在后台串行发送，最多 5 次，25 秒后停止等待。未能同步时继续游戏。日志中搜索 [Resonance] event sync，timeout 表示等待超时，no-raid-ticket 表示服务器没有对应的 PMC 战局记录，waiting-host 表示尚未匹配房主。已知正常战局内暂停搜索菜单对象。
## 0.14.0 · 裁判配件与单排词条
商店配件每周每款一次，邮件领取。IRBIS 前握把 18 TC，Chevron 黄/红各 16，Phase5 黄 24，Justice 28，FALKE LE 32，FC1 基座 8，FC1 瞄具 26。已领取等级不补发。Ref parts are available once per week per item. Collect by mail. FC1 requires a compatible base.

单排 PMC 战局的正向技能增长按内向 +30%、外向 −30% 在结算时调整，与全局技能加成相加。未绑定战局不调整，绑定但房间为空按单排处理。Fika 房间信息缺失可能误判，建议联机先验证。Solo skill changes apply to positive PMC raid gains only, additively with SkillBoost.

## 0.14.0 · S2 可选规则（实验版）
停服备份玩家档案、旧插件和 start.txt。服务端与全部客户端一起升级，协议 v17。首次启动默认保留 S1。在服务端 user/mods/SPTEcho.Seasons/perk-rules.json 写入以下内容并重启即可启用 S2，改回 1 切回 S1。

    {"Season":2,"DisableInsurance":false,"SkillBoost":false}

两项独立开关分别禁止新投保和给 PMC 战局正向技能增量加 25%，默认均关。其余全局规则未接入。切换后每位玩家在主菜单打开面板刷新一次，重新登录再进图。S1 和 S2 分开存配点，共享重配次数、领取记录、通行证和 TC。回退旧插件前先切回 S1 并让所有玩家刷新存档。

依据 [S2 第三方预览](https://tarkov.aquapado.com/guide/en/season/modifiers/)，非正式版数据。互斥沿用 S1 并增加推定组合。56 项中，30 项接入原生效果待实测，6 项由服务端处理（商人维修、保护费、Kappa、内向、外向、失宠），6 项由客户端处理待验证，4 项部分适配（植被、机械钥匙、安全箱、故障排除），8 项禁用，2 项隐藏并禁止选择。禁用项无法获得点数或风险经验。原生和部分适配项按所选点数结算，未检测战局内是否真正触发。新增项使用符号图标和自译说明。独立测试档优先，未验证正式联机。界面 S01 仍指“封锁线”通行证。

Server owners can set Season to 2 and restart. Refresh at the main menu and log back in. Picks are separate, claims and reset fees are shared. Native effects require in-game verification. Back up profiles first.

## 0.12.1 · 词条详情
游戏中悬停查看详情，点图标固定或取消，点文字区配点。Ctrl + F6 点击图标查看详情。原名、说明和图标来自客户端本地 SPT_Runtime/SPT_Data；若文件缺失则回退到简写。官方说明不代表所有效果都已在 PVE 生效。
Hover for details. Click the icon to pin or unpin, and click the text to change your selection. On Ctrl + F6, click an icon for details.

## 0.12.0 · 随机战局
备份档案，停服并升级服务端、所有玩家客户端。沿用原目录和 start.txt。首次启动在 user/mods/SPTEcho.Seasons/events.json 生成配置。编辑后重启服务端。
- InfectionPercent 为感染区概率，默认 15。DoubleXpPercent 为双倍通行证经验概率，默认 20。两者为 0 到 100 的整数，合计不能超过 100。CoopPercent 默认 30，六种新增事件各约 5%，只使用剩余概率，余下普通战局。InfectionIntensity 是地图感染强度，默认 35，范围 1 到 100，不是僵尸数量比例。配置非法则停用本模组抽选。
- 仅赛季内 PMC 战局，排除教程和 Scav。未配置感染波次的地图将感染概率归入普通。原生已有感染的地图沿用感染状态。本模组不再开启全局万圣节活动，仅对抽中的普通地图战局副本增加感染强度和 SPT 事件波次。避免和其他修改万圣节、刷怪的插件同时启用。已有全局感染不会被清除。
- 进图使用 EFT 原生通知条，位置和时长由游戏管理。普通战局也提示。Fika 通过房主标识、房间码和地图匹配，进图后同步房主结果。请用两人测试同房、重连和转图。未能获取事件时显示同步失败。未在真实 Fika、无头主机或联机重连环境验证。
- 双倍计算基础通行证 XP、减益加成和撤离奖励，任务 XP 不翻倍，角色 XP 和 RP 不翻倍。感染区按小队目标结算。感染者不计入普通击杀与段位击杀分。
- 验收时可将两项概率依次设为 100/0、0/100 和 0/0，在海关检查感染者、双倍结算、普通提示，完成后恢复默认 15/20。测试档优先。
Events roll once per PMC raid. Edit events.json beside EchoServer.dll and restart. Infection 15%, double pass XP 20%, cooperative events 30%, otherwise normal. Task bonuses do not double.

## 0.12.0 · PVE
服务器加载后检查日志 PvE tasks added: 20。若有任一相同 ID 的任务，整条链跳过以免覆盖。Prapor 提供 20 个任务，使用原 KORD BREACH 顺序及 ID，目标为本模组自拟的击杀 Scav 和成功撤离。每个任务奖励 1000 至 5750 PMC XP。完成并交付上一节后领取下一节。并非原版剧情复刻，不保证官方赛季页面同步。安装前备份档案，卸载已接任务的版本时建议还原备份。
段位页领取七档对应的实物，每档一次，邮件保留 7 天。服装、竞技场权益和全局规则未改动。个人词条保留原 13 项顺序，新增项见翻页按钮。保存后重启客户端。风险 XP 由插件执行，其他原生效果依赖 PVE 支持，未逐项实测。保护费为自定义每赛季周 25000 卢布，Kappa 每赛季一件，保存对应词条后在右栏领取。洗点不回收邮件物资。
Prapor offers 20 custom PvE objectives using the original season IDs. Turn each in to unlock the next one. Claim physical items on the Rank page. Native perk behavior depends on PvE support. Street Tax pays 25,000 RUB each season week and Kappa is limited to one per season. Claim them on the Perks page after saving.

## S01 · 封锁线 / Blockade
游戏面板底部和 Ctrl + F6 网页顶部使用「中 / EN」切换语言。游戏内语言会保存，Ctrl + F6 默认跟随游戏面板。插件标识、安装目录和档案键保持不变。
100 级后在商店「官方文件」兑换 8 种文件，每种每周一次，每次 10 TC 换 5 份。邮件取件后在官方通行证上交。官方赛季和任务开放条件仍由 SPT 决定。
首次达到 500、1000、1500、2000、2500、3000 RP 分别自动发 30、50、80、120、200、200 TC。首局有效 PMC 结算后可领取第一档实物，其他档位按历史最高段位补领。日常和周常自动累计，精英合约任选 5 项完成后可手动免费开通。

## English quick start
Back up profiles and stop the server and game. Merge the server package's user folder into SPT_Runtime and the client package's BepInEx folder into every player's game directory. Keep start.txt and the existing plugin folders. Select 中 / EN at the bottom of the panel or at the top of the Ctrl + F6 page.
At pass level 100, open Store → Pass docs. Each of the eight document types costs 10 TC for five copies once per season week. Collect by mail and submit on the official pass. Promotions pay TC automatically once per rank. Daily and weekly tasks track PMC raids automatically.

## 物资箱更新
普通轨每组第 4 级发一个 Twitch 2026 赛季物资箱，4–39 级普通、44–79 级稀有、84–99 级史诗。每档对应一个原生模板，含武器、弹药等。开箱内容以服务端 inventory.json 为准。已领取档位不补发。商店和里程碑不变。

## 界面说明
面板打开时暂停底层 Unity 菜单输入，按 Esc 或右上角返回退出。调用游戏已有的悬停、翻页、选择、领取和交易音效。测试时请检查关闭后主页是否恢复点击、拖动模型是否误触底层、组队弹窗是否能在返回后操作。横幅按 16:9 截图定位，主菜单每两分钟刷新等级和剩余天数。必须同时更新服务端与所有玩家客户端。退出游戏后将 Client 压缩包中的 BepInEx 文件夹合入客户端根目录。图像已嵌入 DLL。左侧选择档位，中间优先加载游戏原生 3D 物品，左键拖动旋转，滚轮缩放。模型不可用时显示原生图标或分类缩写。自选箱需先选择具体物品，右侧领取或兑换。Ctrl + F6 打开网页版。预览图基于离线渲染，游戏实际字体及输入需实测。

## 升级至 0.15.1
从旧版升级时关闭游戏并停服，同路径覆盖客户端和服务端文件，保留 start.txt 与档案。两端均需更新。上锁箱按原物品邮寄，需在藏身处按配方解锁。原生界面依赖本机对应的 IL2CPP 类型，尚未验证实际显示、中文字体、按钮位置及鼠标输入冲突。

## 服主
1. 在独立测试服停服后，备份整个 user/profiles。用两个新建测试档先验收。假如其他 Mod 已接管赛季词条，先不要启用配点。
2. 只把 Server 压缩包中的 user 目录合入服务端根目录。核对 user/mods/SPTEcho.Seasons/EchoServer.dll。保留已有 Fika 服务端。启动日志应有 [Echo] S01 loaded。
3. 服务端首次加载时在插件目录写入 start.txt，以北京时间当天为第 1 天，使用公历 yyyy-MM-dd。每 60 天自动换季，S4 结束后进入新一轮 S1。更新或迁移时保留原文件。旧版误写的佛历日期若减去 543 年后落在过去十年内（含今天），启动时会自动备份到同目录的 start.txt.*.bak 并修正。正常的未来开赛日期会保留。
4. 进度和领取记录随账号存入服务端档案 echoSeason01 字段，代币使用原有账户钱包。不要给玩家分发服务端档案。卸载前把词条清空，停服后移出插件目录。移除 DLL 不会撤销发过的奖励、扣款或档案里已写入的词条。完整回退需停服还原备份，备份后的进度会丢失。
5. 仅在原有可信好友服测试。插件沿用 SPT 登录身份与客户端战局上报，未建立独立反作弊或额外公网服务。

## 玩家
1. 将 Client 压缩包中的 BepInEx 目录合入含 EscapeFromTarkov.exe 的游戏根目录。每位玩家都安装，包括参与游戏的房主。无头主机无需面板。确认 BepInEx/plugins/SPTEcho.Seasons 下同时有 EchoClient.dll 和 Pass.html。
2. 正常登录同一 SPT 服务端，在主菜单中央、官方通行证正上方点击 SPTECHO 横幅 打开游戏内面板，点击右上角返回。商店选中商品再点一次确认兑换，收纳容器每季每种一次，其余每周每种一次。任务和词条已在顶部导航中，保存配点前检查价格并二次确认。保存后重启客户端。完整榜单仍可使用网页版。在游戏主菜单前台按 Ctrl + F6，用默认浏览器打开面板。不要直接双击 HTML。浏览器页面只连接本机 127.0.0.1 随机端口，游戏退出即失效。勿转发带令牌的地址。重新登录后重新按 Ctrl + F6。无响应时检查 BepInEx/LogOutput.log 中 Echo 报错、端口权限及 Ctrl + F6 冲突。
3. 回到仓库后点刷新进度。实物奖励由系统邮件发放，7 天内提取。网页操作可能需要重进菜单同步。遇到超时先刷新核对余额、邮件及领取状态。词条在主菜单保存，完全重启客户端后测试。卸载客户端时关闭游戏并移出 SPTEcho.Seasons 文件夹。

## 首版范围
- PMC 结束战局后按净增经验的 10% 结算，差值非正时尝试战局经验。成功撤离 +100，首胜 +300。每日 3 项、每周 7 项固定目标自动结算。每日北京时间零点刷新，周任务从赛季开始日每 7 天刷新。
- 每 1000 XP 升级，共 100 级。普通每组依次发卢布、医疗、口粮、Twitch 物资箱和装备，第五级另送 TC。每 20 级双轨分别可自选物资、武器或贵重物品盲盒。精英每组依次发 TC、高级医疗、双份或三份口粮、配件和 TC，每 20 级再自选补给。新档全季普通 555 TC，精英另加 1110 TC。沿用原领取记录，未领档按新版发放。精英 500 TC 或六选五，包含完成 15 个日常。商店含 5 件常规物资、24 档盒装弹药和 6 种上锁箱。常规弹药箱、医疗箱、武器箱、垃圾箱每种全季一次，旧版同赛季购买计入，既有奖励保留。满级每 2000 XP 发 10 TC，每天最多 50。
- S1 的 34 个个人词条写入 PMC SeasonalPerks，互斥规则和风险加成由插件执行。原生属性取决于客户端对普通 PMC 档的支持。每周首次重配免费，之后 30、60、100 TC 封顶。只在确认原生减益生效后考虑正式运营。
- 七段位，成功撤离基础 20 RP，普通击杀 +2，首领 +10，击杀最多 40，单局上限 60。阵亡保留一半击杀分（上限 20）再扣段位分，匆忙撤离、逃离、失踪不计击杀分。暂未区分所有 AI、队友和特殊首领，未接入全队撤离、友伤、连续胜利、赛季轮换或历史勋章。排行榜按 RP 排序。
- 试验版同档操作串行，校验版本和重复领取。异常停电、并发原生商店购买、邮件或档案写入中断未验证原子恢复。不要用于唯一正式存档。

## 双人验收
- 两人进同一局 PMC，一人撤离、一人阵亡，核对各自地图、XP、段位及独立任务。交换房主再打一局。打一次 Scav 确认不增加。无头房主另测。
- 同一玩家开两个标签领取同一奖励，确认只发一次。另一玩家应无变化。检查精英补领、20 级三选一、邮件和余额。停服再启动核对档案。
- 比较有无词条的同装备体力与水分消耗，并核对队友。若未生效请清空词条。任一结算异常时保留 [Echo] 日志和测试时间，勿上传包含账号令牌的整份日志。
- 已通过编译、隔离规则测试、实际 Harmony 挂接和路由匹配测试、内存钱包与模拟邮件测试、页面渲染逻辑测试。尚未在运行中的游戏、真实服务端和双人 Fika 战局内验收。



## 0.12.0 验收补充
- 结算时自动打开独立战报，F7 复查。每个减益点为本局基础通行证 XP 加 5%，上限 40%，增益不抵扣，任务和撤离奖励不参与乘算。
- 采用本机 SPT 现有词条参数，增加医疗包消耗 +25%、耐力上限 −10 且恢复 −20%、耐力消耗 −20%、耐力上限 +10 且能量消耗 −20%。不包含整套官方 S2。
- 客户端从游戏目录 SPT_Runtime/SPT_Data/images/league/rank 读取七档图标，缺图则显示编号。检查 Fika 双人独立结算、邮件开盒、图标和词条实际效果。
- 弹药按口径分三组，共 22 个弹种、24 个规格，余额足够即可复购，其他商品限购不变。TT 保持下架。






















