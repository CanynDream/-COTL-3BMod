# 3BMod 验证记录

最后更新：2026-11-17 22:22（Asia/Shanghai）

本文件只保留当前构建、近期验收、待验证任务和风险。完整历史证据：
`docs/archive/2026-11-17-context-compression/VERIFICATION.pre-compression.md`；
上一份压缩快照：
`docs/archive/2026-11-15-context-compression-2/VERIFICATION.pre-compression.md`。

## 状态定义

- **已验收关闭**：策划明确确认实机结果。
- **已构建待实机**：构建与静态证据完成，仍需策划测试。
- **暂停/未完成**：当前没有继续验证。

## 3B85系列（已验收关闭）

2026-11-17 16:00策划明确验收`3B85.0-3B85.4`，五个任务全部关闭。

### 最终构建

- Release：2026-11-17 12:30。
- 插件和patcher：`0 warnings / 0 errors`。
- Harmony显式目标303项通过。
- 安装插件SHA-256：
  `66344F78DB11E58A07936DC602F518ED52274EFE5B1C964DC3CA5B3B68965E86`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致。

### 26身份链与共同规则

- 图鉴序号26 `Enemy Blood Waller`。
- Addressable Key`bef2ed6ec61c40f45b7dd06f1d2274ea`。
- Prefab`Assets/Prefabs/Enemies/DLC/Enemy Blood Waller.prefab`。
- 根MonoScript PathID`-7798933327792685247`。
- 精确类/程序集`EnemyBloodWaller / Assembly-CSharp`。
- 四类墙统一经过`InitWall(GameObject, MMVibrate.HapticTypes)`。
- 每面实际墙同步生成27同款血池：
  `TrapPoison + Goop Blood`、4秒、缩放1.10。
- 可摧毁障碍按原生路径处理；不可摧毁障碍不阻止墙；可行走区域外不生成墙池。

### 3B85.0血池与墙位规则

- `CheckWallObstacles`对26候选点跳过原生障碍拒绝，仅保留玩家可行走区域判断。
- 墙位敌人不再`ForceKill`；大型、近身和直线墙扣最大生命25%。
- 普通16面小型环形墙不造成这项敌伤；26本体也不受环形墙此项伤害。
- 玩家和友方始终不进入墙位敌伤分支。
- 不可摧毁障碍保留；区域外墙取消缩放、关闭碰撞且不生成血池。

### 3B85.1环形墙五连弹

- 仅普通小型`Blood Wall`触发；大型追踪墙、近身七墙、直线墙不触发。
- 每面墙同点发射5发`ArrowTurrets/Projectile`。
- 方向为“墙位 -> 本轮环形中心 -> -30°”，速度`2/3/5/7/10`，
  `SpeedMultiplier=1`，无随机项。
- 最终碰撞方案：每发子弹使用独立0.3触发探针，设置
  `IsProjectilesParent=true`关闭原逐帧重叠查询；探针通过Enter/Stay回调
  调用原生`Projectile.OnRayEnter2D`。
- 探针与26墙具体Collider、同批探针之间均使用
  `Physics2D.IgnoreCollision`配对；对象池禁用时恢复原查询。
- 旧版逐帧过滤路径已删除，Harmony显式目标由304降至303。

### 3B85.2环形墙轮换

- 26原生数量门槛`currentWalls.Count < maxCurrentWalls`被覆盖；Prefab上限6，
  单轮16面，不再阻止环形墙释放。
- 新环真正开始时，中心取原生最近目标位置；同一26上一轮小型墙逐面调用原生
  `DestroyWall`清理，然后生成新环。
- 不清理大墙、近身墙、直线墙、血池、子弹或其他26实例。

### 3B85.3环形墙不伤害敌人

- 普通小型环形墙在墙位生命分支直接跳过`DamageEnemyAtWall`。
- 覆盖26本体、`Team2`、`DangerousAnimals`、`KillAll`和带`UnitObject`目标。
- 大型、近身和直线墙仍保留25%最大生命伤害。
- 小型环形墙自身原生伤害碰撞体和玩家受击规则不变。

### 3B85.4禁止连续环形墙

- 每实例`OnStateChange`记录最后实际攻击方式。
- 上次为`CreateWall`时，下一次`get_ShouldCreateWall`返回`false`，原生改用
  `CreateBigWall`。
- 大型、近身或直线攻击后重新允许环形墙。
- 选择大墙时不清理上一轮环墙；下一次真正开环时才执行3B85.2清理和中心刷新。

## 最新实机证据

- 优化版两次启动共232面小型墙、1160发子弹，全部每墙5发；中心、Prefab、
  玩家目标缺失均为0，探针碰撞调用失败为0。
- 旧路径216面墙/1080发产生63593次逐帧墙过滤；新路径为0条。
- `ignoredCollisionPairs=18072`为一次性Collider配对构建，不是每帧回调；
  相邻采样最大增量150，活动弹体峰值75，最多追踪43个墙体Collider。
- 3B85.1日志由旧版1282行/237635字符降至493行/104202字符，墙数和弹数略高。
- 3B85.2最新测试15轮环形墙、15次转大墙、1次近身墙、0次连续环形墙。
- 3B85.0最新测试260行，无异常、拒绝、血池或加载失败。
- 日志SHA-256：`3b85.0`
  `2E775E8275AD6AB79CD5CF123388F69DD83089A616AD6DD80F21AF1C453AEB6E`；
  `3b85.1`
  `0D576AC42CF24EAC721AE51A9CB1C81834168C283DD0EAFC61599CC883398B6A`；
  `3b85.2`
  `1C99C3EF99755C2BD8C8608C0BB1DCC5698E60CA23921C594DB6436D4DBF51AD`。

## 3B85已接受边界

- 受限房间过滤可行走区域外候选点，环墙实际数量可能为10-16面，因此弹数可能
  低于80。
- “禁止连续环形墙”不等于立即强制大墙；玩家进入近身距离时，近身墙可先发生。
- 性能日志没有帧时间或Profiler数据；一次性Collider配对的极低端瞬时开销已由
  策划结合实机体感接受。

## 3B86.0（已验收关闭）

2026-11-17 19:48完成序号33头节续体首版构建；首轮实机确认断头续体生效，
但发现首段死亡提前生成尸体。2026-11-17 20:10完成问题1修正构建；策划复测后
明确验收断头接替、尸体时机和末段收口，任务关闭。

- 图鉴序号33 `Enemy Fire Segmented Worm`，Key
  `07021dccfd776b7439d77eedce24eff0`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Fire Segmented Worm.prefab`。
- Prefab根PathID`-2731140472005425556`；根管理器MonoScript
  `EnemySegmentedWormManager / Assembly-CSharp`；10个子体节脚本均为
  `EnemySegmentedWorm / Assembly-CSharp`。
- 原生`EnemySegmentedWorm.OnDie`在当前头节死亡时遍历`TailSegments`并逐段
  `DealDamage(999)`。新机制在精确实例中先清空该头节的尾节列表，让原生头节
  死亡、岩浆区域和`RecalculateSegments`继续运行。
- 原生死尸组件只存在于首段：`SpawnDeadBodyOnDeath`组件PathID
  `756001205057436432`，引用`DeadBodySliding` FileID`11`、PathID
  `-6513209514698290446`，`Speed=1700`。首版因此第一次断头就生成尸体。
- 修正版初始化时停用首段原生死尸订阅并保存其预制体与速度；仍有其他存活体节
  时不生成尸体，最后存活段死亡时才在最后段位置生成一次原生池尸体。
- 下一头节仍由原生`RecalculateSegments -> SetAsHead`选择，不自行重建Prefab、
  复制体节或修改共享资源。
- 插件与patcher均`0 warnings / 0 errors`；Harmony显式目标305项通过。
- 安装插件SHA-256：
  `648B32FD8139248EF7374DD6CBC2B7DC3C10A1D36B72DFBD09045CCBA1E5526C`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致；成品IL确认精确`SetupWorm`与`OnDie`
  目标、首段尸体组件捕获/停用、其余存活段计数、原生`DeadBodySliding`池生成和
  `DeadBodySliding.Init`均已编译。
- 问题1修复复测通过：首段和中间段不生成尸体，最后段位置仅生成1具尸体。

## 3B86.1（已验收关闭）

2026-11-17 20:22完成序号33按剩余体节加速冲刺的构建。

- 精确33当前头节的`EnemySegmentedWorm.CurrentMoveFrequency` Postfix统计
  `EnemySegmentedWormManager.WormSegments`中`Health.HP > 0`的体节数`N`。
- 完整冲刺周期从10节的`1.0×`线性缩短到1节的`0.5×`。以基础频率`0.8`和
  完整预警`1.0`计，10至1节的目标完整周期约为
  `1.80/1.70/1.60/1.50/1.40/1.30/1.20/1.10/1.00/0.90s`。
- 实现预测原生`Children`预警时长并反算空闲频率，消除`Children>=5`预警从
  `0.8`跳回`1.0`造成的反向边界。原生预警、冲刺力、方向、伤害和预警规则不变。
- 插件与patcher均`0 warnings / 0 errors`；Harmony显式目标306项通过。
- 安装插件SHA-256：
  `4C77321C9AE8BAF9DB9D73CD598F0FCF68AE96680B64F7F217775E2717675976`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致；成品IL确认精确getter目标、头节验证、
  存活段计数、目标周期插值、预警预测与频率写回。
- 2026-11-17策划实机逐节验证完成：完整10节保持当前冲刺周期，减至1节期间
  每次减少体节后冲刺间隔进一步缩短，1节达到最快且原生预警和冲刺流程完整。
- 策划明确验收整个`3B86.0/3B86.1`系列，两个任务均关闭。

## 3B87.0（实机日志满足标准，待策划确认）

2026-11-17 21:04完成序号39点燃触碰与熄火射击首版构建。

- 图鉴序号39 `Enemy Lava Ignitor`，Key
  `c2e9fae740ea549eb806725ffe6d3b5e`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Lava Ignitor.prefab`。
- Prefab根PathID`7520672659113865804`；根MonoScript PathID
  `-5080363283915145884`，精确`EnemyLavaIgnitor / Assembly-CSharp`。
- 原生`damageColliderEvents`只在扑击落地时开启；Prefab默认点燃但首段死亡前
  非扑击期间没有触碰伤害。新机制在`onFire`且存活时启用并阻止关闭该碰撞体。
- 首轮实机确认熄火射击，但发现扑击飞行期间仍有触碰伤害。原生`PounceOnTarget`
  起飞时关闭`circleCollider`并在落地后恢复；修复版把`circleCollider.enabled`
  作为贴地门槛，同时拦截飞行中重新开启伤害体。
- 2026-11-17 21:54-21:57日志确认7次扑击均正确执行
  `suspended for flight -> activation suppressed -> resumed after landing`；
  贴地阶段没有错误门槛拒绝。此前日志缺少`OnDamageTriggerEnter`记录，无法判断
  触碰未伤害是回调未触发还是玩家无敌帧。
- 诊断前日志：`.test-captures/3b87.0-runtime.log`，76行，SHA-256
  `22964FFE1026E6672BAB30AA5333C410C3AD88EC247831A4C04BA650FA9FB909`。
- 诊断版增加`OnDamageTriggerEnter`前后Trace，记录目标HP、无敌/不可触碰、
  grounded/onFire和伤害体激活状态，以及HP实际差值。
- 22:08-22:09第二轮日志共5次玩家触碰，全部满足回调、伤害体激活、贴地点燃、
  非无敌/非不可触碰，但每次HP均为`6.00 -> 6.00`。
- 反编译确认原生回调调用非立即结算的`Health.DealDamage`；该方法可能因玩家
  Dodging/CustomAnimation/GoToAndStopping状态或已有`damageEventQueue`而拒绝。
- 第二层诊断新增针对39攻击者的`Health.DealDamage` Postfix，记录返回值、
  玩家状态、immediate和队列占用。
- 22:08-22:09日志中5次玩家触碰均进入回调且伤害体激活，玩家非无敌/不可触碰，
  但HP始终为6；原生调用使用`dealDamageImmediately=false`，确认问题发生在延迟
  承伤队列而非碰撞器。
- 修复版将39精确玩家触碰改为原生`Health.DealDamage`立即结算，保留贴地、点燃、
  存活、无敌/不可触碰和Dodging门槛；诊断日志继续记录HP差值。
- 测试房使用锁血，HP是否下降不能作为伤害依据。诊断新增
  `hitAccepted=DealDamage result`与`hpDeltaRequired=false`；`result=True`即受击，
  即使`delta=0.00`也通过。
- 22:20-22:21最终日志中8次玩家进入39接触范围：6次`hitAccepted=True`，2次
  `False`且玩家`untouchable=True`，属于连续受击无敌保护。所有扑击仅有飞行
  暂停/落地恢复，没有飞行阶段玩家命中。
- 最终日志171行，SHA-256
  `5CA5DA8B358D522B08D2484FA0F4BCDCAC1AC6BDD443BE045FFB009234F219F0`。
- 未点燃驱动使用原生ArrowTurrets Key
  `d45b7d0f68051dc44b5e3b0311ae4004`；每`1.0s`向最近玩家发射1枚，
  `Speed=3`、`SpeedMultiplier=1`、Damage沿用Prefab的1，不追踪、不爆炸。
- 插件与patcher均`0 warnings / 0 errors`；Harmony显式目标313项通过。
- 安装插件SHA-256：
  `6CEC4C4A0CDC7BFA93C83C78F43DC7D40F1D4AB2D5DFAEA2A4B24F3E8A727441`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致；成品IL确认五个Harmony目标、触碰
  开关、燃烧/死亡门槛、最近玩家查询、原生Projectile生成、速度写回与生命周期
  回收均已编译。
- 日志满足验收标准，等待策划明确确认关闭。

## 其他近期验收

- `3B84.0/3B84.1`：43固定4.3秒瞬移、前后召唤、影怪无热诚；50%命中换位、
  CD重算、强制原生近战和影怪单次续战，已验收。
- `3B83.0`：34低血回钻、分段治疗、满血重新武装、Snap勾引原生出土，已验收。
- `3B82.1/3B82.0`：36/37血肉合流、实时落点、1.5秒孵化、70%37概率、
  血条刷新和崩溃修复，已验收。
- `3B80.0/3B79.0`：56顺序符文与首道扩散闪电、54十字架闪电，已验收。
- `3B77.0/3B76.0/3B75.1/3B75.0/3B74.2/3B74.1`：已验收。
- 更早验收和详细证据按编号在任务或归档中检索。

## 待实机/未完成

- `3B78.0`：83尖刺完成动画后对象池回收，已构建待实机。
- `3B74.0`：48同轮轴对称镜像弹道，已构建待实机。
- `3B63.0`：63/64/65/83钻地土堆贴图和渲染诊断，已构建待实机。
- `3B64.0`：难度修改回主界面重载后切换血战功能，暂缓待实机。
- `CR1`：全量审查与修复后待实机；`CR2`未启动。
- `ENEMY-ENHANCEMENT-MATRIX`：已补至3B83.0，待策划确认。
- `3BAI2.3`：AI远程避弹暂停；恢复只读`TASKS/3BAI-HANDOFF.md`。

## 当前风险

- 测试配置仍为`EnableTestRoom=true`、`EnableRuntimeTraces=true`、
  `EnablePausedEnemyPrototypes=true`；发布前必须关闭测试入口和运行追踪。
- 手柄导航、提示、焦点、字形和物理设备回归尚未完成。
- 多只26、合作模式、其他墙型25%伤害、可摧毁障碍和不同阵营敌人接触
  原生0.2秒墙伤窗仍未逐项覆盖。
- `3B78/3B74/3B63`仍需实机确认；CR1仍有待测修复。
- AI第七修正版仍未通过墙角、远程避弹、近战/AOE/毒区/火区和迫击炮落区。
- 工作树长期含大量未提交、暂存删除和未跟踪文件，禁止清理或批量提交。

## 历史与证据入口

- 本次压缩全文：
  `docs/archive/2026-11-17-context-compression/README.md`。
- 编号任务：`TASKS/<编号>.md`。
- 可复现运行日志：`ModDev/.test-captures/`。
- 历史详细过程：`WORKLOG.md`及归档目录，按关键词检索，不整篇加载。
