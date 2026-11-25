# BOSS3.5：`boss 06` Yngya 原生场景

状态：验收通过（2026-11-23 策划验收，任务关闭）

最后更新：2026-11-23 01:31（Asia/Shanghai）

## 验收结果

- `Dungeon Boss Yngya`原生单房场景正确加载。
- `01:11:45`进入`(0,0)`的`Boss Room Yngya(Clone)`。
- 重资产生成完成，`Intro`调用原生`Interaction_Generic`。
- `EnemyYngyaBoss`激活，探针持续`healths=1, living=1`。
- Boss HUD注册`EnemyYngyaBoss`，阶段80%/60%/40%。
- 玩家在较长原生入场后恢复`Idle`，并出现`HitRecover`。
- 自动兜底仅由`BBB_AUTO_TEST_BOSS=6`启用；本次手动测试未触发。
- 会话保持`allowSaving=False, disableSaving=True`。

策划已于2026-11-23明确验收`BOSS3.0–3.6`，本任务关闭。

## 身份链

`B69-006 -> d355189caae054140ad24bef74fd885d ->
Assets/Prefabs/Enemies/DLC/Enemy Yngya Boss.prefab ->
m_Script -3906424590458556501 -> EnemyYngyaBoss / Assembly-CSharp`

- Prefab bundle：`c6b33e91dc362ec85a9d8300e715a0f6.bundle`
- Prefab根：`Enemy Yngya Boss`，PathID `5423679456280466627`
- 战斗组件PathID：`-8409805272183026881`
- Health：Team2，500基础HP
- OverrideRooms：`(0,0) Boss Room Yngya.prefab`

## 验证与风险

- 快照：
  `.test-captures/boss3.1-3.6-native-20261123-0113.runtime.log`，
  SHA-256
  `589255A75309287AFEE490392F90C9250E1A6E95EEC0CD40341B6C9F32E40321`。
- 自行入场的最慢路径和全部对白分支尚未逐一回归。
- 退出、死亡、奖励、`restart`和发布清理尚未完成。
