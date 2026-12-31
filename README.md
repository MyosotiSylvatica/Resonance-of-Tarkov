# Resonance of Tarkov

**Original author / 原作者 · Echo**  
[Original repository / 原始仓库](https://github.com/MyosotiSylvatica/Resonance-of-Tarkov) · [Forge](https://sp-mod.com/mod/3725/another-battle-pass-resonance) · [MIT License](LICENSE)

Copyright (c) 2026 Echo. Forks are welcome. Keep the copyright and permission notices in copies or substantial portions of the software as required by the MIT License. To help players identify the original project, please label your fork and describe your changes.

欢迎二次开发。按 MIT 许可，在软件副本或实质性部分中保留版权和许可声明。为方便玩家辨认原版，也请标明衍生版本和改动内容。

**S01 · Blockade / 封锁线** · v1.1.6 · SPT 5.0.x · Solo PvE & Fika

Client 1.1.6 · Server 1.1.6 / 客户端 1.1.6 · 服务端 1.1.6

[Daily Market rules and stock configuration / 黑市规则与商品配置](docs/BAZAAR.md)

No extra font installation is required. Numbers use DIN Next LT Pro when available, then Segoe UI or the game font.

无需安装字体。数字优先使用本机 DIN Next LT Pro，缺失时使用 Segoe UI 或游戏字体。

Update both client and server. See [Build and verification](docs/BUILD.md) for the reviewed source. The original 1.0.9 tag points to older code.

请同时更新客户端和服务端。原 1.0.9 标签指向旧代码，请使用本分支的源码和[构建说明](docs/BUILD.md)。

[English](#english) · [简体中文](#中文) · [Releases](../../releases) · [Changelog / 更新日志](CHANGELOG.md) · [Build / 编译](docs/BUILD.md)

<p align="center"><img src="docs/cover.png" width="360" alt="Resonance of Tarkov — S01 Blockade / 封锁线"></p>

## In-game screenshots / 实机截图

![Pass rewards / 通行证奖励](docs/game100/pass.png)
![Season archive / 赛季档案](docs/game100/archive.png)
![Perks / 词条配置](docs/game100/perks.png)
![Special operations / 特殊行动](docs/game100/operations.png)
![Rank rewards / 段位权益](docs/game100/rank.png)

## English

[1.1.6 release notes](CHANGELOG.md) · [Season controls](SeasonAdmin.md) · 中 / EN / RU

Resonance of Tarkov adds seasonal progression to SPT. Your PMC raids advance a personal battle pass and contribute to a campaign shared by the whole server. Play solo or work with a Fika squad, even if you extract at different times.

### What carries over between raids?

- **Battle pass** — Earn one level per 1,000 pass XP across 100 levels. Choose a crate every 20 levels. Claim All leaves choices for later.
- **TarCoin** — Spend your earnings on the Elite track, ammunition, injectors, bundles, and supplies for the original pass.
- **Operator profile** — Pick perks and drawbacks, earn rank points, unlock titles, and review your seasonal record.
- **Server campaign** — Complete objectives together. Unclaimed rewards remain available when the next round starts.

### Surviving an outbreak

In Special Ops, queue a personal UAV for your next infection raid. The server charges 5 TC once on infection sync. Ordinary raids keep the booking. Insufficient funds at activation cancel it. The standard sweep covers 100 m every 30 seconds.

Squad kills advance the shared objective. Your own kills determine your loot. Every 20, 50, and 100 kills guarantees an extra Common, Rare, or Epic item or better. These milestones stack. You keep up to 15 of the highest-quality drops, even if you die. Collect them from system mail within seven days.

### Infected event settings

Start the server once, stop it, then edit `SPT_Runtime/user/mods/SPTEcho.Seasons/events.json`. Set both `EnableInfectedZone` and `EnableHeavyInfectedZone` to `false` to disable both outbreaks. Each defaults to `true`. Restart the server after editing. Fika uses the server settings.

Regular infection rolls on supported outdoor maps. Heavy infection requires booking by default. Set `RandomHeavy` to `true` to restore random heavy rolls. Set `AllowHeavySelection` to `false` to disable manual deployment. Test other spawn mods separately.

### Installation

Back up your profile and close the game and server. Download the release assets from [Releases](../../releases). GitHub’s automatic source archives are for developers.

1. **Solo, standard layout** — Extract the combined archive into the folder containing `EscapeFromTarkov.exe`. It expects the server in `SPT_Runtime/`.
2. **Separate server or Fika** — From the same ZIP, copy SPT_Runtime to the server root and BepInEx to each game root, including the host and any headless instance.
3. Start the server and game. Open the Resonance banner on the main menu. Press **Ctrl + F6** for the web panel.

### Compatibility and feedback

Built against SPT 5.0.0 and Fika.Core 3.0.0 on Windows. The declared SPT range is `~5.0.0`. Live validation is still needed for UAV rendering, infected navigation, and arm animation adjustments. Please include your versions, map, event, host or guest role, and relevant log lines in an [issue](../../issues). Remove personal data first.

## 中文

[1.1.6 更新日志](CHANGELOG.md) · [赛季管理](SeasonAdmin.md) · 支持中文、英文及俄语。

Resonance of Tarkov 为 SPT 加入赛季成长系统。每局 PMC 战斗都能推进个人通行证，并为全服战役贡献进度。支持单人 PvE 和 Fika 小队，队友可以分批撤离。

### 赛季玩法

- **双轨通行证** — 共 100 级，每 1,000 点通行证经验升一级。每 20 级可自选盲盒，一键领取会保留待选奖励。
- **TarCoin 商店** — 可激活精英轨道，兑换弹药、针剂、组合包和原版通行证所需物品。
- **个人档案** — 自选增益与减益，积累段位分，解锁成就称号，回顾赛季战绩。
- **全服战役** — 玩家共同完成目标。新一轮开始后，上一轮未领取的奖励依然保留。

### 感染区与战利品

在「特殊行动」预约下一次感染局的个人 UAV，感染局同步时一次扣 5 TC。普通局保留预约，激活时余额不足自动取消。标准扫描每 30 秒覆盖周围 100 米。

小队共享清剿进度，个人击杀决定战利品。每击杀 20、50、100 只感染者，分别额外获得至少普通、稀有、史诗品质的奖励，保底可叠加。单局保留品质最高的 15 件，阵亡也可获得。请在 7 天内领取系统邮件。

### 感染事件设置

首次启动服务端后停服，编辑 `SPT_Runtime/user/mods/SPTEcho.Seasons/events.json`，保存后重启。Fika 统一读取服务端配置。

- `EnableInfectedZone` 控制普通感染区，`EnableHeavyInfectedZone` 控制重度感染区。两项默认均为 `true`，均设为 `false` 可关闭两类事件。
- 普通感染默认在支持的室外地图随机触发。重度感染默认预约进入。恢复随机重度可设置 `RandomHeavy` 为 `true`，关闭手动预约可设置 `AllowHeavySelection` 为 `false`。
- 普通单人、小队和重度单人、小队的补刷上限分别由 `SoloInfectedLimit`、`SquadInfectedLimit`、`HeavySoloLimit`、`HeavySquadLimit` 控制，默认依次为 10、16、14、18。其他刷怪模组共存仍需实测。

### 安装

先备份存档并关闭游戏和服务端。从 [Releases](../../releases) 下载发布附件。GitHub 自动生成的 Source code 压缩包仅供开发使用。

1. **单人标准目录** — 将整合包解压到 `EscapeFromTarkov.exe` 所在目录。整合包假设服务端位于 `SPT_Runtime/`。
2. **独立服务端或 Fika 联机** — 将整合包中的 SPT_Runtime 放在服务端根目录，将 BepInEx 放在房主、队员和 Headless 实例的游戏根目录。
3. 启动服务端和游戏，点击主菜单的 Resonance 横幅。按 **Ctrl + F6** 打开网页面板。

### 兼容性与反馈

构建环境为 Windows、SPT 5.0.0 和 Fika.Core 3.0.0，声明兼容范围为 `~5.0.0`。UAV 轮廓、感染者寻路及摆臂补偿仍需实机验证。提交 [问题反馈](../../issues) 时，请注明版本、地图、战局事件、房主或队员身份，并附上去除个人信息的相关日志。

## Development / 开发

[Build and test instructions / 构建与测试](docs/BUILD.md) · [MIT License / 许可证](LICENSE)

The MIT license covers this project's code. Game files and third-party dependencies are not included.  
MIT 许可适用于本项目代码。仓库不包含游戏程序和第三方依赖库。
