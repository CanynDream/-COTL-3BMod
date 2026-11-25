# BOSS3.6：`boss 07` The One Who Waits 原生场景

状态：验收通过（2026-11-23 策划验收，任务关闭）

最后更新：2026-11-23 01:31（Asia/Shanghai）

## 验收结果

- `Dungeon Boss 5`原生场景生成完成。
- 进入`(0,0)`的`Boss Room Dungeon 1_6(Clone)`。
- 原生`Interaction_FinalBossAltar`祭坛流程完成。
- 测试命令支持：
  - `boss 07 1`：原生第一战，自动选择拒绝下跪，解析
    `EnemyGuardian1`。
  - `boss 07 2`：快捷第二阶段，执行
    `DeathCatController.Play()+StartPhase2()`并解析
    `EnemyDeathCatBoss`。
  - `boss 07`默认按第一阶段处理。
- `boss 07 1`日志确认`deathCatPhase=1`和
  `deathcat phase one refuse callback invoked`。
- `EnemyGuardian1`激活，探针持续`healths=1, living=1`；玩家恢复移动并出现
  `HitThrown/HitRecover`。
- 历史第二阶段验证中`EnemyDeathCatBoss`激活并持续攻击玩家。
- 会话保持`allowSaving=False, disableSaving=True`。

策划已于2026-11-23明确验收`BOSS3.0–3.6`，本任务关闭。

## 身份链

`B69-007 -> d74465d6411b742c3abf8fd0e2ee4e7c ->
Assets/Scenes/Dungeon Boss 5.unity ->
Assets/_Rooms/Boss Room Dungeon 1_6.prefab ->
Enemy Death Cat Boss ->
m_Script -6332233760652391547 -> EnemyDeathCatBoss / Assembly-CSharp`

- 房间bundle：`4e29d09749220347b387be315ed8da34.bundle`
- 房间资产GUID：`4017d22738af94b458cb7ee324fb34f3`
- Health组件PathID：`1237262219263310632`
- Health：Team2，170HP
- `DeathCatController` PathID：`-831810744062031098`
- Altar精确类型：`Interaction_FinalBossAltar`

## 验证与风险

- 第一阶段快照：
  `.test-captures/boss3.6-boss07-phase1-20261123-0127.runtime.log`，
  SHA-256
  `D85125EF00918E451B0D6350721C7EE7A0F9634CEB4F3E638B37F37044331FCB`。
- BepInEx快照SHA-256
  `3EDC61FFCDE8C8DE12CCD7293AC843936BD64E262A118B16F297DF0ED3B9312D`。
- 01:25 Release构建通过，插件与patcher均0 warnings / 0 errors；
  Harmony目标361；插件SHA-256
  `5698D4870A7B968C1C76D06DDB96BFDE0CED748C2F7C6D96BB67A965A3514026`。
- `boss 07 2`新命令参数已通过静态构建检查；其执行路径沿用此前已验证的
  第二阶段短路行为。
- 死亡、奖励、多阶段完整推进、退出恢复和`restart`尚未回归。
- 已完成策划验收；后续回归项仍按风险清单执行。
