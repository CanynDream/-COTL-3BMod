# 3BMod 当前交接

最后更新：2026-11-19 21:55（Asia/Shanghai）

压缩前完整原文：
`docs/archive/2026-11-18-context-compression/`。

## 当前目标

当前没有正在开发的新任务；`3B95.0`已由策划验收关闭。

- `3B95.0`已由策划验收关闭。
- `3B94.0`已由策划验收关闭。
- `3B92.1`、`3B93.0`已由策划验收关闭。
- `3B92.0`已由策划验收关闭。
- `3B91.0`已由策划验收关闭。
- `3B90.0`已由策划验收关闭。
- `3B88.0`、`3B89.0-3B89.1`已由策划验收关闭。
- `3B87.0-3B87.2`、`3B86.0-3B86.1`、`3B85.0-3B85.4`已验收关闭。
- AI专题继续暂停，恢复入口为`TASKS/3BAI-HANDOFF.md`。

## 最近验收：3B95.0

- 序号32 `Enemy Fire Flesh Swarmer Breeder`，Key
  `f0f2cba5087914becbea355b7a328d28`。
- 根MonoScript`-5827764952552063090`对应
  `EnemyFleshSwarmer / Assembly-CSharp`；该类型与31共享，必须按精确名称隔离。
- 每实例每0.5秒调用`Health.Heal(totalHP×1%)`；满血时清理区间余量。
- 首轮日志证明134次治疗均实际增加HP；已补充原生血条刷新。
- 每次成功治疗同时调用原生`UpdateMonsterScale`，外观随HP比例同步。
- 死亡、禁用、离战和插件关闭时清除计时；多只32独立计时。
- 治疗、血条刷新和繁殖外观同步均已由策划验收。
- 任务入口：`TASKS/3B95.0.md`；诊断目标：
  `ModDev/.test-captures/3b95.0-runtime.log`。

## 最近验收：3B94.0

- 110死亡爆炸由左右各1个89改为上下左右各1个，共4个，已验收关闭。

## 最近验收：3B92.1与3B93.0

- 61复活HP首轮原生、后续逐次减半且最低0.1。
- 49/50同类型死亡原生狼嚎与逐层移动/出土冷却/攻击频率强化。

## 最近验收：3B92.0

- 62死亡时在原生3个61基础上额外分裂1个，总计4个；四向位置与战斗统计已由
  策划验收关闭。

## 最近验收：3B91.0

- 35六种攻击前摇和Spine动画同步拉长50%，不同攻击模式切换增加2秒Idle缓冲，
  已由策划验收关闭。

## 最近验收：3B90.0

- 42 `Enemy Necromancer`冲刺力度`3000`、冲锋后一次原生近战及少于2只时补足
  至4只均已验收。
- 强制近战后交还原生投掷/召唤周期，死循环修复已验收。

## 最近验收：3B89系列

- 序号61身份链：
  `177e9c3993fd77a40ad92e3d9bd1fe73` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Woodman.prefab` ->
  MonoScript`5397164334856654184` -> `EnemyWoodman / Assembly-CSharp`。
- 普通61完整重生区间从非永久`OnDie`持续到`Health.HP>0`复活。
- 每多1个重生中普通61，其他普通61攻击倒计时按25%线性加速；4个及以上按
  最短0间隔。62 Woodman Big不受影响。
- 同一61实测间隔：无重生均值`4.532s`，2个重生中均值`3.404s`，
  实际墙钟下降约`24.9%`；墙钟还包含攻击动作、移动和随机延迟。
- 每只重生61死亡位置生成独立1.5倍持久`TrapPoison + Goop Blood`大血池。
- 61复活移除自己的血池，全部61永久死亡移除全部；清理先走原生
  `DespawnPoison`淡出，再对象池回收。
- 最终日志`3b89.0-runtime.log`：198行，SHA-256
  `0ECE0DA4D38759792C5A830133AAE71769B01F233605F46652F3804DF84500CC`。

## 3B88.0验收摘要

- 序号30 `Enemy Dog Mage`，Key
  `6b0d5a0b7d250b04994957f78e561912`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Dog Mage.prefab`。
- 精确类`EnemyDogMage / Assembly-CSharp`，根MonoScript
  `1030942073794865232`。
- 原生Prefab：直线`numAvalanchesLine=7`、圆形
  `numAvalanchesCircle=3`、`LineChasesPlayer=true`。
- 当前实现把精确30直线跟踪闪电设为10；圆形仍为3。
- 策划已实机验收关闭。

## 最近验收摘要

- `3B87.1-3B87.2`：39飞行300%、半径5玩家环绕、0.1秒/速度2.5射击、
  弹体从39当前位置生成、多实例名称兼容。
- `3B87.0`：39原生点燃触碰与熄火1秒/速度3射击。
- `3B86.0`：33头节逐段死亡接替，仅最后段生成尸体。
- `3B86.1`：33从10节100%到1节50%渐进加快冲刺。
- 更早验收按`VERIFICATION.md`和任务编号检索。

## 最终构建

- 分支`main`；版本`v0.2.0`；HEAD
  `e6687010e2981ff1398ae80c0ebf9dfc4e12ffe4`。
- 最后Release：2026-11-19 21:41 3B95.0血条与外观同步版确定性重建。
- 插件和patcher均`0 warnings / 0 errors`；Harmony显式目标341。
- 插件SHA-256：
  `8DB95EF766B7557D141E1E6D7B9F358151C4CAAE9CF5FE1AE8B5CE4A169DC49D`。
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致；本轮没有助手启动游戏。

## 其他未完成

- `3B95.0`：32每0.5秒恢复1%最大生命，已构建待实机。
- `3B78.0`：83尖刺对象池回收，已构建待实机。
- `3B74.0`：48双侧镜像弹道，已构建待实机。
- `3B63.0`：63/64/65/83土堆贴图与渲染诊断，已构建待实机。
- `3B64.0`：难度重载快照，暂缓待实机。
- `CR1`：修复后待实机；`CR2`未启动。
- `ENEMY-ENHANCEMENT-MATRIX`：补至3B83.0，待策划确认。
- 手柄导航、提示、焦点、字形和物理设备回归尚未完成。

## 测试配置风险

- `EnableTestRoom=true`
- `EnableRuntimeTraces=true`
- `EnablePausedEnemyPrototypes=true`
- `EnableVerboseRuntimeLogs=false`

发布前必须关闭测试房、暂停原型和运行追踪，并完成发布菜单门控。

## Git与文件状态

- 当前暂存区为空；工作树继续含策划既有未提交修改与3BMod新增文件。
- 3B95.0新增源码`EnemyFireFleshSwarmerBreederRegenerationMechanic.cs`
  和任务`TASKS/3B95.0.md`；另修改插件接入、门控和检查点文档。
- 不得清理、覆盖、重置或擅自拆改用户工作树；提交和推送由策划执行。

## 新对话启动

1. 读取本文件、`DECISIONS.md`、`VERIFICATION.md`、`TASKS/INDEX.md`。
2. 只按当前任务编号读取`TASKS/<id>.md`。
3. 编号敌人实现前完成
   `序号 -> Addressable Key -> Prefab -> m_Script -> 精确类/程序集`。
4. 游戏测试由策划执行；助手不得自行启动或操作游戏。

## 精确下一步

1. 等待策划给出下一项任务。
2. 若继续未完成项，先读取对应活动任务和日志。
3. 每次里程碑后更新任务、验证记录和交接页。
