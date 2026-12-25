# Resonance of Tarkov

**S01 · Blockade / 封锁线** · v0.30.0 · SPT 5.0.x · Solo PvE & Fika

Client 0.30.0 · Server 0.30.0 / 客户端 0.30.0 · 服务端 0.30.0

[English](#english) · [简体中文](#中文) · [Releases](../../releases) · [Changelog / 更新日志](CHANGELOG.md) · [Build / 编译](docs/BUILD.md)

<p align="center"><img src="docs/cover.png" width="360" alt="Resonance of Tarkov — S01 Blockade / 封锁线"></p>

## English

See [0.30.0 test notes](CHANGELOG.md) for Black Fox specializations, infection settings and the UI redesign.

Resonance of Tarkov adds seasonal progression to SPT. Your PMC raids advance a personal battle pass and contribute to a campaign shared by the whole server. Play solo or work with a Fika squad, even if you extract at different times.

### What carries over between raids?

- **Battle pass** — Earn one level per 1,000 pass XP across 100 levels. Choose a crate every 20 levels. Claim All leaves choices for later.
- **TarCoin** — Spend your earnings on the Elite track, ammunition, injectors, bundles, and supplies for the original pass.
- **Operator profile** — Pick perks and drawbacks, earn rank points, unlock titles, and review your seasonal record.
- **Server campaign** — Complete objectives together. Unclaimed rewards remain available when the next round starts.

### Surviving an outbreak

In regular and heavy infection zones, a UAV checks a 100 m radius every 30 seconds. Orange outlines last two seconds and fade over half a second. Each player sees their own sweep.

Squad kills advance the shared objective. Your own kills determine your loot. Every 20, 50, and 100 kills guarantees an extra Common, Rare, or Epic item or better. These milestones stack. You keep up to 15 of the highest-quality drops, even if you die. Collect them from system mail within seven days.

### Infected event settings

Start the server once, stop it, then edit `SPT_Runtime/user/mods/SPTEcho.Seasons/events.json`. Set both `EnableInfectedZone` and `EnableHeavyInfectedZone` to `false` to disable both outbreaks. Each defaults to `true`. Restart the server after editing. Fika uses the server settings.

Disabled rolls become ordinary raids. Disabling heavy infection also hides Special Ops and blocks queued deployments. To disable manual deployment only, set `AllowHeavySelection` to `false`. Independent Halloween events and other mods are unaffected. Infected kill objectives still require infected kills.

### Installation

Back up your profile and close the game and server. Download the release assets from [Releases](../../releases). GitHub’s automatic source archives are for developers.

1. **Solo, standard layout** — Extract the combined archive into the folder containing `EscapeFromTarkov.exe`. It expects the server in `SPT_Runtime/`.
2. **Separate server or Fika** — Install the Server archive alongside `SPT.Server.exe` once. Install the Client archive alongside the game executable on every host, joining PC, and headless instance. Use the versions listed above. Skip these separate archives if the combined package already installed both components.
3. Start the server and game. Open the Resonance banner on the main menu. Press **Ctrl + F6** for the web panel.

### Compatibility and feedback

Built against SPT 5.0.0 and Fika.Core 3.0.0 on Windows. The declared SPT range is `~5.0.0`. Live validation is still needed for UAV rendering, infected navigation, and arm animation adjustments. Please include your versions, map, event, host or guest role, and relevant log lines in an [issue](../../issues). Remove personal data first.

## 中文

Resonance of Tarkov 为 SPT 加入赛季成长系统。每局 PMC 战斗都能推进个人通行证，并为全服战役贡献进度。支持单人 PvE 和 Fika 小队，队友可以分批撤离。

### 赛季玩法

- **双轨通行证** — 共 100 级，每 1,000 点通行证经验升一级。每 20 级可自选盲盒，一键领取会保留待选奖励。
- **TarCoin 商店** — 可激活精英轨道，兑换弹药、针剂、组合包和原版通行证所需物品。
- **个人档案** — 自选增益与减益，积累段位分，解锁成就称号，回顾赛季战绩。
- **全服战役** — 玩家共同完成目标。新一轮开始后，上一轮未领取的奖励依然保留。

### 感染区与战利品

普通和重度感染区每 30 秒自动扫描玩家周围 100 米。橙色轮廓持续 2 秒，随后用 0.5 秒淡出。每位队员独立扫描。

小队共享清剿进度，个人击杀决定战利品。每击杀 20、50、100 只感染者，分别额外获得至少普通、稀有、史诗品质的奖励，保底可叠加。单局保留品质最高的 15 件，阵亡也可获得。请在 7 天内领取系统邮件。

### 感染事件设置

首次启动服务端后停服，编辑 `SPT_Runtime/user/mods/SPTEcho.Seasons/events.json`，保存后重启。Fika 统一读取服务端配置。

- `EnableInfectedZone` 控制普通感染区，`EnableHeavyInfectedZone` 控制重度感染区。两项默认均为 `true`，均设为 `false` 可关闭两类事件。
- 关闭的事件回退为普通战局。关闭重度感染也会隐藏特殊行动并阻止预约生效。仅需关闭手动预约时，将 `AllowHeavySelection` 设为 `false`。
- 不影响外部万圣节活动或其他模组。感染者击杀目标仍需实际击杀才能推进。

### 安装

先备份存档并关闭游戏和服务端。从 [Releases](../../releases) 下载发布附件。GitHub 自动生成的 Source code 压缩包仅供开发使用。

1. **单人标准目录** — 将整合包解压到 `EscapeFromTarkov.exe` 所在目录。整合包假设服务端位于 `SPT_Runtime/`。
2. **独立服务端或 Fika 联机** — 将 Server 分包解压到 `SPT.Server.exe` 所在目录，服务端只装一次。房主、队员和 Headless 实例分别将 Client 分包解压到各自游戏根目录。按页首版本搭配，已使用整合包安装的组件无需重复安装。
3. 启动服务端和游戏，点击主菜单的 Resonance 横幅。按 **Ctrl + F6** 打开网页面板。

### 兼容性与反馈

构建环境为 Windows、SPT 5.0.0 和 Fika.Core 3.0.0，声明兼容范围为 `~5.0.0`。UAV 轮廓、感染者寻路及摆臂补偿仍需实机验证。提交 [问题反馈](../../issues) 时，请注明版本、地图、战局事件、房主或队员身份，并附上去除个人信息的相关日志。

## Development / 开发

[Build and test instructions / 构建与测试](docs/BUILD.md) · [MIT License / 许可证](LICENSE)

The MIT license covers this project's code. Game files and third-party dependencies are not included.  
MIT 许可适用于本项目代码。仓库不包含游戏程序和第三方依赖库。



