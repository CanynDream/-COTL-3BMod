# BOSS3.4：`boss 05` Marchosias 原生场景

状态：验收通过（2026-11-23 策划验收，任务关闭）

最后更新：2026-11-23 01:31（Asia/Shanghai）

## 验收结果

- `Dungeon Boss Wolf`原生场景和`Boss_Wolf`地点正确。
- `01:11:04`进入`(0,1)`的`Boss Room Wolf(Clone)`。
- 原生重资产生成完成，`Wolf Intro Convo`调用
  `Interaction_SimpleConversation`。
- `EnemyWolfBoss`激活，探针持续`healths=84, living=84`。
- Boss HUD显示85%/40%/20%三阶段。
- 玩家在竞技场内移动并进入战斗状态。
- 会话保持`allowSaving=False, disableSaving=True`。

策划已于2026-11-23明确验收`BOSS3.0–3.6`，本任务关闭。

## 身份链

`B69-005 -> 4321a2714ffacd34c91bffaf02003104 ->
Assets/Prefabs/Enemies/DLC/Enemy Wolf Boss.prefab ->
m_Script 8231040928685717806 -> EnemyWolfBoss / Assembly-CSharp`

- Prefab bundle：`c6b33e91dc362ec85a9d8300e715a0f6.bundle`
- Prefab根：`Enemy Wolf Boss`，PathID `-8497128518082979141`
- 战斗组件PathID：`2573283289404391253`
- Health：Team2，700基础HP
- OverrideRooms：
  `(0,0) D5 Mountain Top Wolf Boss.prefab`、
  `(0,1) Boss Room Wolf.prefab`

## 验证与风险

- 快照：
  `.test-captures/boss3.1-3.6-native-20261123-0113.runtime.log`，
  SHA-256
  `589255A75309287AFEE490392F90C9250E1A6E95EEC0CD40341B6C9F32E40321`。
- 退出、死亡、奖励、`restart`和Wolf Manager完整生命周期尚未回归。
- 正式游戏资产和正式存档未改动。
