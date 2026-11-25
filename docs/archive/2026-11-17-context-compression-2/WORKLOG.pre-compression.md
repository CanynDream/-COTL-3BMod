# 3BMod 开发工作日志

最后更新：2026-11-17 16:00（Asia/Shanghai）

本文件保留压缩后的近期历史。本次压缩前全文：
`docs/archive/2026-11-17-context-compression/WORKLOG.pre-compression.md`。
历史过程按关键词检索，不整篇加载。

## 2026-11-17 16:00 - 验收并关闭3B85系列

- 策划明确验收`3B85.0`、`3B85.1`、`3B85.2`、`3B85.3`、`3B85.4`，
  五个任务全部关闭。
- 最终安装构建仍为2026-11-17 12:30 Release；插件和patcher
  `0 warnings / 0 errors`，Harmony显式目标303项。
- 最终插件SHA-256：
  `66344F78DB11E58A07936DC602F518ED52274EFE5B1C964DC3CA5B3B68965E86`。
- 完整交接、决策、验证、工作日志和3B85任务快照已归档到
  `docs/archive/2026-11-17-context-compression/`。
- 压缩后只保留近期3B85实现链、当前构建、未完成任务和风险。

## 2026-11-17 15:46 - 3B85.1探针碰撞性能日志验证

- 优化版两次启动共生成232面小型墙、1160发子弹，全部每墙5发；中心、Prefab、
  玩家目标缺失均为0，探针碰撞调用失败为0。
- 旧版逐子弹过滤日志为1059条；新路径为0条，只剩254条墙面Collider注册。
  3B85.1日志由1282行/237635字符降至493行/104202字符。
- `ignoredCollisionPairs=18072`为一次性`Physics2D.IgnoreCollision`配对，
  不是逐物理帧回调；活动弹体峰值75，最多追踪43个墙体Collider，相邻采样
  最大增量150。
- 日志没有帧时间/Profiler数据；可确认逐帧脚本碰撞热点消失。

## 2026-11-17 12:30 - 优化3B85.1血墙碰撞路径

- 删除`Projectile.OnRayEnter2D` Harmony Prefix；每发活动子弹增加0.3触发探针
  和运动学`Rigidbody2D`，设置`IsProjectilesParent=true`关闭原逐帧查询。
- 探针继续调用原生`Projectile.OnRayEnter2D`处理玩家、敌人、地形和普通障碍。
- 26墙具体Collider与探针通过`Physics2D.IgnoreCollision`成对隔离；新墙生成时
  同步配对活动子弹，对象池禁用时恢复原查询并关闭探针。
- 同批5个同点探针之间也成对忽略，避免互相产生Enter/Stay回调。
- Release构建0警告0错误；Harmony显式目标由304降为303；安装DLL确认旧Prefix
  不存在，触发探针和碰撞配对路径存在。

## 2026-11-17 12:12 - 3B85.1-4实机日志审查

- 策划实机反馈体感无问题。
- 旧过滤版日志：271面墙全部生成血池；216面小型墙×5=1080发；1059发至少忽略
  一次自家血墙碰撞，共63593次墙命中；无中心、Prefab、目标缺失或异常。
- 216条弹道反算全部符合“墙位 -> 中心 -> -30°”，最大浮点差0.205°。
- 3B85.2记录15轮环形墙、13次环形转大墙、13次大墙、6次近身墙；连续
  `CreateWall`为0；14次清理共销毁191面上一轮存活墙，无失败。
- 非阻断风险：受限房间14个完整环轮中4轮不足16面；环形墙后若进入近身距离，
  近身墙可先于大墙发生。

## 2026-11-17 12:01 - 新增3B85.4禁止连续环形墙

- `OnStateChange`按26实例记录最后实际攻击状态。
- `get_ShouldCreateWall`发现上次为`CreateWall`时返回`false`，让原生选择
  `CreateBigWall`；其他攻击后可再次释放环墙。
- 选择大墙时不清理旧环墙；下一次普通环墙真正开始时才执行3B85.2的清理和
  中心刷新。
- 新增`consecutive ring suppressed`追踪。

## 2026-11-17 00:57 - 新增3B85.3环形墙不伤害敌人

- 普通小型环形墙在墙位生命分支直接跳过`DamageEnemyAtWall`，不造成
  `totalHP × 0.25`伤害。
- 覆盖26本体、`Team2`、`DangerousAnimals`、`KillAll`和带`UnitObject`目标。
- 大型、近身和直线墙保留25%伤害；玩家、友方、可摧毁障碍和墙自身碰撞不变。
- 新增`ring wall ignored enemy health damage`和抑制计数。

## 2026-11-17 00:49 - 环墙中心弹道与3B85.2轮换

- 3B85.1改为墙位指向本轮环心后偏移`-30°`；中心在轮次开始时固定，不再跟随
  玩家移动。
- 3B85.2确认原生`ShouldCreateWall`依赖
  `currentWalls.Count < maxCurrentWalls`；Prefab上限6，单轮环墙16面。
- 新增26轮次组件：开环前清理同实例上一轮小型墙，并记录原生最近目标位置。
- 只登记实际通过可行走区域检查的小型墙；清理逐面调用原生`DestroyWall`。
- 原生该分支在环墙与大墙间二选一；3B85.4后续负责禁止连续环墙。

## 2026-11-17 00:31 - 调整3B85.1弹道角度与速度

- 固定偏移由`-45°`改为`-30°`。
- 五档速度由`2/3/5/8/12`改为`2/3/5/7/10`；速度倍率1，无随机项。

## 2026-11-17 00:22 - 修复3B85.1子弹被血墙销毁

- 静态确认小型墙主体Collider在Layer 8 `Obstacles`，子弹根在Layer 24 `VFX`，
  Physics2D矩阵允许查询。
- 原生`DestroyOnWallHit=true`使同点生成的子弹当帧销毁。
- 当时使用子弹标记和`Projectile.OnRayEnter2D` Prefix跳过自家墙碰撞；
  后续因逐帧开销过高，由12:30版本改为Collider探针配对。

## 2026-11-17 00:05 - 构建3B85.1环形墙五档速度子弹

- 完成26与`ArrowTurrets.prefab`身份链。
- 仅16面小型`Blood Wall`发弹；每面同点5发，使用原生`Projectile`、
  Owner/Team继承26和对象池。
- 初版参数为-45°、2/3/5/8/12；后续按策划反馈调整。

## 2026-11-16 - 3B85.0血池与墙位规则

- 完成26身份链和统一`InitWall`入口。
- 每面实际墙生成27同款血池；墙位仅保留玩家可行走区域门槛。
- 可摧毁障碍按原生路径移除；敌人不再`ForceKill`，改最大生命25%伤害。
- 后续3B85.3将普通小型环墙从该敌伤中排除。

## 2026-11-17 19:50 - 构建3B86.0序号33头节续体

- 完成图鉴序号33身份链：Key`07021dccfd776b7439d77eedce24eff0` ->
  Prefab`Assets/Prefabs/Enemies/DLC/Enemy Fire Segmented Worm.prefab` ->
  根MonoScript`EnemySegmentedWormManager / Assembly-CSharp` ->
  体节MonoScript`EnemySegmentedWorm / Assembly-CSharp`。
- Prefab根PathID`-2731140472005425556`；根Transform PathID
  `-1259766101303185749`；根管理器组件PathID`-7979827015661232681`；
  根脚本引用PathID`-7442307734202986620`；10个子体节行为脚本PathID
  `4310194246742535030`。
- 反编译原生`EnemySegmentedWorm.OnDie`确认整体死亡来自头节遍历
  `TailSegments`并逐段`Health.DealDamage(999)`；管理器
  `RecalculateSegments`已有下一段`SetAsHead`续体逻辑。
- 新增`EnemySegmentedWormHeadSuccessionMechanic`，仅在精确父Manager根名、
  10段阵容和当前`IsHead()`同时满足时清空头节`TailSegments`。
- 当前头节仍走原生`UnitObject.OnDie`、死亡音效、岩浆区域和零延迟
  `RecalculateSegments`；尾节不再接收整体999连锁。
- 2026-11-17 19:48 Release构建成功，插件与patcher均`0 warnings / 0 errors`，
  Harmony显式目标304项通过。
- 安装插件SHA-256
  `9D3A057938C11D13D9D0FFB25D63FD6CD8D2A8CE869B746DBCB5DB7B39A5CDC9`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认补丁目标、头节门槛、父管理器验证、下一存活段查询和尾节清理均存在。
- 本轮没有启动游戏；等待策划实机测试。

## 2026-11-17 20:10 - 修复3B86.0首段死亡提前生成尸体

- 策划首轮实机确认33断头续体生效；问题1为首次杀死头节便生成尸体。
- Prefab核对确认`SpawnDeadBodyOnDeath`仅挂在首段，组件PathID
  `756001205057436432`，引用`DeadBodySliding` FileID`11`、PathID
  `-6513209514698290446`、`Speed=1700`。原生组件直接订阅首段Health，因此
  第一次头节死亡即触发尸体。
- 修正版在精确实例`SetupWorm`后获取并停用首段原死尸订阅，保存同一原生
  `DeadBodySliding`和速度；每次头节死亡统计其他存活段。
- 其他段仍存活时不生成尸体；其他存活段为0时，在最后死亡段位置以同一原生池
  `DeadBodySliding.Init`生成一次尸体。血战关闭或插件关闭时恢复首段原组件。
- 2026-11-17 20:10 Release构建成功，插件与patcher均`0 warnings / 0 errors`，
  Harmony显式目标305项通过。
- 安装插件SHA-256
  `648B32FD8139248EF7374DD6CBC2B7DC3C10A1D36B72DFBD09045CCBA1E5526C`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认`SetupWorm`/`OnDie`双补丁、首段尸体组件停用、存活段计数、
  `DeadBodySliding`池生成与初始化均存在。等待策划复测，本轮没有启动游戏。

## 2026-11-17 20:23 - 验收3B86.0并构建3B86.1残节冲刺加速

- 策划复测确认3B86.0断头续体、首段/中间段无尸体、最后段位置生成一具尸体和
  末段收口均符合要求，任务关闭。
- 新增3B86.1：反编译确认`HeadIdleState.OnEnter`读取
  `EnemySegmentedWorm.CurrentMoveFrequency`，累计达到阈值后进入原生预警和冲刺。
- 精确33当前头节统计`WormSegments`中Health仍存活的`N`段，把完整冲刺周期从
  10节100%线性缩短到1节50%。
- 实现先按原生`Children`规则预测本轮预警时长，再从目标周期反算
  `CurrentMoveFrequency`。目标完整周期从10至1节约为
  `1.80/1.70/1.60/1.50/1.40/1.30/1.20/1.10/1.00/0.90s`，逐节严格缩短。
- 专门处理`Children>=5`时预警从`0.8`跳回`1.0`的边界，避免7节到6节反向变慢。
- 只影响下一轮`HeadIdleState`读取值；不改预警、冲刺力、方向、伤害或体节生命。
- 2026-11-17 20:22 Release构建成功，插件与patcher均`0 warnings / 0 errors`，
  Harmony显式目标306项通过。
- 安装插件SHA-256
  `4C77321C9AE8BAF9DB9D73CD598F0FCF68AE96680B64F7F217775E2717675976`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认getter目标、精确头节验证、存活段计数、目标周期插值、预警预测和
  `ref __result`频率写回。
- 本轮没有启动游戏；等待策划逐节实机验证3B86.1节奏。

## 2026-11-17 20:40 - 验收3B86系列

- 策划完成3B86.1逐节实机测试，确认完整10节保持当前冲刺速度，存活体节减少时
  冲刺间隔逐级缩短，1节达到最快，原生预警和冲刺流程完整。
- 策划明确验收`3B86.0-3B86.1`整个系列，两个任务全部关闭。
- 3B86.1最终基线：完整冲刺周期10节100%、1节50%，中间线性递减；通过预测原生
  `Children`预警时长反算`CurrentMoveFrequency`。
- 本轮没有启动或操作游戏。

## 2026-11-17 21:05 - 构建3B87.0序号39点燃触碰与熄火射击

- 完成序号39身份链：Key`c2e9fae740ea549eb806725ffe6d3b5e` ->
  Prefab`Assets/Prefabs/Enemies/DLC/Enemy Lava Ignitor.prefab` ->
  根MonoScript PathID`-5080363283915145884` ->
  `EnemyLavaIgnitor / Assembly-CSharp`。
- 原生碰撞体组件`ColliderEvents` PathID`-2936765500738174991`；
  `OnEnable`先关闭，扑击落地时开启，扑击结束关闭。
- 新增精确39状态补丁：`SetOnFire`后开启伤害碰撞体，
  `SetExtinguised`后关闭；点燃且存活时拦截`ColliderEvents.SetActive(false)`。
- 新增每实例驱动：未点燃每`1.0s`选择最近玩家并发射1枚原生ArrowTurrets，
  速度3、无追踪/爆炸/随机角；点燃时重置并暂停计时。
- 2026-11-17 21:04 Release构建成功，插件与patcher均`0 warnings / 0 errors`，
  Harmony显式目标311项通过。
- 安装插件SHA-256
  `FC566DD2064DAF5E12DD2A69D99B84877DFEE81EFC0CB0F596EC9A57372B5BD1`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认五个Harmony目标及触碰/射击路径均存在。本轮没有启动游戏，等待策划
  实机验证点火触碰与熄火射击。

## 2026-11-17 21:52 - 修复3B87.0飞行期间触碰伤害

- 策划首轮实机确认熄火每1秒速度3射击，同时报告点燃触碰时有时无且飞行期间仍
  会受伤。
- 反编译`PounceOnTarget`确认起飞时关闭39的`circleCollider`，飞行结束落地后
  才重新开启；该字段可明确区分贴地与起飞/飞行。
- 修正触碰资格为`onFire && !isDying && HP>0 && circleCollider.enabled`。
- `ColliderEvents.SetActive`现同时拦截飞行中开启伤害体和贴地点燃时关闭伤害体；
  驱动在起飞后关闭伤害体，落地后恢复永久触碰。
- 2026-11-17 21:50修复版Release构建成功，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标311项通过。
- 安装插件SHA-256
  `F5B98820D067EDC2D9560D4FE539C3DB5EC7639E05D1D1801285C64FCE84059C`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认`circleCollider.enabled`贴地门槛、飞行停伤和落地恢复路径。等待
  策划复测，本轮没有启动游戏。

## 2026-11-17 22:00 - 诊断3B87.0地面触碰偶发无伤害

- 读取21:54-21:57实机日志：7次扑击均有
  `contact damage suspended for flight`、飞行中激活拦截和
  `contact damage resumed after landing`；贴地阶段无错误门槛拒绝。
- 日志此前没有原生`OnDamageTriggerEnter`记录，也无法区分回调未触发与玩家
  无敌/不可触碰导致伤害被吞。
- 新增精确39触碰回调前后诊断：记录collider、目标、Team、HP、invincible、
  untouchable、grounded、onFire、伤害体激活状态及HP实际差值。
- 2026-11-17 21:59诊断版Release构建成功，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标312项通过。
- 安装插件SHA-256
  `AFA3246577FF7033FDF9FC1F31C0E5DFA8A460E8386EB0266279578E3B4DD44F`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 等待策划按持续站立/离开步骤复测，本轮没有启动游戏。

## 2026-11-17 22:11 - 诊断39接触HP不变

- 最新日志5次玩家触碰均进入`OnDamageTriggerEnter`，伤害体激活、贴地点燃、
  玩家非无敌且不可触碰，但HP均保持`6.00`。
- 反编译确认原生调用非立即`Health.DealDamage`；玩家Dodging、CustomAnimation、
  GoToAndStopping或已有`damageEventQueue`等条件可阻止实际结算。
- 新增仅针对39攻击者的`Health.DealDamage` Postfix，记录返回值、玩家状态、
  immediate、HP和队列状态。
- 2026-11-17 22:11 Release构建成功，插件与patcher均`0 warnings / 0 errors`，
  Harmony显式目标313项通过。
- 安装插件SHA-256
  `82F1B311C9890DEAD7909EC2B5D8561F001784454B0E863A1BFFAA2E8C2A0BCD`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 等待一次有伤害/无伤害对照日志，本轮没有启动游戏。

## 2026-11-17 22:15 - 修复39触碰延迟承伤不落地

- 最新日志5次玩家触碰均进入原生回调，伤害体激活、贴地点燃、非无敌/不可触碰，
  但玩家HP始终`6.00->6.00`。
- 反编译确认原生接触调用`Health.DealDamage(... false)`，使用延迟伤害队列；
  回调结束时只产生队列事件，实际伤害可能被玩家状态或后续事件覆盖。
- 修复将精确39的玩家触碰改为原生`Health.DealDamage`立即结算：
  Damage1、AttackType Melee、AttackFlags0、`dealDamageImmediately=true`。
- 保留点燃、贴地、存活、无敌、不可触碰和玩家Dodging门槛；本轮日志hash
  `985CC2AE3BFEC10E21E7C72D04F13D9CA7C522E2DA4B6E65DF2572E4D5D728C0`。
- 2026-11-17 22:14修复版Release构建成功，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标313项通过。
- 安装插件SHA-256
  `20218DEE752139EC403A077BDD905279E666DF47DFCB3D92A2C9FEE74E423A41`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 等待策划复测触碰HP差值与飞行无伤害，本轮没有启动游戏。

## 2026-11-17 22:16 - 调整3B87.0为锁血受击判定

- 策划说明测试房使用锁血，HP不变不能作为未受击依据。
- 触碰结果日志增加`hitAccepted={DealDamage result}`与
  `hpDeltaRequired=false`；合法受击即使HP delta为0也算成功。
- 保持原生立即结算以及无敌、不可触碰、Dodging、贴地和飞行门槛。
- 2026-11-17 22:16 Release构建成功，插件与patcher均`0 warnings / 0 errors`，
  Harmony显式目标313项通过。
- 安装插件SHA-256
  `6CEC4C4A0CDC7BFA93C83C78F43DC7D40F1D4AB2D5DFAEA2A4B24F3E8A727441`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 等待策划按`hitAccepted`复测，本轮没有启动游戏。

## 2026-11-17 22:22 - 核验3B87.0最终锁血日志

- 22:20-22:21测试实例`-275602`共8次玩家进入39接触范围，6次
  `hitAccepted=True`；2次`False`时玩家`untouchable=True`，为连续受击后的
  原生无敌保护。
- 每次扑击日志均按飞行关闭伤害体、落地恢复运行，无飞行阶段玩家命中。
- 最终日志171行，SHA-256
  `5CA5DA8B358D522B08D2484FA0F4BCDCAC1AC6BDD443BE045FFB009234F219F0`。
- 日志满足当前任务标准；等待策划明确验收后关闭3B87.0，本轮没有启动游戏。
