# 3BMod 开发工作日志

最后更新：2026-11-11 22:53（Asia/Shanghai）

本文件只保留近期开发历史。压缩前全文：
`docs/archive/2026-11-10-context-compression/WORKLOG.pre-compression.md`

## 2026-11-11 22:53 - 验收关闭3B66.2

- 策划实机确认64强化通过：弹数16、落地速度+20%、钻地时间-50%、
  弹道扇形30°。
- 3B66.2关闭，当前参数作为后续平衡基线。

## 2026-11-11 22:45 - 优化3B66.2

- 64保持`DistanceRange=(4,8)`，`MoveSpeed`由3改为6，钻地移动时间缩短50%。
- 64 `Arc`由20°乘以1.5改为30°，保持原`RandomArcOffset(-5,5)`。
- 弹数仍16、`GravSpeed=-9.6`；全部实例字段在离战/禁用时恢复。
- Release插件与patcher均`0 warnings / 0 errors`，Harmony预检220项；安装
  插件SHA-256为
  `30E0BD36D57FEFD12EAE497D1C041271A73D865B312651E999B62483C1F72206`。
- 尚未启动游戏，等待策划验证。

## 2026-11-11 22:40 - 验收3B66.1并构建3B66.2

- 策划确认3B66.1验收通过，关闭任务。
- 64身份链确认：Key`8c7b...`、Prefab`Enemy Forest Burrowing Worm`、
  根MonoScript`EnemyWormTurret / Assembly-CSharp`；原值弹数8、GravSpeed-8。
- 新增64实例覆盖：弹数×2、GravSpeed×1.2，离战/禁用恢复；仅精确Prefab。
- Release插件与patcher均`0 warnings / 0 errors`，Harmony预检220项；安装
  插件SHA-256为
  `7F9CED08842B4A9D8C5D03708D45BD567550F54E60FE1A957B62B11206CC9417`。
- 3B66.2尚未启动游戏，等待策划验证。

## 2026-11-11 22:32 - 修正63钻地距离

- 按策划澄清保持63 `MoveSpeed=5.0`，将实例`DistanceRange`从`(4,8)`
  乘以2为`(8,16)`；离战/禁用时恢复。
- 63尖刺动画timeScale=0.25，伤害碰撞窗口0.8-2.8秒与动画阶段同步。
- 22:32 Release插件与patcher均`0 warnings / 0 errors`，Harmony预检220项；
  安装插件SHA-256为
  `CC2C874C0977D11508C2BB08A02C86D7ABD5B13FDEAF520410D94F57DF53939F`。
- 尚未启动游戏。

## 2026-11-11 22:18 - 63尖刺再次翻倍

- 63尖刺伤害碰撞延续时间从1.0秒再提升到2.0秒，开启窗口为0.2-2.2秒。
- Spine动画timeScale从0.5再降到0.25，视觉总持续时间为原生的4倍。
- 22:18 Release插件与patcher均`0 warnings / 0 errors`，Harmony预检220项；
  安装插件SHA-256为
  `78878EB0CC0E0FA53D5FDB4D8092A2EC54EB3D38E51B3C1495B8B55CF620F3A6`。
- 尚未启动游戏，等待策划复验。

## 2026-11-11 22:15 - 解释63伤害与65加速

- 63轨迹视觉和碰撞窗口均延长到约1.2秒结束，但玩家受击后原生untouchable
  约1秒；同一次首次命中无法在延长段再次扣血，需先离开无敌再重新进入。
- 若要求延长段强制叠加伤害，需要新任务明确允许绕过玩家无敌，当前不修改。
- 65没有修改MoveSpeed；加速来自每帧更新目标位置、原生Distance/MoveSpeed
  固定时长和SmoothStep缓动，峰值沿线速度约4.5世界单位/秒，终点赋值会
  放大远距离收尾观感。
- 本说明不修改代码或参数，等待策划决定65观感是否保留。

## 2026-11-11 22:01 - 二次优化3B66.1

- 63保持`MoveSpeed=5.0`、`MoveDelay=1.0`；新增63轨迹时长标记，伤害窗口
  由0.5秒延长到1.0秒，Spine动画timeScale=0.5以延长视觉持续时间。
- 65目标落点由距玩家2.0单位改为玩家当前坐标，仍每帧更新；MoveDelay保持1.5。
- 首轮构建因把`AddComponent`错误调用在轨迹组件而非GameObject上失败；
  修正后通过。
- 22:01 Release插件与patcher均`0 warnings / 0 errors`，Harmony预检220项；
  安装插件SHA-256为
  `8B4B4469C8BB5E405A8C7EA465B5E0144FF6ED326EAE5A27542952B0202770D9`。
- 尚未启动游戏，等待策划验证63尖刺和65当前位置出土。

## 2026-11-11 21:52 - 优化3B66.1参数

- 63改为固定`MoveSpeed=5.0`、`MoveDelay=1.0`。
- 65保持永久追踪，并新增`GetNewTargetPosition`后置：地下目标落点校正到距
  玩家`2.0`世界单位；Update持续更新目标。`MoveDelay=1.5`，较原生3.0缩短50%。
- 21:52 Release插件与patcher均`0 warnings / 0 errors`，Harmony预检219项；
  安装插件SHA-256为
  `0D54B3F87D8CE6F672E2B2A5372ECDBCBFCB6A3590C44FB7E4E3B0A267F14038`。
- 尚未启动游戏，等待策划验证。

## 2026-11-11 21:42 - 实现3B66.1

- 新增`EnemyWormTurretVariantMechanic`，只处理精确Prefab名称63和65。
- 63：`MoveSpeed`原生值×2，`MoveDelay`原生值×0.5；“出地时间”按现有
  `MoveDelay`口径实现。
- 65：`ChanceToPathTowardsPlayer=1`、`MinimumPlayerDistance=0`、
  `DistanceToPathTowardsPlayer=999`、`VisionRange=999`；保留原生1.5-3步长、
  射线检查和移动协程。
- OnEnable/Update/OnDisable维护并恢复实例字段；接入血战开关和插件关闭。
- Release插件与patcher均`0 warnings / 0 errors`，Harmony预检218项；安装
  插件SHA-256为
  `B9965BC3CB44F8DD0012B56325C684DFE10B43D288C062EFA2C1B9F7C1B53890`。
- 尚未启动游戏，等待策划实机验证。

## 2026-11-11 21:32 - 3B66.0分析63与65差异

- 完成Addressables、Prefab根对象和MonoScript身份链：63/65都使用
  `EnemyWormTurret / Assembly-CSharp`、`TurretSpiker` Skin和同一伤害轨迹。
- 读出Prefab字段：63 `ChanceToPathTowardsPlayer=0`随机游走；65为`1.0`，
  `DistanceToPathTowardsPlayer=99`，`MaxMoveDistance=(1.5,3.0)`，在距离>3时
  朝玩家方向重复选点。
- 两者`Shoots=0`、`canSpikeCircle=0`、移速/等待/随机距离相同，因此短时间
  观察和伤害反馈会非常接近。
- 63允许敌人修饰且无照明；65不允许修饰、带照明/材质覆盖及血液反馈。
- 本任务仅静态分析，没有源码或资产修改；等待策划远距离实机确认。

## 2026-11-11 21:20 - 验收关闭3B65.0

- 策划确认正式地牢调试菜单和spawn控制台可以使用，3B65.0通过。
- 正确根因是调试控制器单例被场景销毁后未重建；改由已确认运行的
  `TestRoomController.Tick`驱动并在Tick入口自动重建。
- 临时`[DEBUG-3B65]`前缀已清理为`[3B65.0]`，保留地牢门禁、自动重建和必要
  生命周期日志。
- 最终Release插件与patcher均`0 warnings / 0 errors`，Harmony预检215项；
  安装插件SHA-256为
  `9A82099EEC365E97AECA73F6967239D6CFCF60BA3FE706E2E26EDE1F755F2B9D`。

## 2026-11-11 21:11 - 3B65.0自动重建调试单例

- 21:07日志仍无门禁日志；成品IL确认`TestRoomController.Tick`调用存在。
- 因而问题缩小到`BloodyBattleDebugMenuController.Tick()`入口：
  静态单例已是Unity假空对象，原代码直接返回。
- 21:11版在Tick入口输出`instanceAlive`，单例为空时立即重建，再运行门禁。
- 21:11 Release插件与patcher均`0 warnings / 0 errors`，Harmony预检215项；
  安装插件SHA-256为
  `D68A1082EC0523AB62F873BA3114B9D26A4B12870D965E5226365DA9C67E141D`。

## 2026-11-11 21:07 - 3B65.0改由TestRoomController驱动

- 21:02复验日志仍只有`formal debug controller created`，没有门禁日志；
  `Plugin.Update`在当前运行环境未推进控制器。
- 日志中`TestRoomController.Update active`明确执行，因此把正式菜单控制器
  接入其已验证的`Tick()`；该对象为`DontDestroyOnLoad`，并继续限制为正式地牢。
- 21:07 Release插件与patcher均`0 warnings / 0 errors`，Harmony预检215项；
  安装插件SHA-256为
  `07B3CE27A1362A480B728C4569E2D14C32C8A2578AB81104CE308C5F18737E47`。
- 等待策划重启并进入地牢复验。

## 2026-11-11 21:02 - 3B65.0定位控制器未Tick

- 最新日志证明：插件加载、血战快照开启、正式调试控制器对象创建，但没有首条
  `[DEBUG-3B65] controller gate changed`，说明控制器自身`Update`没有执行。
- 菜单、Canvas和spawn输入层均未进入；`spawn`未生效是同一上游问题的结果。
- 修复为由`Plugin.Update`显式调用`BloodyBattleDebugMenuController.Tick()`，
  不再依赖组件自身`Update`。
- 按策划澄清把正式菜单限制为`GameManager.IsDungeon`，只在真实地牢显示。
- 21:02 Release插件与patcher均`0 warnings / 0 errors`，Harmony预检215项；
  安装插件SHA-256为
  `F34C541FEE12A43D418C90544F1D9F95D5DB0A3CDC6BD7E4EFEDCBDF68E1DA44`。
- 等待策划重启并进入正式地牢复验。

## 2026-11-11 20:57 - 3B65.0实机未生效与分层诊断

- 策划反馈正常游戏中菜单和控制台均未出现/生效。
- `BepInEx/LogOutput.log`确认：插件加载成功，读档后
  `3BMod active mode enabled; selected=102; reason=save loaded`，无3B65相关
  异常或Canvas/字体错误。
- 现有日志不能区分控制器未创建、控制器门禁拒绝、菜单创建失败和输入未进入。
- 新增`[DEBUG-3B65]`日志：控制器创建、门禁状态变化、菜单初始化失败/成功、
  控制台打开/关闭和命令提交。
- 20:57 Release构建通过，插件与patcher均`0 warnings / 0 errors`，Harmony
  预检215项；诊断插件SHA-256为
  `86369BACC0CDC1F35A27EA8C04818F65522A549B8941FF943636A9F4B6D1928E`。
- 等待策划下一轮启动后提供日志；未启动游戏。

## 2026-11-11 20:48 - 3B65.0补充正式spawn控制台

- 正式血战调试菜单新增`Enter`控制台入口，支持图鉴序号、`barrier`、`dvd`、
  `eye`四类命令。
- `TestRoomSpawnConsole`从直接绑定`TestRoomController`改为宿主播口委托，
  测试房和正式游戏共用命令解析、历史和GUI。
- 正式宿主使用同一Addressables敌人目录、出生保护、DVD屏障组配置和资源
  句柄；场景切换时停止协程、销毁刷怪根并释放句柄。
- 首轮构建因方法组空传播和未使用委托字段失败；改为显式条件委托后通过。
- 最终Release插件与patcher均`0 warnings / 0 errors`，Harmony预检215项；
  安装插件SHA-256为
  `0B73C38E9678A15A886BF380B92223897D6E416D015040054699466B33F73F0C`。
- 尚未启动游戏，等待策划验证正式菜单和四条spawn路径。

## 2026-11-11 20:41 - 3B65.0正式游戏调试菜单构建

- 正常血战流程新增`3BMOD / 血战调试`左上角菜单；首版只开放
  `1`/小键盘`1`切换100%暴击。
- 正式游戏分支隐藏并禁用难度切换、假人、炮塔、AI山羊和塔罗/圣物项目，
  避免绕过3B64.0或主动修改正式存档。
- 新增持续控制器，按血战活动快照和当前玩家创建/重建菜单；主界面、非血战、
  测试房和无玩家时清理。
- Release插件与patcher均`0 warnings / 0 errors`，Harmony目标预检215项通过；
  安装插件SHA-256为
  `A2051E3FCCF2879C4286556A5FBAEDEF73817950D2799E04CF4E30424FA4F64C`。
- 尚未启动游戏，等待策划实机验证。

## 2026-11-11 20:33 - 验收关闭3BAI1.0

- 策划确认`3BAI1.0`验收通过并关闭。
- 已接受的基线为：测试房按`I`生成/关闭原生 AI 山羊，AI 只跟随玩家一并
  保持约两格距离。
- 不继续在本任务扩展攻击、绕障、指令或升级；后续 AI 行为另立任务。

## 2026-11-11 19:09 - 3BAI1.0跟随原型构建

- 建立`3BAI1.0`，范围限定为测试房内原生二号山羊的生成、开关与两格跟随。
- 新增`TestRoomAiGoatController`；使用
  `CoopManager.SpawnCoopPlayer(1, false, -1f)`生成山羊，设置
  `temporaryDisableRemoval=true`避免无真实二号设备时被原生移除。
- 跟随距离按测试房每格`2.0`世界单位计算为`4.0`；超过`4.35`接近，
  低于`3.65`后退，死区避免抖动。
- Harmony只拦截AI山羊的`GetHorizontalAxis/GetVerticalAxis`；攻击、交互、
  拾取、法术、菜单和其他玩家仍走原生输入。
- 测试房菜单新增`[ I ] AI Goat`状态；关闭或离房时恢复合作临时标志、
  关闭`CoopActive`、恢复主玩家并重新加载难度。
- 首轮构建因`Vector3 - Vector2 * float`二义性失败；显式转换后第二次Release
  构建成功，插件与patcher均`0 warnings / 0 errors`。
- Harmony目标预检215项通过；成品反编译确认两个移动目标与编译常量`4.0`。
- 安装插件SHA-256为
  `34B4631F8C6E44E66EE557D46FDAFE166E38D4C965B08208909609362FCE9884`，
  与`obj/Release`一致。
- 未启动游戏；等待策划验证生成、跟随、关闭重开和离房清理。

## 2026-11-11 19:02 - 暂缓3B64.0

- 策划要求先按下不表，之后实机测试再观察难度快照方案是否生效。
- 保留当前实现、Release构建和安装产物，不继续修改或主动请测。

## 2026-11-11 18:26 - 3B64.0实现并构建

- 策划确定：正常地牢/基地中修改难度后，必须退出到主界面并重新加载存档，
  才开启或关闭血战功能集；测试房开发期忽略该限制。
- `BloodyBattleDifficulty.IsEnabled`改为读取活动快照，不再实时读取
  `PrimaryDifficulty`。
- 读档完成和主界面进入游戏时应用最新选择；主界面只清理旧会话；
  `ForceDifficulty`在正常游戏中只记录延后状态，测试房内保持即时切换。
- 首次构建因Harmony特性不能使用`Type.EmptyTypes`常量失败；改为
  `new Type[0]`后成功。
- 18:25 Release插件与patcher均`0 warnings / 0 errors`；Harmony目标预检
  213项通过。安装插件SHA-256为
  `9DE95530511F1AF660DD354268F28D8ACF7C32A01A5489E4A26F9A88214BC1B7`。
- 尚未启动游戏，等待策划验证存档重载、普通换房/日切和测试房路径。

## 2026-11-11 18:13 - 3B64.0加载触发统计

- 游戏程序集共有111个`MMTransition.Play`调用点和93个调用方法，另有2个直接
  `SceneManager.LoadScene`：`GameManager.QuitToMenu`、`EndCurrentDay`。
- `Play`不等于加载：同时包含纯淡入淡出、回调、房间重建和真实场景替换。
- 真实场景替换共同经过`MMTransition.LoadScene()`：先Single加载
  `BufferScene`，清理对象池/地图/资源，再Single加载目标；一次替换至少产生
  Buffer和目标两次`sceneLoaded`。
- `SaveAndLoad.Load`是同步数据/MetaData加载；`BiomeBaseManager.OnEnable`
  可能在基地场景启用后补读，故数据加载和场景加载不能混为同一事件。
- 推荐在`MMTransition.LoadScene()`前置 seam 读取转换 Callback 后的最新存档
  状态并应用，另覆盖两个直载入口；`sceneLoaded`只用于诊断。
- 推荐接受每次实际场景替换都作为边界，包括地牢换房；选择未变化时幂等跳过。
  不推荐维护“首次进地牢”特判。当前仍为设计评审，未改源码、未构建。

## 2026-11-11 18:04 - 建立3B64.0加载边界方案

- 策划提议难度切换只在游戏加载边界更新血战配置。
- 评估结论：方向正确，但必须拆分“已选择难度”和“本局实际生效快照”；
  仅延迟`RefreshState`无效，因为现有107处门控直接读取实时
  `DifficultyManager.PrimaryDifficulty`。
- 当前每场景`OnSceneLoaded`强制刷新会让同一地牢换房也重算，不符合目标。
- 测试房依赖即时切换，需要显式测试旁路；插件卸载仍必须立即清理。
- 3B64.0已建立为设计评审任务，等待策划确认原生难度是否同延迟，以及同局
  换房不重算的边界。未修改源码、未构建、未实机测试。

## 2026-11-11 00:46 - 终止3B63.0

- 策划要求终止3B63.0并转正式游戏环境验证。
- 任务以“已终止、未验收”状态关闭；当前分层诊断版和日志证据保留，
  不标记为修复。
- 助手停止继续实现和实机请测，未启动游戏、未操作正式存档。

## 2026-11-11 00:44 - 3B63.0策划否定与分层诊断

- 策划确认63在测试房仍没有原生土堆和伤害尖刺；正常环境有可造成伤害的尖刺。
  前一轮根据组件开启和自动截图作出的“画面已恢复”判断撤回。
- 静态解剖确认伤害尖刺就是`EnemyWormTurret.SpawnTrails()`生成的目标轨迹
  Prefab；63的`Damage Collider`子对象带层11的Trigger
  `CircleCollider2D`和`ColliderEvents`。
- `EnemyBurrowingTrail.OnEnable`先关闭伤害碰撞器，`EnableColliderIE`
  在Prefab配置的`0.2s`后开启，保持约`0.5s`；这不是独立攻击Prefab。
- 新增诊断每秒抽样一条轨迹，记录`0.05/0.25/0.60/0.90s`的Spine附件、
  `renderer.isVisible`、包围盒、伤害碰撞器开关、玩家层碰撞矩阵和
  `TimeFrozen`，并记录原生`OnDamageTriggerEnter`是否进入。
- 00:42 Release构建插件与patcher均`0 warnings / 0 errors`，Harmony目标
  预检211项通过；安装插件SHA-256为
  `EA61BC28FBF767477976A43C83566B19448D658B3649C150ED24E4D9F7730E13`。
- 诊断版尚未实机验证，不标记修复通过。

## 2026-11-11 00:30 - 3B63.0渲染组件诊断（画面结论已否定）

- 首轮关闭材质裁切后，日志显示目标轨迹仍被
  `SkeletonAnimationLODManager`关闭，Spine视觉包围盒仅约`0.4×0.06×0.1`。
- 进一步对目标实例设置`ForceVisible=true`、关闭LOD管理层，并把渲染器放到
  测试房`Ground`层`sortingOrder=2`，避免被自定义地板覆盖。
- 00:10-00:25运行日志确认目标轨迹持续运行`tunneling`动画、Spine和渲染器
  开启、裁切关闭，可见包围盒恢复到约`1.3-1.4`宽。
- 连续画面捕获显示63的土堆轨迹已重新出现在测试房地面之上；证据为
  `.test-captures/3b63-skeleton-63-contact.png`。
- 00:28 Release重建插件与patcher均`0 warnings / 0 errors`，Harmony目标
  预检210项通过；安装插件SHA-256为
  `BC6ED6FC719D55A4EE6DBE93313D386964819CB72540E5A38CD819EA363EB4D5`。
- 当前只有63的连续画面证据；64/65/83及无行为副作用等待策划实机确认，
  不标记整体验收通过。

## 2026-11-10 23:53 - 3B63.0钻地土堆恢复实验

- 完成63/64/65/83到`EnemyWormTurret`及其
  `EnemyBurrowingTrail`轨迹Prefab的身份链。
- 静态确认轨迹`tunneling`动画会挂载`DigMound_1/2/3`，
  `TunnelBurrow.atlas`也完整包含这些土堆帧。
- 最高假设为轨迹材质的`_CLIPBELOWGROUND`在测试房自定义地面环境中裁掉
  土堆主体；轨迹SharedMaterial为`TunnelBurrow_Material`，裁切值=1。
- 新增目标轨迹实验修复：关闭实例材质地面裁切、强制渲染可见，并记录
  Spine皮肤、当前动画、材质关键词、排序层和渲染器状态。
- 23:52 Release构建插件与patcher均`0 warnings / 0 errors`；Harmony目标
  预检210项通过；安装插件SHA-256为
  `273B067795A3E73E68AF9347B336C6199CFE00649DDB428B31D4177248A11FC2`。
- 实机尚未验证，不标记通过。

## 2026-11-10 23:40 - 3B62.0策划验收

- 23:15-23:16日志确认71连续多轮配置前后弹数为12→24或24→24，
  `angleStep=15.0`，玩家命中后继续本轮；70持续记录5颗、速度9和受击连续。
- 策划明确反馈验收，`3B62.0`关闭并成为当前正式验收基线。

## 2026-11-10 23:03 - 3B62.0修复71翻倍配置时机

- 23:01首轮实机日志确认70连续三轮完成均为5颗、速度9；70/71玩家命中均
  进入保留本轮射击分支。
- 71画面仍为原生弹数；运行日志没有任何`71 configured`或
  `OnEnable entered`，说明问题不是圆环公式，而是`OnEnable`时机未完成
  实例配置。
- 新增71 `ShootArrowRoutine` Prefix，在原生圆环协程每次启动前强制配置并
  记录`shotsBefore/shotsAfter`；保留`OnEnable`和命中保护诊断。
- 23:02 Release构建插件与patcher均`0 warnings / 0 errors`；Harmony目标
  预检209项通过；安装插件与`obj/Release` SHA-256一致，为
  `69C23076B2DB9BE2F663AAA94C9E3B51ED106B10904DCBB2E43FC1581F66D2C6`。
- 策划尚未复测修复版71弹数；不标记验收。

## 2026-11-10 22:59 - 3B62.0修复测试房初始化中止

- 22:56实机启动日志显示测试房入口消失的直接原因：
  `EnemyTurretAreaAttack`没有声明`OnDisable`，Harmony错误地把继承自
  `UnitObject`的方法作为派生类目标，`PatchAll`整体失败。
- 启动patcher与配置均正常，`EnableTestRoom=true`，安装插件哈希与构建产物
  一致；故障发生在插件初始化而非测试房配置。
- 71禁用清理改为补丁实际声明者`UnitObject.OnDisable`，在Postfix中按
  `EnemyTurretAreaAttack`实例类型过滤。
- 新增`Tools/verify-harmony-targets.ps1`并接入`build.ps1`。构建后强制检查
  208个显式类型/方法Harmony目标均由目标类型自身声明；发现继承/缺失目标时
  构建直接失败。
- 22:58 Release重建插件与patcher均`0 warnings / 0 errors`，Harmony目标
  预检通过；安装插件与`obj/Release` SHA-256一致，为
  `62D0850756BBFBCDF5754B49A1BF4C9E14094E9CAC5D710CD5659D03071E8B5E`。
- 修复后尚未重新启动游戏确认测试房入口；不标记实机回归通过。

## 2026-11-10 22:53 - 3B62.0 70/71射击强化与受击连续

- 完成70 `Enemy Forest Turret / EnemyTurrret`与71
  `Enemy Forest Turret Area Attack / EnemyTurretAreaAttack`完整身份链。
- 反编译确认原生中断均来自精确类`OnHit`：停止全部协程、清`Shooting`并把
  射击延迟抬到至少1秒；71还会立即切回`idle`。
- 新增精确模块：玩家来源命中且本轮射击已开始时保留命中表现但绕过中断；
  非玩家来源仍执行原生中断。
- 70改为每轮5颗，新增2颗落在原生三颗之间；单发等待为原生一半，首末时刻
  保持，弹速从6提高到9。
- 71在实例上把原生12颗翻倍为24颗，沿用原生圆周公式，角度步长从30°加密到15°。
- 22:52首轮Release构建插件与patcher均`0 warnings / 0 errors`；安装DLL与
  `obj/Release`一致，插件SHA-256为
  `9FF82DC96D845ABB919574F314F082CA3D4E08EF35DC871EF2A7EC313FCCF375`。
  该版本随后被22:59测试房修复版替代。
- 实机尚未验证，不标记通过。

## 2026-11-10 22:23 - 全小怪方案表完成标记与分组排序

- 单体强化完成42格、通用强化完成50格，统一使用原表绿色`#D9F2DF`。
- 111行按通用强化效果归为30组；完整完成组优先，组内单体完成项优先。
- 26个多怪通用强化组纵向合并D列。
- 111张默认外观图片随行排序逐行重锚定，无错位；公式错误0。
- 成品写回原路径，SHA-256
  `BC111EC08DF0CFD50FFA210D664E627F1A57A7E4B6291C8796B71553ADC4064E`。

## 2026-11-10 22:10 - 全小怪强化方案表同步

- 按3B40.2至3B60.3的当前验收结果更新强化方案表，保留未完成方案的
  `【建议】`和`【测试房原型】`状态。
- 将原第23列引用状态移动到列E，并改名“引用情况”；中文名及后续列右移。
- 111个序号、111张外观图片和原有101/10引用结论均保留。
- 同步修正移动列后的统计公式，公式错误扫描为0。
- 文件直接写回`ModDev/3B30_全小怪图鉴_全量强化方案.xlsx`；SHA-256
  `D8A8A16412CE9811CED6F9A7175263990FB9E28FBC3C5B446358307C00BD71FC`。

## 2026-11-10 21:43 - 放弃3B60.4独立压缩

- 策划决定放弃本次100双脚本独立压缩，等待全部玩法内容完成后再统一压缩所有脚本。
- `3B60.4`标记为已放弃，评估方案、预计收益和风险保留供后续全局压缩使用。
- 当前两个源码文件未修改，哈希保持评估基线。

## 2026-11-10 21:40 - 3B60.4双脚本压缩评估

- 建立`3B60.4`评估任务，未修改源码。
- 当前两脚本合计2661行：体节1710、追踪951；其中空行229，约651行为Harmony
  补丁外层结构，约400-450行为详细诊断。
- 严格保留全部诊断与行为时，安全压缩预计约200-300行（8%-11%）。
- 允许压缩已验收诊断并整理样板时，预计可减少450-650行（17%-24%）。
- 合并状态或重排补丁预计可减少650-900行，但需要完整100回归，风险较高。
- 推荐A+B保守子集，目标约2150-2250行，等待策划批准后再修改。

## 2026-11-10 21:36 - 3B60.2/3B60.3实机验收与残余风险

- 21:34日志确认7次扣节均刷新5秒计时；停止扣节后约每5.002秒恢复1节，
  `visibleTails`从1连续恢复到5。
- 7片毒区在再生期间保持存在且未新增；组件禁用时恢复8节并完成清理。
- 尖刺命中退出持续输出`reason=100 hit player`；系统日志无相关异常、
  空引用或Harmony失败。
- 策划确认可以验收，`3B60.2/3B60.3`关闭；扣节后近距离放刺保持当前实际表现，
  不再调距。
- 残余风险：同场反复扣节/再生可使毒区超过8片；本轮未直接观察到恢复到8节
  和部分体节状态下的头节死亡，均转总回归。

## 2026-11-10 21:29 - 3B60.3体节5秒脱战再生

- 策划要求序号100损失体节后，若5秒内没有新的体节损失则恢复1节；实现按
  连续无扣节间隔每5秒恢复1节，直到8尾节满。
- 每次有效扣节重置`NextRegrowthAt = Time.time + 5f`；Update Postfix调用
  `MaintainRegrowth`，到期恢复末端尾节Renderer/Collider2D并增加可见节数。
- 再生不新增或删除毒区；头节死亡、离战、禁用、房间卸载和插件关闭停止再生。
- 扣节后的近距离放刺被策划明确接受为当前游戏实际表现，不再继续调距。
- 21:28 Release构建插件与patcher均`0 warnings / 0 errors`；安装DLL与
  `obj/Release`一致，插件SHA-256为
  `EECEBC0AD4485B5D8DDF2A62FABBC906E9A9826560C2BF1CC5CDE13133242429`。
- 实机尚未验收，不标记通过。

## 2026-11-10 21:17 - 尾节外观持续抑制与最近可见体节放刺

- 21:10-21:11日志确认`tracking exit, reason=100 hit player`，尖刺命中退出
  已按运行证据生效。
- 实机仍反馈尾节外观未消失且扣节后放刺过近。反编译确认
  `FollowAsTail.Update()`每帧按前一节重设`MeshRenderer.enabled`，单次关闭
  会被覆盖；`CanAttack()`完整身体中心也与可见体节缩短效果冲突。
- 21:17增加`FollowAsTail.Update`后置抑制，已扣尾节持续关闭Renderer与
  Collider2D；完整身体继续走原版`CanAttack()`，扣节后改为最近可见体节与
  原生`attackDistance`比较，攻击仍由原版`Attack()`执行。
- 新增`attack gate`日志，记录面板/最近体节/中心距离和判定模式，便于实机调距。
- 21:17 Release构建插件与patcher均`0 warnings / 0 errors`；安装DLL与
  `obj/Release`一致，插件SHA-256为
  `0B7C44503D0083CB03FF5364DDF060A74D68DCAA01D71913CE33877D27ABC8AB`。
- 实机尚未验收，不标记通过。

## 2026-11-10 21:06 - 100恢复原版放刺距离与命中退出

- 策划确认20:54修复已解决扣节后不生成尖刺，但发现扣节后只有近距离放刺。
  根因是20:54版本把`spines`等缓存裁剪为剩余可见体节，
  `EnemyMillipedeSpiker.CanAttack()`的平均中心随身体缩短。
- 21:05改为全部9节GameObject和FollowAsTail持续运行，被扣尾节只关闭
  Renderer与Collider2D；四个原生缓存始终保留完整1头节+8尾节，恢复原版
  平均中心、放刺距离、动画与攻击节奏。
- 策划变更追踪退出条件：100原生尖刺命中玩家Health即退出，不要求实际掉血。
  已在`EnemyMillipede.OnDamageTriggerEnter`入口记录`reason=100 hit player`。
- 21:05 Release构建插件与patcher均`0 warnings / 0 errors`；安装DLL与
  `obj/Release`一致，插件SHA-256为
  `88D55154FF7A15BDE3B71A18375709B40BC29F8147C2BF7FCBB39823C06B2663`。
- 实机尚未验收，不标记通过。

## 2026-11-10 20:55 - 100扣节后缓存塌缩根因与修复

- 新日志证明实例`-147504`扣1尾节后缓存从
  `bodyParts=9/spines=9/colliderEvents=8` 变为
  `bodyParts=1/spines=1/colliderEvents=0`，后续攻击只剩头节动画和音效。
- 根因是缓存重建重新查询当前层级；`FollowAsTail`改父级后，尾节Health、
  Spine、Flash和ColliderEvents均不再被查询到。
- 修复为初始化9个体节时保存全部组件引用，扣节后从固定快照按可见尾节前缀
  重建四个原生缓存，不再依赖运行时层级。
- 问题2日志确认100尖刺来源、玩家Health和调用链均正确，但无限生命把伤害
  参数改为`0.00`，HP始终`6.00->6.00`；策划关闭无限生命复测，不修改逻辑。
- 20:54 Release构建插件与patcher均`0 warnings / 0 errors`；安装DLL与
  `obj/Release`一致，插件SHA-256为
  `DEDDFC475FDCD1DC2073DEEB8AD006F0032092BA615ECCFCBF5A760CB76C5C83`。
- 实机尚未复测，不标记通过。

## 2026-11-10 20:46 - 3B60.2首轮反馈与分层诊断

- 策划首轮实机日志覆盖100扣节、毒区和武器命中退出追踪；反馈减少尾节后
  原生尖刺不再生成，以及追踪态伤害玩家后不退出追踪。
- 旧日志确认实例`-115156`在20:39:58从8尾节减到7尾节，20:40:00进入追踪，
  20:40:11仅因组件禁用恢复；日志没有原生尖刺碰撞器、Spine附件、伤害触发和
  延迟队列记录，因此未据此猜测根因。
- 20:46 Release构建新增缓存数量、每次原生攻击的Spine尖刺附件和ColliderEvents
  active快照、每次追踪态尖刺触发目标，以及玩家承伤前后HP/来源/队列记录。
- 插件/patcher构建`0 warnings / 0 errors`；安装DLL与`obj/Release`逐字节一致，
  插件SHA-256为`1262079BB555BF9DD6A69BF96F656174DA0754802589F0AC6C1E1A528F0E267D`。
- 新诊断尚未实机验证，等待策划按任务文档的两个隔离场景复测。

## 2026-11-10 20:03 3B60上下文压缩与交接

- 3B61.0测试房入口已通过，助手实机确认主菜单按钮可见并能进入测试房。
- 3B60.2实现和Release构建完成但未验收；配置与测试房前置条件已就绪。
- 100首轮未生效原因为`EnablePausedEnemyPrototypes=false`，现已自动设为true。
- 当前插件`BED299...AB5B`，patcher`E4C696...4DFC`。
- 压缩交接写入`HANDOFF.md`与
  `docs/archive/2026-11-10-3b60-handoff/CONTEXT.md`。

## 2026-11-10 19:48 助手自主实机验证测试房恢复

- 按策划明确授权启动游戏自主测试。
- 主菜单成功显示“测试房间”；按钮activeInHierarchy/interactable均为true。
- 点击后成功进入测试房，角色、武器、地板、界面和敌人生成区域正常加载。
- 截图保存为`.test-captures/3b61-main-menu-click.png`和
  `.test-captures/3b61-test-room-entered.png`。
- 3B61.0确认通过。

## 2026-11-10 19:45 恢复经实机证明可靠的测试房入口

- 策划实机确认撤销StartInput注入后测试房消失，运行时MainMenu.Update未能接管。
- 恢复StartInput单调用注入到TestRoomController.InjectMainMenuEntry。
- 保留MainMenu.Update、插件Update和可见性诊断作为兜底。
- 该例外继续受Assembly-CSharp哈希门禁和EnableTestRoom配置控制。
- Release构建成功；待确认测试房按钮。

## 2026-11-10 19:41 撤销与CR1冲突的测试房IL注入

- 确认恢复MainMenuController.StartInput注入与CR1风险审查结论冲突。
- 撤销启动补丁的主菜单注入，patcher恢复为CR1版本。
- 改为MainMenu.Update Harmony Postfix持续调用EnsureMainMenuEntry，不修改
  游戏程序集IL。
- Release构建成功；插件与patcher均`0 warnings / 0 errors`，待重启确认。

## 2026-11-10 19:38 恢复MainMenuController.StartInput测试房注入

- 19:36日志仍无插件/控制器Update或MainMenu.Start日志，运行时消息循环晚于
  主菜单有效时机。
- 启动补丁恢复CR1前的注入点，在MainMenuController.StartInput返回前调用
  TestRoomController.InjectMainMenuEntry。
- 启动补丁只注入一个静态调用，不复制旧版主菜单UI创建逻辑。
- Release插件与patcher均构建成功，待重启确认测试房按钮。

## 2026-11-10 19:34 将测试房入口探测移至插件Update

- 19:32日志只有控制器创建，没有MainMenu.Start或按钮创建日志。
- Plugin自身已证明持续运行，因此改为每0.5秒调用EnsureMainMenuEntry。
- Main Menu场景加载后立即再强制一次，并增加入口跳过原因与控制器Update日志。
- Release构建成功，插件与patcher均`0 warnings / 0 errors`；待重启确认。

## 2026-11-10 19:32 按CR1根因恢复主菜单入口

- CR1删除了StartupPatcher中的MainMenuController.StartInput注入，运行时按钮
  又依赖TestRoomController.Update轮询，未可靠接管。
- 新增MainMenu.Start Harmony Postfix，在原生菜单初始化完成后立即调用
  EnsureMainMenuEntry，绕过Update轮询时机。
- 保留按钮诊断、可见性重置和PlayButton模板修复。
- Release构建成功，插件与patcher均`0 warnings / 0 errors`；待重启确认。

## 2026-11-10 19:28 增加测试房按钮创建诊断与可见性修复

- 第二轮重启证明148个Harmony补丁已成功安装，故障后移到按钮创建/布局。
- 优先克隆实际可见的PlayButton，并对已存在克隆按钮重新激活和重绑点击。
- 创建后重置CanvasGroup、interactable和RectTransform缩放并强制布局刷新。
- 增加无条件的`[3B61.0]`日志：控制器创建、主菜单解析、按钮复用/创建与
  activeInHierarchy状态。
- Release构建成功，插件与patcher均`0 warnings / 0 errors`；待重启确认。

### CR1回归差异补充

- CR1从StartupPatcher删除了MainMenuController.StartInput注入和
  AddTestRoomButton。
- CR1同时新增错误的EnemyArcher.Update Harmony目标，导致PatchAll整体失败。
- 事务式初始化在补丁失败时提前返回，TestRoomController.Initialize未执行。
- CR1把按钮成功Info降为默认关闭的DebugLog，隐藏了失败现场。

## 2026-11-10 19:23 修复测试房入口因Harmony目标缺失消失

- 启动日志确认`EnemyArcher.Update`不存在，`Harmony.PatchAll`整体失败，
  导致`TestRoomController.Initialize()`未执行。
- 当前`EnemyArcher`继承`UnitObject.Update`，没有声明自己的Update。
- 将闪避无敌恢复Postfix改挂到`UnitObject.Update`，只处理EnemyArcher实例。
- 静态扫描全部显式Harmony目标，未发现其他缺失的声明方法。
- Release构建成功，插件与patcher均`0 warnings / 0 errors`；待重启确认测试房。

## 2026-11-10 18:35 实现并构建3B60.2体节生命与毒区域

- 实现精确100伤害免疫；玩家普通武器攻击扣1尾节，重击扣2尾节。
- 使用PlayerWeapon.TimeOfAttack和100实例去重，同一次攻击只扣一次。
- 固定8尾节池按末端隐藏，并同步重建spines、bodyParts、flashes、
  colliderEvents；没有运行时销毁体节。
- 每节死亡位置生成1片原生Trap Poison，锁定自动消失；头节死亡、离战、
  禁用和关闭时统一清理。
- 只剩头节时通过内部允许的ForceKill执行原生死亡；玩家武器命中同步退出追踪。
- Release构建成功，插件与patcher均`0 warnings / 0 errors`；待实机验收。

## 2026-11-10 18:14 完成3B60.1体节删减静态调查

- 确认100为1头节+8尾节，共9个SkeletonAnimation；尾节以
  FollowAsTail.FollowObject串成线性链，每节Distance=0.4。
- 尾1-8均有独立Health、StateMachine、Collider和Damage Collider，但Health
  总值为1且攻击脆弱度/伤害倍率为0；主根Health保持12。
- 原生EnemyMillipede.Awake一次性缓存spines、bodyParts、flashes和
  colliderEvents；运行时直接销毁会留下失效引用，内部节还会导致后继链自毁。
- 结论：Awake前删除最后尾节可行；内部节有条件可行，但需先迁移后代并重连
  FollowObject。运行时动态节数推荐固定尾节池+可见数量+重建缓存，不实际销毁。
- 本任务只做静态调查，未修改行为代码、未构建、未启动游戏。

## 2026-11-10 18:04 登记CR2并固定CR1审查基线

- 策划决定先保留CR1修复与风险表现场，继续开发更多新内容后再进行第二次
  CodeReview `CR2`。
- 新建`TASKS/CR2.md`，状态为未启动；记录启动条件、审查范围、CR1保留项
  继承规则和独立策划表要求。
- CR1源码基线固定为87个源码/项目文件，源码树指纹
  `E1505E593D2187C4D62E63D9BB93A46F8392DAF457BA691A9829B488B5517AE9`。
- CR1插件与patcher哈希、80条风险策划表哈希一并记录。
- CR2启动前优先建立提交或标签；若仍无提交，必须重新生成完整源码指纹，
  不能以整个累计工作树直接充当审查范围。

## 2026-11-10 13:55 完成CR1代码修复批次

- 按策划要求修复CR1中无需玩法取舍的确定性缺陷和安全缺口。
- 插件初始化改为事务式；逐功能启停和关闭隔离异常，避免单模块阻断全部恢复。
- 3B48/3B49/3B60加入暂停原型总开关并默认关闭；普通Info/Debug日志和
  运行文件追踪也改为默认关闭的配置门控。
- 修复95离战集合修改异常、96离战循环取消、94重新启用、弓手闪避无敌恢复、
  锁链真实承伤门、3B60两类真实伤害归因，以及多个对象池/Addressables失败路径。
- 启动patcher移除主菜单IL注入，并增加当前Assembly-CSharp SHA-256门禁和
  `MMTransition.Play`完整签名验证；不支持版本时保留原生启动流程。
- 3B49失败的全局Arrow_Hitback尾迹干预已移除。
- 最终Release构建插件与patcher均`0 warnings / 0 errors`，安装产物与
  `obj/Release`一致。
- 策划表更新为80条风险并新增修复状态/说明：42条代码已处理，37条保留，
  1条永久规则。未启动游戏，等待策划实机回归。

## 2026-11-10 12:34 完成CR1全量代码审查

- 按策划要求审查3BMod全部新增内容，覆盖当前85个C#文件、约35,442行。
- 审查保持项目规范、任务规格和运行期危险分层，不把已验收主路径当成组合无风险。
- 生成80条策划风险：`P0=2`、`P1=25`、`P2=50`、`P3=3`；Excel使用范围85行。
- P0包含：95离战时遍历活动列表并同步删除元素导致确定性异常；启动patcher
  整体重写游戏协程IL并深注入主菜单。
- P1集中包含：插件失败仍报告loaded、暂停/未验收机制仍启用、3B60真实伤害
  归因缺口、96循环取消缺口、多个全局承伤补丁无序组合、日志与同步文件I/O
  未发布门控、键盘专用开发UI等。
- Release构建通过，插件与patcher均`0 warnings / 0 errors`；安装产物哈希与
  `obj/Release`一致。
- 未启动游戏，未把静态审查写成实机验收；等待策划审阅和风险取舍。

## 2026-11-10 01:47 暂停3B60.0

- 策划要求暂停当前3B60.0并下达新任务。
- 任务保持未验收；当前需求变更版源码、Release构建、运行日志和文档现场保留。
- 未继续修改、构建或请求测试。

## 2026-11-10 01:43 取消3B60.0追踪强制尖刺

- 策划取消追踪强制尖刺表现，要求追踪状态不影响原生弹出尖刺。
- 删除Spine冻结、持续ColliderEvents、即时接触伤害与CanAttack抑制。
- 追踪只修改原生朝向和5秒状态；原生攻击、前摇、动画和碰撞器完全保留。
- 原生尖刺伤害仍为延迟队列；记录伤害前生命，并在实际掉血后退出追踪。
- 需求变更版Release构建成功，插件与patcher均`0 warnings / 0 errors`。

## 2026-11-10 01:39 修复3B60.0张开保持帧与延迟接触伤害

- 第二轮实机确认完整attack动画会结束并收刺；接触虽使玩家受伤，但追踪未退出。
- 解码`Millipede.skel`确认attack时长1.3333s，尖刺附件在0-1.3333s期间为
  `images/Millipede_Spike`。
- 追踪态改为将全部体节Spine冻结在attack的`trackTime=0 / timeScale=0`，
  从而保持尖刺张开；退出时恢复run循环。
- 确认原生尖刺伤害进入延迟队列，调用返回时生命尚未变化，旧比较必然失败。
- 仅对精确100追踪接触调用即时原生1点伤害，成功即退出；追踪期拦截原生延迟
  伤害队列，避免重复伤害。
- Release构建成功，插件与patcher均`0 warnings / 0 errors`；待复测。

## 2026-11-10 01:31 修复3B60.0尖刺持续与接触退出

- 首轮实机日志确认插件、目标组件、5秒追踪和玩家攻击退出正常；问题集中在
  追踪态尖刺表现与接触伤害。
- 已证伪“仅持续切换原生ColliderEvents即可满足追踪尖刺”的假设。
- 修复版持续播放原生`attack`尖刺动画，退出时恢复原生`run`游荡动画。
- 使用各体节真实Collider与玩家Collider检查接触；每`0.1s`重试原生
  `OnDamageTriggerEnter`，直到玩家实际掉血或离开接触。
- 追踪期间通过`CanAttack`前缀暂停原生攻击协程，避免动画和碰撞器竞争；
  退出后恢复原生攻击资格。
- Release构建成功，插件与patcher均`0 warnings / 0 errors`；待策划复测。

## 2026-11-10 01:20 实现并构建3B60.0

- 完成序号100完整身份链：Prefab根MonoScript确认为
  `EnemyMillipedeSpiker`。
- 新增每实例5秒游荡计时；追踪时只改写原生朝向，保留随机游荡以外的原生
  最大速度、障碍避让和攻击流程。
- 追踪期间持续启用原生各体节`ColliderEvents`，离战和退出时关闭。
- 玩家来源让100实际掉血、100原生尖刺让玩家实际掉血，均退出追踪并重新
  累计5秒。
- 前两次构建分别因受保护方法`nameof`和`ISet<>`类型泄漏失败；第三次Release
  构建成功，插件与patcher均`0 warnings / 0 errors`。
- 成品反编译与安装/构建DLL哈希核对通过；实机测试待策划执行。

## 2026-11-10 01:05 验收关闭3B59.0

- 策划验收95的1秒三连发与斜向/横竖/斜向交错分裂。
- 飞行阶段四合一保持为一个完整ProjectileSplit；末段每次只生成一套4颗。
- 第二发8方向问题由基类EndOfLife虚分派重入导致，非虚
  `DestroyProjectile(false)`修复后通过。

## 2026-11-10 01:01 修复95第二发重复分裂

- 反射调用基类EndOfLife仍触发`ProjectileSplit.EndOfLife`，额外执行原生斜向4发。
- 改为显式音效/命中粒子后调用非虚DestroyProjectile，再生成标记四向。

## 2026-11-10 00:58 95分裂改为斜向优先

- 三发起始角由`0/45/0`改为`45/0/45`：
  斜向、横竖、斜向。
- 三连发间隔保持1秒。

## 2026-11-10 00:55 95三连发间隔改为1秒

- `BurstInterval 0.15→1.0s`，其余三连发和分裂逻辑不变。

## 2026-11-10 00:49 实现95三连发

- 95每次攻击生成3颗Arrow Split。
- 运行时标记让三颗依次采用横竖、斜向、横竖四发。
- 其他ProjectileSplit发射者仍使用原生斜向分裂。

## 2026-11-10 00:41 验收3B58.2并确认95结构

- 96速度6-8反比例梯度、对称37.5%弯曲曲线验收。
- 确认95四合一飞行体是一个完整ProjectileSplit，不是4个独立个体。

## 2026-11-10 00:36-00:24 96速度与曲线迭代

- 速度最终为中心8、两端6，归一化反比例`4/(1+t)+4`。
- 角度改为对称`±26.25°`，二次权重最终0.375。
- 波间2.4秒，21颗数量不变。

## 2026-11-10 00:00-23:55 96弹幕结构

- 单波由8颗扩展到21颗，弧线首尾不变。
- 中心原有加倍速度经多次调节，最终纳入6-8反比例梯度。
- 21发仍几乎同帧生成，波间2.4秒。

## 2026-11-09 23:57-23:14 95结构调查

- 95 Arrow Split根对象只有一个ProjectileSplit、Collider和Rigidbody。
- 四个可见弹体是同一根对象的视觉子对象，寿命结束才分裂。

## 历史入口

- 3B53-3B57：88/89/90弹幕、86刷怪、87传送、81/82双向、94强化。
- 3B43-3B52：蜘蛛、Hopper、武器重击、弓手、84/85冲刺。
- 3B31-3B42：血战、图鉴、测试房、守卫和飞行怪。
- 更早细节按关键词查归档，不整篇加载。
