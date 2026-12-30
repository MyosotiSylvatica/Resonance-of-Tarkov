# 感染者受击诊断 / Infected hit diagnostics

此选项默认关闭。只在实际运行 AI 的单机客户端或 Fika 主机上测试。普通联机客机不负责原生 AI 决策。当前插件的批处理模式会跳过客户端初始化，不能用它检查无头主机。

1. 在 F12 → Resonance of Tarkov → Diagnostics 开启 **Infected decision trace**。主机日志应出现 `[InfectedAI] enabled`。
2. 在感染者追击时单发打中躯干或四肢，观察约 3 秒。优先用同一地图、相同 AI 插件设置，分别测试原版万圣节和通行证感染区。尽量分别采集持枪与近战个体。
3. 在游戏目录 `BepInEx/LogOutput.log` 搜索 `[InfectedAI]`。保留同一 `trace` 从命中到结束的日志，并注明地图、插件版本和是否发生折返。测试完成后关闭选项。

## 字段说明

- `bot` 是本局 Unity 对象编号。每次跟踪只观察一只感染者。日志不输出角色档案编号、玩家昵称或地图坐标。
- `before=true` 是命中前最近一次独立采样。若新生成、刚开启、未进入采样范围或样本超过 0.75 秒，会缺少这一行。此时不能用零时刻推断中弹前的行为。
- `t=0` 是 `BotOwner.OnApplyDamage` 入口，之后最多每 0.25 秒采样一次，窗口约 3 秒。只记录正伤害的 `Bullet` 或 `Blunt` 回调。后续命中计入 `extraHits`，不会延长窗口。
- `mode` 是原生感染模式，`decision` 是 `StandartBotBrain.LastDecision`。两次采样间的短暂动作可能遗漏。`unknown` 表示取不到数据。
- `target` 是本次跟踪内的目标记录序号。记录改变或丢失后重新出现时递增，未必代表换了一个玩家。`visible` 是 AI 内存中的目标可见状态。
- `step` 是相邻采样间的位移长度，`along` 是位移在指向 AI 最后记录目标位置方向上的投影，单位为米。正值靠近，负值远离。目标变动、地形和绕路均会影响该值。

若日志保持 `runToEnemyZigZag` 或 `goToEnemyZigZag`，优先检查追击绕行。若连续出现 `runToCover` 或 `goToCoverPoint`，说明采到掩体相关决策。单次负位移或一次折返不足以判断原因。该诊断不会调用 `GetDecision()`，也不改写目标、伤害、移动或 AI 配置。

## Sampling limits

Enable **Infected decision trace** on the AI host. While waiting for a hit, the probe reads up to 64 alive player entries twice per second, keeping one baseline per infected bot only. It samples one infected at a time for three seconds, with at least six seconds between trace starts and at most 20 traces per raid. The hook is disabled when the setting is turned off. Compare pre-hit decisions, target changes and signed movement across matched native Halloween and Resonance raids before attributing a reversal to cover seeking.
