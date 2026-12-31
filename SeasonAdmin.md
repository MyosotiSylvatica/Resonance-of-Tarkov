# Resonance 赛季管理

## Server settings · 1.1.6

Update the server and all clients. Back up profiles and keep start.txt. Start once to generate `SPT_Runtime/user/mods/SPTEcho.Seasons/season-settings.json`. Stop the server before editing. Do not replace the generated file or edit Anchor.

For S3, set SwitchToSeason to 3 and restart. The command resets to 0. A different season resets seasonal XP and rank for everyone at sync, including when revisiting a theme. Permanent rewards carry over. Selecting the current season does nothing. Backups are in season-backups. Keep these private.

StartingSeason (1–4) applies only before the first launch. SeasonDurationDays defaults to 60 (1–365). AutoRotation set to false holds the season indefinitely. To resume, choose a duration longer than the elapsed days or switch to a different season. Daily and weekly refreshes continue.

## Настройки сервера · 1.1.6

Обновите сервер и все клиенты. Сохраните профили и start.txt. После первого запуска остановите сервер и откройте `SPT_Runtime/user/mods/SPTEcho.Seasons/season-settings.json`. Не заменяйте файл и не меняйте Anchor.

Для S3 задайте SwitchToSeason равным 3 и запустите сервер. Значение вернётся к 0. Смена сезона сбросит сезонный опыт и ранг всех игроков при синхронизации, даже при возврате к прежней теме. Постоянные награды сохранятся. Выбор текущего сезона ничего не сбрасывает. Не публикуйте резервные копии из season-backups.

StartingSeason (1–4) действует только до первого запуска. SeasonDurationDays задаёт длительность от 1 до 365 дней, по умолчанию 60. При AutoRotation = false сезон бессрочный. Чтобы вернуть ротацию, увеличьте срок до значения больше числа прошедших дней или выберите другой сезон. Ежедневные и еженедельные обновления продолжатся.

## 服务端配置 · 1.1.6

服务端、房主和队员同步更新。由管理员停服修改 `SPT_Runtime/user/mods/SPTEcho.Seasons/season-settings.json`，重启后全服生效。客户端不能单独换季。

## 已有服务器

首次升级直接启动即可。系统沿用 start.txt 的日期和原来的 60 天轮换，生成配置。备份并保留 start.txt、season-settings.json、其他配置和 user/profiles。不要删除或手改 Anchor，也不要用下面的新服示例替换已有文件。

例如当前 S1，想提前玩 S3，停服后只把 `"SwitchToSeason": 0` 改成 `"SwitchToSeason": 3`，再启动。无需打完 S1。新赛季从当天算起，按 UTC+8 零点换日。默认 60 天后进入 S4，再回 S1。要固定在 S3，同时把 AutoRotation 改为 false。

- SwitchToSeason 可填 1 到 4。成功处理后自动归零，指定当前赛季不会重置进度。
- 切换到不同赛季会触发正常换季。玩家下次同步时归档原赛季，重置本季经验和段位，按原有规则继承永久奖励、转生等。切回同名赛季会开始新一轮，无法读取此前同名赛季的进度。跳过的赛季没有额外奖励。
- 每次手动换季或调整轮换规则前会在模组目录 season-backups 下备份 user/profiles 顶层 JSON、模组顶层 JSON 和 start.txt。备份失败会中止操作。备份含玩家资料，请勿上传。回滚时停服并另存当前数据，再把同一次备份的 profiles 和 mod 分别还原到原目录，存档会回到备份时点。
- 固定赛季仍按日、周刷新。全服周事件仍沿用原始时钟。修改时长或恢复轮换时保留已过天数。如果新时长已经用完，改用更长时长或同时切至其他赛季。配置错误请查看服务端日志并修正后重新启动。

## 新服务器

首次运行前、还没有 start.txt 时，可创建以下文件，从 S3 起步。默认从 S1 开始，时长允许 1 到 365 天。初始化以后 StartingSeason 不再改变当前赛季。

```json
{
  "StartingSeason": 3,
  "SeasonDurationDays": 60,
  "AutoRotation": true,
  "SwitchToSeason": 0
}
```

以上设置控制 Resonance 的赛季轮换，不切换原版通行证、游戏天气或 perk-rules.json 里的词条规则。
