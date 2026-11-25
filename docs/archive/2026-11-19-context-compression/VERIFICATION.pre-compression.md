# 3BMod 验证记录

最后更新：2026-11-19 21:55（Asia/Shanghai）

本文件保留当前构建、近期验收、待验证项和风险。完整压缩前证据：
`docs/archive/2026-11-18-context-compression/VERIFICATION.pre-compression.md`。

## 状态定义

- **已验收关闭**：策划明确确认实机结果。
- **已构建待实机**：构建和静态证据完成，仍需策划测试。
- **暂缓/未完成**：当前不继续验证。

## 当前构建

- Release：2026-11-19 21:41 3B95.0血条与外观同步版确定性重建。
- 插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标341项。
- 插件SHA-256：
  `8DB95EF766B7557D141E1E6D7B9F358151C4CAAE9CF5FE1AE8B5CE4A169DC49D`。
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致。

## 3B95.0（已验收关闭）

- 序号32 `Enemy Fire Flesh Swarmer Breeder`，Key
  `f0f2cba5087914becbea355b7a328d28`；根MonoScript
  `-5827764952552063090` -> `EnemyFleshSwarmer / Assembly-CSharp`。
- 精确32每实例累计缩放时间，每0.5秒调用`Health.Heal(totalHP×1%)`。
- 满血时清理区间余量，死亡/禁用/离战/关闭停止并清除计时。
- 共享类的31和其它Flesh Swarmer不受影响。
- 首轮日志134次治疗均实际增加HP；浮动血条只监听原生受击事件，因此治疗时
  不刷新。修复版在每次成功治疗后调用原生`ShowHPBar.OnHit`刷新显示。
- 治疗成功时同时调用原生`UpdateMonsterScale(currentHP/totalHP×100)`，
  使32的`Big_0..Big_4`外观同步回升；31仍不受影响。
- 两次Release构建哈希一致；Harmony目标341项；成品IL确认四个补丁目标。
- 策划已实机验收32治疗、血条刷新和繁殖外观同步。

## 3B94.0（已验收关闭）

- 序号110 `Enemy Forest Jellyfish Exploder Big Variant`，Key
  `83e7c03f75840a442b59bb0af900c55d`。
- 根MonoScript`1684764440670839964` -> `EnemyExploder / Assembly-CSharp`；
  死亡生成组件`DropOnExplosion / Assembly-CSharp`。
- Prefab原生`DropOnExplosion.NumToSpawn=2`，`EnemyList`为序号89 Key
  `baa8e68fc6e374399a374bd5e4499cec`。
- 110存活期间持续把数量覆盖为4；`OnExplode` Prefix再做一次保障。
- 原生等角公式在4个时输出右`0°`、上`90°`、左`180°`、下`270°`，
  即上下左右各1个。
- 禁用/离战/关闭恢复原生2，重新启用再应用4。
- 两次Release构建哈希一致；Harmony目标337项；成品IL确认三个精确目标和回调字段。
- 策划已实机测试并验收四向89生成。

## 3B93.0（已验收关闭）

- 49 `Enemy Winter Burrow Dog`：Key
  `5ef1c38669c5885489173d80dba87e86`，根MonoScript
  `-1583310184635611600` -> `EnemyDog / Assembly-CSharp`。
- 50 `Enemy Winter Charger Dog`：Key
  `2a665cdc789f3174e824d6c98197f67a`，使用同一精确MonoScript类。
- 两Prefab根对象在bundle
  `0621aa14c24c9b19af1487573b55b848.bundle`中解析；字段值和49/50身份分别
  记录在任务文档。
- 同类型死亡筛选`EnemyDog.Dogs`；存活同类排队调用原生`DoHowlRoutine`，
  每完成一次增加1层并应用倍率。
- 49每层`maxSpeed/hopMoveSpeed/BurrowMoveSpeed ×1.2`、
  `BurrowStunnedDuration ×0.85`。
- 50每层`maxSpeed/hopMoveSpeed ×1.1`、`MeleeAttackCooldown ÷1.2`。
- 狼嚎期间暂停原生主动协程，结束后重启`ActiveRoutine`；离战/关闭恢复字段。
- 两次Release构建哈希一致；Harmony目标334项；成品IL确认三个补丁目标。
- 策划已实机测试并验收关闭。

## 3B92.1（已验收关闭）

- 序号61 `Enemy Woodman`，Key
  `177e9c3993fd77a40ad92e3d9bd1fe73`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Woodman.prefab`。
- 根MonoScript`5397164334856654184`对应
  `EnemyWoodman / Assembly-CSharp`；原生复活生命写入点为
  `Health.Revive(totalHP * resurrectHealthPrecentage)`。
- 首次复活保留原生值；后续每次使用该实例上次实际复活HP的50%，下限0.1。
- 精确`Health.Revive`Prefix/Postfix只处理当前HP为0且挂有精确61的调用；
  OnEnable/OnDestroy清理实例复活链。
- 两次Release构建哈希一致；Harmony目标331项；成品IL确认三个补丁目标。
- 策划已实机测试并验收关闭。

## 3B92.0（已验收关闭）

- 序号62 `Enemy Woodman Big`，Key
  `7dcf45a3ae7c0894c80f313882aae83e`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Woodman Big.prefab`。
- 根MonoScript PathID`642231470097351331`，精确解析为
  `EnemyWoodmanBig / Assembly-CSharp`。
- 原生`woodmanOnDeathCount=3`，`woodmanSmallPrefab`指向序号61
  `Enemy Woodman`，Key`177e9c3993fd77a40ad92e3d9bd1fe73`。
- 精确`SpawnWoodmen` Prefix临时将本次数量设置为原生+1，四向分布、61 Prefab、
  对象池和战斗登记保持原生；Finalizer恢复原值。
- 两次Release构建哈希一致；Harmony目标328项；成品IL确认Prefix/Finalizer和
  精确`EnemyWoodmanBig.SpawnWoodmen`目标。
- 策划已实机测试并验收关闭。

## 3B91.0（已验收关闭）

- 序号35 `Enemy Jailer`，Key
  `8259cb64261423a42ada2de3c41a2ef5`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Jailer.prefab`。
- 根MonoScript PathID`-2833967159211596723`，精确解析为
  `EnemyJailer / Assembly-CSharp`。
- 六种攻击`Attack_0`～`Attack_5`的原生`timeScaleMultiplier`按`2/3`覆盖：
  `1.8/1.35/1.5 -> 1.2/0.9/1.0`，原生`1.0`攻击变为`0.667`。
- 该倍率同时控制Spine动画`TimeScale`、前摇等待和钩链运动，因此攻击前摇、
  动画及对应动作同步拉长50%。
- `OnStateChange`在不同攻击状态之间暂停原生处理，显示原生Idle并等待缩放
  游戏时间2秒；随后用相同状态重新进入原生处理以启动下一攻击。
- 两次Release构建哈希一致；Harmony目标327项；成品IL确认四个补丁目标。
- 策划已实机测试并验收关闭。

## 3B90.0（已验收关闭）

- 序号42 `Enemy Necromancer`，Key
  `de0e48550b1c9a44b9f67fdffb1bb991`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Necromancer.prefab`。
- 根MonoScript PathID`-8931781811819122195`，精确解析为
  `EnemyNecromancer / Assembly-CSharp`。
- Prefab原生值`MoveForce=1750`、`MeleeAttackCount=2`、`NumToSpawn=4`；
  召唤物Key`617c6d0ca5de67b4194c83779e22d57e`为序号22
  `Enemy Skeleton Lamb Swordsman`。
- 当前实现将`MoveForce`设为3000，并在原生移动状态从`Moving`回到`Idle`后
  临时把`MeleeAttackCount`设为1，启动原生`DoCloseCombatAttack`。
- 42自己的`GetAliveMinions()<2`时，主动启动原生`DoSummon`；精确抑制该次
  召唤开头的`KillAllMinions`，保留现有存活个体并补足至4只。
- 首轮实机确认首次召唤后进入连续冲锋近战，原生投掷未发生；日志未记录
  投掷或补足。
- 修复版在强制近战后锁定下一次冲锋近战，精确监听
  `DoThrowMinionsAttack`/`DoSummon`开始后再解锁，使原生投掷与补足重新进入
  行为循环。
- 两次Release构建哈希一致，Harmony目标323项；成品IL确认六个补丁目标。
- 策划已实机复测并验收修复版关闭。

## 3B89系列（已验收关闭）

- 61身份链：`177e9c3993fd77a40ad92e3d9bd1fe73` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Woodman.prefab` ->
  `EnemyWoodman / Assembly-CSharp`。
- 完整重生区间为`OnDie`到`Health.HP>0`；每有1个其他重生中普通61，其他普通
  61攻击间隔按25%线性缩短，4个以上按0间隔。62不受影响。
- 同一61实测：无重生`4.211/4.852s`，2个重生中`3.027/3.780s`；
  平均`4.532→3.404s`，墙钟下降约`24.9%`。墙钟还包含动作、移动和随机延迟。
- 每只重生61生成独立1.5倍持久`TrapPoison + Goop Blood`血池；复活移除自己的
  池，全部永久死亡移除全部池；使用`DespawnPoison`原生淡出后回收。
- 最终日志`3b89.0-runtime.log`：198行，SHA-256
  `0ECE0DA4D38759792C5A830133AAE71769B01F233605F46652F3804DF84500CC`。

## 3B88.0（已验收关闭）

- 序号30 `Enemy Dog Mage`，Key`6b0d5a0b7d250b04994957f78e561912`。
- Prefab原生`numAvalanchesLine=7`、`numAvalanchesCircle=3`、
  `LineChasesPlayer=true`。
- 当前每次直线跟踪闪电生成10个`LightningStrikeAttack`；圆形保持3个。
- 策划已实机验收直线10个和圆形3个，任务关闭。

## 3B87系列（已验收关闭）

- 39维持原生点燃碰撞；飞行阶段延长到300%。
- 以玩家实时位置为圆心、半径5，使用独立平滑位置覆盖原生扑击Tween。
- 飞行每`0.1s`从39当前位置发射速度2.5弹体；地面为`1s/速度3`。
- 同场多个39均生效，批量名称`(n/N)`已兼容。

## 3B86系列（已验收关闭）

- 33当前头节死亡只杀该段，下一存活段原生接替。
- 全部体节死亡前无尸体；最后段死亡时生成一次原生尸体。
- 完整冲刺周期从10节100%线性缩短到1节50%。

## 3B85系列（已验收关闭）

- 26每面墙生成27同款血池；大型/近身/直线墙对敌造成25%最大生命。
- 小型环墙每面5发中心偏移`-30°`，速度`2/3/5/7/10`。
- 环墙忽略原生数量上限并清理同实例上一轮；不能连续释放环形墙。
- 两次实机共232面墙、1160发子弹；旧逐帧墙过滤63593次归零。

## 其他近期验收

- `3B84.0-3B84.1`：43瞬移、召唤、换位与强制续战。
- `3B83.0`：34低血回钻和分段治疗。
- `3B82.0-3B82.1`：36/37合流、实时落点和1.5秒蛋。
- `3B79.0/3B80.0`：54十字架、56顺序符文与首道扩散AOE。
- `3B75.0-3B77.0`：57翻滚、47复甲、51闪电炸弹。
- `3B71.0-3B74.2`：27血区、28五连炸弹、40/41持久火、48镜像弹道、55狼群。
- 更早验收按任务编号检索。

## 待实机/未完成

- `3B95.0`：32每0.5秒恢复1%最大生命。
- `3B78.0`：83尖刺对象池回收。
- `3B74.0`：48双侧镜像弹道。
- `3B63.0`：63/64/65/83土堆贴图与渲染诊断。
- `3B64.0`：难度重载快照，暂缓。
- `CR1`：修复后待实机；`CR2`未启动。
- `ENEMY-ENHANCEMENT-MATRIX`：补至3B83.0，待策划确认。
- `3BAI2.3`：远程避弹第七版未复测；AI暂停。

## 当前风险

- `EnableTestRoom=true`、`EnableRuntimeTraces=true`、
  `EnablePausedEnemyPrototypes=true`；发布前必须关闭。
- 手柄导航、提示、焦点、字形和物理设备回归尚未完成。
- 3B78/3B74/3B63仍需实机；CR1仍有待测修复。
- AI墙角、近战/AOE/毒区/火区和迫击炮落区仍未通过。
- 工作树含用户未提交源码、任务、策划资料和归档；禁止清理或批量提交。

## 证据入口

- 当前压缩：`docs/archive/2026-11-18-context-compression/README.md`。
- 上一份压缩：`docs/archive/2026-11-17-context-compression-2/`。
- 运行日志：`.test-captures/`。
- 详细历史：按关键词搜索`WORKLOG.md`或归档。
