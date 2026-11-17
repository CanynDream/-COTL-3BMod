# 3BMod 验证记录

最后更新：2026-11-11 22:53（Asia/Shanghai）

本文件保留当前构建与近期验收索引；任务参数与测试步骤见`TASKS/`。
压缩前完整证据：
`docs/archive/2026-11-10-context-compression/VERIFICATION.pre-compression.md`

## 状态定义

- **已通过**：有策划实机验收或指定等效证据。
- **部分通过**：只覆盖部分场景或存在已知子问题。
- **未验证**：现有证据不能确认。

## 3B66.2身份与构建证据

- 序号64 Addressable Key `8c7b00f74009f4214b15fef408c9dcd8`，Prefab
  `Enemy Forest Burrowing Worm.prefab`，bundle
  `6fe4425ce1cde8989f5ddd4b1099d3a8.bundle`。
- Prefab根GameObject PathID`-6362593670144427771`，MonoScript
  `1545112743410473352` -> `EnemyWormTurret / Assembly-CSharp`。
- Prefab原值：`NumberOfShotsToFire=8`、`GravSpeed=-8`、
  `MoveSpeed=3`、`DistanceRange=(4,8)`、`Arc=20`、`Shoots=true`。
- 成品实例覆盖：弹数`×2=16`、`GravSpeed×1.2=-9.6`、`MoveSpeed=6`、
  `Arc×1.5=30`；`DistanceRange`保持原值。精确名称过滤，禁用/离战恢复。
- 2026-11-11 22:45 Release插件与patcher均`0 warnings / 0 errors`；
  Harmony预检220项通过。
- 插件SHA-256：
  `30E0BD36D57FEFD12EAE497D1C041271A73D865B312651E999B62483C1F72206`。
- 2026-11-11策划实机确认验收通过。

## 3B66.0静态差异证据

- 63：Key `4d3dd14b9706744a598560d205293075`，Prefab
  `Enemy Forest Burrowing Spiker Worm.prefab`，bundle
  `ddb34a5ee98763f60be3423fbf02527d.bundle`，根PathID
  `-5327019772733730844`。
- 65：Key `1e0c7395c2afd204896e220c1de4b2fa`，Prefab
  `Enemy Forest Burrowing Worm Chaser.prefab`，bundle
  `6fe4425ce1cde8989f5ddd4b1099d3a8.bundle`，根PathID
  `4726158736992188799`。
- 两者根MonoScript均为`1545112743410473352` ->
  `EnemyWormTurret / Assembly-CSharp`，Skin均为`TurretSpiker`，
  TrailPrefab PathID均为`-7955510633127367143`。
- 63的`ChanceToPathTowardsPlayer=0`、`MaxMoveDistance=(0,0)`；65为
  `1.0`和`(1.5,3.0)`，且`DistanceToPathTowardsPlayer=99`。
- 两者`Shoots=0`、`canSpikeCircle=0`、`MoveSpeed=3`、`MoveDelay=3`、
  `MinimumPlayerDistance=3`、`DistanceRange=(4,8)`。
- 63允许敌人修饰、无照明；65不允许修饰、带`EnemyLighting`和额外
  SkeletonUtility/材质覆盖；65有受击/死亡血液反馈，死亡音效索引也不同。
- 结论：主要行为差异是65朝玩家选择下一地下落点，63随机选择；两者共用伤害
  轨迹且都没有远程射击或环形尖刺技能。

## 3B66.1构建与静态证据

- 新增`EnemyWormTurretVariantMechanic`，只按精确Prefab名称过滤63/65。
- 22:32修正后成品确认63实例`MoveSpeed=5.0`、`MoveDelay=1.0`，
  且`DistanceRange`由`(4,8)`乘以2为`(8,16)`。
- 成品确认65实例`ChanceToPathTowardsPlayer=1`、
  `MinimumPlayerDistance=0`、`DistanceToPathTowardsPlayer=999`、
  `VisionRange=999`、`MoveDelay=1.5`；目标落点校正为距玩家
  当前坐标。
- 63轨迹标记把动画起点按`timeScale=0.25`同步到约`0.8s`，伤害碰撞开启
  窗口为`0.8-2.8s`，使视觉与伤害的归一化起止阶段一致；
  65轨迹不加标记。
- 玩家受击后原生约`1.0s untouchable`，短于63延长段的完整视觉时间，但
  同一次接触的首次命中后无法在额外0.5秒内再次扣血；需要重新离开并进入
  延长窗口才能产生独立命中。
- 65每帧更新`TargetPosition`，原生`MoveRoutine`仍使用固定时长
  `Distance/MoveSpeed`和`SmoothStep`；峰值沿线速度约`1.5×3=4.5`
  世界单位/秒，终点再直接赋值为最新玩家位置，因此远距离移动端点会放大
  加速/收尾观感。
- OnEnable/Update/OnDisable均维护目标状态；离战和插件关闭恢复实例字段。
- 2026-11-11 22:32 Release插件与patcher均`0 warnings / 0 errors`；
  Harmony预检220项通过。
- 插件SHA-256：
  `CC2C874C0977D11508C2BB08A02C86D7ABD5B13FDEAF520410D94F57DF53939F`。
- 尚未实机验证。

## 3BAI1.0静态与构建证据

- 测试房新增`TestRoomAiGoatController`，通过原生
  `CoopManager.SpawnCoopPlayer(1, false, -1f)`生成二号山羊。
- 成品反编译确认Harmony补丁精确指向
  `RewiredGameplayInputSource.GetHorizontalAxis`和
  `RewiredGameplayInputSource.GetVerticalAxis`，仅当目标为当前AI山羊时返回
  虚拟移动。
- 测试房地板边长为`2.0`世界单位；两格跟随距离编译值为`4.0`世界单位，
  距离死区为`±0.35`。
- AI山羊不提供攻击、交互、拾取、法术或菜单输入。
- 关闭和离房清理会恢复`temporaryDisableRemoval`、
  `PreventRecycleInCurrentRoom`与`disableCoopSpawnWhileButtonHeld`，关闭
  `CoopActive`并重新加载难度。
- 2026-11-11 19:08 Release构建插件与patcher均`0 warnings / 0 errors`；
  Harmony目标预检215项通过。
- 插件SHA-256：
  `34B4631F8C6E44E66EE557D46FDAFE166E38D4C965B08208909609362FCE9884`。
- 安装插件与`obj/Release`产物SHA-256及长度一致。
- 2026-11-11 20:33策划确认`3BAI1.0`验收通过；生成、跟随和开关行为作为
  后续 AI 山羊原型基线。

## 3B65.0静态与构建证据

- 正常游戏新增`BloodyBattleDebugMenuController`，仅在开发门控、
  血战活动快照、非测试房且玩家存在时创建左上角菜单。
- 正式游戏菜单只显示`100%暴击`和血战状态；测试房专属假人、炮塔、AI山羊、
  难度切换、塔罗/圣物项目不显示、不响应。
- 正式菜单按`Enter`打开共用`spawn`控制台；命令解析与测试房解耦，
  `spawn <index>`、`barrier`、`dvd`、`eye`均由正式游戏宿主生成。
- 正式刷怪使用同一个敌人Addressables目录和0.15秒出生位置保护；场景切换时
  停止进行中的刷怪协程、销毁刷怪根并释放资源句柄。
- `ShouldForceCriticalHit`现在同时接受正式游戏菜单和测试房菜单，但仍要求
  血战活动快照启用。
- 场景切换或玩家替换时销毁旧菜单并重新绑定当前`PlayerFarming`；主界面、
  非血战快照、测试房和无玩家场景会清理菜单。
- 2026-11-11 20:48 Release构建插件与patcher均`0 warnings / 0 errors`；
  Harmony目标预检215项通过。
- 插件SHA-256：
  `0B73C38E9678A15A886BF380B92223897D6E416D015040054699466B33F73F0C`。
- 安装插件与`obj/Release`产物SHA-256及长度一致。
- 尚未实机验证。
- 2026-11-11策划实机反馈正式游戏菜单和`spawn`控制台均未生效；
  `LogOutput.log`确认插件已加载并在读档后启用血战活动快照，但缺少控制器、
  菜单创建和输入层证据。
- 20:57诊断构建新增`[DEBUG-3B65]`日志：控制器创建、逐状态门禁变化、
  Canvas/字体失败、菜单创建结果、控制台开关和命令提交。
- 诊断插件SHA-256：
  `86369BACC0CDC1F35A27EA8C04818F65522A549B8941FF943636A9F4B6D1928E`；
  尚未在下一轮实机中验证。
- 下一轮日志确认控制器对象创建，但首条`controller gate changed`缺失，
  定位为控制器自身`Update`未执行。21:02修复版改由`Plugin.Update`显式
  `Tick()`，并把正式入口限制为地牢。
- 修复版插件SHA-256：
  `F34C541FEE12A43D418C90544F1D9F95D5DB0A3CDC6BD7E4EFEDCBDF68E1DA44`；
  等待进入正式地牢复验。
- 复验日志仍只有控制器创建，没有`controller gate changed`，排除“仅组件
  自身Update未运行”；`Plugin.Update`在本运行环境也未推进控制器。
- 21:07版改由日志已证明执行的
  `TestRoomController.Update -> Tick()`调用调试控制器；Release构建通过，
  Harmony预检215项，安装插件SHA-256为
  `07B3CE27A1362A480B728C4569E2D14C32C8A2578AB81104CE308C5F18737E47`。
- 21:07复验仍无门禁日志；成品反编译确认调用存在，判断静态单例已变为Unity
  假空对象。21:11版在Tick入口记录`instanceAlive`并自动重建已销毁控制器；
  Release构建通过，插件SHA-256为
  `D68A1082EC0523AB62F873BA3114B9D26A4B12870D965E5226365DA9C67E141D`。
- 2026-11-11 21:20策划确认正式地牢调试菜单及spawn控制台可用，3B65.0通过。
- 随后移除`[DEBUG-3B65]`临时前缀，保留`[3B65.0]`生命周期日志和自动重建；
  最终Release插件与patcher均`0 warnings / 0 errors`，Harmony预检215项。
- 最终插件SHA-256：
  `9A82099EEC365E97AECA73F6967239D6CFCF60BA3FE706E2E26EDE1F755F2B9D`。

## 小怪全量强化方案表同步证据

- 文件：`ModDev/3B30_全小怪图鉴_全量强化方案.xlsx`。
- 有效区域A1:W117；111个序号唯一，单体与通用强化列均111行非空。
- 列E为“引用情况”，位于“通用强化效果”和“中文名”之间。
- 引用状态保持101个“有正式引用”、10个“确定未使用”。
- 42个单体完成格、50个通用完成格使用原表绿色`#D9F2DF`。
- 111行按共享通用效果分为30组，其中26组已纵向合并；完成组和组内完成项优先上移。
- 111张默认外观图片保留且逐行对齐；公式错误扫描0；关键区域渲染检查通过。
- 成品SHA-256：
  `BC111EC08DF0CFD50FFA210D664E627F1A57A7E4B6291C8796B71553ADC4064E`。

## 3B60.1静态证据

- 身份仍为序号100 `Enemy Forest Millipede`，根MonoScript
  `EnemyMillipedeSpiker`。
- Prefab为1个头节视觉对象+8个FollowAsTail尾节；尾节按
  `FollowObject`线性串接，Distance=0.4。
- 尾节Skin顺序为BODY_0、BODY_0、BODY_1、BODY_2、BODY_2、BODY_3、
  BODY_3、BODY_4；头节为MILLIPEDE_HEAD。
- 原生`EnemyMillipede.Awake`一次性缓存`spines`、`bodyParts`、`flashes`、
  `colliderEvents`；运行时删除内部节会使后继FollowObject断链并自毁。
- 结论与机制建议见`TASKS/3B60.1.md`。本任务未构建、未实机验证。

## 当前构建

- 当前开发构建：`3B62.0`验收版+`3B63.0`诊断+`3B64.0`难度快照+
  `3BAI1.0` AI山羊跟随原型+`3B65.0`正式游戏调试菜单+`3B66.1`+
  `3B66.2`，2026-11-11 22:45 Release。
- 插件与patcher：`0 warnings / 0 errors`。
- 插件SHA-256：
  `30E0BD36D57FEFD12EAE497D1C041271A73D865B312651E999B62483C1F72206`。
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装插件、patcher分别与各自`obj/Release`产物SHA-256一致。
- Harmony目标预检215项通过。
- `3B64.0`与`3B65.0`尚未实机验证；测试房仍保留开发期即时开关。
- 2026-11-10 23:40策划验收`3B62.0`，正式验收基线更新为`3B62.0`。

- 上一验收构建：`3B60.2`+`3B60.3`+`3B61.0`，2026-11-10 21:28 Release。
- 插件与patcher：`0 warnings / 0 errors`。
- 插件SHA-256：
  `EECEBC0AD4485B5D8DDF2A62FABBC906E9A9826560C2BF1CC5CDE13133242429`。
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装DLL与`obj/Release`产物SHA-256和长度完全一致。
- 尾节Update后渲染抑制、当前放刺表现、尖刺命中退出和5秒逐节再生
  已由21:34实机日志与策划确认验收。

- 诊断前实现版本：`3B60.2`+`3B61.0`，2026-11-10 19:45 Release。
- 插件与patcher：`0 warnings / 0 errors`。
- 插件SHA-256：
  `BED2990F6AF4F015E46A05147080A6F13E6C921BE1654DAF49360D941254AB5B`
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`
- 安装DLL与`obj/Release`产物逐字节一致。
- 最近实机：2026-11-10 21:34策划测试3B60.2/3B60.3并确认可验收；
  19:47助手实机验证3B61.0测试房入口。
- 正式验收基线更新为`3B60.3`。
- 3BMod不读取或写入正式存档。

## 3B62.0构建与静态证据

- 2026-11-10 23:01首轮策划实机：70日志连续三轮均为5颗、速度9，70/71
  玩家命中均进入保留射击分支；71画面仍为原生弹数。
- 71运行日志没有`configured`或`OnEnable entered`。根因边界已缩到实例配置
  时机，不是24颗公式或圆环角度计算。
- 修复版在71 `ShootArrowRoutine`入口强制执行实例配置，并通过
  `shotsBefore/shotsAfter`记录配置前后弹数。

- 22:56首轮启动日志证明测试房消失是插件初始化失败：
  `EnemyTurretAreaAttack.OnDisable`未在派生类声明，Harmony找不到显式目标，
  `PatchAll`整体中止。配置、patcher和安装DLL均正常。
- 已把71禁用清理改到实际声明者`UnitObject.OnDisable`，并只过滤
  `EnemyTurretAreaAttack`实例。
- `build.ps1`现强制运行`Tools/verify-harmony-targets.ps1`；23:02构建检查
  209个显式类型/方法目标全部通过。

- 身份：70为`EnemyTurrret / Assembly-CSharp`，71为
  `EnemyTurretAreaAttack / Assembly-CSharp`，均已由
  Prefab根MonoScript反查确认。
- 成品反编译确认70替代协程生成5颗，单发间隔为原生一半，
  `Projectile.Speed=9`，首末射击时间保持原生约`0.83s`至`1.49s`。
- 成品反编译确认71使用实例`ShotsToFire = OriginalShotCount * 2`，精确
  Prefab会从12颗变为24颗，原生等角公式把步长从30°缩短为15°。
- 成品反编译确认玩家命中保护补丁精确落在
  `EnemyTurrret.OnHit`和`EnemyTurretAreaAttack.OnHit`；仅射击态且攻击来源
  可追溯到玩家时跳过中断。
- 2026-11-10 23:02 Release构建插件与patcher均`0 warnings / 0 errors`；
  `git diff --check`仅报告既有LF/CRLF提示。
- 23:15-23:16日志确认71连续多轮`shotsAfter=24`、`angleStep=15.0`，
  70每轮5颗、速度9，两者受击均保留本轮；策划已确认整体验收。

## 3B63.0构建与静态证据

- 轨迹Spine的`tunneling`动画在`DigMound`槽挂载
  `DigMound_1/2/3`；`TunnelBurrow.atlas`包含对应土堆贴图。
- `TunnelBurrow_Material`启用`_CLIPBELOWGROUND`且
  `_ClipBelowGround=1`；测试房使用后加`Ground`层、`sortingOrder=1`地板。
- 实验修复只处理63/64/65/83对应轨迹Prefab名称，在
  `EnemyBurrowingTrail.Start`后关闭实例材质的地面裁切。
- 静态解剖确认“伤害尖刺”由`EnemyWormTurret.SpawnTrails()`生成同一轨迹
  Prefab；63的`Damage Collider`子对象层为11，`CircleCollider2D`
  半径`0.2`且为Trigger，Prefab配置`damageColliderDelay=0.2`。
- `EnemyBurrowingTrail.OnEnable`先关闭伤害碰撞器，`EnableColliderIE`
  等待`0.2s`后开启并调用`OnActivate`，再保持约`0.5s`。
- 2026-11-11策划复测明确否定前一轮“画面已恢复”判断：63在测试房仍没有
  土堆和伤害尖刺，正常环境则有可伤害尖刺。组件显示开启不等于实际可见。
- 2026-11-11 00:42 Release构建加入每秒一条轨迹的生命周期诊断，记录
  `DigMound`实际附件、`renderer.isVisible`、伤害碰撞器开关、玩家层碰撞矩阵
  和原生`EnemyWormTurret.OnDamageTriggerEnter`入口；插件与patcher均
  `0 warnings / 0 errors`，安装DLL与`obj/Release`逐字节一致，Harmony目标
  预检211项通过。
- 诊断版尚未实机验证；不能标记修复或整体通过。
- 2026-11-11 00:46策划要求终止3B63.0并转正式游戏环境验证；任务以未验收
  状态关闭，诊断版保留，助手未启动游戏。

## 当前测试配置

- `EnableTestRoom=true`
- `EnableRuntimeTraces=true`
- `EnablePausedEnemyPrototypes=true`
- `EnableVerboseRuntimeLogs=false`
- 首轮100未生效已确认是`EnablePausedEnemyPrototypes=false`；现已自动开启。

## 3B61.0测试房恢复证据

- 2026-11-10 19:19日志证明`EnemyArcher.Update`目标缺失使
  `Harmony.PatchAll`整体中止，测试房控制器未初始化。
- 当前游戏`EnemyArcher`仅声明Awake/OnEnable/OnDisable等，Update继承自
  `UnitObject`。
- 修复后成品补丁目标为`UnitObject.Update`，Postfix过滤EnemyArcher。
- 全显式Harmony目标静态扫描无其他缺失声明方法。
- 安装DLL与`obj/Release`逐字节一致；待实机重启确认测试房按钮。
- 第二轮日志已确认`Harmony patched 148 methods`且插件正常加载；按钮仍不可见。
- 当前版本增加`[3B61.0]`按钮创建诊断，并改为优先PlayButton模板、重激活
  已有按钮和强制可见状态。
- CR1差异确认启动补丁的主菜单注入已被删除；当前版本改为MainMenu.Start
  Postfix直接创建入口，不再等待Update轮询。
- 19:32日志未出现MainMenu.Start或按钮日志，因此又增加插件自身Update探测和
  Main Menu场景加载后强制创建。
- 19:36日志仍无运行时消息循环日志；当前恢复MainMenuController.StartInput
  启动注入，只调用TestRoomController.InjectMainMenuEntry。
- 该恢复与CR1风险审查冲突，已撤销；当前改为MainMenu.Update Harmony Postfix
  运行时接管，patcher回到CR1版本。
- 实机反馈撤销后测试房再次消失；当前恢复StartInput最小注入，并保留运行时
  兜底。该例外以哈希门禁和EnableTestRoom配置为约束。
- 2026-11-10 19:47助手自主实机：主菜单显示测试房按钮，点击成功进入测试房；
  日志确认按钮activeInHierarchy=True、interactable=True。
- 截图证据：
  `.test-captures/3b61-main-menu-click.png`、
  `.test-captures/3b61-test-room-entered.png`。
- 3B61.0据此关闭为已通过。

## 3B60.2构建证据

- 100身份仍为`EnemyMillipedeSpiker`；原生毒区域为`TrapPoison`，
  Prefab`Assets/Prefabs/Enemies/Misc/Trap Poison.prefab`。
- 成品确认普通武器扣1、重击扣2、`TimeOfAttack`去重、全Health伤害免疫。
- 成品确认四个原生体节缓存刷新、可见尾节池、原生`ForceKill`死亡。
- 成品确认原生`Trap Poison`生成、自动消失锁定、头节死亡清毒和生命周期清理。
- 安装DLL与`obj/Release`产物SHA-256和长度完全一致。
- 当前配置已开启原型门控；3B60.2已验收，残余风险转总回归。

## 3B60.2首轮策划实机与根因

- 2026-11-10 20:38-20:40策划实测确认普通攻击扣1尾节、重击扣2尾节；
  8个尾节可依次减到0，每节生成毒区，头节死亡时同步清毒。
- 同轮追踪中武器命中扣节能够立即退出追踪。
- 问题1已由20:51日志证明：实例`-147504`扣节前为
  `bodyParts=9, spines=9, colliderEvents=8`，扣1节后立即变为
  `bodyParts=1, spines=1, colliderEvents=0`。原因是缓存重建使用当前层级查询，
  而`FollowAsTail`已改父级的尾节不再被查询到；后续攻击只剩头节动画和音效。
- 问题2已由20:50-20:51日志证明：原生尖刺触发、玩家Health和100来源均正确，
  但`DealDamage`参数为`0.00`，玩家HP始终`6.00->6.00`；同场炮塔伤害也为0。
  `HealthPlayer.DealDamage`源码确认无限生命会在进入原生结算前把伤害改为0。
  策划当时决定关闭无限生命复测，不修改追踪退出逻辑。
- 2026-11-10 20:54版本曾将9个体节的Health、Spine、Flash和ColliderEvents
  引用保存在固定尾节池中，扣节后按可见前缀从快照重建，不再查询
  已被`FollowAsTail`改父级的场景层级。
- 21:00策划确认“扣节后尖刺不再生成”已解决，但反馈尖刺只在近距离触发。
  20:54版本按可见尾节裁剪`spines`，使`EnemyMillipedeSpiker.CanAttack()`使用的
  平均中心随身体缩短，偏离原版放刺距离。
- 21:05修复改为不修改尾节GameObject激活状态：全部9节继续FollowAsTail和位置
  更新，只关闭被扣尾节的Renderer与Collider2D。四个原生缓存始终保留完整
  1头节+8尾节，因此平均中心、攻击距离、动画和尖刺节奏恢复原版口径。
- 玩家追踪退出条件改为`EnemyMillipede.OnDamageTriggerEnter`命中PlayerTeam
  Health；不检查伤害值或前后HP，伤害为0也退出。
- 21:10-21:11运行日志确认命中退出已生效：实例`-114358`在21:10:59出现
  `tracking exit, reason=100 hit player`，实例`-118270`在21:11:15也出现同一退出。
- 同轮实机仍反馈扣节后放刺距离过近、尾节外观未消失。反编译确认
  `FollowAsTail.Update()`每帧按前一节重设`MeshRenderer.enabled`，单次关闭
  渲染会被立即覆盖；原生`CanAttack()`的平均中心则与体节缩短机制冲突。
- 21:17构建增加`FollowAsTail.Update`后置抑制，已扣尾节每帧重新关闭Renderer
  和Collider2D；扣节后`CanAttack()`改用最近可见体节与原生`attackDistance`
  比较，完整8尾节仍走原版门槛。攻击动画、音效、伤害与冷却仍由原生`Attack()`执行。
- 保留诊断：
  `EnemyMillipede.EnableDamageColliders`攻击快照；
  `native cache rebuilt`体节/Spine/ColliderEvents数量；
  每个可见Spine的`Millipede_Spike`附件；
  每次追踪态原生尖刺触发到的Collider与目标Health；
  每次追踪态玩家承伤前后HP、来源、AttackType、立即结算标志和伤害队列。
- 成品反编译确认`FollowAsTail.Update`后置抑制、`CanAttack`最近可见体节门槛、
  `reason=100 hit player`命中退出及attack gate诊断均已编译；实机待策划复测。

## 3B60.3体节再生构建证据

- 身份仍为序号100 `Enemy Forest Millipede`，根MonoScript
  `EnemyMillipedeSpiker / Assembly-CSharp`；实现复用该精确类实例状态和现有
  `EnemyMillipedeSpiker.Update` Postfix。
- 2026-11-10 21:28 Release构建插件与patcher均`0 warnings / 0 errors`；
  安装DLL与`obj/Release`产物SHA-256和长度完全一致。
- 安装插件SHA-256：
  `EECEBC0AD4485B5D8DDF2A62FABBC906E9A9826560C2BF1CC5CDE13133242429`。
- 成品反编译确认`RegrowthSeconds=5f`、每次有效扣节重置
  `NextRegrowthAt`、`MaintainRegrowth`在Update中调用、到期恢复1个尾节，
  未满时继续下一轮5秒计时。
- 头节死亡、离战、禁用和生命周期清理会停止再生；再生不新增或删除毒区。
- 2026-11-10 21:34运行日志确认实例`-387152`的7次扣节分别刷新再生计时；
  停止扣节后`visibleTails`从1按约5.002秒间隔恢复到2、3、4、5。
- 7片毒区在再生期间保持存在且未新增；组件禁用时恢复8节并完成清理。
- 系统日志未发现`3B60.2/3B60.3`异常、空引用或Harmony失败。
- 实机：策划确认可以验收。残余风险为重复扣节/再生可能导致毒区超过8片，
  以及本轮未直接观察到恢复到8和部分体节状态下的头节死亡。

## CR1代码审查证据

- 审查对象：`BloodyBattleBalance/`与`StartupPatcher/`当前全部85个C#文件，
  约35,442行；基线`v0.2.0 / b389598`。
- 2026-11-10 13:55执行`.\build.ps1 -Configuration Release`；插件与patcher
  均`0 warnings / 0 errors`，安装DLL与`obj/Release`逐字节一致。
- 插件SHA-256：
  `B773E71C40732E1ECF7525D0007069C4CA704B29740F57F76E5328D2C9F030C4`。
- patcher SHA-256：
  `64C088229D1441863063E7F5A71C72C599D7D3018670FCE7B787D3D375EFE8BC`。
- `git diff --check`通过；仅报告既有LF→CRLF转换提示。
- 策划表共80条风险：`P0=2`、`P1=25`、`P2=50`、`P3=3`；Excel使用范围85行，
  低于500行上限。代码处理42条，其中已修复（静态）29条、已缓解（静态）
  13条；保留37条、永久规则1条。
- 输出：
  `C:/Users/lenovo/.codex/visualizations/2026/11/10/01a1c3a8-b21d-7ba0-b7b2-4a0ac16e0722/outputs/CR1_3BMod_代码审查策划表.xlsx`
- 策划表SHA-256：
  `0EC0D1749152E755DD1B1AC8493C93B034EB68424490BD7FBC40F410075523DC`。
- 表格公式错误扫描为0；重新导入保存文件后，汇总公式仍为
  `P0=2 / P1=25 / P2=50 / P3=3 / 总行数=80`。
- 成品反编译确认事务式初始化、配置门控、真实伤害补丁、95快照遍历、
  启动哈希门禁和普通日志门控均已编译。
- 源码扫描确认普通`Debug.Log(`为0，普通Info日志调用为0；警告与错误仍保留。
- 实机：未执行。构建、静态检查和策划表不能替代策划实机验收。

## CR2审查基线预留

- 策划决定继续开发更多新内容后再启动第二次CodeReview `CR2`。
- CR1源码树指纹：
  `E1505E593D2187C4D62E63D9BB93A46F8392DAF457BA691A9829B488B5517AE9`。
- CR1插件/patcher哈希与策划表哈希记录在`TASKS/CR2.md`。
- CR2尚未启动；未执行新审查、未生成新风险表、未取得新实机结论。

## 近期验收基线

| 任务 | 状态 | 关键结果 |
|---|---|---|
| `3B59.0` | 已通过 | 95按1秒三连发；分裂斜向/横竖/斜向，单套4颗 |
| `3B58.2` | 已通过 | 96速度6-8反比例梯度与对称37.5%弯曲 |
| `3B58.1` | 已通过 | 96弧线内21发均匀填充 |
| `3B58.0` | 已通过 | 96八发弧线，波间3.0→2.4秒 |
| `3B57.1` | 已通过 | 94两次普通或一次重击立即跳跃 |
| `3B57.0` | 已通过 | 94索敌4.5、跳距6格、浮空约0.5秒 |
| `3B56.0` | 已通过 | 81/82正反各10发，两侧预警同步 |
| `3B55.0` | 已通过 | 87额外84；传送起点/稳定落点各1只89 |
| `3B54.0` | 已通过 | 86固定三轮循环，爆炸减伤90% |
| `3B53.1` | 已通过 | 88/89/90死亡弹幕8/4/16发 |
| `3B52.2` | 已通过 | 84制导60°/s；85爆炸3.0、冲刺0.4 |
| `3B51.1` | 已通过 | 83两波六向尖刺与反向偏转 |
| `3B50.0` | 已通过 | Hammer重击360°判定与速度曲线 |

## 3B60.0构建证据

- 身份：100 `Enemy Forest Millipede`，Prefab根MonoScript
  `EnemyMillipedeSpiker / Assembly-CSharp`。
- 原生游荡由`EnemyMillipede.Update`随机朝向与障碍避让驱动；尖刺为各体节
  默认关闭的`ColliderEvents`。
- 成品反编译确认`5f`游荡周期、精确100名称过滤、原生`colliderEvents`字段、
  `EnemyMillipedeSpiker.Update`前后缀、`EnemyMillipede.OnHit`和
  `EnemyMillipede.OnDamageTriggerEnter`补丁。
- 两类退出分别为玩家来源实际造成100受伤、原生尖刺使玩家生命实际下降。
- 安装插件与`obj/Release`产物SHA-256和长度完全一致。
- 实机未验证；运行证据将在策划测试后写入
  `.test-captures/3b60.0-runtime.log`。

## 3B60.0首轮实机反馈

- 2026-11-10 01:27首轮测试：插件、100组件、5秒追踪和玩家攻击退出正常。
- 追踪状态未持续显示尖刺；接触玩家没有退出追踪。
- 日志证明原生伤害入口在追踪开始前可被调用，但仅切换伤害碰撞器不足以形成
  持续尖刺。
- 修复版改为持续播放原生`attack`动画、按真实体节Collider检测接触、每
  `0.1s`重试原生伤害直到玩家实际掉血，并在追踪期间抑制原生攻击协程。
- 修复版构建成功，安装DLL与`obj/Release`逐字节一致；待策划复测。

## 3B60.0第二轮实机反馈

- 2026-11-10 01:34第二轮：完整`attack`动画会正常收刺；接触时玩家受伤，
  但追踪未退出。
- Spine时间线核对：`attack`时长`1.3333s`，
  `images/Millipede_Spike`附件从`0.0000s`持续到`1.3333s`。
- 尖刺表现改为每个体节冻结在`attack`的`trackTime=0 / timeScale=0`。
- 原生尖刺伤害为非即时队列，旧生命比较发生在队列应用前。当前仅对追踪态
  精确100调用即时原生1点伤害，成功即退出，并抑制追踪态重复排队。
- 第二修复版构建成功，安装DLL与`obj/Release`逐字节一致；待策划复测。

## 3B60.0需求变更版证据

- 2026-11-10策划取消追踪强制尖刺表现，要求追踪不影响原生弹出尖刺。
- 已删除Spine动画冻结、持续碰撞器、即时接触伤害和`CanAttack`抑制。
- 成品反编译确认不再引用`ColliderEvents`、`Spine`、`SetAnimation`、
  `CanAttack`或`DealDamage`。
- 追踪仍每5秒进入，持续朝最近玩家转向；玩家攻击受伤退出保持不变。
- 原生`OnDamageTriggerEnter`正常进入；追踪状态记录玩家伤害前生命，并在原生
  延迟伤害实际应用、生命下降后退出追踪。
- 安装插件与`obj/Release`产物SHA-256和长度完全一致。
- 需求变更版实机未验证；待策划复测原生弹出尖刺和两类退出。

## 3B59.0证据

- 身份：95 `Enemy Forest Scuttle Ringshot Turret`，脚本
  `EnemyScuttleTurret`；投射物`Arrow Split`，脚本`ProjectileSplit`。
- Arrow Split根对象只有一个Collider/Rigidbody和四个视觉子对象，飞行阶段
  是一个完整个体；末段才生成4颗独立子Arrow。
- 当前三发间隔1秒，分裂起始角依次45°、0°、45°。
- 首轮第二发出现8方向；已确认基类EndOfLife反射发生虚分派重入。
  当前改为非虚`DestroyProjectile(false)`，每次只生成一套4颗。
- 成品反编译确认3发、1秒、4颗以及`ShootArrowRoutine`与
  `ProjectileSplit.EndOfLife`补丁。
- 运行证据：`.test-captures/3b59.0-runtime.log`。

## 3B58.2证据

- 96当前21发，角度对称`±26.25°`，37.5%二次弯曲：
  `shapedDistance=0.625t+0.375t²`。
- 速度两端6、中心8，反比例`4/(1+t)+4`；波间2.4秒。
- 离战、禁用和对象池复用恢复原生4发、30°、3秒。
- 运行证据：`.test-captures/3b58.2-runtime.log`。

## 更早证据

- `3B43-3B57`：Hopper、蜘蛛、武器重击、测试房、87传送和94强化。
- `3B31-3B42`：血战、图鉴、生成控制台、弓手、守卫和飞行怪。
- `3B48/3B49`暂停，旧实验参数不是最终验收。
- 完整历史查验压缩归档和对应任务文档。

## 复验原则

- 构建成功后核对安装DLL哈希、成品装配和精确目标类型。
- 实机失败先用`.test-captures/`区分插件、组件、补丁和业务门槛。
- 没有策划反馈或指定证据时不得标记通过。
