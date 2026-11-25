# BOSS3.3：`boss 04` Shamura 原生场景

状态：验收通过（2026-11-23 策划验收，任务关闭）

最后更新：2026-11-23 01:31（Asia/Shanghai）

## 验收结果

- `Dungeon Boss 4`原生场景生成完成。
- `01:10:13`进入`(0,1)`的`Boss Room Dungeon 1_4(Clone)`。
- `spider presentation repositioned`完成。
- `EnemySpiderMonster`激活，探针持续`healths=1, living=1`。
- Boss HUD注册`EnemySpiderMonster`，阶段阈值50%。
- 玩家恢复移动，`01:10:49`出现`HitThrown`。
- 会话保持`allowSaving=False, disableSaving=True`。

策划已于2026-11-23明确验收`BOSS3.0–3.6`，本任务关闭。

## 身份链

`B69-004 -> 7ec9fe71857cd4c31891a1d064643bdd ->
Assets/Prefabs/Enemies/Dungeon 4/Enemy Spider Monster.prefab ->
m_Script -511311651205428633 -> EnemySpiderMonster / Assembly-CSharp`

- Prefab bundle：`683f0006ffe793c06bd70ff3546510cc.bundle`
- Prefab根：`Enemy Spider Monster`，PathID `6900813321075819272`
- 战斗组件PathID：`-901773648452914247`
- Health：Team2，220基础HP
- 原生Boss房：`Assets/_Rooms/Boss Room Dungeon 1_4.prefab`

## 验证与风险

- 快照：
  `.test-captures/boss3.1-3.6-native-20261123-0113.runtime.log`，
  SHA-256
  `589255A75309287AFEE490392F90C9250E1A6E95EEC0CD40341B6C9F32E40321`。
- 退出、死亡、奖励、`restart`和剧情条件尚未完整回归。
- 正式游戏资产和正式存档未改动。
