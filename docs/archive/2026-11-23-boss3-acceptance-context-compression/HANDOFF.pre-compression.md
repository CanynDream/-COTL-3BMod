# 3BMod 当前交接

最后更新：2026-11-23 01:27（Asia/Shanghai）

BOSS系列详细交接：`TASKS/BOSS-HANDOFF.md`。

## 当前目标

BOSS系列进入`BOSS3.0`原生遭遇启动器。Dungeon 1通用房及BOSS2.1/2.2路线
已弃用。`boss 01..07`已由助手完成原生场景和正式Boss战斗技术验证；
`08..58`必须明确pending，不得回退通用房。等待策划验收01–07。

## 活动任务

- `BOSS2.1`：已弃用；Dungeon 1通用房路线由BOSS3.0取代。
- `BOSS2.2`：已弃用；通用房清场、隔离、强制落位和默认剑仅供迁移参考。
- `BOSS2.3`：3B69表H列已改为`状态/触发条件`，注明Juiced二周目、DLC NG+
  与Easy触发；工作簿回读和58张图片检查通过，待策划查看。
- `BOSS3.0`：`boss 01..07`技术验证完成，待策划验收；
  `08..58`显式pending；旧通用房不再进入调度。
- `BOSS1.0`：单/双Boss阶段线、百分比和逐级红色带已实现；尚无带实际阶段
  阈值Boss的实机视觉证据。
- `BOSS2.0`：58个两位序号与三条键鼠命令保留；完整Boss测试宿主由2.1取代。
- `CR2`：小怪/武器静态修复完成，仍有32条风险和8条修复待实机。
- `MULTI-INSTANCE-ALPHA1.0`、`3B66.3`、`3B65.1`和
  `PURGATORY-BLOODYBATTLE-TEST`待复测。
- `DIAG-ROOM-BLACKSCREEN`保持未定位；最近未复现，不能关闭。
- `3BAI2.3`暂停，恢复只读`TASKS/3BAI-HANDOFF.md`。

## BOSS3.0第一切片

- `BossNativeRouteCatalog`登记58条原生路线：
  `01-07`为原生场景，`08-58`为带原因的pending。
- `01-07`场景分别为`Dungeon Boss 1..4`、`Dungeon Boss Wolf`、
  `Dungeon Boss Yngya`、`Dungeon Boss 5`。
- `LoadRouteRoutine`只调用原生路线目录；旧`LoadPrefabRoute`和
  `LoadNormalDungeonBossRoom`已标注DEPRECATED且不可达。
- 未接入的原生路线明确显示`native route pending`，不加载Prefab、不进入通用房。
- `boss 01..07`分别进入各自精确原生场景和Boss房：
  `EnemyWormBoss`、`EnemyFrogBoss`、`EnemyTentacleMonster`、
  `EnemySpiderMonster`、`EnemyWolfBoss`、`EnemyYngyaBoss`、
  `EnemyDeathCatBoss`均出现激活与正生命值。
- 02–07均观察到玩家移动或受击，进入正式战斗而非仅加载场景。
- 退出、死亡、奖励、`restart`和完整剧情分支尚未验证。

## 最近构建

- Release：2026-11-23 01:13；插件与patcher均0 warnings / 0 errors。
- Harmony显式目标361；飞斧、DVD、Boss HUD和Boss Lab路线检查通过。
- 插件SHA-256：
  `5698D4870A7B968C1C76D06DDB96BFDE0CED748C2F7C6D96BB67A965A3514026`。
- patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与各自`obj/Release`逐字节一致。

## 本轮代码变化

- 新增`TestRoom/BossNativeRouteCatalog.cs`与统一原生路线接口。
- `BossLabController`接入原生路线调度；旧通用房仅作迁移参考。
- `boss 01`设置原生`Boss_1`地点、恢复正确战场房、等待原生落位后进入
  `WormBossIntroRitual`触发区，并以激活的`EnemyWormBoss`作为成功条件。
- 02–04接入场景生成依赖修复、对应原生仪式和精确Boss类型。
- 05补齐`GenerateRoom.SpawnHeavyAssets()`后定位`Wolf Intro Convo`。
- 06使用原生`Intro`交互；自动兜底只由匹配的`BBB_AUTO_TEST_BOSS=6`启用。
- 07新增`boss 07 1`/`boss 07 2`：第一阶段走原生拒绝下跪和
  `EnemyGuardian1`；第二阶段保留`Play()+StartPhase2()`快捷入口。
- 原生Boss等待窗口改为90秒，便于人工推进对白；日志拆分旧
  `catalogKind`与真实`native route resolved`。
- 自动测试入口由`BBB_AUTO_TEST_BOSS`显式启用，依次进入测试房和执行指定Boss；
  自动模式会推进原生对白，不改变正式启动流程。
- 进入原生场景前重复强制`AllowSaving=false`、`DisableSaving=true`。
- `build.ps1`改用`test-boss-native-routes.ps1`，验证01–07场景、08–58 pending
  和无通用房回退。
- `Tools/run-boss-agent-smoke.ps1`使用窗口`PrintWindow`截图，供授权测试复用。

## 证据入口

- `TASKS/BOSS-HANDOFF.md`：BOSS系列状态、截图、日志哈希与下一步。
- `TASKS/BOSS3.0.md`：原生遭遇启动器范围、第一切片和后续适配器。
- `TASKS/BOSS2.2.md`：莱蟋入场场景清理、身份链、构建和实机步骤。
- `TASKS/BOSS2.3.md`：3B69状态列三组变体的定义、触发证据和工作簿验证。
- `TASKS/BOSS2.1.md`：正常Boss房路线。
- `TASKS/BOSS2.0.md`：58个序号、命令与路线风险。
- `TASKS/BOSS1.0.md`：21类阶段阈值来源和HUD参数。
- `VERIFICATION.md`：构建与实机摘要。
- `.test-captures/boss3.1-3.6-native-20261123-0113.runtime.log`：
  02–07完整运行快照，SHA-256
  `589255A75309287AFEE490392F90C9250E1A6E95EEC0CD40341B6C9F32E40321`。
- `.test-captures/boss3.1-3.6-native-20261123-0113.bepinex.log`：
  BepInEx快照，SHA-256
  `ADFE66FC0EC464F525245253694A71B29470ADABBD2C500CA62E26E28B4B9681`。
- `.test-captures/boss3.0-boss01-native-r9-20261122-2252.*`：01证据。

## 已知风险

- 已安装版本保留`EnableTestRoom/RuntimeTraces/PausedEnemyPrototypes/`
  `VerboseRuntimeLogs`与Boss Lab诊断探针，发布前必须清理。
- 启动期存在`SkeletonAnimationLODGlobalManager.Update`和`TrapPoison.OnEnable`
  空引用日志；未证明与Boss路线根因相关。
- 曾观察到短时窗口“未响应”；最新一轮连续运行6分钟，Boss房更新、移动和
  `restart`正常。风险保留，不能宣称已彻底修复。
- `boss 01–07`已技术验证；最终01:13诊断修正尚未在重启后的进程中复测。
- `08-58`原生适配器仍待完成。
- 临时状态夹具、退出恢复、原生死亡/奖励流程和老场景兼容尚未完成。
- 手柄导航、提示、焦点、字形和物理设备回归尚未完成。

## Git与文件状态

- `main...origin/main`工作区长期有大量用户`M`/`??`与3BMod新增文件；
  助手未清理、提交或重置，不能把整个工作树当作单任务基线。

## 精确下一步

1. 先读`TASKS/BOSS-HANDOFF.md`、`TASKS/BOSS3.0.md`和活动切片。
2. 由策划验收`boss 01–07`；下一次确认最终构建的
   `native route resolved: kind=Scene`日志。
3. 补01–07退出/死亡/reward/restart，再选择26–58首个原生MiniBoss房适配器。

## 新对话启动

1. 读取本文件、`DECISIONS.md`、`VERIFICATION.md`、`TASKS/INDEX.md`。
2. 只按当前任务编号读取`TASKS/<id>.md`。
3. 编号敌人实现前完成
   `序号 -> Addressable Key -> Prefab -> m_Script -> 精确类/程序集`。
4. 按用户当前授权决定是否由助手启动游戏；不得默认扩大授权。
