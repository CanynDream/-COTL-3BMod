# 3BMod 验证记录

最后更新：2026-11-10 01:05（Asia/Shanghai）

本文件保存当前构建、近期验收基线和证据索引。完整逐轮日志、反编译细节和
历史构建哈希见
`docs/archive/2026-11-09-context-compression/VERIFICATION.pre-compression.md`；
各任务的可执行验收步骤仍以`TASKS/<id>.md`为准。

## 状态定义

- **已通过**：有策划实机验收或明确指定的等效证据。
- **部分通过**：只覆盖部分武器、输入、场景或已知子问题。
- **未验证**：现有证据不能确认。

## 当前构建

- 当前构建：`3B59.0`，2026-11-10 01:01 Release；已由策划实机验收。
- 插件与patcher：`0 warnings / 0 errors`。
- 插件SHA-256：
  `96E66F6E1F14909570181AD9D77E0901A32B6C5430372F3B085F0021A1F23CB3`
- patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`
- 安装DLL与`obj/Release`产物逐字节一致。
- 最后实机验证：2026-11-10 01:05，策划验收`3B59.0`。
- 存档：3BMod玩法不读取或写入正式存档。

## 近期验收基线

| 任务 | 状态 | 关键结果 |
|---|---|---|
| `3B59.0` | 已通过 | 95三连发；四合一按斜向/横竖/斜向交错分裂 |
| `3B58.2` | 已通过 | 96对称37.5%弯曲、速度6-8反比例梯度 |
| `3B58.1` | 已通过 | 保持96八发弧线首尾，内部填充到21颗 |
| `3B58.0` | 已通过 | 96单波8颗、左右各扩2颗，波间间隔缩短20% |
| `3B57.1` | 已通过 | 94受到玩家两次普通命中或一次重击时立即跳跃，跳过硬直 |
| `3B57.0` | 已通过 | 94索敌半径4.5、跳距6格、浮空时间约0.5秒 |
| `3B56.0` | 已通过 | 81/82正反各10发，两侧预警与方向同步 |
| `3B55.0` | 已通过 | 87额外84；传送起点和稳定落点各1只89 |
| `3B54.0` | 已通过 | 86固定三轮循环，原生召唤表现，爆炸减伤90% |
| `3B53.1` | 已通过 | 88/89/90死亡弹幕8/4/16发，玩家触发爆炸可伤害玩家 |
| `3B52.2` | 已通过 | 84制导60°/s；85爆炸3.0、冲刺0.4、反击可伤玩家 |
| `3B52.1` | 已通过 | 84受击反向短击退，85受击立即爆炸 |
| `3B52.0` | 已通过 | 84/85冲刺首帧与全过程弱制导 |
| `3B51.1` | 已通过 | 83两波六向尖刺，第二波反向偏转并立即入土 |
| `3B50.0` | 已通过 | Hammer重击360°判定、速度曲线和近死概率 |

## 3B57.1证据

- 精确目标：94 `Enemy Forest Patrol Worm Variant`。
- 身份链：Key`19948de4d578fee45a381d99751a0267` -> Prefab ->
  MonoScript`-4290209327937486783` -> `EnemyPatroller / Assembly-CSharp`。
- 成品反编译确认`EnemyPatroller.OnHit`前缀、普通命中计数2、重击首击触发、
  `StopAllCoroutines`、`ApplyingForce/DisableForces`复位和直接调用
  `DiveMoveRoutine`。
- 玩家来源覆盖直接/父级`PlayerFarming`、投掷斧、投掷匕首、
  `Projectile.Owner`和`Health.GetSpellOwner`；敌方/元素/环境伤害不累计。
- 运行证据：`.test-captures/3b57.1-runtime.log`。

## 3B58.2当前证据

**已通过（策划实机验收）**

- 21颗数量保持；弧线为对称`-26.25°..+26.25°`，角度使用37.5%二次权重：
  `shapedDistance=0.625t+0.375t²`。
- 中心索引10使用8速，两端索引0/20使用6速。
- 其余速度按`4/(1+t)+4`，其中`t=abs(index-10)/10`；左右对称。
- 波间2.4秒、伤害、阵营、Owner、Aiming、动画、音效和击退不变。
- 成品反编译确认Base6/Center8、对称`±26.25°`和
  `0.625t+0.375t²`角度映射。
- 运行证据：`.test-captures/3b58.2-runtime.log`。

## 3B59.0当前证据

- 95使用`EnemyScuttleTurret`，其`Arrow`引用为
  `Assets/Prefabs/Enemies/Weapons/Arrow Split.prefab`。
- `Arrow Split`根对象只有一个`ProjectileSplit`、一个
  `CircleCollider2D`和一个`Rigidbody2D`。
- 四个可见弹体是根对象下四个子Transform；没有独立根碰撞或Projectile脚本。
- 飞行阶段四颗视觉子对象共享根速度、寿命、碰撞、伤害、阵营和Owner，
  因此是一个完整个体。
- 寿命结束时`ProjectileSplit.EndOfLife`才按`NumSplit=4`生成四颗独立Arrow。
- 当前对精确95发射3颗Arrow Split，间隔1.0秒。
- 三颗分裂起始角依次为45°、0°、45°，生成斜向、横竖、斜向四发。
- 运行时标记只作用于95生成的ProjectileSplit；OnDisable和离战清理，
  非血战或插件关闭时回退原生45°斜向分裂。
- 第二发首轮出现8方向；根因是基类`Projectile.EndOfLife`反射调用仍虚分派并
  重入原生斜向分裂。当前改为非虚`DestroyProjectile(false)`，只生成4颗。
- 2026-11-10策划完成复测并验收3B59.0。
- 成品反编译确认`BurstShots=3`、`BurstInterval=1.0`、
  `SplitProjectileCount=4`及两个Harmony前缀。
- 运行证据：`.test-captures/3b59.0-runtime.log`。

## 3B58.1证据

**已通过（策划实机验收）**

- 3B58.0已验收弧线首尾为目标方向`-30°..+22.5°`，总跨度52.5°。
- 当前在闭区间内均匀生成21颗，步长`52.5/20=2.625°`。
- 自定义循环替换私有`ShootArrowRoutine`，保留Aiming、红白闪烁、镜头抖动、
  射击动画、音效、Arrow/Projectile、速度6、阵营、Owner和击退。
- 补齐原生`IdleWait=1s`、`Shooting`和`ShootDelay`状态；波间间隔继续使用
  3B58.0的2.4秒。
- 成品反编译确认21发定义、`-30°..+22.5°`、2.625°步长和
  `ShootArrowRoutine`前缀替换。
- 运行证据：`.test-captures/3b58.1-runtime.log`。
- 2026-11-10策划明确验收3B58.1的21发均匀填充。

## 3B58.0证据

**已通过（策划实机验收）**

- 精确目标：96 `Enemy Forest Scuttle Turret`。
- 身份链：Key`cecc53cc5f9c84bf6a9811ad09b04905` -> Prefab ->
  MonoScript`521736926137917637` -> `EnemyScuttleTurret / Assembly-CSharp`。
- 原生4发、`AngleArc=30`、步长7.5°、波间隔3.0秒、片间隔0.01秒。
- 当前实例改为8发、60°、步长7.5°，等价于原4发左右各扩展2发；
  波间`ShootDelayTime=2.4s`。
- 成品反编译确认8发/60°、0.8波间倍率、`ShootDelay`恢复和
  `EnemyScuttleTurret.Awake/OnEnable/OnDisable`补丁。
- 运行证据：`.test-captures/3b58.0-runtime.log`。
- 2026-11-09策划明确验收3B58.0的8发弧线和2.4秒波间间隔。

## 3B57.0证据

- 94原生`AttackTriggerRange=3`、跳距4格、`MoveSpeed=6`；
  当前实例为4.5、6格、移动速度12。
- `GetNewPlayerPosition`仅对血战94使用6格落点，并保留房间边界与物理可达性
  检查；开放区域浮空时间约`0.667s -> 0.5s`。
- 离战、禁用和对象池复用时恢复原生字段。
- 运行证据：`.test-captures/3b57.0-runtime.log`。

## 3B56.0证据

- 81/82原生`ShotsToFire=5`；当前每拍正反各1枚，共10拍、20枚。
- 81动态方向、82强制向右；保留Arrow、Projectile、速度6、阵营、Owner、
  动画、瞄准和冷却。
- 反向预警复制原生Aiming，旋转180°，同步Sprite、颜色闪烁和UI隐藏。
- 运行证据：`.test-captures/3b56.0-runtime.log`。

## 3B55.0证据

- 87的MonoScript为`EnemyBlueJellySpawner`，与86同脚本不同Prefab。
- `spawning`边沿额外生成84；传送开始记录起点，`teleporting=false`后读取稳定
  落点，最终位移超过`0.1`才生成终点89。
- 89使用精确Prefab、原生Exploder生命周期和3B53.1死亡弹幕。
- 运行证据：`.test-captures/3b55.0-runtime.log`。

## 3B54.0/3B53.1证据

- 86固定`89×5 -> 88×3 -> 90×1`，从自身位置按玩家方向等分360°吐射；
  本批生成后立即推进轮次，冷却中传送不会重复上一轮。
- 86只对原生`Explosion`最终即时伤害应用10%；离战恢复原生1-2只89。
- 88/89/90死亡弹幕全部在死亡点快照同点生成；89菱形4发、88四角星8发、
  90八角星16发；星尖速度4.0、内凹2.4、伤害0.5。
- 运行证据：`.test-captures/3b54.0-runtime.log`及
  `.test-captures/3b53.1-*`。

## 更早证据索引

- 41-50系列：Hopper、蜘蛛、武器重击、测试房及难度系统。
- 39-40系列：测试房、弓手、飞行冲撞怪和Hammer早期强化。
- 31-38系列：血战难度、全小怪图鉴、测试房控制台、守卫和弓手演进。
- 3B48/3B49为暂停任务，不得把当时实验参数视为最终验收。
- 完整历史原文：
  `docs/archive/2026-11-09-context-compression/VERIFICATION.pre-compression.md`

## 复验原则

- 验证前固定任务范围，不把工作树累计diff当成单任务diff。
- 构建成功后必须再核对安装DLL哈希、成品装配和精确目标类型。
- 实机失败时先用项目内运行日志区分插件、组件、补丁和业务门槛。
- 未收到策划反馈或指定证据时，状态不得升为“已通过”。
