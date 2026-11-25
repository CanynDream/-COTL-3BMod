# 3BMod 当前交接

最后更新：2026-11-18 00:57（Asia/Shanghai）

完整压缩前上下文：
`docs/archive/2026-11-17-context-compression-2/`。

## 当前目标

`3B89.0/3B89.1`已由策划验收关闭：61重生攻击加速、实测日志和重生大血池
均通过实机。
`3B88.0`序号30直线跟踪闪电10个仍待实机。
`3B87.0-3B87.2`、`3B86.0-3B86.1`、`3B85.0-3B85.4`已验收关闭。
AI任务暂停，恢复入口为`TASKS/3BAI-HANDOFF.md`。

## 3B89.0/3B89.1验收摘要

- 序号61身份链：Key`177e9c3993fd77a40ad92e3d9bd1fe73` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Woodman.prefab` -> MonoScript
  `5397164334856654184` -> `EnemyWoodman / Assembly-CSharp`。
- 完整重生区间从非永久`OnDie`持续到该61 `Health.HP>0`复活；原生
  `MyState==Resurrecting`仅作漏检回退。
- 攻击倒计时为私有`AttackDelay`和`MaxAttackDelay`，原生按
  `deltaTime×Spine.timeScale`递减。
- 每有1个其他普通61重生，其他普通61有效攻击间隔为原生75%；2/3个分别为
  50%/25%，4个及以上按最短0间隔处理。
- 62 Woodman Big、重生等待时间、重生生命比例和原生随机延迟范围均不改。
- 每次`FightPlayer`日志记录时间戳和`sincePrevious`，可直接计算实际攻击间隔。
- 重生死亡位置生成每实例唯一的大型持久`TrapPoison + Goop Blood`血池，
  缩放1.5；该61复活时移除自己的池，全部61永久死亡时移除全部池。
- 血池清理先调用原生`DespawnPoison`缩放到0，等`despawnDuration`结束后再
  对象池回收，不再瞬间`Recycle()`。
- 成品Harmony目标：`Update/OnDie/TryKillAllWoodmen/OnDisable/FightPlayer`；
  显式目标总数317。
- 同一61无重生间隔均值`4.532s`，2个重生中均值`3.404s`，实测下降约`24.9%`；
  墙钟间隔包含攻击动作、移动和随机延迟。
- 血池复活/全灭路径均记录`nativeFade=True`；策划已验收关闭。

## 3B88.0当前状态

- 序号30身份链：Key`6b0d5a0b7d250b04994957f78e561912` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Dog Mage.prefab` -> MonoScript
  `1030942073794865232` -> `EnemyDogMage / Assembly-CSharp`。
- Prefab原生值：`numAvalanchesLine=7`、
  `numAvalanchesCircle=3`、`LineChasesPlayer=true`。
- 精确`EnemyDogMage.OnEnable/OnDisable/LineLightningAttack`补丁把每个30
  实例直线跟踪闪电设为10；圆形攻击保持3。
- 30实例原始字段在禁用、离战和插件关闭时恢复；多实例`(n/N)`名称可识别。
- 等待远距离直线攻击和近身圆形攻击实机验证。

## 3B87系列验收摘要

- 39维持原生点燃碰撞；飞行延长到`300%`。
- 玩家实时为圆心、半径5，独立平滑状态防止原生Tween下拉。
- 飞行每`0.1s`从39当前位置发射速度2.5弹体，地面仍`1s/速度3`。
- 批量名称后缀兼容，同场多个39均生效；策划已验收关闭。

## 3B87.0历史验收（碰撞改造已被3B87.1撤销）

- 身份链：39 `Enemy Lava Ignitor`，Key
  `c2e9fae740ea549eb806725ffe6d3b5e` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Lava Ignitor.prefab` -> MonoScript
  `-5080363283915145884` -> `EnemyLavaIgnitor / Assembly-CSharp`。
- 原永久触碰、碰撞拦截和立即承伤改造已删除，当前碰撞恢复原生规则。
- 未点燃每`1.0s`向最近玩家发射1枚原生ArrowTurrets，`Speed=3`、
  `SpeedMultiplier=1`、Damage1，不追踪、不爆炸。
- 原生触碰延迟队列不稳定，精确39改为原生`Health.DealDamage`立即结算；
  保留Dodging、无敌、不可触碰、贴地和飞行门槛。
- 测试房锁血下以`DealDamage result=true`判定命中，不要求HP下降。
- 最终日志：8次玩家接触，6次命中；2次仅因`untouchable=true`无敌帧拒绝；
  飞行阶段无玩家命中。
- 最后有效测试段截至22:21，171行，SHA-256
  `5CA5DA8B358D522B08D2484FA0F4BCDCAC1AC6BDD443BE045FFB009234F219F0`。
- 当前日志因22:29-22:30启动追加为175行，当前SHA-256
  `47C2110B222487DB9F8513DB21D58FA4C178359F22C034420B63D7AD096BA3E4`；
  追加段没有触碰测试。
- 策划已明确验收，任务关闭。

## 最近验收

- `3B87.0-3B87.2`：39飞行环绕、0.1秒射击、弹体当前位置和多实例兼容。
- `3B86.0`：33断头续体，最后段才生成尸体。
- `3B86.1`：33完整冲刺周期10节100%到1节50%线性加快。
- `3B85.0-3B85.4`：26血池、五连弹、环墙轮换、敌伤边界、禁止连续环墙。
- 更早验收摘要见`VERIFICATION.md`，精确参数见对应任务。

## 最终构建

- 分支`main`；版本`v0.2.0`；未提交、未推送。
- 最后Release：2026-11-18 00:48。
- 插件和patcher均`0 warnings / 0 errors`；Harmony显式目标317项。
- 插件SHA-256：
  `547674AB15BF2C65B0A0CBAB78593F5DC7B2BAF61DB2F08D0E43F205ADE3879B`
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`
- 安装产物与各自`obj/Release`逐字节一致。
- 确定性重建复现相同哈希；无源码或安装产物漂移。
- 未修改游戏正式资源或正式存档；本轮没有助手启动游戏。

## 其他未完成事项

- `3B78.0`、`3B74.0`、`3B63.0`：已构建待实机。
- `3B64.0`：暂缓待实机。
- `CR1`：修复后待实机；`CR2`未启动。
- `ENEMY-ENHANCEMENT-MATRIX`：补至3B83.0，待策划确认。
- `3BAI2.3`及后续AI：暂停，只读`TASKS/3BAI-HANDOFF.md`。
- 手柄导航、提示、焦点、字形和物理设备回归尚未完成。

## 测试配置风险

- 当前`BepInEx/config/local.cultofthelamb.bloodybattlebalance.cfg`：
  `EnableTestRoom=true`、`EnableRuntimeTraces=true`、
  `EnablePausedEnemyPrototypes=true`、`EnableVerboseRuntimeLogs=false`。
- 发布前必须关闭测试房与运行追踪；正式调试菜单也需执行发布门控。

## Git与文件状态

- 当前HEAD为`e668701`（2026-11-17，`v0.2.1 readme更新`）。
- 当前暂存区为空；11个已跟踪文件有未暂存修改，另有32个未跟踪文件。
- 未跟踪内容包括3B86/3B87/3B88/3B89源码与任务、上下文压缩归档和策划文档。
- 提交和推送由策划执行；不得清理、覆盖或重置现有工作树内容。

## 新对话启动

1. 读取本文件、`DECISIONS.md`、`VERIFICATION.md`、`TASKS/INDEX.md`。
2. 只按新任务编号读取对应`TASKS/<id>.md`。
3. 编号敌人实现前完成
   `序号 -> Addressable Key -> Prefab -> m_Script -> 精确类/程序集`预检。
4. 玩法测试由策划执行；助手不得自行启动或操作游戏。

## 精确下一步

1. 3B89系列已关闭；等待策划给出下一项强化任务。
2. `3B88.0`序号30的10发直线跟踪闪电仍处于已构建待实机。
3. 若继续任务，按新编号读取对应任务并执行编号敌人身份预检。
