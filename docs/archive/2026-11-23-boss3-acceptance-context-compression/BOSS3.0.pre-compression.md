# BOSS3.0：原生遭遇启动器

状态：验收通过（2026-11-23 策划验收，任务关闭）

最后更新：2026-11-23 01:31（Asia/Shanghai）

## 目标

把`boss 01..58`统一接到正式游戏的原生Boss场景、Boss房和原生Manager，
替代BOSS2.1的Dungeon 1通用Boss房预制体替换方案。

## 第一切片验收标准

- `boss 01..07`使用各自原生Boss场景启动。
- `boss 08..58`如果尚未接入原生路线，必须明确提示
  `native route pending`，不能静默回退到通用Boss房或直接spawn Prefab。
- `LoadRouteRoutine`不再调用`LoadPrefabRoute`、`LoadNormalDungeonBossRoom`
  或BOSS2.1通用房间入口。
- 58个命令序号和Addressable Key仍全部保留，方便后续逐条迁移。
- 成品检查验证01–07的精确场景：
  - 01 `Dungeon Boss 1`
  - 02 `Dungeon Boss 2`
  - 03 `Dungeon Boss 3`
  - 04 `Dungeon Boss 4`
  - 05 `Dungeon Boss Wolf`
  - 06 `Dungeon Boss Yngya`
  - 07 `Dungeon Boss 5`
- Release构建0 warnings / 0 errors。
- 实机验收已由策划于2026-11-23确认；`BOSS3.0–3.6`整体关闭。

## 策划验收

- 2026-11-23策划明确回复“验收3.0~3.6”。
- `boss 01`、`boss 02..06`、`boss 07 1`均完成原生场景和战斗验证。
- `boss 07 2`保留最终形态快捷入口；`boss 07`默认第一阶段。
- 本任务关闭，后续退出、死亡、奖励和`restart`作为新的回归工作追踪。

## `boss 01`修复记录

用户实测发现`boss 01`进入武器/法术准备房。复现证据确认：

- `Dungeon Boss 1`场景加载成功，但实际首房是
  `Assets/_Rooms/Entrance Room Dungeon 1.prefab`。
- 原判定把准备房内的任意Team2 Health当成Boss，两个普通目标因此触发了
  “native scene ready”。
- 测试会话进入场景前玩家地点仍是`Base`，没有切换到原生`Boss_1`。
- 场景`(0,1)`的原生房间数据在已安装版本中序列化为
  `Executioner Mini Boss Room.prefab`，且场景生成时已经缓存了该实例。

测试专用修复：

1. 进入场景前设置`PlayerFarming.Location = Boss_1`。
2. 通过场景的`BiomeGenerator.OverrideRooms`恢复`(0,1)`为
   `Assets/_Rooms/Boss Room Dungeon 1_1.prefab`；若场景已缓存旧实例，则用
   原生`Addressables_wrapper.InstantiateAsync`替换对应`BiomeRoom`。
3. 等原生`BiomeGenerator.ChangeRoom`完成玩家落位后，再传入
   `WormBossIntroRitual`的BoxCollider中心，保留原生墙壁、门锁和边界。
4. `boss 01`成功条件收紧为当前战场房内存在激活的精确`EnemyWormBoss`且
   Health大于0；不再接受准备房或普通Team2实体。
5. 仅在`BBB_AUTO_TEST_BOSS`与当前序号一致时自动推进原生对白，供无人值守
   回归；普通手动测试仍保留原生对白和登场。
6. 原生场景加载前重复强制`AllowSaving=false`、`DisableSaving=true`。

## 后续切片

1. 普通MiniBoss原生房适配器：26–58按正确Dungeon、Layer、`_P2`变体和
   `MiniBossManager`选择。
2. 主教/剧情Boss适配器：01–04的剧情状态和入口时机。
3. DLC Manager/场景适配器：08–24、25、DLC NG+与双生Boss。
4. 临时存档状态夹具：Layer2、NG+、DLC节点、前置剧情和原生Boss倍率。
5. Boss选择控制条：`boss`、`next/prev`、`retry`、`phase next`、`exit`。

## 非目标

- 不在本切片假装08–58已经可原生测试。
- 不继续修复Dungeon 1通用房中的空气墙、清场、默认剑和Manager缺失。
- 不把Addressables Prefab直接spawn作为正式Boss验收路线。
- 不修改正式游戏Boss行为或正式存档。

## 约束

- 当前键鼠开发优先；所有入口最终仍需手柄导航与提示。
- 临时`DataManager`和`AllowSaving=false`继续作为测试会话边界。
- 编号Boss身份链继续以3B69表为准。
- 旧BOSS2.1通用房代码标记弃用，只作迁移参考。

## 原生路线模块接口

外部调用只需要：

- `BossNativeRouteCatalog.TryGet(index, out route)`
- `route.Kind`
- `route.SceneName`
- `route.Fidelity`
- `route.PendingReason`
- `route.Location`
- `route.BossRoomPath`

内部实现负责场景映射、房间、Manager、条件状态和错误模式。调用方不直接选择
MiniBoss数组位置，也不直接实例化Boss Prefab。

## 测试缝

- `Tools/test-boss-native-routes.ps1`：验证58条原生路线、01–07场景、
  08–58 pending和旧通用房不在执行路径。
- `Tools/run-boss-agent-smoke.ps1`：通过`BBB_AUTO_TEST_BOSS`进入游戏内测试房
  并执行指定Boss，截图使用`PrintWindow`避免抓取前台其他窗口。
- 限制：静态检查不能替代原生场景内的玩家落位、Boss登场、Manager和死亡流程
  实机验收。

## 已完成

- 已确认BOSS2.1通用房直接spawn会持续产生Manager、门锁、清场和变体问题。
- 已确认01–07存在原生Boss场景资源。
- 已确认当前58个命令与Addressable Key映射保留。
- 新增`BossNativeRouteCatalog`，58个编号全部有原生路线记录；01–07为
  `Scene/NativeScene`，08–58为`Pending/Unresolved`。
- `LoadRouteRoutine`已改为只查询原生路线目录；场景路线进入
  `LoadNativeSceneRoute`，其余明确返回pending。
- `LoadPrefabRoute`和`LoadNormalDungeonBossRoom`标注DEPRECATED；成品检查确认
  调度路径不调用旧通用房。
- `build.ps1`已从旧BOSS2.1检查切换到`test-boss-native-routes.ps1`。
- `boss 01`已跳过准备房并进入正确的原生莱蟋战场；原生登场对白、莱蟋变身、
  Boss顶栏和战斗均已实际出现。

## 修改文件

- `BloodyBattleBalance/TestRoom/BossNativeRouteCatalog.cs`
- `BloodyBattleBalance/TestRoom/BossLabController.cs`
- `BloodyBattleBalance/TestRoom/TestRoomController.cs`
- `BloodyBattleBalance/BloodyBattleBalance.csproj`
- `Tools/test-boss-native-routes.ps1`
- `Tools/run-boss-agent-smoke.ps1`
- BOSS交接、索引、验证和工作日志。

## 验证

- 构建：2026-11-22 22:49 Release通过；插件和patcher均`0 warnings /
  0 errors`；Harmony显式目标360。
- 静态：58个原生命令序号唯一；01–07场景名精确；08–58全部pending且有原因；
  `LoadRouteRoutine`调用`BossNativeRouteCatalog.TryGet`，不调用旧
  `LoadPrefabRoute`/`LoadNormalDungeonBossRoom`；场景路线使用
  `MMTransition.Play`。
- 插件SHA-256：
  `8CDE533B7CECAC568B88F875E8D9205DB329B264FC01DDC9D6620CB1AE1C6DE4`；
  安装产物与`obj/Release`逐字节一致。
- patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`；
  安装产物与`obj/Release`逐字节一致。
- 实机：2026-11-22 22:50-22:52，助手按用户授权自动运行`boss 01`。
  日志确认：
  - 加载并进入`Assets/_Rooms/Boss Room Dungeon 1_1.prefab`。
  - 原生对白自动推进完成。
  - `EnemyWormBoss`为`active=True`，当前房间Health为1、存活为1。
  - 玩家位于竞技场内并进入`Idle`、`HitThrown`、`HitRecover`战斗状态。
  - 画面存在正式“莱蟋”顶栏和原生Boss战斗。
- 证据：
  - `.test-captures/boss3.0-agent-boss01-r9-boss-01-225134s.png`
  - `.test-captures/boss3.0-agent-boss01-r9-boss-01-225144s.png`
  - `.test-captures/boss3.0-agent-boss01-r9-boss-01-225159s.png`
  - `.test-captures/boss3.0-boss01-native-r9-20261122-2252.runtime.log`
  - `.test-captures/boss3.0-boss01-native-r9-20261122-2252.bepinex.log`
  - `.test-captures/boss3.0-boss01-native-r9-20261122-2252.room-trace.log`

## 2026-11-23 01:05-01:13 02–07技术验证

- `boss 02..04`分别进入`Dungeon Boss 2..4`及
  `Boss Room Dungeon 1_2..1_4`，原生仪式后激活
  `EnemyFrogBoss`、`EnemyTentacleMonster`、`EnemySpiderMonster`。
- `boss 05`进入`Dungeon Boss Wolf / Boss Room Wolf`，生成原生重资产，
  调用`Wolf Intro Convo`并激活`EnemyWolfBoss`。
- `boss 06`进入`Dungeon Boss Yngya / Boss Room Yngya`，调用原生`Intro`，
  `EnemyYngyaBoss`进入正式战斗；本次手动路线未触发自动兜底。
- `boss 07`进入`Dungeon Boss 5 / Boss Room Dungeon 1_6`，调用原生祭坛，
  `boss 07 1`通过原生拒绝下跪分支激活`EnemyGuardian1`；
  `boss 07 2`保留`DeathCatController.Play()+StartPhase2()`快捷入口。
- `boss 07 1`已实机确认`EnemyGuardian1`为`healths=1, living=1`，
  玩家可移动并受击。
- 02–07均在竞技场内出现玩家移动或受击状态，且会话保持
  `allowSaving=False, disableSaving=True`。
- 证据快照：
  `.test-captures/boss3.1-3.6-native-20261123-0113.runtime.log`，
  SHA-256
  `589255A75309287AFEE490392F90C9250E1A6E95EEC0CD40341B6C9F32E40321`。
- 01:13 Release构建通过，插件与patcher均0 warnings / 0 errors，
  Harmony目标361；插件SHA-256
  `5698D4870A7B968C1C76D06DDB96BFDE0CED748C2F7C6D96BB67A965A3514026`。
- 最终构建增加仅测试用的90秒原生Boss等待和原生路线诊断标签；
  此诊断修正尚未在重启后的游戏进程中复测。

## 已知问题与风险

- `boss 01..07`已完成助手技术验证，但退出、死亡、奖励和剧情条件仍需回归。
- 08–58在原生适配器完成前不可测，这是显式缺失，不允许回退掩盖。
- 当前BOSS2.2的通用房清理/隔离实现将退出执行路径。

## 下一步

1. 后续补`boss 01..07`退出、死亡、奖励和`restart`回归。
2. 选择08–58中的首批原生MiniBoss/DLC适配器。
3. 正式发布前关闭测试入口、高频追踪和原型代码。

## 禁止重复

- 不把08–58退回Dungeon 1通用房。
- 不用Prefab直接spawn冒充原生遭遇。
- 不按MiniBoss数组顺序猜测Boss变体。
