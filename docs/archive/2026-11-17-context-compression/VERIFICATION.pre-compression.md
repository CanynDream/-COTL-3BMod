# 3BMod 验证记录

最后更新：2026-11-17 16:00（Asia/Shanghai）

本文件是当前构建、近期验收和风险索引。本次压缩前完整证据：
`docs/archive/2026-11-17-context-compression/VERIFICATION.pre-compression.md`。

## 状态定义

- **已通过/已验收**：策划确认实机结果或指定交付物验收。
- **部分通过**：只覆盖部分场景或存在已知子问题。
- **未验证**：现有证据不能确认。

## 3B85系列验收

- 2026-11-17 16:00策划明确验收3B85.0、3B85.1、3B85.2、3B85.3和3B85.4，
  五个任务全部关闭。
- 最终构建：2026-11-17 12:30 Release，插件/patcher `0 warnings / 0 errors`；
  Harmony显式目标303项。安装插件SHA-256：
  `66344F78DB11E58A07936DC602F518ED52274EFE5B1C964DC3CA5B3B68965E86`。

## 3B85.1碰撞路径性能优化（已验收关闭）

- 旧实现逐帧用`Physics2D.OverlapCircleNonAlloc`取得附近Collider，再经Harmony
  `Projectile.OnRayEnter2D` Prefix逐次过滤26血墙；上一轮日志累计63593次。
- 已删除该Harmony Prefix。每发3B85.1子弹现在增加独立0.3半径触发探针和运动学
  `Rigidbody2D`，设置`Projectile.IsProjectilesParent=true`跳过原逐帧查询。
- 探针通过`OnTriggerEnter2D/OnTriggerStay2D`调用
  `Projectile.OnRayEnter2D`处理其他碰撞；26血墙全部具体Collider与探针用
  `Physics2D.IgnoreCollision`实例级隔离，新墙生成时同步与活动子弹配对。
- 对象池禁用时恢复`IsProjectilesParent`并关闭探针；复用时重新Arm。关闭血战
  或插件时会解除所有活动探针。
- 同批同点生成的子弹探针之间也成对忽略，避免5个探针互相回调。
- 2026-11-17 12:30 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标303项通过。安装插件SHA-256：
  `66344F78DB11E58A07936DC602F518ED52274EFE5B1C964DC3CA5B3B68965E86`，
  与`obj/Release`逐字节一致。
- 安装DLL不再包含`IgnoreBloodWallerWallCollisionPatch`，并包含触发探针及
  `Rigidbody2D/CircleCollider2D`创建路径。
- 优化版实机（两次启动）共生成232面小型墙、1160发子弹，全部`fired=5`；
  中心、Prefab和玩家目标缺失均为0，探针碰撞调用失败为0。
- 旧逐子弹墙碰撞过滤记录在新路径中为0条；新日志改为254条墙Collider注册。
  3B85.1日志由旧测试的1282行/237635字符降至493行/104202字符，同时本轮墙数
  和弹数略高。
- 运行计数器`ignoredCollisionPairs`最终为18072，代表一次性
  `Physics2D.IgnoreCollision`配对构建次数，不再按物理帧重复；活动弹体峰值75，
  单次最多追踪43个墙体Collider。
- 相邻日志采样中，配对计数单次最大增量为150，说明峰值也是一次小批量
  `IgnoreCollision`建链，而不是逐帧持续碰撞处理。
- 日志未记录帧时间或Profiler数据，不能量化毫秒收益；但从逐帧63593次脚本
  碰撞路径降为18072次一次性配对，主要脚本回调热点已消除。
- 实机日志：
  `3b85.0` 260行、`3b85.1` 493行、`3b85.2` 67行；均无异常或探针失败。
- 优化版日志SHA-256：`3b85.0` =
  `2E775E8275AD6AB79CD5CF123388F69DD83089A616AD6DD80F21AF1C453AEB6E`；
  `3b85.1` =
  `0D576AC42CF24EAC721AE51A9CB1C81834168C283DD0EAFC61599CC883398B6A`；
  `3b85.2` =
  `1C99C3EF99755C2BD8C8608C0BB1DCC5698E60CA23921C594DB6436D4DBF51AD`。

## 3B85.1-4旧碰撞路径联合实机与日志审查（仅旧构建）

- 策划于2026-11-17实机反馈：体感无问题。
- `3b85.0-runtime.log`本轮记录271面墙：216面小型`Blood Wall`、55面
  `Big Blood Wall`；全部271个血池`poolSpawned=True`，无异常、拒绝或加载失败。
- 本轮只有2次敌人与小型环形墙重叠，均记录
  `ring wall ignored enemy health damage`；`damagedEnemies=0`。其他墙型未遇到敌人，
  因此本轮的25%伤害分支没有被实机覆盖。
- `3b85.1-runtime.log`记录216面小型墙全部`fired=5`，共1080发；中心缺失、
  Prefab未就绪和玩家缺失均为0。1059个不同子弹记录了至少一次血墙碰撞忽略，
  共忽略63593次墙Collider命中。
- 对216条发射记录反算“墙位 -> 中心 -> -30°”：全部与记录角度一致，最大差异
  0.205°（游戏使用近似π值造成的浮点误差），没有方向错误。
- `3b85.2-runtime.log`记录15轮环形墙、13次“环形墙后改大型墙”抑制、
  13次大型追踪墙、6次近身墙和0次直线墙；攻击序列中连续`CreateWall`次数为0。
- 其中2次环形墙后的下一时间点先进入近身墙，而不是大型追踪墙；当前实现只保证
  环形墙不连续，不保证严格“环形墙后立即大型墙”。
- 14次环轮清理共逐面销毁191面上一轮墙体，与各轮`previousWalls`累计一致；
  无原生`DestroyWall`失败。
- 日志SHA-256：
  `3b85.0` =
  `5961E237B1F1AFF6BAEBFD0FBDEC98EA8BF06F99686AC8BB2C65121EA21A0EDA`；
  `3b85.1` =
  `4338F2BA3037A28B95D90F759668F36DA91E299FCE63FC8CCBF7DA69A014FFDD`；
  `3b85.2` =
  `105DA1F54F2C68907D8F35DC22FC7E09B3CD64DBA03ACBF6A8E567E07AAF352A`。
- 无阻断性功能风险。非阻断风险见下方各任务。

## 3B85.4序号26禁止连续环形墙（已验收关闭）

- 26身份链与前序任务一致：`EnemyBloodWaller / Assembly-CSharp`。
- 原生`get_ShouldCreateWall`只控制`CreateWall`与`CreateBigWall`二选一。
  新增精确`OnStateChange` Postfix，只在
  `CreateWall`/`CreateBigWall`/`CreateWallLine`/`CreateCloseRangeWall`
  实际进入时记录每实例最后攻击类型。
- 若最后攻击类型为`CreateWall`，下一次`get_ShouldCreateWall`返回`false`，
  原生选择`CreateBigWall`，并记录`consecutive ring suppressed`。
- 大型、近身或直线墙后重新允许普通环形墙；首次外围攻击也不受该连续限制。
- 只有实际再次开始普通环形墙时才执行3B85.2的旧环清理和中心刷新；选择大型
  追踪墙时保留上一轮环形墙。
- 2026-11-17 12:01 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标304项通过。安装插件SHA-256：
  `A97A2781F09C2650F593DE19589CE1CDE227616FDF825A131D6F8582CB02CA53`，
  与`obj/Release`逐字节一致。
- 安装DLL的Cecil检查确认Patch目标包含
  `EnemyBloodWaller.get_ShouldCreateWall`、`EnemyBloodWaller.OnStateChange`
  和`EnemyBloodWaller.OnDisable`；实机日志验证连续`CreateWall`为0。

## 3B85.3序号26环形墙不伤害敌人（已验收关闭）

- 沿用26 `EnemyBloodWaller / Assembly-CSharp`身份链和
  `EnemyBloodWaller.InitWall` Postfix。
- 当前墙位生命处理先识别敌对生命；普通16面小型`Blood Wall`在
  `IsSmallRingWall`分支直接跳过`DamageEnemyAtWall`，不再造成
  `totalHP × 0.25`伤害。
- 该跳过适用于所有被识别为敌人的`Health`，包括26本体、
  `Team2`、`DangerousAnimals`、`KillAll`和带`UnitObject`的目标。
- 大型追踪墙、近身七墙和直线墙仍保留3B85.0的25%最大生命伤害；玩家、友方、
  可摧毁场景障碍和墙体自身碰撞规则不变。
- 本轮实机只覆盖同阵营26与小型环形墙的生成伤害跳过；小型环形墙原生
  `Damage Collider`仍按阵营规则运行，本轮未覆盖不同阵营敌人接触该0.2秒伤害窗。
- 新增`ring wall ignored enemy health damage`追踪及
  `ringWallEnemyDamageSuppressed`汇总。
- 2026-11-17 00:57 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标303项通过。安装插件SHA-256：
  `01F6515CF01AD9A61636C3FC6633E8F706D849B802786F121F4300B3D6F8941A`，
  与`obj/Release`逐字节一致。
- 安装DLL的IL确认`TryHandleObstacle`先调用`IsEnemyHealth`，再进入
  `IsSmallRingWall`跳过分支；非环形墙仍调用`DamageEnemyAtWall`。
- 实机日志有2次环形墙内敌人命中检测，均成功跳过伤害。

## 3B85.2序号26环形墙轮换不受数量上限（已验收关闭）

- 沿用26身份链：Key`bef2ed6ec61c40f45b7dd06f1d2274ea`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Blood Waller.prefab`，精确类
  `EnemyBloodWaller / Assembly-CSharp`。
- 原生`get_ShouldCreateWall`返回`currentWalls.Count < maxCurrentWalls`；
  Prefab值为`wallsAmount=16`、`maxCurrentWalls=6`。第一轮环形墙存活后原生
  条件必然为假，`KeepDistanceState`会转向`CreateBigWall`。
- 新增`EnemyBloodWallerRingCycleMechanic`：精确26在血战时，数量门槛Postfix
  允许环形墙，并在同一时点记录原生最近目标位置作为本轮环形中心。
- 同一26每次进入新环时，逐面调用原生`DestroyWall(GameObject)`清理上一轮
  成功生成的`Blood Wall`；不处理`Big Blood Wall`、近身墙、直线墙、血池、
  子弹或其他26实例。
- 实际通过可行走区域检查的小型墙在`InitWall`流程中登记为本轮墙；26禁用时
  删除该实例轮次状态。
- 原生该分支受3B85.4控制为环形墙与大型追踪墙交替；近身墙和直线墙路径不变。
- 2026-11-17 00:49 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标303项通过。安装插件SHA-256：
  `AA8F1B9E1AD6412DB9462B6465AAADC42C04573769255B9767C8699E484E9975`，
  与`obj/Release`逐字节一致。
- 安装DLL的Cecil检查确认Patch目标精确为
  `EnemyBloodWaller.get_ShouldCreateWall`与`EnemyBloodWaller.OnDisable`。
- 运行追踪写入`ModDev/.test-captures/3b85.2-runtime.log`；实机验证15轮环形墙与
  14次清理，无连续环形墙。

## 3B85.1序号26环形墙中心偏移五档速度子弹（已验收关闭）

- 沿用26身份链：Key`bef2ed6ec61c40f45b7dd06f1d2274ea`，精确
  `EnemyBloodWaller / Assembly-CSharp`，统一墙体入口
  `InitWall(GameObject, MMVibrate.HapticTypes)`。
- 子弹身份：Key`d45b7d0f68051dc44b5e3b0311ae4004`，Prefab
  `Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab`；当前Bundle
  `677d8aec94040e2cc7ceebcbf5f3d803.bundle`，根对象PathID
  `506858737844630213`，MonoScript PathID`6571680699654140539`，精确
  `Projectile / Assembly-CSharp`。
- 只识别实际名称以`Blood Wall`开头的小型环形墙；`Big Blood Wall`及其他墙体
  不发弹。
- 每面小型环形墙在自身最终世界坐标同帧生成5发子弹，方向为墙位指向本轮环形
  中心再偏移`-30°`；速度依次为`2/3/5/7/10`，`SpeedMultiplier=1`，无随机项。
- 子弹阵营和Owner来自26；`target`字段不参与方向或追踪。保留原`Projectile`
  伤害、碰撞、寿命和视觉。
- `ArrowTurrets`异步加载后预热80发对象池；每轮理论生成80发。
- 最新实机日志已记录两轮各16面墙、每面5发，共`80+80`发生成；问题不是漏发。
- Prefab静态复核：`ArrowTurrets`根对象为Layer 24 `VFX`；小型
  `Blood Wall`的`Trap SmashableBlock` BoxCollider2D为Layer 8 `Obstacles`，
  `Big Blood Wall`同样使用Layer 8主体碰撞体。`globalgamemanagers`的
  Physics2D矩阵中Layer 24对Layer 8的位为开启。
- 原生`Projectile.OnRayEnter2D`只在碰撞体为`Obstacles`或`Island`层时执行
  `DestroyOnWallHit`销毁；`ArrowTurrets`默认该值为`true`。子弹与墙在相同位置
  生成且检测半径0.3，墙主体Collider覆盖该点，因此会当帧进入墙体销毁分支。
- 修复仅为本任务生成的`Projectile`添加对象池安全的来源标记；Harmony只在
  `Projectile.OnRayEnter2D`收到`Blood Wall`/`Big Blood Wall`祖先碰撞体时跳过
  本次墙体判定。插件/血战关闭、普通子弹、其他障碍、房间地形和共享Prefab不变。
- 旧过滤版曾记录`ring bullet ignored blood wall collision`并汇总
  `ignoredWallContacts`、`ignoredBullets`；性能优化版已移除该路径。
- 2026-11-17 00:22 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标301项通过。安装插件SHA-256：
  `6CF46CD58049753F6651C68539B9A59DB1A70A21296B7A2BBD25781D394C17E7`，
  与`obj/Release`逐字节一致；patcher SHA-256仍为
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 旧过滤版的Cecil检查曾确认HarmonyPatch目标为`Projectile.OnRayEnter2D`；
  性能优化版已删除该Prefix，保留并扩展`EnemyBloodWallerRingBulletMarker`
  作为独立触发探针。
- 按策划优化要求完成第二轮参数调整：方向`-45° -> -30°`，速度
  `2/3/5/8/12 -> 2/3/5/7/10`。
- 2026-11-17 00:31 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标301项通过。安装插件SHA-256：
  `4B4E8E9563A7E56DBDB2BA35D446626F2184E1845188EF5D40F59DC9F2E1E8FC`，
  与`obj/Release`逐字节一致。
- 安装DLL的Cecil检查确认`DirectionOffsetDegrees=-30`，编译后的五档静态数组
  数据为`2/3/5/7/10`；血墙碰撞Prefix和专用子弹标记仍在。
- 按策划要求，方向来源由实时玩家位置改为`3B85.2`记录的本轮环形中心；中心在
  该轮开始后固定，不随玩家移动变化。
- 安装DLL的IL确认`TryFireForWall`调用`TryGetRingCenter`，中心点作为
  `Utils.GetAngle`的方向终点；玩家位置不再参与角度计算。
- 2026-11-17 00:49 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标303项通过。安装插件SHA-256：
  `AA8F1B9E1AD6412DB9462B6465AAADC42C04573769255B9767C8699E484E9975`，
  与`obj/Release`逐字节一致。
- 2026-11-17 00:05 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标300项通过。安装插件SHA-256：
  `DEDDDC255F2A4977E6304140F3CC615C3CC3BBBEE9FA85D53CF4988B2EE9A302`，
  与`obj/Release`逐字节一致；patcher SHA-256仍为
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认`ArrowTurrets.prefab`、`ObjectPool.Spawn`、
  `Projectile.SetOwner/SetTarget`和`Utils.GetAngle`进入安装DLL。
- 运行追踪写入`ModDev/.test-captures/3b85.1-runtime.log`。
- 环形中心弹道、墙碰撞、每面5发、同点、五档速度以及80发性能均待策划复测。

## 3B85.0序号26血墙同步生成血池（已验收关闭）

- 身份：26 `Enemy Blood Waller`，Addressable Key
  `bef2ed6ec61c40f45b7dd06f1d2274ea`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Blood Waller.prefab`。
- 当前Catalog provider dependency为
  `00b3cd7d3aedd873c83089674a439228.bundle`。当前内容中两份同名Prefab副本：
  `4861d1d2075295359d14b2b92801983d.bundle`根对象PathID
  `4408720786887235929`；`789e1f3987f1f731bcbe29f86c6e2483.bundle`根对象
  PathID`2760389080313419951`。两份根行为组件均引用`m_Script.m_FileID=1`、
  PathID`-7798933327792685247`。
- MonoScript bundle为`3fcca9a4bda8ced84b8818f970eef896.bundle`；对应对象
  `m_ClassName=EnemyBloodWaller`、空命名空间、`m_AssemblyName=Assembly-CSharp`。
- 当前Prefab四类血墙最终均调用
  `EnemyBloodWaller.InitWall(GameObject, MMVibrate.HapticTypes)`：普通环形墙、
  `bigBloodWall`大型追踪墙、`closeRangeWall`近身七墙和`directionalWall`直线墙。
- 新增精确`EnemyBloodWaller.InitWall` Postfix，只在精确26实例初始化成功后，
  以墙对象最终世界坐标调用共享27血池生成入口。
- 共享入口新增对象池生成后的世界坐标回写，避免测试房父节点发生坐标叠加。
  27既有回旋镖血池同步复用该入口，不改其0.20秒/0.40格的取样规则。
- 血池继续复用`TrapPoison`碰撞与毒伤、`Goop Blood`视觉、`4s`寿命和`1.10`
  缩放；血墙的生成、伤害、寿命与音效不变。
- 2026-11-16 23:19 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标298项通过。安装插件SHA-256：
  `B46B94B9EE285A3FDA1E17767A1D1FA8F0821F3C77786F583204D47827759678`，
  与`obj/Release`逐字节一致；patcher SHA-256仍为
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认新增模块调用
  `SpawnSharedBloodPool(Vector3, Transform, string)`；游戏程序集精确存在
  `EnemyBloodWaller.InitWall(GameObject, MMVibrate/HapticTypes)`。
- 运行追踪写入`ModDev/.test-captures/3b85.0-runtime.log`。
- 2026-11-16实机问题1：26小型环形墙在15个批次中分别只生成
  `2/4/3/5/2/5/2/4/3/2/5/4/4/4/2`面，而不是Prefab配置的16面。
- 已生成墙与血池数量一致；问题不是血池占用墙位。`Trap Poison`为Layer 11，
  血墙根为Layer 21、`Trap SmashableBlock`主体碰撞体为Layer 8，而原生
  `wallBlockCreationLayermask`为Layer 9(`m_Bits=512`)；血池不在该墙位检测层。
- 原生`CreateWallState`对16个环形候选点逐点执行`CheckWallObstacles`和
  `BiomeGenerator.PointWithinIsland`，失败点直接跳过；缺失发生在`InitWall`
  之前，因此本任务Postfix不会造成墙体被删。
- 另发现1面`(5.50,2.50)`的Big Blood Wall因共享血池入口执行岛内检查而
  `poolSpawned=false`，需按“既有墙位置生成池”修正。
- 问题日志保存为`3b85.0-runtime.problem1.log`，SHA-256
  `34716597537B84B8B9D4119350FA9327B0C9B17834B623C9D18B3E54CD8717BA`；
  共享池日志`3b71.1-runtime.3b85-problem1.log`，SHA-256
  `48611803ACBEA087B5C131E8D309AD66586B9853EE05E5AAB4AF08761CF9B2FF`。
- 修复版按策划新规则改为：26候选墙位跳过原生障碍拒绝，只保留玩家可行走区域
  判定；墙体生成后查询墙位Layer 9障碍，可破坏障碍用原生死亡路径摧毁，
  不可破坏障碍保留但不再阻止墙。
- 只有墙位在玩家可行走区域外时才抑制墙体：取消缩放动画、缩为零并禁用碰撞，
  不生成血池。
- 26墙池调用共享入口时关闭重复的岛内检查，确保“有墙必有池”；27轨迹池仍保留
  原有岛内检查。
- 2026-11-16 23:39 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标300项通过。安装插件SHA-256：
  `2D63FEBE9B8841DC54C107DF55FDCE461BDF04AEE0EB9757A0241E9A3582E19E`，
  与`obj/Release`逐字节一致；patcher SHA-256仍为
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 实机问题2：上一版把墙位上的敌人也当作可破坏障碍执行`ForceKill`。修复版
  在障碍分支前识别`Team2`、`DangerousAnimals`和`KillAll`敌对生命。历史版本
  曾改为使用`totalHP × 0.5`，后续下调至25%；当前小型环形墙由3B85.3跳过，
  其他墙型维持25%。
- 场景障碍仍按原规则处理：有`Health`的可破坏物使用`ForceKill`直接摧毁；
  `BreakableObject/BreakableDoor`调用原生破坏流程。玩家和友方不进入敌人伤害
  或障碍摧毁分支。
- 2026-11-16 23:59 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标300项通过。安装插件SHA-256：
  `A53FF6EC4A194AB9426EE222F93246BF98B4F6E9326BE945560FC4398569DE8F`，
  与`obj/Release`逐字节一致。
- 历史问题3：相邻两面环形墙在6毫秒内各命中26本体一次，`40+40`将26从
  `72.08 HP`打到0。日志中26行为组件ID`-456332`、Health组件ID`-456336`属于
  同一GameObject。
- 历史版本曾回退26专属白名单，对敌对生命统一使用`totalHP × 0.25`。3B85.3
  当前已将普通小型环形墙从该伤害中移除；其他三类墙仍维持25%。当前血墙自身及子碰撞体
  仍排除，玩家和友方仍受保护。
- 2026-11-16 23:59 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标300项通过。安装插件SHA-256：
  `A53FF6EC4A194AB9426EE222F93246BF98B4F6E9326BE945560FC4398569DE8F`，
  与`obj/Release`逐字节一致。
- 已实机验证环形墙内26不伤敌；其他墙型25%伤害、场景障碍摧毁和区域外抑制
  尚未在本轮遇到对应对象。
- 完整16环仍受玩家可行走区域限制，本轮多轮出现13/10/14/11面；可破坏障碍和
  不可破坏障碍的墙体处理尚未在本轮实际触发，
  以及墙位离开可行走区域时墙池均不生成。

## 3B84.1序号43影怪玩家命中换位与瞬移CD重算（已验收关闭）

- 沿用3B84.0身份链：43 `Enemy Oogler`，根行为组件
  PathID`4055021360963750717`，MonoScript
  `3288035945092483120 -> EnemyOogler / Assembly-CSharp`。
- 原生`SpawnClones`把影怪`cloneParentHealth`设为生成它的43 Health，并设置
  `IsClone=true`。
- 新增精确`Health.DealDamage` Prefix；只有玩家武器命中精确43影怪时才触发概率，
  靠近2单位不再独立触发换位。
- 成功时在伤害写入前返回false取消本次伤害，避免0.01生命的影怪被玩家攻击直接
  杀死；概率失败时保留原生伤害和死亡。
- 早期修订曾在43瞬移时冻结影怪并延迟换位，后续已改为命中瞬间中断瞬移。
- 成功后交换43与影怪世界坐标，清零双方刚体速度，清除43旧路径并在新位置恢复
  原生寻路。
- 换位成功时从当刻把43下一次瞬移重算到`4.3s`后；最终版会直接中断已开始的
  当前瞬移。
- 2026-11-16 22:17 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标296项通过。
- 成品IL确认`Health.DealDamage`精确目标、玩家攻击来源筛选、`cloneParentHealth`、
  `Random.value`、CD重算、伤害取消和世界位置写入。
- 安装插件SHA-256：
  `14249025BCCF5645D0B6E8441C8AEBF5EBD7F1DD2931A2CA13FDA9EB82C59DBF`；
  安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
  两个安装产物均与各自`obj/Release`逐字节一致。
- 运行追踪写入`ModDev/.test-captures/3b84.1-runtime.log`。
- 历史100%概率诊断版：2026-11-16 20:26 Release，
  `SwapChance=1.0`，插件和patcher均`0 warnings / 0 errors`。
- 100%诊断版安装插件SHA-256：
  `DA7FFD18A8F3A91457FFAEF97CF167BED5E0764E0D9497FD4D2D71C3B2A0A2D6`。
  该历史版本只用于判断命中换位是否稳定执行；最终测试概率后改为50%。
- 首版续战优化错误地重启影怪原生`CloneAttack`，导致同一影怪攻击生命周期反复
  归零并成为持续存在的新实体；问题日志保存为
  `3b84.1-runtime.problem4.log`，SHA-256
  `F599C063BAD14A233623DEDFA3C479BF329996D69ABCB44346308A4706B47EE4`。
- 修正版换位只改影怪位置，保留原`CloneAttack`进度、淡出和对象池回收；43仍立即
  执行一次原生`FightPlayer`近战。
- 保留旧攻击进度的版本仍会让影怪按换位前计时立即消失；复测日志保存为
  `3b84.1-runtime.problem5.log`，SHA-256
  `DCFBBF45793239F3F0A31484AE7853312B6ACE15C2753C0CADD25312E8D1E5AC`。
- 最终修订为每只影怪最多换位一次：成功后丢弃旧`CloneAttack`进度并只重启一次
  新攻击周期，`HasSwapped`阻止后续再次换位续命。
- 实机出现43强制近战后站立。日志保存为`3b84.1-runtime.problem6.log`，SHA-256
  `930B318EC968D56C3A077CC61237C6B188FACDAD8246E1B902CFDBEC1ED387D2`。
  强制近战均有完成记录，但强制近战原先与43原生协程共用同一容器，缺少独立、
  确定性的移动恢复。
- 修正版把强制近战移到`EnemyOoglerForcedMeleeRunner`；攻击结束后显式停止残留
  协程、恢复寻路/分离/受力/Idle，并只启动一条原生`WaitForTarget`。
- 实际问题根因：43影怪原生生命为0.01，玩家攻击先进入`Health.DealDamage`并致死，
  旧的靠近2单位判定没有机会执行。问题日志保存为
  `3b84.1-runtime.problem7.log`，SHA-256
  `930B318EC968D56C3A077CC61237C6B188FACDAD8246E1B902CFDBEC1ED387D2`。
- 后续修订新增精确`Health.DealDamage` Prefix：玩家攻击命中43影怪瞬间执行概率，
  成功时取消该次伤害并换位。
- 成功换位设置0.2秒伤害宽限，防止同一次攻击的后续命中立即杀死影怪；宽限结束
  后后续攻击按原生规则结算。
- 早期版本曾在延后换位时检查影怪攻击状态；最终版取消延后后不再依赖该门槛。
- 强制近战期间新增精确`EnemyOogler.OnHitEarly`拒绝门槛，防止玩家招架通过
  `StopAllCoroutines`打断；伤害和死亡结算仍保留。
- 2026-11-16 22:17 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标296项通过。安装插件SHA-256：
  `14249025BCCF5645D0B6E8441C8AEBF5EBD7F1DD2931A2CA13FDA9EB82C59DBF`。
- 问题8反馈攻击动画中受击会卡住，换位后影怪位置与43不符。日志保存为
  `3b84.1-runtime.problem8.log`，SHA-256
  `805BE3D56AD3A0196BDB738E80E4BF7274F057447AEC082AB254262533FC7575`。
- 22:24日志显示43瞬移延迟为0.45-0.73秒；旧实现在该窗口执行
  `StopAllCoroutines`冻结影怪。日志没有交换前坐标和延迟采样，无法区分坐标
  未交换与影怪启动追击后产生的观察位置差。
- 修复版在重启攻击前清除Spine轨道并切回原生待机姿势，下一帧才启动一次
  原生`CloneAttack`，避免旧`attack-impact`姿势残留。
- 43瞬移等待期间不再冻结影怪；影怪以原生待机动作向玩家移动，保持至少1单位
  且不启动攻击，43瞬移完成后才换位并进入新攻击周期。
- 交换时同时写入Transform和Rigidbody2D坐标、清零速度及角速度，并调用
  `Physics2D.SyncTransforms()`。新增交换前后和交换后0帧/0.1/0.5/1秒坐标、
  动画、状态及碰撞器采样；新增精确`EnemyOogler.CloneAttack`前置目标记录
  影怪原始幻影颜色。
- 2026-11-16 22:34 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标297项通过。安装插件SHA-256：
  `90B70BF07070BAD1C72640E23B9B0D2467C45FCE723570C793E23966EB6BC597`，
  与`obj/Release`逐字节一致；patcher SHA-256仍为
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认`AnimationState.ClearTrack/SetAnimation`、
  `Physics2D.SyncTransforms`、`Rigidbody2D.position/velocity/angularVelocity`、
  原始幻影颜色捕获、待机移动及交换采样均进入安装DLL。
- 问题9反馈“玩家攻击到影怪瞬间没有与43交换位置”。日志保存为
  `3b84.1-runtime.problem9.log`，SHA-256
  `7822E489B6411D317CEC760C6923DF80D58586DB7FBE8CD76876A6E7BB898CFA`。
- 问题9日志中6次交换坐标误差均为0，但6次命中时43都在瞬移，旧逻辑把换位延迟
  到瞬移完成后；命中至换位分别耗时457、639、457、596、735、521毫秒。
  根因是主动延迟，不是位置交换失败。
- 修复版删除延迟换位队列；命中瞬间停止43当前瞬移与瞬移驱动循环，恢复无敌、
  受力、寻路、待机动画和状态，随后在同一命中回调内交换坐标并重算4.3秒CD。
- 2026-11-16 22:47 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标297项通过。安装插件SHA-256：
  `912B2D1CAF5FB4C64CC6A77F90A5DFD205C0FEBF404F5326F1AABBFAF5DDDC11`，
  与`obj/Release`逐字节一致；patcher SHA-256仍为
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认交换路径调用精确`TryPrepareOriginForShadowSwap`，其中包含
  `StopDriving/BeginDriving`和原位置同步；旧延迟、冻结和Pending路径已从成品删除。
- 100%诊断版最新日志审计：9次命中到换位耗时13-22毫秒；9次均在43瞬移开始后
  立即中断，下一次瞬移均从换位时刻重算4.3秒。9个影怪实例互不重复，全部
  `SwapCount=1`且全部进入`OnDisable`；未发现插件异常、重复换位或未回收实体。
- 隐藏风险：9次强制近战有2次仅持续14-15毫秒，因43与玩家距离超过原生
  `AttackWithinRange`而直接退出；其余7次持续1.50-1.70秒。当前保留原生攻击
  距离，不自行扩展。
- 被中断瞬移不会执行原生“瞬移完毕”召唤；当前视为瞬移未完成，需策划确认。
- 100%审计日志保存为`3b84.1-runtime.pre50-100.log`和
  `3b84.0-runtime.pre50-100.log`，SHA-256分别为
  `C134EE6780C774BE46098F4592B1A58B3EB32E7261EFF63D54E428FF33C2FDEC`、
  `0B529F52EEEF70168BADCB0DDC2DAD34303A87F1361D0447B56479E19A4BAC38`。
- 2026-11-16 22:59 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标297项通过。`SwapChance=0.5`，安装插件SHA-256：
  `C61BDCC412126DAF9D5F3D77037C596EE0482B45433A87A4E44E6E04E0384F3D`，
  与`obj/Release`逐字节一致；patcher SHA-256仍为
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认`Initialize`和`OnShadowDamage`均使用`ldc.r4 0.5`。
- 2026-11-16 23:08策划确认50%最终版本验收通过，3B84.0/3B84.1关闭。
- 最终50%日志共21次命中判定、9次成功换位、12次失败；成功项均保持
  `SwapCount=1`并重新写入43下一次瞬移CD。最终日志保存为
  `3b84.1-runtime.accepted-50.log`，SHA-256
  `56E3FD2A5CBCE476E4737D06B8ABDDB408CA72E68D6FF78476E8029DB9DC6EF3`；
  配套运行日志`3b84.0-runtime.accepted-50.log`，SHA-256
  `08FBE22443266D6B853A67E50DFD04EC6AF55DE24F20C651E65E75C5315B5EDF`。

## 3B84.0序号43固定瞬移、前后召唤与影怪无热诚（已验收关闭）

- 身份：43 `Enemy Oogler`，Key`2bf6e30ea79dc5c41bb77fac3a61d55f`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Oogler.prefab`。
- Canonical Prefab位于`798d719e2c270f152dc6053d7e48fb9b.bundle`；根对象
  `Enemy Oogler`，Transform PathID`-7006369460811057241`，根行为组件
  PathID`4055021360963750717`。
- 根`m_Script`为`m_FileID=1`、PathID`3288035945092483120`；MonoScript bundle
  `3fcca9a4bda8ced84b8818f970eef896.bundle`精确解析为
  `EnemyOogler / Assembly-CSharp`。
- 原生状态机周期由`WaitForTarget -> KeepDistanceFromPlayer`控制；
  `CanSpawnClones`决定自主召唤，`FightPlayer`负责近战接管，
  `CastTeleportMechanicRoutine`在受击时启动并在末尾自动再调用一次
  `SpawnClones`。
- 新增驱动器在血战中对原版43关闭`CanSpawnClones`并临时设
  `DefensiveAttack=false`；保留原生寻路、动画和影怪生成参数。
- 相邻瞬移开始时间固定为`4.3s`；驱动器在到期前按原生`BellCastTime`启动一次
  `SpawnClones`，到期后调用原生瞬移，瞬移末尾沿用原生第二次`SpawnClones`。
- `OnHit`前置临时置`QueuedTeleport=true`，使原生受击分支跳过立即瞬移；后置再
  清零。因此不改写固定周期，也不启动受击瞬移协程、动画或音效。
- 原版43 Prefab根`DropLootOnDeath` PathID`2269919831647529003`，
  `LootToDrop=30`即`BLACK_SOUL`。43影怪死亡时该值被替换为`NONE`；
  影怪受击路径的`Health.HandleFervourOnHit`也返回拒绝。
- 影怪原有移动、近战、消失、对象池回收和其他非热诚额外掉落保持不变。
- 2026-11-16 18:22 问题1修复版Release构建：插件和patcher均
  `0 warnings / 0 errors`；
  Harmony显式目标294项通过。
- 成品IL确认6个精确目标：`EnemyOogler.OnEnable/OnDisable/OnHit/CanSpawnClones`、
  `DropLootOnDeath.Play`、`Health.HandleFervourOnHit`；包含原生
  `SpawnClones`、`CastTeleportMechanicRoutine`、`GetDistantRandomPoint`、
  `WaitForTarget`、私有状态字段和黑魂枚举引用。
- 安装插件SHA-256：
  `51502C25F6FC19DDD4A79A3F39740CD283D06F70E69AE3EFD8DA635D9007BF5F`；
  安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
  两个安装产物均与各自`obj/Release`逐字节一致。
- 运行追踪写入`ModDev/.test-captures/3b84.0-runtime.log`。
- 策划首轮实机问题1：43仅近战，不召唤、不瞬移。日志
  `3b84.0-runtime.problem1.log`（SHA-256
  `3B54E6967324F51556190BB5B7FB40D90D376F533251D2900ADCACB6F3EFCFC0`）
  证明插件已加载、精确43 `OnEnable`和`CanSpawnClones`补丁已进入，但没有驱动器
  调度、前召唤或瞬移事件。
- 根因是启动门槛在创建帧要求`Health.HP > 0`，未就绪时驱动器直接退出，且没有
  后续重试等待。修复版改为实例存在即启动，逐帧等待HP/实例/血战/房间/目标就绪。
- 问题1修复版复测已成功启动主流程：日志出现`first teleport scheduled`、
  `driver runtime ready`、四次瞬移和影怪热诚抑制事件。
- 策划第二轮反馈问题2：“两次瞬移期间额外召唤影怪”。完整日志保存为
  `3b84.0-runtime.problem2.log`，SHA-256
  `F9EEFE3D1F792DB46F3889A9492AEDFB2620BC9DEB9295D138B7D00EDB0EE7CC`。
- 按实际生成影怪事件统计，瞬移1→2为2只、2→3为2只、3→4为2只；每段都是
  瞬移后的1只加下一轮瞬移前的1只，日志中不存在第3次生成。当前证据不支持
  “额外调用`SpawnClones`”假设；策划随后确认上一轮判断失误并撤回问题2。
- 4.3秒周期和前后各一次的结构已由日志时间线支持；策划已撤回问题2。
- 2026-11-16 23:08策划确认最终50%集成版验收通过；3B84.0随3B84.1一并关闭。
  影怪无热诚已有事件日志，最终验收仍未关闭。
- 原生Prefab`timeBetweenAttacks=(2,3)`，不考虑距离/受击瞬移时平均间隔`2.5s`，
  即`0.400只/s`、`24只/分钟`；强化版每`4.3s`释放2只，即`0.465只/s`、
  `27.9只/分钟`，标称长期平均提高约`16.3%`。
- 本次实测从首只`19:36:07.676`到第7只`19:36:21.028`共`13.352s`，6个召唤
  间隔平均`2.225s`，约`0.449只/s`、`27.0只/分钟`。
- 主流程复测已通过；最终玩法验收仍待策划明确确认。

## 3B30全量强化方案表补至3B83.0（待策划确认）

- 目标文件：`ModDev/3B30_全小怪图鉴_全量强化方案.xlsx`。
- 按既有C/D分列规则补入20只已验收怪物：10、27、28、34、36、37、40、41、47、51、
  54、55、56、57、63、64、65、69、70、71。
- 新增说明均以`【已实现】3Bxx.x`开头，并沿用绿色完成标记`#D9F2DF`；未实现方案未改写。
- `数据说明!B34:C34`更新为`2026-11-15`和“已按3B40.2至3B83.0的当前验收结果补齐”。
- 重新导入后工作簿仍为2个工作表，主表A1:W117、111个记录；公式错误扫描0。
- 95个媒体文件内容、111个图片锚点、26个D列合并范围与更新前源表一致。
- 更新后SHA-256：
  `87A1FB4A48A3A36378D5113222EA7D9B5C796EE146FA40235873975DE5533FEF`。
- 未启动游戏；本次仅编辑策划文档。

## 3B83.0序号34低血量回钻地与原生Dormant勾引（已验收关闭）

- 身份：34 `Enemy Hole`，Key`9493243422a7b497aaa13d13d4744449`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Hole.prefab`。
- Canonical Prefab位于`c6b33e91dc362ec85a9d8300e715a0f6.bundle`；根对象
  PathID`5509323385329163965`，根行为组件PathID`-5865777469058256039`，
  根`m_Script`PathID`-7691534919209653372`。
- `globalgamemanagers.assets` MonoScript PathID`1945`精确为
  `EnemyHole / Assembly-CSharp`。
- 精确34 Prefab原生休眠字段为`health.Dormant=1`、`health.invincible=0`，
  Trap激活、Spine关闭、DamageCollider关闭；`snapColliderEvents`位于根对象并对应
  根`CircleCollider2D`。
- 原生Snap进入`onSnapColliderTriggerEnter -> AttackPlayer`，随后
  `TriggerSurpriseAttack`通过Trap `trigger-attack`出地；`AttackRoutine`为普通
  攻击循环，私有`attackRoutineRef`和`moveTween`保存当前攻击/位移。
- 首轮日志证明旧版Trap反放确实执行0.33秒，但Spine在播放前已经隐藏，因此玩家
  看不到身体回钻。第二修订版先保持Spine激活并正向播放原生`burrow`，同步将Trap
  `trigger-attack`从末尾以`TimeScale=-1`倒放。
- 第二轮实机发现井口外观仍早于倒放结束。旧等待只按Spine播放速度计时；第三修订版
  分别累计Spine与Trap各自的缩放播放时间，二者都完成后额外等待`0.12s`，再进入
  Trap `static`。
- 钻地期间`Health.invincible=true`、免疫击退、伤害碰撞关闭；每`0.25s`执行
  `Health.Heal(totalHP * 0.03)`并调用`ShowHPBar.OnHit`刷新血条。
- 钻地完成时设置`health.Dormant=true`并等待玩家进入原生Snap方位，不自动出地。
  原生`AttackPlayer`接管出土和攻击；若玩家在回钻动画结束前已经位于Snap内，修订版
  会在转入Dormant后直接启动同一条原生出土入口。
- 回满时重新武装回钻能力但继续等待勾引；未回满就被勾出时保持未武装，本次生命
  周期不再回钻。
- 第二轮日志显示满血后恢复协程直接结束，但`state.Active`仍为`true`，因此之后
  所有低于50%的受击都被门槛拦截。第三修订版在满血后继续逐帧等待原生把
  `health.Dormant`改为`false`，只有在原生出土接管后才清除活动状态。
- 第三修订版在原生出土后清除`isInterrupted`和击退免疫，将刚体恢复为仅冻结旋转，
  并等待原生`attackRoutineRef`创建；若超时仍缺失则启动原生`AttackRoutine`。
- 出土后执行3轮移动审计；当目标距离大于近战侧砸范围、Spine停在`idle`且本轮
  实际位移低于`0.1`时，重启原生`AttackRoutine`恢复移动。
- 第三轮实机日志显示`routine=True state=Moving animation=idle path=0 speed=0`，
  第一轮审计`moved=0.00`；随后玩家攻击触发原生击退，下一轮立即出现
  `walk/path=1`。这证明普通移动被原生`DisableForces`卡住，而非攻击协程缺失。
- 根因：低血量回钻调用`StopAllCoroutines()`时中断了原生受击`ApplyForceRoutine`；
  该协程原本负责在持续时间结束后写回`DisableForces=false`，被中断后永久停留在
  `true`。玩家下一次攻击重新启动该协程，结束后才恢复普通移动。
- 第四修订版在停止原生协程后立即清除`DisableForces`、`knockRoutine`和刚体速度，
  并记录`interrupted knockback cleared`，之后才执行回钻动画。
- 第四轮机测日志确认反向动画已播放超过自身时长，但画面仍与钻地姿态叠加。
  根因是Spine切换轨道时默认混合上一动画；第五修订版在Spine `burrow`、Trap反向
  `trigger-attack`及最终Trap `static`启动前调用`ClearTrack(0)`，并设置
  `TrackEntry.MixDuration=0`。
- 第五轮机测仍能看到叠加，确认零混合无法解决两个SkeletonAnimation同时显示的问题。
  第六修订版彻底移除回钻阶段Trap反向`trigger-attack`，回钻期间隐藏Trap，只播放
  Spine `burrow`；Spine动作完成后才显示Trap `static`。
- 新增`native combat state restored`和`native movement audit`日志，记录攻击协程、
  Dormant、无敌、刚体约束、状态机、路径、速度、位移及目标距离。
- 敌人禁用/死亡、血战关闭和插件关闭会停止协程并恢复进入前的生命无敌、击退免疫、
  Spine/Trap激活状态和伤害碰撞状态；离战/关闭后若敌人仍存活会恢复原生攻击循环。
- 2026-11-15 20:17 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标288项通过。
- 成品IL和独立Cecil检查确认4个目标精确指向
  `EnemyHole.OnEnable/OnDisable/OnDie/OnHit`，并包含`Health.Heal`、
  `ShowHPBar.OnHit`、`Collider2D.OverlapPoint`、`Health.Dormant`、Spine/Trap
  字段，以及`burrow`、`trigger-attack`、`static`、`AttackPlayer`、
  `AttackRoutine`、`isInterrupted`、`DisableForces`、`knockRoutine`、
  刚体约束和速度恢复。
- 安装插件SHA-256：
  `F703F3C3BFE8D0A0E4FA8E12457E5695258125F171F334B04A5DF9EDCD42F764`；
  安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
  两个安装产物均与各自`obj/Release`逐字节一致。
- 运行追踪写入`ModDev/.test-captures/3b83.0-runtime.log`。
- 2026-11-15策划明确确认3B83系列验收完毕；第六修订版通过最终实机验收。

## 3B82.1序号36/37合流表现与肉团召唤强化（已验收关闭）

- 36肉团蛋是36 Prefab内嵌`Flesh Egg`，GameObject PathID
  `-400599382597672885`；组件PathID`-1619582920621986594`，脚本精确为
  `FleshEgg / Assembly-CSharp`。
- 原生`hatchTime=3.0s`；`hatchlings`为28 `Enemy Bulb Lamb`、40
  `Enemy Lava Snail`、37 `Enemy Lamb Flesh`。
- 新增只针对精确36 `EnemyKebab.ThrowEgg`新增Throwable的归属标记。标记蛋的
  `hatchTime`按原值乘`0.5`，即当前`3.0s->1.5s`。
- 标记蛋的孵化选择改为37 `70%`；其余唯一类型均分30%，当前28和40各15%。
  FleshEgg其余原生生成、缩放、`Interaction_Chest`登记和蛋死亡流程保留。
- 非36来源（包括`TrapFleshBall`）不进入归属表，继续使用原生3秒与等概率选择。
- 37合流跳跃启动前临时清空`loadedIndicator`来源并清理当前indicator；原生
  `DodgeIE`首帧执行后立即恢复加载资源引用，因此该次跳跃不创建预警圈。
- `EnemyLambFlesh.DealLandingDamage`Prefix只在合流状态且抑制标志有效时返回，
  普通37受击闪避仍执行原生落地伤害。
- 首轮实机发现36无血条/看似无敌，随后37失去合流目标。Player.log确认36死亡时
  `EnemyKebab.OnDie -> TrySummonFleshling -> ThrowEgg`进入新增Prefix，
  `ObjectPool.GetSpawned`解引用已销毁模板GameObject并抛`NullReferenceException`；
  异常中断36原生OnDie后续流程。37并非补丁未进入，而是36已变为HP0无效目标。
- 原始故障日志保存为
  `ModDev/.test-captures/3b82.1-Player.log.failure.log`，SHA-256
  `24C2054EB33D720602C82F5BE68F306931EC88C58BE6C1C6E03D4F29EE809079`。
- 修复版删除死亡链中的`ObjectPool.GetSpawned`/模板解引用，改为36 `ThrowEgg`
  同步上下文期间由新FleshEgg的`OnEnable`直接标记；Finalizer负责清除上下文。
- 增加36 OnDie/OnDisable的HP、激活状态、invincible、untouchable证据，并记录
  被拒绝的37目标候选状态。
- 策划复测确认整体可验收，但发现36血条已显示时，37治疗后血条保持旧值，需隐藏
  重现或玩家攻击才更新。原生`Health.Heal`不通知`ShowHPBar`；即时条与延迟条仍使用
  旧缓存。原生治疗型敌人使用`ShowHPBar.OnHit`刷新，本实现已调用同一入口。
- 2026-11-15 18:41 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标284项通过。
- 成品IL确认`EnemyKebab.ThrowEgg`、`FleshEgg.OnEnable/Hatch/OnDisable`和
  `EnemyLambFlesh.DealLandingDamage`精确目标；新增模块中
  `ObjectPool.GetSpawned`引用数为0。
- 成品IL确认治疗顺序为`Health.Heal`→`GetComponent<ShowHPBar>`→
  `ShowHPBar.OnHit`。
- 安装插件SHA-256：
  `DFCEDECE7E8ADC5CA5AA449C081D2DA046B0E4CFE13AE6CFE3885E2DF2C0EA8F`；
  安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
  两个安装产物均与各自`obj/Release`逐字节一致。
- 运行追踪写入`ModDev/.test-captures/3b82.1-runtime.log`。
- 血条刷新补充修复已实机通过。2026-11-15策划明确确认3B82系列验收完毕；
  37治疗后36血条立即显示正确生命值。

## 3B82.0序号36与37血肉合流（已验收关闭）

- 身份：36 `Enemy Kebab`，Key`85f2a6bb7ec7f854a898707163630f58`；37
  `Enemy Lamb Flesh`，Key`b075cfcf8769ce14d84eee935a356ed2`。
- 两个Canonical Prefab均位于
  `c6b33e91dc362ec85a9d8300e715a0f6.bundle`；36根对象PathID
  `-5977484440019950425`、根行为组件PathID`3347028150769743212`、根
  `m_Script`PathID`-1562030461160395392`；37根对象PathID
  `-7837352501972648961`、根行为组件PathID`-8429233153062869303`、根
  `m_Script`PathID`8443951184777280770`。
- `globalgamemanagers.assets`中的MonoScript分别为`EnemyKebab`（PathID
  `3961`）和`EnemyLambFlesh`（PathID`1023`），程序集均为`Assembly-CSharp`；
  37的`mergeResult`也指向36根脚本。
- 37原生`MovementRoutine`继续控制追踪；新增控制器把存活36设为目标，未改
  `maxSpeed=0.015`。进入`1.0`单位后调用原生`DodgeIE(36.gameObject)`。
- 原生`DodgeIE`的`JumpAnimation`、`JumpSFX`、幻影、无敌、逐帧`Lerp`、落地粒子
  和`DealLandingDamage`均保留；跳跃期间重定向
  `CurrentDodgeTargetPosition`到36实时坐标，结束边界再校正一次落点。
- 落地后重定向通过原生`WaitForTarget`边界认可，下一帧执行
  `Health.Heal(totalHP * 0.25)`并`ObjectPool.Recycle`37，单实例只消费一次。
- 无36时不清理37原生`targetObject`；36在追踪或跳跃中死亡时取消治疗和删除。
  37受击触发原生闪避后，下一次`WaitForTarget`边界恢复36追踪。
- 2026-11-15首轮实机出现卡死崩溃：36跳到37附近/上空后，37在距离`0.497`时
  `WaitForTarget`与原生`MovementRoutine`在同一帧反复重入。原生移动协程在
  `<0.5`时立即退出并再次调用`WaitForTarget`，新Prefix又立即返回移动协程。
  原始日志0.7秒内出现340次`WaitForTarget entered`和307次替换，证明不是寻路
  异常或目标坐标缺失。
- 原始崩溃日志保存为
  `ModDev/.test-captures/3b82.0-runtime.pre-reentry-fix.log`，SHA-256
  `6E7040F46B6A06B2675370AD50B0C9987F4057A18B916C8CA716EB06C7C92290`。
- 修复版在`1.0`单位内由`WaitForTarget`返回单帧yield协程，禁止同步返回
  `MovementRoutine`；控制器改为优先启动跳跃，仅在距离大于`1.0`时启动移动。
- 2026-11-15 16:31崩溃修复版Release构建：插件和patcher均
  `0 warnings / 0 errors`。
- Harmony显式目标279项通过。成品IL确认8个新增目标分别指向
  `EnemyKebab.OnEnable/OnDisable/OnDie`及
  `EnemyLambFlesh.OnEnable/OnDisable/OnDie/WaitForTarget/`
  `get_CurrentDodgeTargetPosition`，并引用`MovementRoutine`、`DodgeIE`、
  `Health.Heal`和`ObjectPool.Recycle`。
- 安装插件SHA-256：
  `19459D45249F1434B27074D45FFC9D401FDD9ADC54484158308C5EB4F02517BF`；
  安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
  两个安装产物均与各自`obj/Release`逐字节一致。
- 运行追踪写入`ModDev/.test-captures/3b82.0-runtime.log`。
- 2026-11-15策划复测崩溃修复版并明确验收`3B82.0`，包括36跳到37附近/上空的
  崩溃条件已不再复现。验收基线插件SHA-256为
  `19459D45249F1434B27074D45FFC9D401FDD9ADC54484158308C5EB4F02517BF`。

## 3B79.0序号54十字架闪电（已验收关闭）

- 策划原请求写作`3B78.0`；因该编号已用于83尖刺对象池修复，本次独立记录为
  `3B79.0`。
- 身份：54，Key`e59ba62578863de408965069c031b7b8`，Prefab路径
  `Assets/Prefabs/Enemies/DLC/Enemy Winter Lightning Tracker.prefab`。
- Canonical Prefab位于`798d719e2c270f152dc6053d7e48fb9b.bundle`；根对象
  `Enemy Winter Lightning Tracker`PathID`4052354249935691906`。
- 根行为组件PathID`-7689953577971782799`，`m_Script`为FileID`1`、
  PathID`-2435129480752225141`。
- MonoScript位于`3fcca9a4bda8ced84b8818f970eef896.bundle`，精确解析为
  `EnemySummonerLightning`、命名空间空、`Assembly-CSharp`。
- 原生`DoLightningStrike`落雷同时调用`Explosion.CreateExplosion`和
  `LightningRingExplosion.CreateExplosion`；Prefab中心Indicator世界边长约
  `1.62`，扩散环目标最大半径`6.5`。
- 新增精确54驱动，在原生瞄准Indicator可见时克隆8个同尺寸副圆圈，上下左右
  各2个；副圆圈跟随原生中心移动。
- 原生中心即时`Explosion.CreateExplosion`返回后，按中心Indicator边长派发
  8个同参数原生即时爆炸；不调用`LightningRingExplosion`，副圆圈无扩散环。
- 添加线程内递归保护，防止副圆圈爆炸再次进入派发。
- 敌人禁用、血战关闭和插件关闭时销毁副圆圈；对象池再次启用时重建。
- 运行追踪写入`ModDev/.test-captures/3b79.0-runtime.log`，可区分目标
  `OnEnable`、驱动创建、十字架创建、strike拒绝和完整派发。
- 2026-11-15 13:39 Release构建：插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标268项通过；成品IL确认交叉机制引用
  `EnemySummonerLightning`和`Explosion.CreateExplosion`，不引用
  `LightningRingExplosion.CreateExplosion`。
- 安装插件SHA-256：
  `C9D40B1D22C1DF6A89D2EEDB77C9707830FB1595AC03E0432D583111A288DB76`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致。
- 首轮实机由策划完成：十字架机制已生效，但横向/纵向各多了2个圆圈。2026-11-15
  13:39将臂长`4->2`后重新构建。
- 2026-11-15策划完成修正版实机复测并确认`3B79.0`验收通过。

## 3B80.0序号56顺序符文与首道扩散闪电（已验收关闭）

- 身份：56，Key`47aad7887d787ed46a1799a73e4e4fd2`，Prefab路径
  `Assets/Prefabs/Enemies/DLC/Enemy Winter Quad Lightning Summoner.prefab`。
- Canonical Prefab位于`c6b33e91dc362ec85a9d8300e715a0f6.bundle`；根对象
  `Enemy Winter Quad Lightning Summoner`PathID`-6830620649455410620`，
  Transform PathID`-4398220651649376790`且`m_Father=0`。
- 根行为组件PathID`5631035751953985247`，根`m_Script`为FileID`1`、
  PathID`1700042611844101314`；MonoScript精确解析为
  `EnemyQuadLightning`、命名空间空、`Assembly-CSharp`。
- Prefab的`directionalArrows[0..3]`对应四个`Aiming`方向预警；
  `runes`对应含`RuneParticle_01..08`的符文圆粒子。
- 原生`LightningAttack(BeamPattern)`在同一帧创建四条方向束；横纵方向数组为
  `up/down/right/left`，斜向为`NE/SE/SW/NW`。
- 新实现只替换精确56的`LightningAttack`启动：横纵按`[0,2,1,3]`，即
  上、右、下、左顺时针；斜向按`[0,3,2,1]`，即右上、左上、左下、右下
  逆时针。每次只点亮当前方向预警。
- 首道保持原生总前摇`1.0s`，后续每道立即切换预警并等待`0.25s`后释放，
  四道方向束的释放间隔均为`0.25s`。
- 每道继续调用五次原生`ArrowLightningBeam.CreateBeam`形成原生5层厚度；
  长度`10`、宽度`0.75`、束持续`0.5s`、束前摇`0.5s`、阵营和Owner沿用原生。
- 仅第一道放电时在56当前位置调用一次`LightningRingExplosion`：扩张速度
  `5.0`、最大半径`6.5`、玩家伤害`1.0`、Owner为56；后三道不重复生成。
- 敌人禁用、血战关闭和插件关闭时停止自定义协程并关闭全部方向预警。
- 2026-11-15 14:10 Release构建：插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标271项通过；成品IL确认机制引用精确`EnemyQuadLightning`、
  `ArrowLightningBeam.CreateBeam`、`LightningStrikeAttack`和
  `LightningRingExplosion.CreateExplosion`。
- 安装插件SHA-256：
  `9D193B997A1CDA2A4F6B2F575D7AA4082B157D8E764BFBD894EDC21C41C38444`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致。
- 首轮实机由策划完成：方向序列、`0.25s`间隔和首道唯一AOE均生效；反馈
  扩散速度偏慢。2026-11-15 14:10将扩张速度`1.0->5.0`后重新构建。
- 策划完成扩散速度修正版复测并确认`3B80.0`验收通过。

## 3B81.1序号53远程避战参数调整（已放弃，代码回退）

- 迭代3B81.0：移动速度改为原生`MaxChaseSpeed × SpeedMultiplier`，并在每次
  安全距离寻路前将`maxSpeed`恢复为原生`MaxChaseSpeed`。
- 避战紧急区改为`<3.0`或`>6.0`；攻击安全区`3.0-5.5`；游荡和重新定位
  目标半径均为`4.0-5.5`。
- 原生`LightningRingAttackState`触发冷却改为固定`7.0s`，不修改Prefab字段。
- 首轮实机日志保存为`ModDev/.test-captures/3b81.1-runtime.log`。日志证明：
  补丁已进入`ChaseTargetState.Update`，且出现`WanderHold/WanderMove`；问题
  不是补丁未加载。
- 日志中连续三次`native ring attack started`时间戳为
  `14:35:31.833`、`14:35:47.480`、`14:36:01.782`，实际间隔
  `15.647s`和`14.302s`；7秒门槛后仍被“必须刚好处于WanderHold”拖住。
- 追击观感根因：Hold只设置`CURRENT_STATE=Idle`，没有把Spine从原生
  `attack-move`切换回`idle`。
- 游荡不足根因：`WanderMove`因玩家移动每`0.2s`重选点并重置终点期限，
  长时间无法进入Hold。
- 修复版为空闲/移动模式显式播放`IdleAnimation`或
  `ElectrifiedMovingAnimation`，同步Idle/Moving状态。
- 游荡路径只在无路径或无进展时刷新；重新定位仍按玩家移动刷新。
- 攻击改为独立`NextRingAttackAt`计时，7秒到期且距离在`3.0-5.5`内即可从
  任一安全区移动状态切入原生闪电环，不再要求刚好处于Hold。
- 受击、死亡、禁用、离战和插件关闭继续执行3B81.0清理规则；受击保留原生击退。
- 第二轮实机追加日志证明：高命中期间`reason=hit`在数十毫秒到数百毫秒内重复，
  每次命中都重置游荡状态并清空路径，是“实际不游荡”的直接原因。
- 同一日志在`2.96-3.01`之间反复切换`Reposition/WanderHold`，内边界缺少滞回。
- 该轮12个有效攻击间隔均约为`7.000-8.440s`，7秒冷却门槛本身正常；旧会话与
  新会话之间出现一次`500.634s`间隔，属于两次测试会话拼接，不是单次CD。
- 修复版命中只清除当前路径目标，不再重置安全区模式；受击期间依赖原生
  `DisableForces`暂停，恢复后继续游荡。
- 重新定位退出区增加滞回为`3.4-5.4`，紧急区仍为`<3.0`/`>6.0`，攻击安全区
  仍为`3.0-5.5`。
- 新增最多12次命中来源日志和每次换点的`wander target/reposition target`
  起止坐标，后续可直接区分玩家连续攻击、自我伤害和路径未移动。
- 第三轮实机坐标日志确认命中来源全部为`PlayerPrefab(Clone)`的
  `Melee/Heavy`，没有闪电环误伤；高频命中是玩家实际攻击。
- 53坐标确实变化，例如`(993.49,1001.34)->(990.37,1000.88)`，但路径目标
  每`0.2-0.6s`重选，持续折返，观感仍是追击而非游荡。
- 另记录`(994.13,1000.47)`连续约5秒坐标不变，同时每`0.2s`重设路径；
  说明频繁路径覆盖会导致原生命令无法稳定执行。
- 修复版将游荡目标改为当前位置附近的随机步进`1.0-2.4`格，并限制终点仍
  处于玩家周围`4.0-5.5`。
- 路径刷新冷却`0.6s`、玩家移动刷新阈值`1.5`；重新定位连续`1.2s`无进展
  进入`Pinned`并停止`0.8s`后重试。Hold边界增加`0.35s`宽限。
- 2026-11-15 14:56 Release构建：插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标275项通过；另有1个运行时预检的私有嵌套目标。
- 安装插件SHA-256：
  `3258C2514DBE53A28847543F097E5A60B4CE580990DC8484F96B9B598D3D049F`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致；修复版未启动游戏，等待策划复测
  高命中下实际路径游荡、命中来源和约7秒攻击间隔。
- 2026-11-15策划明确放弃3B81系列；控制器源码、插件初始化/关闭、难度切换
  和项目编译项全部删除。53恢复完整原生追踪。

## 3B81.0序号53远程避战型安全距离（已放弃，代码回退）

- 身份：53，Key`b1f856bad41526440b6805d62d8c199e`，Prefab路径
  `Assets/Prefabs/Enemies/DLC/Enemy Winter Lightning Cross.prefab`。
- Canonical Prefab位于`c6b33e91dc362ec85a9d8300e715a0f6.bundle`；根对象
  `Enemy Winter Lightning Cross`PathID`234387891370259255`，
  Transform PathID`-4839924168838206661`且`m_Father=0`。
- 根行为组件PathID`-4527796117162731972`，根`m_Script`为FileID`1`、
  PathID`1837448306910529083`；MonoScript精确解析为
  `EnemyLightningCross`、命名空间空、`Assembly-CSharp`。
- Prefab原生值：`AttackDistance=1.5`、`AttackCooldown=1.0`、
  `TriggerDistance=4.5`、`MaxChaseSpeed=0.1`、
  `LightningExpansionSpeed=5.0`。
- 原生私有`ChaseTargetState.Update`每`0.2s`追向玩家，并在距离`<=1.5`时
  切入`LightningRingAttackState`；原生闪电环最大半径`6.5`，具备远程攻击能力。
- 直接复用3B45.0已验收安全距离参数：紧急区`<2.25`或`>5.75`、
  舒适区`2.75-5.25`、重新定位退出区`3.25-4.75`、游荡带`3.0-4.8`。
- 新增精确53控制器，手工Harmony Prefix接管
  `EnemyLightningCross+ChaseTargetState.Update`；只在血战、精确53、玩家目标、
  存活、非受击和`Idle/Moving`时控制，否则执行原生更新。
- 安全区内使用原生`givePath`、墙体探针、随机游荡和无进展重试；在Hold且原生
  攻击冷却完成时，通过反射切入私有`LightningRingAttackState`。
- 不修改53的`AttackDistance`、攻击动画、闪电环伤害、扩张速度或全局状态机。
- 受击、死亡、禁用、离战和插件关闭时清除临时路径、速度和安全距离状态。
- 运行追踪写入`ModDev/.test-captures/3b81.0-runtime.log`。
- 2026-11-15 14:23 Release构建：插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标275项通过；另有1个运行时预检的私有嵌套目标
  `EnemyLightningCross+ChaseTargetState.Update`。Mono.Cecil确认
  `parent`字段、`LightningRingAttackState`、`SimpleStateMachine.SetState`、
  `GetCurrentState`和`lastAttackTimestamp`均存在。
- 安装插件SHA-256：
  `406D8BA855ED5E61188B2D6FBDA408AA14C51F1520A15A4EA4D381E23D5D7DAD`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致；尚未启动游戏，等待策划验证后撤、
  安全区游荡、远程闪电环攻击和恢复清理。

## AI任务暂停状态

- `3BAI2.3`停在第七修正版：已构建、未复测、未验收。
- 当前安装插件SHA-256：
  `9D193B997A1CDA2A4F6B2F575D7AA4082B157D8E764BFBD894EDC21C41C38444`。
- 当前安装版已回退3B81系列，`3BAI2.3`运行代码没有变化。
- 最近真实游戏测试针对上一安装版
  `904949C6803F5ED6867DD6E04DDDCA344C39C5BADA7F69A86013C7A25B3D61D2`。
- 恢复AI任务时从`TASKS/3BAI-HANDOFF.md`继续；当前优先处理`3BXX`系列。

## 3BAI2.3 AIGoat远程弹体移动优先避弹（七轮失败，第七修正版待复测）

- 2026-11-14 23:05完成首版远程弹体规划器：统一采集活动`Projectile`与
  `TennisBall`，预测线性、转向/追踪和网球三类运动。
- 规划周期`0.03s`，预测视野至少`0.75s`；移动候选为16方向×两档速度，
  用AI/弹体相对线段连续判距并检查测试房边界。
- 存在安全移动时直接移动且不请求翻滚；只有安全移动数为0时才评估16方向
  翻滚，且实际起滚仍由原生状态与`DodgeDelay`决定。
- 重新开放`GetDodgeButtonDown/Held`两个输入接口；其余40个按钮继续屏蔽。
- 规划器不读取敌人序号，不包含索敌、攻击、近战/AOE识别或伤害拦截。
- 2026-11-14 23:12首轮实机日志保存为
  `.test-captures/3bai2.3-runtime.pre-fix1.log`。
- 首轮日志记录了16次待机、9次安全移动、11次翻滚和7次最小伤害回退；
  连续出现`Move -> None -> Roll`，证明移动承诺被“停止安全”覆盖。
- `ArrowTurrets(Clone)`和`ArrowTurretsDogTurret 2(Clone)`共记录5次命中事件，
  均`rawDamage=0.0`、`hpDamageEvents=0`；只证明空间碰撞/受击回调，
  不能写成真实HP损失。
- 首次Coop生成曾记录`isGoat=False`；已改为等待新加入的`IsGoat=true`玩家。
- 48测试中单次AI Tick最大`35.2337ms`；已加入威胁宽相位过滤并移除无安全解
  时的第二次全候选扫描。
- 修复版加入移动承诺、`CanMove`控制状态门槛、原生剩余`DodgeDelay`、
  `0.03s`规划周期和命中时刻诊断。
- 23:33第二轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix2.log`；
  出现`rollSafe=0`仍执行`LeastDamageRoll`、边界`threatId=-1`混入子弹风险、
  单段移动持续约`1.89s`，首次生成仍出现`isGoat=False`。
- 第二轮53次决策变化中10次为翻滚，其中8次为`rollSafe=0`的
  `LeastDamageRoll`。
- 第二轮13次命中中6次是97近战本体、7次是炮塔投射物；全部`rawDamage=0`、
  `hpDamageEvents=0`。
- 第二修正版删除`LeastDamageRoll`，拆分子弹/边界碰撞，加入安全翻滚时机门槛、
  `0.18s`移动承诺上限、回退方向粘性和Coop山羊晚初始化归一化。
- 23:47第三轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix3.log`；
  `LeastDamageRoll`和错误山羊身份已消失，但移动候选仍按完整`0.75s`检查，
  `DelayRollMovement`与待机约每`0.03s`互换。
- 第三轮27,230帧中`rollDecisions=5`、`dodgeStarts=5`、`hitEvents=2`；
  两次均为炮塔投射物空间碰撞，`rawDamage=0`、`hpDamageEvents=0`。
- 第三修正版将移动候选窗口改为`0.18s + 2物理步`，翻滚窗口改为实际入口与
  时长；延迟翻滚移动增加3物理步最小执行承诺，并增加命中前最后决策日志。
- 00:00第四轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix4.log`；
  仅2次Roll、10次命中，命中前多数为
  `lastMoveSafe=0,lastRollSafe=0,lastReason=LeastDamageMovement`。
- 根因是普通`Projectile`在原生`Dodging`期间会忽略碰撞，而规划器仍将翻滚
  期间的弹体重叠算作失败；第四修正版只检查起滚前与翻滚结束后的普通弹暴露，
  `TennisBall`仍全程检查，并删除`DelayRollMovement`。
- 00:11第五轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix5.log`；
  20次Roll决策、23次实际起滚，但仍有12次零伤害炮塔命中。
- 第五轮命中前均为`moveSafe=0,rollSafe=0`；标准`0.3s`翻滚无完整安全窗口。
  第五修正版在标准无解时评估按住到原生`DodgeMaxDuration=0.5s`的延长翻滚。
- 00:26第六轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix6.log`；
  多次`SafeMovement, moveSafe=32`后待机并贴墙往复，命中均为零伤害碰撞。
- 第六修正版增加墙体探针：移动距离取
  `max(2×角色半径, 最大移速×0.18s)`，并对候选末位置/探针离墙距离加分，
  决策日志输出位置和`wallClearance`。
- 00:33第七轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix7.log`；
  墙体探针生效但安全候选仍偏好更近墙方向，5次命中均为零伤害碰撞。
- 第七修正版将离墙裕量作为安全候选首要比较项；差距超过`0.12`时优先更靠
  房间内部的方向，待机/无解分支也记录真实离墙距离。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标265项通过。
- 安装插件SHA-256：
  `1512C87A9243DE98ABC599AFAF1FD7C96DC4F28500341B253F4DA9FEA4D99A3D`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品确认规划器、威胁快照、移动输入和翻滚按下/按住补丁存在；旧行为树、
  危险缓存和AI伤害拦截类型仍不存在。
- 第七修正版未启动游戏；等待策划先验证墙角脱困，再验证交叉弹。

## 3BAI2.2 AIGoat移动专用干净基线（已验收关闭）

- 2026-11-14 22:48按策划要求停用AIGoat全部战斗与自动避险代码，只保留移动、
  生成/关闭、生命和基础诊断。
- 旧控制器、行为树、危险缓存整体置于`#if false`；活动控制器不包含索敌、
  攻击、翻滚、连段、武器维护、危险扫描或伤害拦截。
- 主移动轴继续使用`SetMovement`/`StopMovement`；非移动按键在输入源层对
  AIGoat返回未按下。生成后默认静止，等待后续避弹算法驱动。
- 保留`AI hit event`和`AI HP loss`；移动专用`Runtime summary`只报告帧时间、
  命中事件、真实HP损失和累计损失。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标263项通过。
- 安装插件SHA-256：
  `DD450AACC3D32351A0AAA396B802F08A7B553B03DD033F1CA1F9DEF03C60661A`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致；成品只剩移动专用AIGoat控制器，
  旧行为树、危险缓存和伤害拦截补丁类型均不存在。
- 2026-11-14策划确认生成、关闭、静止、按键隔离和真实HP损失验收通过。

## 3BAI2.0 AIGoat斧头版（已构建待实机）

- 2026-11-14 22:03策划决定放弃AIGoat重击格挡方案，不继续修补输入锁存、
  看门狗或格挡特效。
- AIGoat改为生成时装备1级斧，并以`0.5s`周期维持斧头；外部换武器后恢复为
  斧。玩家剑重击强化不受影响。
- 已删除AIGoat中的`SwordHeavyAttackMechanic`依赖、重击输入与看门狗、
  重击格挡伤害分支、格挡特效、`AI sword`日志、剑挥清弹补丁和对应统计。
- 近战威胁恢复为行为树接触前翻滚：攻击窗口内`ColliderEvents`、激活的
  `DamageCollider`和近距离敌方攻击状态都进入“躲碰撞攻击/躲近战”。
- 直接敌方近战伤害不再从`Health.DealDamage`入口取消；预测失败时允许正常
  受伤。投射物同样保留接触前翻滚策略。
- 重击按键补丁仅用于阻止玩家物理输入传到AIGoat，不代表AIGoat执行重击。
- 2026-11-14 22:03 Release构建成功；插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标278项通过。
- 安装插件SHA-256：
  `BF8EEB526784E005D02ED063B78ED071BD7FA24E1DD83FB996544B18901411FC`。
- 安装插件与`obj/Release`逐字节一致；成品IL中AIGoat控制器与行为树对
  `SwordHeavyAttackMechanic`、`RecordBlockedEnemyMelee`和
  `Swipe.DamageProjectiles`的引用均为0。
- 尚未启动游戏；等待策划验证斧头攻击、近战翻滚、97、100和48。

### 已撤销方案历史证据

- 21:25的97日志中4只97冲刺本体曾被剑格挡；反向弹同时受到Health拦截和AI
  剑挥清除。后续已移除投射物伤害入口拦截。
- 21:51重击格挡测试出现`heavyBlockRequests=1065`、`swordBlocks=2504`并
  停在`Attacking, charging=False`。该日志证明方案的输入与特效问题；22:03
  已整体撤回，不再作为当前行为定义。

- 2026-11-14 16:57最新实机日志保存为
  `.test-captures/3bai2.0-runtime.pre-fix5.log`，共150行。
- 目标过滤已生效：日志选择100根Health和48，未再选择`unit=False`的
  `Spine GameObject (Chaser)`子节点。
- 第一段汇总：`normalAttacks=45`、`comboFollowups=0`、`hazardDodges=175`、
  `dodgeStarts=161`、`comboRolls=0`、`hitEvents=19`、
  `hpDamageEvents=0`。过度躲避确实存在，且攻击连段未正常推进。
- 帧时间：`avgFrameMs=4.87`、`maxFrameMs=152.05`、
  `framesOver25Ms=50`、`framesOver50Ms=43`；AI Tick平均`0.0071ms`，
  最大`5.9271ms`。
- 最终17:00修复版取消100攻击动画的宽泛触发，将投射物窗口收紧到`0.22s`，
  迫击炮距落点`2.5`内触发，并在伤害结算前执行AI专用即时翻滚。
- 2026-11-14 16:44第四轮日志保存为
  `.test-captures/3bai2.0-runtime.pre-fix4.log`，共84行。
- `Target changed`确认100的`Spine GameObject (Chaser)`子节点为
  `unit=False`；上一版取消UnitObject门槛导致AI把这些分节/轨迹当作敌人追近。
- 48仍出现2次命中，原始伤害0、HP不变。旧投射物逻辑只按最近一发选择垂直
  方向，没有评估同一扇形内其他弹道。
- 最新版恢复“独立UnitObject战斗单位”通用门槛，48炮塔仍符合；
  对全部当前Projectile使用16个候选方向预测整段翻滚，选择碰撞最少、
  最小间距最大的方向。
- 每个敌方Health子树缓存`ColliderEvents`；攻击窗口启用的动态触发器按Bounds
  进入“躲碰撞攻击”，覆盖100体节尖刺，不依赖`DamageCollider`。
- 取消“看到任意攻击动画就闪避”的宽泛规则。100前摇期间可继续攻击；
  `Projectile`预测窗口收紧到`0.22s`，迫击炮在距落点`2.5`单位内触发。
- 新增AI专用结算前即时闪避：`Health.DealDamage`即将作用于AI时，取消本次
  结算并按来源反方向请求翻滚。仅处理敌方伤害，玩家来源和ForceKill不拦截。
- Runtime summary新增`imminentEvasions`；前12次记录来源和方向。
- 2026-11-14 16:36第三轮日志保存为
  `.test-captures/3bai2.0-runtime.pre-fix3.log`，共71行。
- 日志确认AI为`9999/9999`、`GodMode=None`、无永久invincible/untouchable。
- 毒区识别和`dodgePending=True`均出现，但等待起滚期间仍继续攻击，造成
  “在毒里打空气”。
- 48炮塔短时间产生7次`HitThrown`命中事件；旧版每帧清空`untouchable`
  删除了原生受击短暂保护，导致重复命中和快速连续受伤。
- 最新版在`dodgePending`期间增加“等待翻滚”最高优先级，停止选敌/攻击；
  生成后不再持续清空`untouchable`，保留原生受击保护。
- 可攻击目标排除invincible、untouchable、ImmuneToPlayer和Projectile类；
  目标变化前20次记录名称、HP、Inanimate/UnitObject和碰撞体半径。
- 目标半径改为优先Health自身碰撞体，避免炮塔装饰子碰撞体造成远距离空挥。
- 2026-11-14 16:17第二轮日志保存为
  `.test-captures/3bai2.0-runtime.pre-fix2.log`，共88行。
- 48身份链及Prefab Health字段确认其为Team2、`InanimateObject=1`；旧选敌
  的`!InanimateObject`过滤是AI不攻击48的直接原因。
- 日志12次命中事件来源为序号4、`Tennis Ball`和`Trap Poison(Clone)`，
  记录均为`damage=0.0`且AI状态为`Attacking`。这是结算前命中记录，不能证明
  实际HP下降；测试房可能不扣血。
- 最新版将日志拆成`hitEvents`与`hpDamageEvents/hpDamageTaken`，前12次伤害
  同时记录攻击来源、flags、AI状态、HP前值和真实HP差值。
- 按策划要求，AI山羊生命固定为`9999`，`DamageModifier=1`、
  `GodMode=None`、`invincible=false`、`untouchable=false`；AI专用立即伤害
  免伤补丁已移除。
- 选敌不再要求`UnitObject`或排除`InanimateObject`；所有存活Team2 Health
  都可成为目标。攻击距离改为目标非Trigger碰撞体表面距离，并加入1.5格目标粘性。
- 2026-11-14 15:49首轮AI2.0实机确认三个问题；原始日志保存为
  `.test-captures/3bai2.0-runtime.pre-fix1.log`。
- 首轮生成：`10×4`、`3×2`、`4×8`、`48`、`55×4`。运行汇总：
  `normalAttacks=77`、`comboRolls=28`、`comboFollowups=5`，
  说明23次攻击后摇取消没有成功起滚/接刀，和罚站反馈一致。
- 首轮帧时间：`avgFrameMs=4.20`、`maxFrameMs=133.66`、
  `framesOver25Ms=9`、`framesOver50Ms=6`、`avgAiTickMs=0.0043`、
  `maxAiTickMs=3.8071`；AI逻辑不是主要整帧峰值。
- 罚站根因：先停止攻击协程，再发送一帧翻滚输入；该输入被原生
  `DodgeDelay`或`RecoverFromAttack`门槛拒绝后，状态可停在
  `Attacking/CanBreak`或攻击动画末尾。
- 修复为持续翻滚请求，直到原生状态真正进入`Dodging`；成功起滚后才清除请求。
  增加`0.75s`卡死守护，超时退出`CanBreak`等待并恢复移动。
- 第二轮AI日志：`躲子弹4`、`躲近战55`、`躲预警圈13`、`待命14`，
  行为识别已生效；同时产生383行AI状态Info日志。
- 2026-11-14 15:20用户报告掉帧的日志已保存为
  `.test-captures/3bai1.1-runtime.log`：共442行，`[3BAI1.1]`383行，
  `[3BAI2.0]`0行，0 Error、1条主菜单按钮时序Warning。
- 同轮生成记录为`spawn 10 4`一次、`spawn 3 2`五次。当时安装的AI2.0 DLL
  时间戳为15:30，晚于该日志，故报告结果属于AI1.1，不是AI2.0回归。
- 性能假设：0.05s危险扫描周期执行4次`FindObjectsOfType`，近战判断重复
  查询Spine，行为切换无条件Info输出，造成GC和主线程I/O压力。
- 直线弹体改用原生`Projectile.Projectiles`静态列表。
- `MortarBomb`/`KnockableMortarBomb`预警使用OnEnable/OnDisable注册表；
  AI生成时只做一次活动对象重建。
- 每个敌人缓存`UnitObject`、DamageCollider数组和SkeletonAnimation，后续
  0.05s危险检查不再调用全局对象搜索或组件树查找。
- 行为动作每种只记录一次Info，目标变化只在Verbose开启时构造字符串。
- 动画名改为大小写不敏感查找，不再每帧调用`ToLowerInvariant`；死亡/未激活
  敌人不会创建组件缓存。
- 普通攻击进入`CanBreak`或`RecoverFromAttack`时请求侧向翻滚；翻滚开始
  0.04s后允许在Dodging状态请求下一次普通攻击，实现后摇取消连击。
- AI专用闪避冷却为`0.30s`，与原生翻滚收尾时长对齐。
- `TrapPoison`、`TrapLava`使用生命周期注册；毒池在碰撞体出生动画完成前也按
  世界边界提前规避。
- `TennisBall.TennisBalls`纳入感知；普通弹体预测半径`10`、危险带`1.45`、
  预测窗口`1.0s`。
- AI关闭时写一条`Runtime summary`，记录整帧平均/最大值、超过25ms/50ms
  的帧数、AI Tick平均值/最大值、普通攻击/后续接刀/危险闪避/后摇翻滚、
  实际起滚、卡死救援、命中事件、真实HP损失事件和累计HP损失。
- Release构建`0 warnings / 0 errors`；Harmony显式目标277项通过。
- 插件SHA-256：
  `3A84C831A02A9824479D7E930CC6BD0445D1D033D0C64620630DD8E30B2BB490`。
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装插件与`obj/Release`逐字节一致；未启动游戏。
- 待验证：危险请求次数较175显著下降、Target只选择`unit=True`独立单位、
  100前摇仍攻击、48可被攻击且实际掉血、
  AI为`9999/9999`但保留仅限受击后的原生短暂保护、
  `hitEvents=0`、`hpDamageEvents=0`、`comboRescues=0`。

## 3BAI1.1 AI Goat行为树战斗原型（近战/预警/全房间待复测）

- 新增最小行为树运行时和响应式优先级：
  躲弹 -> 攻击 -> 接近敌人 -> 跟随。
- 敌我感知以`Health.team2`为数据源，只选择激活、可受伤且带`UnitObject`的
  敌人；选敌频率`0.20s`，弹体扫描`0.08s`。
- AI 山羊在测试房自动装备1级剑并设置`PlayerWeapon.ForceWeapons=true`；
  关闭时恢复原值。
- 虚拟输入新增普通攻击与闪避；重击按下/保持固定为`false`，AI不施法、
  不拾取、不交互。
- 攻击和闪避请求安排到下一帧且只持续一帧，避免重复启动原生攻击协程。
- 测试房菜单显示AI当前行为：跟随、接近敌人、攻击、攻击中或躲子弹。
- 动作变化、目标变化、首次攻击请求和首次闪避请求写入`[3BAI1.1]`日志。
- Release构建`0 warnings / 0 errors`；Harmony显式目标268项通过。
- 插件SHA-256：
  `AEBE0E3E6B4890FB9C8C97C29382A8199037325825F246A60D789712EBAF8D89`。
- 安装插件与`obj/Release`逐字节一致；未启动游戏。
- 首轮实机日志确认选敌、接近、剑攻击和跟随正常；全场只出现1次躲子弹与
  首次闪避请求。
- 根因：原`CanRequestDodge()`只允许`Idle/Moving`，攻击状态中的威胁全部被
  门槛拒绝；不是原生翻滚补丁失效。
- 强化版检测到威胁时先调用`PlayerWeapon.StopAttackRoutine()`，允许从
  `Attacking/SignPostAttack/RecoverFromAttack/ChargingHeavyAttack`进入闪避。
- 扫描间隔改为`0.05s`、半径`7`、危险带`1.25`、预测窗口`0.80s`、冷却
  `0.55s`。
- 强化版Release构建`0 warnings / 0 errors`；插件SHA-256
  `E02A9DF7561444DA174D5527DF7D708EBABE6A5B02B3414925842315190FED2F`。
- 2026-11-14 15:04第二轮日志：子弹闪避动作12次，近战/预警圈闪避0次；
  因无目标回队产生44次“跟随”。
- 闪避感知扩展为：迫击炮预警圈 -> 敌方DamageCollider -> 近战攻击状态 ->
  直线Projectile。
- 预警圈读取`MortarBomb.TargetWarning`和
  `KnockableMortarBomb.TargetWarning`世界边界并保留安全边距。
- 近战碰撞器只接受已启用、非IgnorePlayer且父级Health为Team2的
  DamageCollider；近战状态覆盖前摇、攻击、蓄力和反击前摇。
- 近身`CustomAnimation`中动画名含attack/charge/impact/close-combat时也判定为
  近战威胁，覆盖序号10 `grunt-attack-charge2`前摇。
- 删除跟随叶子、玩家距离门槛和8格战斗拴绳；目标为测试房可行走边界内
  全部有效敌人，无目标时原地待命。
- 新版Release构建`0 warnings / 0 errors`；插件SHA-256
  `7B3B52808B8D11DC02CFDEA8662FF3536CE9FC8BE91B8ADE2EBCC1F8B8557BDB`。
- 待复测：近战前摇/碰撞器闪避、预警圈离开、全房间追敌、无敌人待命和离房清理。

## 当前构建

- 开发基线：`3BAI2.3` + `3B62.0` + `3B63.0`诊断 + `3B64.0` + `3B65.0` +
  `3B66.1` + `3B66.2` + `3B67.0` + `3B68.0` + `3B71.1` + `3B72.0` +
  `3B73.0` + `3B73.1` + `3B74.0` + `3B74.1` + `3B74.2` + `3B74.3` +
  `3B75.0` + `3B75.1` + `3B76.0` + `3B77.0` + `3B78.0` + `3B79.0` +
  `3B80.0`。
- 最后Release：2026-11-15 15:02；插件与patcher均`0 warnings / 0 errors`。
- Harmony显式目标271项通过；另含动态输入目标。
- 安装插件/patcher分别与`obj/Release`逐字节一致。
- 安装插件SHA-256：
  `9D193B997A1CDA2A4F6B2F575D7AA4082B157D8E764BFBD894EDC21C41C38444`
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`

## 3B76.0序号47碎甲后咬中反甲（已验收关闭）

2026-11-13 23:42完成实现与Release构建，尚未启动游戏。

- 身份：47 `Enemy Swordsman Wolf`，Key
  `96acd1e904126f647a80ab2af49b748b`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Swordsman Wolf.prefab`，根MonoScript
  `EnemySwordsmanWolf / Assembly-CSharp`。
- 原生碎甲入口确认为`OnDieEarly`：头盔飞出并销毁，皮肤切到
  `Wolf_Berserk`，开启狂暴、放大Spine并回满原生生命。
- 精确跟踪原生碎甲周期；`OnDamageTriggerEnter`只记录撕咬接触和伤害入队。
- 原生伤害以`dealDamageImmediately=false`进入`Health.damageEventQueue`，
  再由`Health.Update`用`dealDamageImmediately=true`实际结算。现在只在
  `Health.DealDamage`立即结算中确认“攻击者是精确47、目标玩家且HP下降”
  后执行反甲。
- 咬中后立即设置`health.HP=health.totalHP`并刷新HP条；同周期只消费一次。
- 咬中帧立即恢复满血、`Wolf_Swordsman`、普通速度/体型并关闭狂暴粒子。
- 穿甲时只调用原生`SimpleSpineFlash.FlashFillRed(1f)`，在47身上播放
  碎甲时的红白闪光，并重启47自带`rageParticle`全部子粒子0.7秒；
  反甲阶段不创建或播放任何飞出的头盔。
- 反甲完成后可再次触发原生碎甲和下一个反甲周期。
- 只过滤精确`Enemy Swordsman Wolf`，不处理`Enemy Swordsman Bell`及测试Prefab。
- Harmony相关5个精确目标；显式总计258项。成品包含
  `EnemySwordsmanWolf.OnEnable/OnDisable/OnDieEarly/OnDamageTriggerEnter`
  和`Health.DealDamage`。
- 安装插件SHA-256：
  `8E46FBF2E855786240150B626D577B63776F93C26F889FE242D3296276EFD035`。
- 运行日志：`.test-captures/3b76.0-runtime.log`。
- 首轮实测：碎甲与首次咬中回血触发；重击倒地造成短暂禁用，旧逻辑错误
  清空碎甲周期并恢复穿甲；咬中反甲协程完成但独立头盔视觉不可见。
- 修复：存活狂暴对象的短暂禁用不再清空周期；反甲视觉继承47角色layer，
  排序层置于角色上方10级，并增加可见性诊断和原生白光反馈。
- 旧日志：`.test-captures/3b76.0-runtime.pre-fix1.log`。
- 00:14曾改为独立头盔向外飞散特效；策划确认该方案仍错误。
- 00:19移除反甲头盔对象及所有移动/旋转/淡出表现，只在咬中穿甲时调用
  47身体原生的`FlashFillRed(1f)`碎甲闪光。前版日志保留为
  `.test-captures/3b76.0-runtime.pre-body-effect.log`。
- 00:24日志确认`bodyFlash=true`进入，但材质闪光在测试设置下不可见。
- 00:26增加47原生`rageParticle`全部子粒子短时重启0.7秒，保证身体位置
  有可见粒子爆发；旧日志保留为
  `.test-captures/3b76.0-runtime.pre-body-particle.log`。
- 00:37策划反馈存在未命中/未实际扣血仍反甲。00:38为
  `OnDamageTriggerEnter`增加HP前后快照，只有`afterHP < beforeHP`才消费
  反甲周期；没有扣血时记录`bite contact without HP loss`并保留周期。
- 旧日志保留为`.test-captures/3b76.0-runtime.pre-hp-gate.log`。
- 00:43正常地牢日志显示全部同步撕咬接触均为HP不变
  （`7->7`、`5->5`、`3->3`），但玩家随后实际从`7->5->3`；确认
  伤害在延迟队列结算，同步快照错位。
- 00:46改为监听`Health.DealDamage`实际结算，仍严格核对精确47攻击者与
  玩家HP下降。失败日志保留为
  `.test-captures/3b76.0-runtime.pre-deferred-damage.log`。
- 待验证：碎甲后未实际扣玩家血不反甲、实际扣血后满血穿甲与身体粒子、
  同周期不重复、再次碎甲循环、Bell变体隔离和离战清理。
- 2026-11-14 12:47策划确认实机验收通过，任务关闭。验收版本为上述延迟伤害
  实际结算版，安装插件SHA-256
  `8E46FBF2E855786240150B626D577B63776F93C26F889FE242D3296276EFD035`。

## 3B78.0序号83尖刺动画生命周期修复（已构建待实机）

- 图鉴序号83 `Enemy Forest Burrowing Spiker Worm Variant`，Key
  `2b11a445229cd2843a1a364908f82788`，根Prefab为
  `Assets/Prefabs/Enemies/Dungeon 3/Enemy Forest Burrowing Spiker Worm Variant.prefab`，
  根MonoScript`EnemyWormTurret / Assembly-CSharp`。
- 尖刺Prefab Key`610b7e08a728c654187c7ed6682af5ed`，路径
  `Assets/Resources_moved/Enemies/Dungeon 1/Enemy Forest Burrowing Spiker Worm Trail Swamp Variant.prefab`。
- 原生`SpawnTrails()`会设置
  `SimpleSpineDeactivateAfterPlay.RecycleOnComplete=true`；
  `GetSpawnSpike()`没有设置。尖刺Prefab序列化值为`false`，导致对象池复用
  时完成动画后可能残留可见状态。
- 83专用生成路径现在获取尖刺根上的生命周期组件并设置
  `RecycleOnComplete=true`；不全局修改该组件，不改变尖刺布局、伤害或时序。
- 已核对CR1差异：该文件相对`v0.2.0`只有`Debug.Log`到
  `Plugin.DebugLog`的日志门控，尖刺生命周期问题不是CR1逻辑修改造成的冲突。
- Release构建0警告0错误；Harmony显式目标278项通过。
- 安装插件SHA-256：
  `DD96579756BD19B865215EC0572F78352216C0FD9664FBE9082B25572C030AE7`，
  与`obj/Release`逐字节一致。
- 待验证：83连续攻击结束后无尖刺残留、对象池能够再次复用、普通轨迹尖刺
  和序号63不受影响。

## 3B77.0序号51自爆炸弹随机闪电替换（已验收关闭）

- 图鉴序号51 `Enemy Winter Exploding Dog`，Key
  `0b446540f56e52a4c985434b6394e0ef`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Winter Exploding Dog.prefab`。
- Prefab根MonoScript为`EnemyDog`，命名空间为空，程序集
  `Assembly-CSharp`；根组件字段确认`DiveBomb=1`、`DeathBombsToFire=3`。
- 原生自爆后炸弹入口为`EnemyDog.OnDie`；`DeathBombPrefab`实际指向
  `Assets/Prefabs/Enemies/Misc/Mortar Normal Bomb.prefab`。
- 每个自爆周期实例化3颗`MortarBomb`并调用原生`MortarBomb.Play`。
- 飞行闪电炸弹为Key`4f42214ca5e1b8747935a3a6a50e318e`对应的
  `Assets/Prefabs/Enemies/Misc/Mortar Lightning Bomb.prefab`；根
  MonoScript为`LightningRingMortar : MortarBomb / Assembly-CSharp`。
- 新增51专用`EnemyDog.OnDie`上下文，按`DeathBombsToFire`随机选择槽位。
- 选中槽位实例化原生`LightningRingMortar`，完整转交普通炸弹的发射起点、
  飞行时长、队伍、音效和父节点参数；另外两颗继续原生播放。
- 首次实现曾使用原地`BombLightning`，实机显示它直接出现在落点且无飞行动画。
  根因是该类没有`MoveRock`飞行阶段；现已停用该路线。
- 只过滤精确`Enemy Winter Exploding Dog`；49、50、55等其他
  `EnemyDog`变体不受影响。
- 51自爆同栈导致其他`EnemyDog`死亡时，外层槽位上下文在对方`OnDie`期间
  暂停，避免误计数或替换。
- Release构建0警告0错误；Harmony显式目标261项通过。新增
  `EnemyDog.OnEnable/OnDie`和`MortarBomb.Play`。
- 安装插件SHA-256：
  `F7B57FC9CD89678A00EE4AE0E139E9C3F2E093CB16B480A98747FC96BE1B`，
  与`obj/Release`逐字节一致。
- 待复测：闪电炸弹从起点完整飞行到落点、落地后原版AOE、每次2普通+1闪电、
  随机槽位和狗类变体隔离。
- 2026-11-14 19:25策划确认验收通过，任务关闭。

## 3B75.1序号57三种翻滚（已验收关闭）

2026-11-13 22:46完成实现与Release构建；22:49策划首轮实机未生效。
22:51完成目标名过滤修复并重新构建。

- 近战：精确`<CloseCombatAttack>d__20.MoveNext()`完成后触发`roll`。
- 投弹：`DoThrowMortar`登记本轮请求，`MortarBomb.Play`携带57 Health Owner
  时触发，避免原生投弹协程4秒尾段造成延迟。
- 逃离：57在Idle且玩家进入4单位范围时远离翻滚。
- 只有逃离触发写入`NextEscapeRollTime=Time.time+6`；近战/投弹触发不写入。
- 翻滚使用0.35秒固定目标点`Rigidbody2D.MovePosition`插值，目标距离2单位；
  随后0.30秒`roll-stop`。从开始到收势结束保持无敌，期间屏蔽新的近战和投弹。
- 插件初始化、血战开关、退出清理和目标实例过滤均已接线。
- 成品精确目标包含`EnemyScuttleSwiper.OnEnable/OnDisable`、
  `EnemyScuttleScout.CloseCombatAttack/ShouldMortar/DoThrowMortar`、
  `MortarBomb.Play`及`<CloseCombatAttack>d__20.MoveNext()`、
  `<DoThrowMortar>d__29.MoveNext()`。
- 首轮运行日志：模块初始化和57实例启用正常，`AfterMelee`补丁进入，
  但对象名`#57 Enemy Winter Scout`被身份门槛拒绝；根因是归一化未处理
  `#57 `前缀。原日志保留在
  `.test-captures/3b75.1-runtime.pre-fix.log`。
- 修复版归一化兼容`#57 `，拒绝日志拆分为具体模块/血战/身份/状态原因。
- 22:53复测确认三种翻滚均触发。逃离完成后的日志只显示6秒CD跳过，
  未再出现近战或投弹触发，说明原生其他行为停滞。
- 22:58优化版增加`ActiveRoutine`心跳快照与自动重启；完成翻滚后刷新目标和
  `IdleWait`。旧运行日志保留在
  `.test-captures/3b75.1-runtime.pre-optimization.log`。
- 23:05复测确认watchdog恢复原生AI有效，但每次翻滚实际距离仅
  `0.54-0.55`。Prefab线性阻尼为10，旧击退速度方案无法定距。
- 23:06改为固定起终点的`MovePosition`插值；旧日志保留在
  `.test-captures/3b75.1-runtime.pre-distance-fix.log`。
- 23:10-23:11最新日志审计：26次翻滚开始/完成一一配对，原生AI重启、
  拒绝和停止均为0；State、目标、IdleWait和MortarTimer持续正常。
  未发现异常冻结；4-4.6秒空档与待机、投弹冷却和投弹尾段相符。
- 翻滚距离23/26次为2.00；`0.11 / 1.60 / 1.79`三次受障碍/碰撞截停。
- Release构建`0 warnings / 0 errors`；显式目标253项通过；安装插件与
  `obj/Release`逐字节一致，SHA-256
  `B968F444D76D3851F46BE7D331BA672BE4D90956B57423E21BEC7DA13F6930E0`。
- 运行日志路径：`ModDev/.test-captures/3b75.1-runtime.log`。
- 验收：4单位逃离、2单位位移、全程无敌、原生行为恢复和6秒CD通过；
  策划已确认任务关闭。

## 3B75.0序号57美术资源静态审计（已验收关闭）

2026-11-13完成序号57 `Enemy Winter Scout`的主骨架、皮肤、当前动画和
候选闪避动画审计；策划已确认调查完成，任务关闭。未改玩法、未构建、
未启动游戏。

- 身份：57，Key`9b4c7cbafb099284da7a6d87c0312f66`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Winter Scout.prefab`，根MonoScript
  `EnemyWinterLightningScout / Assembly-CSharp`。
- 主Spine：`Human Enemy / Human.skel`，`Human_Atlas / Human.atlas`，
  纹理页`Human.png`（4096×2048）；默认皮肤`Wolf_Scout`，带盾皮肤
  `Wolf_Scout_Shield`。
- 共享骨架含38个皮肤、109个动画。57当前调用`idle`、`run`、
  `grunt-attack-charge2`、`grunt-attack-impact2`、`throw-bomb`，并由
  `HeadDirectionManager`在轨道1调用四向`Directions/direction-*`姿势。
- 当前未调用的重点资源：`roll`0.3333s、`roll-back`0.3333s、
  `roll-stop`0.5s、`dodge`0.5s、`dodge-attack-anticipate`1.3333s。
- `roll`/`roll-stop`被多种原生人类敌人用于移动位移收势；`dodge`/
  `dodge-attack-anticipate`由`EnemySwordsman.DodgeIE`用于受击闪避；
  `roll-back`在当前反编译程序集中没有直接调用点。
- `Wolf_Scout`皮肤按动作采样均得到10个可见槽位和非零边界；带盾皮肤
  为11个可见槽位，额外显示`Weapons/SmallShield`。
- `EnemyHasShield`配置为一层50%、二层100%刷新盾牌皮肤；57当前受击
  直接回`idle`，没有调用`hurt-front/back`。
- 死亡使用独立静态Sprite Prefab
  `Assets/Prefabs/Enemies/Dead Bodies/Dead Body - Wolf Scout.prefab`；
  预警图标使用独立`warning-icon_SkeletonData.asset`播放
  `warn-start/warn-stop`。
- 证据：`.test-captures/3b75.0-spine/action-report.json`（109项完整动画
  清单）、`Human.skel.skel`、`Human.atlas`。骨架SHA-256
  `CBF8857ACF0F2A039E7EB8EDA8E3328A61C2AEAC8DACB4F311AD3B284B4CDFD5`，
  Atlas SHA-256
  `6B98EA95B7EDD629F12D5793A123C11D734B0443E1D3709168DA5DDA6E67C9BC`。
- 结论：57确有未使用的翻滚和闪避资源，可在`Wolf_Scout`皮肤下播放；
  是否采用及具体行为需策划另立实现任务。

## 3B74.3测试房Boss地板替换（已撤回关闭）

2026-11-13 22:00根据策划反馈撤回Boss地板方案，恢复上一版方格地板并通过
助手实机验证。

- Boss Prefab内`Spriteshapes Ground`只有5个边界`SpriteShapeRenderer`；
  `Room Back Sprite`背景补齐后仍未达到可接受的正式Boss房间观感。
- 已删除Boss背景层、动态材质、按Boss地板渲染边界重定位出生点和镜头的逻辑。
- 已恢复64×64程序化方格地板、`Floor Tile n`生成和退出时
  `floorRoot`/Sprite/Texture销毁。
- 恢复`Ground/sortingOrder=1/z=0`排序。
- 不新增Harmony目标，总计仍为247项。
- 助手实机日志：生成288片方格，范围`(24.26, 47.74, 0.00)`，
  `sortingLayer=Ground`、`sortingOrder=1`、`z=0`；无异常。
- 证据：`.test-captures/3b74.3-reverted-floor.png`。

## 3B74.2序号55围攻半径与狼群死亡强化（已验收关闭）
## 3B74.2序号55围攻半径与狼群死亡强化

2026-11-13完成狼嚎定身、换房清BUFF和+15%速度修复；策划确认验收。

- 身份：55 `Enemy Winter Pack Dog`，Key
  `63b8ac9c9b1f843daab45ba68b8ba2b8`，根MonoScript
  `EnemyDogPack / Assembly-CSharp`。
- 原生`CircleRadius=3`、`PackCircleSpeed=2`、攻击调度5秒。
- 半径按50%扩大至4.5。
- 多只55同场时，每死亡1只，其余55停止围攻移动并逐个按队列播放原生
  `DoHowlRoutine`；结束后恢复围攻并应用`PackCircleSpeed × 1.15^层数`。
- 精确`PickNewAttackingDog`在层数大于0时使用`5 × 0.80^层数`，其余过滤和
  随机选狗逻辑沿用原生。
- 换房事件清除全部累计速度和层数，但保留`CircleRadius=4.5`。
- 若换房发生在狼嚎期间，停止当前狼嚎协程并恢复围攻，避免下一房间沿用定身。
- Harmony目标新增4项后总计247项通过。
- 日志写入`ModDev/.test-captures/3b74.2-runtime.log`。
- 验收：狼嚎定身、强化累计、换房清BUFF、半径保留和离战恢复通过，任务关闭。

## 3B74.1测试房“开关Object”按钮（已验收关闭）

2026-11-13 18:53构建完成；策划确认按钮、数字6和对象切换通过。

- 测试房菜单底部新增原生`MMButton`，点击与主键盘/小键盘数字6调用同一
  `TestRoomController.ToggleTestObjects`。
- 统一控制近战假人`dummyRoot`、远程假人`rangedDummyRoot`和包含7把武器的
  `pickupRoot`。
- 使用根对象`SetActive`切换并保留同一批对象；武器拾取后的延迟重建会应用
  当前隐藏状态。
- 正式地牢调试菜单不创建该按钮；对象未创建时按钮自动不可用。
- 不新增Harmony目标，总计仍为243项。
- 验收：两个假人、全部武器、武器重建隐藏状态和正式菜单隔离通过，任务关闭。

## 3B74.0序号48轴对称镜像弹道

2026-11-13 18:38构建完成，尚未实机验证。

- 身份：48 `Trap Wolf Turret`，Key
  `6be4bf000527c7341beffa3495bd85ac`，Prefab
  `Assets/Prefabs/Enemies/DLC/Trap Wolf Turret.prefab`，根MonoScript
  `EnemyWolfTurret / Assembly-CSharp`。
- 当前Pattern每轮30发、间隔0.05秒、`rowAngle=180`、`AlternateShots=true`；
  原生每次攻击只生成当前侧别曲线。
- Patch精确`EnemyWolfTurret.SpawnArrowPair`，先执行原生当前侧，再翻转
  `AlternateShotSide`执行原生镜像侧；新增弹道的生成偏移和曲线角度均取反。
- 两条弹道复用原生Projectile Prefab、目标位置、Owner、ParentSpine、Team、
  AttackFlags、速度、伤害、曲线和动画。
- Harmony目标新增1项后总计243项通过。
- 日志写入`ModDev/.test-captures/3b74.0-runtime.log`。
- 待验证：同轮双曲线、镜像轴对称、原参数一致、玩家包围感和离战恢复。

## 3B73.1序号41火焰与迫击炮落火（已验收关闭）

2026-11-13 00:02完成近战还原优化；策划确认验收。

- 身份：41 `Enemy Lava Snail Big`，Key
  `81958f02a5d0de3478562f1459337e41`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Lava Snail Big.prefab`，根MonoScript
  `EnemyLavaSnailBig / Assembly-CSharp`。
- 40/41共享火焰生命周期机制已泛化；41路径、近战和迫击炮生成的`TrapLava`
  均取消原生寿命并在精确41 `OnDie`时清理。
- 目标射击替换协程保留原17颗、动画、音效、散布和冷却，并补齐每颗
  `GrenadeBullet`的41 Owner；轰炸30颗沿用原生Owner。
- `GrenadeBullet.DoCollision`后仅对41炮弹生成落火，Prefab取自41
  `LavaTrail`，与路径火焰同尺寸。
- `GrenadeBullet.OnEnable`清空池中上一轮Owner，避免池复用后继承41归属。
- 已删除41 `MeleeAttackRoutine`覆盖，近战恢复原生单次行为。
- Harmony目标新增4项后总计242项通过。
- 日志写入`ModDev/.test-captures/3b73.1-runtime.log`，记录迫击炮落火。
- 验收：41火焰生命周期、迫击炮落火、原生近战恢复和其他来源隔离通过，
  任务关闭。

## 3B73.0序号40路径火焰持续到该40死亡或合体（已验收关闭）

2026-11-12首轮实机后完成两项修复；策划确认验收。

- 身份：40 `Enemy Lava Snail`，Key
  `a80546ec19e24f243a96d6d4ad2b0388`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Lava Snail.prefab`，根MonoScript
  `EnemyLavaSnail / Assembly-CSharp`。
- 路径生成器：40子对象`LavaTrail`，调用`TrapLava.CreateLava`；Prefab
  `Trap Lava Big`根类`TrapLava / Assembly-CSharp`，默认寿命`7.5s`。
- `AreaBurnTick.SetOwner`后仅识别拥有者为精确`EnemyLavaSnail`的火焰实例，
  将实例`lifetime`设为`-1`并挂接内部标记。
- 精确`EnemyLavaSnail.OnDie`和`StartMerge`后停止该40全部路径火焰伤害，
  调用原生`DespawnLava`淡出回收，同时关闭该40的`LavaTrail`生成器。
- 首轮日志记录696次火焰登记，死亡时请求清理625片，无error/exception；
  实际问题是`DisableDamage`会停用火焰根对象，导致1秒视觉动画瞬间跳过。
- 修复版死亡清理改为只禁用`ColliderEvents`组件，保持火焰根对象激活；
  合体双方40在`StartMerge`时分别清理旧火焰。
- 41、其他40和其他来源`TrapLava`不进入本机制；池回收恢复原生寿命。
- 保留原生换房清理，并在离战/插件关闭时清理登记火焰。
- Harmony目标新增3项后总计238项通过。
- 日志写入`ModDev/.test-captures/3b73.0-runtime.log`，记录register、
  ownerClear、despawn和clearAll。
- 验收：死亡清除恢复原生淡出，合体不再永久残留；任务关闭。

## 3B72.0序号28五连炸弹与砸地引爆（已验收关闭）

2026-11-12构建与实机日志验证完成；策划确认高强爆占比、多28同步集中爆炸和
随机落点被原生投掷校准拉近均为设计内表现，任务验收关闭。

- 身份：28 `Enemy Bulb Lamb`，Key
  `346c8af64d6ba4e4a867f03c02a6fd2d`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Bulb Lamb.prefab`，根MonoScript
  `EnemyBulbLamb / Assembly-CSharp`。
- 炸弹：GameObject`Mortar BulbLamb Organ`，Bundle
  `8255217b7ddb25794dc92dc804ee9f40.bundle`，根类
  `KnockableMortarBomb / Assembly-CSharp`。
- 替换原生`ShootProjectileRoutine`：先播放一次攻击动画与音效，等待原生
  `delayBeforeShot`前摇结束后，同帧生成5颗炸弹，修复动画时序倒置。
- 首轮实机反馈五连落点过于规律。22:54改为每颗炸弹在28自身5单位圆内独立
  随机采样，保留最小间距0.8单位；测试房跳过主岛落点收敛。
- 每颗在`SpawnBomb`前写入独立`Random.Range(0f,10f)`落地后爆炸延迟，调用后
  恢复原值。
- 28实例`slamBombSpawnCount 1->0`，砸地不再额外生成炸弹。
- 28生成的炸弹添加内部标记；在砸地实际落地时点仅筛选带标记且已经落地的
  存活炸弹，调用原生`DelayedExplodeCharge`立即引爆。仍在飞行的炸弹不被
  强制引爆，避免落地前出现瞬爆伤害。
- 每个28挂接5秒周期组件；无攻击动画且计时到期时启动原生砸地，任意砸地都会
  重置周期。
- 强制爆炸期间避免当前砸地协程被`OnProjectileDestroyed`提前结束；非28炸弹
  不带标记，不会被引爆。
- 8个28/炸弹相关Harmony目标通过预检：`OnEnable`、`OnDisable`、`AttackSlamRoutine`、
  `CleanupAttackState`、`ShootProjectileRoutine`、
  `ClampProjectileTargetPosition`、`SpawnBomb`、`Explosion.CreateExplosion`。
- 首轮`3b72.0-runtime.log`证明砸地曾强制引爆生成后仅0.217-0.378秒的空中
  炸弹，而原生轨迹为0.75秒；22:54版本增加落地状态门槛。
- 炸弹日志写入`ModDev/.test-captures/3b72.0-runtime.log`，记录spawn、land、
  explode、落点距28距离、砸地跳过的空中炸弹数和`forced=true/false`。
- 待验证：随机落点分布与5单位上限、砸地不引爆空中炸弹、同帧五发、
  0-10秒随机延迟、无砸地新弹、5秒周期、非28隔离和性能。
- 2026-11-12 22:57-22:58日志审计：新版本285次spawn、285次land、285次
  explode一一配对，无重复实例，无错误/异常；120颗空中炸弹在19次砸地中被
  跳过。所有被强爆的251颗均已有落地记录，强制引爆时距落地至少0.045秒，
  未复现空中提前爆炸。
- 同一日志显示251/285（88.1%）炸弹由砸地强爆，自然计时仅34颗；多只28
  同步砸地时曾在约40ms内连续引爆23颗。落点距离为2.507-4.999单位，无越界；
  但原生投掷校准后部分同组落点最近仅约0.25单位，最小间距下限0.8未在最终
  落点中保持。以上作为待策划判断的平衡与可读性风险，不写成任务失败。

## 3B71.1序号27回旋镖血液轨迹

2026-11-12构建完成，尚未实机验证。

- 身份：27 `Enemy Boomerang Hopper`，Key
  `4aa72eafc7b0b824a879ff5bd0e4d4ec`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Boomerang Hopper.prefab`，根MonoScript
  `EnemyBoomerangHopper / Assembly-CSharp`。
- 回旋镖：Key`7e299b084c44c634eafc5905e7809d88`，Prefab
  `Assets/Prefabs/Enemies/Weapons/Arrow Boomerang Hopper.prefab`，根类
  `Projectile / Assembly-CSharp`。
- 成品Harmony目标为`EnemyBoomerangHopper.ThrowBoomerang`；通过精确
  `currentBoomerang`字段取得投掷物。
- 轨迹每`0.20s`且至少移动`0.40`格生成一片血液区；每片沿用原生
  `TrapPoison`碰撞/毒伤，寿命`4s`、缩放`1.10`。
- 视觉复制`Goop Blood/Graphics`并只作用于27生成的实例；池复用时恢复原生
  毒区视觉、寿命与缩放。
- Release构建0警告0错误，Harmony显式目标226项通过，安装DLL与构建产物一致。
- 首次实机未生效；BepInEx日志确认插件、测试房和`spawn 27`成功，但详细
  3B71.1层级缺失。
- 21:38诊断版本新增独立`3b71.1-runtime.log`，区分插件初始化、27 OnEnable、
  ThrowBoomerang前/后、资源加载、轨迹Update、岛内门槛和首次生成。
- 21:39-21:41复测日志确认补丁、资源、轨迹全部进入，失败原因为测试房坐标
  `(993.5, 996.5)`被`BiomeGenerator.PointWithinIsland`拒绝。
- 21:42修复版在测试房改用`TryGetWalkableBounds`，正常地牢保留原生岛内判断；
  构建0警告0错误，Harmony显式目标227项，安装DLL与产物一致。
- 2026-11-12 21:45测试房复测：27 OnEnable、ThrowBoomerang、资源与轨迹均正常；
  第一片血池成功生成于`(994.74, 997.01)`，寿命`4s`、缩放`1.10`，但画面
  不可见。
- 同日正常地牢复测：血液轨迹显示正常，策划明确验收。
- 最终原因：`ObjectPool.Spawn`使用`transform.localPosition = position`；
  原生`TrapPoison.CreatePoison`之后会把世界坐标重新写回，本实现遗漏该步。
  测试房父节点约在`(1000,1000)`，血池实际被放到约`(1994,1997)`而离开镜头。
  正常地牢父节点接近原点，所以正式玩法显示正常。
- 按策划要求停止修改，任务验收关闭。

## 3B71.0持续伤害区域静态调查（已验收关闭）

2026-11-12完成，未修改可执行代码，无需构建，未启动游戏。策划已确认调查
结论与可行性评估可验收。

- 原生毒区：Key`3044224ac38fd07418983f78e09ccbfd`，Prefab
  `Assets/Prefabs/Enemies/Misc/Trap Poison.prefab`，Bundle
  `c6b33e91dc362ec85a9d8300e715a0f6.bundle`，根类
  `TrapPoison / Assembly-CSharp`；进入`AddPoison`，离开`RemovePoison`。
- 原生熔岩区：Key`72cf3cf581c1a054a80ade1222497052`，Prefab
  `Assets/Prefabs/Enemies/Misc/Trap Lava Big.prefab`，Bundle同上，
  根类`TrapLava`，伤害组件`AreaBurnTick`。
- 血液地面`Goop Blood`：Key`decbf02db0606f645a666ce9e8984940`，Prefab
  `Assets/Prefabs/Enemies/Misc/Goop Blood.prefab`，Bundle
  `758080a3e6090e4ce9c0f490781df6b5.bundle`，类
  `GoopBlood / Assembly-CSharp`；Prefab无Collider，类无触发或伤害入口，
  当前反编译代码无生成调用点。
- 血墙：Key`af75796259a5d9a4986342276377e0eb`，Prefab
  `Assets/Prefabs/Structures/Other/Blood Wall.prefab`；由26号
  `EnemyBloodWaller`生成，并通过子对象`ColliderEvents`调用`DealDamage`。
  它是敌人攻击形成的可破坏墙，不是血液池。
- 结论：没有原生持续伤害血液地面区；复用毒区/熔岩区的碰撞与逻辑并替换
  `Goop Blood`视觉子树可行，但会继承毒或燃烧玩法语义。详细证据见
  `TASKS/3B71.0.md`。

## 3B69/70系列交付验收

2026-11-12策划确认以下图鉴与推荐强化方案交付物通过。验收不表示推荐强化
已经实现；具体实现须另立任务。

### 3B69.0大Boss/小Boss图鉴

- 7个大Boss、51个小Boss，共58项；4个工作表、4个筛选表、58张外观图。
- 资源审计66行；Addressable Key唯一，公式错误0项。
- 交付SHA-256：
  `B5834DE6DC5EE9254B6016D15186CBE757C32C1C3A2EFA9AE9CD8AD3F4438CC4`。

### 3B70.0毛纺图鉴

- 当前菜单31项：玩法/能力15、纯外观15、山羊形态1；另列4个休眠定义。
- 4个工作表、4个筛选表、31张真实图标；公式错误0项。
- 交付SHA-256：
  `594BED256F414F4777F2D642A13A9FD9AB8AE5CDCDF35B63C497CC72538392FB`。

### 3B70.1塔罗图鉴

- 104项代码定义，其中85项正式图鉴、19项非正式定义。
- 主表`A6:R110`，B列90张真实卡面；14项无可用卡面保持空白。
- 4个工作表、4个筛选表、90个图片对象；公式错误0项。
- 交付SHA-256：
  `6F0F2F290BAFE9165434772CF2F1A0007080A877DE2646E82895E8F8AE18B3E7`。

### 3B70.2圣物图鉴

- 85个`RelicType`值中，72个有实际`RelicData`资产并进入主图鉴。
- 普通38、祝福6、诅咒5、腐化8、合作5、DLC火焰/冰霜10。
- 主表`A6:Q78`，72张真实图标；资源审计85行、21条推荐方案。
- 公式错误0项，原生媒体文件72个。
- 交付SHA-256：
  `88C869C30A60E1BE78A2EC240BC51C864CF6AC5B649860B2D1DEFEAB40A7FC94`。

## 其他近期验收

- `3B68.0`已通过：10前摇`0.5s`、炸弹组冷却`2.5s`、每组5颗、间隔`0.3s`、
  投掷动画`0.4s`。
- `3B67.0`已通过：69落地`0.01x`反比例恢复、`0.3s`结束、重叠重算。
- `3B66.2`已通过：64弹数16、GravSpeed`-9.6`、MoveSpeed`6`、Arc`30°`。
- `3B66.1`已通过：63距离`8-16`、等待`1s`、尖刺碰撞`0.8-2.8s`；
  65在玩家当前位置出土、等待`1.5s`。
- `3B65.0`已通过：正式地牢调试菜单、100%暴击与spawn控制台。
- `3BAI1.0`已通过：测试房AI山羊生成、关闭和约两格跟随。
- `3B62.0`已通过：70每轮5颗/速度9；71每轮24颗/15°；玩家命中不中断本轮。
- `3B60.2/3B60.3`已通过：100体节生命、毒区、命中退出与5秒逐节再生。

## 关键身份链

- 63：Key`4d3dd14b9706744a598560d205293075`，Prefab
  `Enemy Forest Burrowing Spiker Worm`，根类`EnemyWormTurret / Assembly-CSharp`。
- 64：Key`8c7b00f74009f4214b15fef408c9dcd8`，Prefab
  `Enemy Forest Burrowing Worm`，根类`EnemyWormTurret / Assembly-CSharp`。
- 65：Key`1e0c7395c2afd204896e220c1de4b2fa`，Prefab
  `Enemy Forest Burrowing Worm Chaser`，根类同上。
- 63/65共用`Enemy Forest Burrowing Spiker Worm Trail`；64使用原生
  `GrenadeBullet`射击流程。

## 当前风险

- `3B72.0`未实机：同帧五发负载、0-10秒随机爆炸、5秒周期砸地时序和性能未确认。
- `3B71.1`已验收：正常地牢可见且可用；测试房坐标偏移原因已查明但不修复。
- `3B71.1-DIAG`运行日志与诊断路径仍在，发布前需统一清理。
- `3B64.0`未实机：游戏原生难度即时变化，3BMod功能快照需重载存档后更新。
- `3B63.0`已终止、未验收：测试房土堆/尖刺可见性问题仍未解决。
- 63长尖刺受玩家约1秒无敌限制；持续站在同一段中不会连续扣血。
- 65远端目标每帧校正，可能出现加速/终点修正观感，且无额外A*绕障。
- 100仍受`EnablePausedEnemyPrototypes=true`控制。
- `EnableRuntimeTraces=true`产生大量日志，发布前需关闭并清理临时诊断。
- 正式调试菜单和测试房是开发功能，发布前必须屏蔽。
- 手柄导航、提示、焦点和物理设备回归尚未统一完成。

## 测试准备

- `EnableTestRoom=true`
- `EnableRuntimeTraces=true`
- `EnablePausedEnemyPrototypes=true`
- `EnableVerboseRuntimeLogs=false`

玩法测试由策划执行；助手不自行进入测试房、生成敌人、操作角色或读写正式存档。
