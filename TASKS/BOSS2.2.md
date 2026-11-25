# BOSS2.2：测试Boss房完全隔离并清除莱蟋

状态：历史实现；通用房清理/隔离/落位/默认剑已由BOSS3.0弃用

最后更新：2026-11-22 21:21（Asia/Shanghai）

## 目标

让Boss Lab测试Boss房只保留当前所选测试Boss；完全删除原生莱蟋本体、入场
仪式和所有非目标敌人，并让`boss 01`跳过自身战前镜头直接开始第一阶段。

## 验收标准

- 进入正常Boss房后不再创建或保留`INTRO RITUAL`层级。
- 原生`Boss`根、`EnemyWormBoss`本体、莱蟋短入场及相关残留全部删除。
- 原`Ritual Enemies`、`Surrounding Enemies`、人类莱蟋、血祭符阵和仪式
  环境机关均不在最终房间中活动。
- 测试会话期间持续审计房间内Team2实体，只允许当前测试Boss的初始Health；
  双生测试允许对应两个Boss。
- 任何原生小Boss、原生莱蟋、Boss主动召唤单位或延迟生成的额外敌人都不留在
  房间中干扰测试。
- 房间墙体、灯光、地面、通路和门等功能性内容保留。
- Boss房就绪后玩家被直接放入竞技场内部，不再被进入房间的锁定门/空气墙
  挡在场外；房间边界和门锁本身保留。
- 玩家落点位于Boss中心下方`4`单位，并优先选择
  `RoomLockController.IsPositionOutOfRoom`判定为房内的方向；双人左右错开。
- `boss 01`生成的`EnemyWormBoss`跳过`WormBossIntro`镜头与演出，
  直接调用原生`BeginPhase1()`。
- `boss 01`只有所选Boss一个初始Team2战斗实体；Boss可正常移动、攻击、
  受伤并显示顶栏。
- 其他Boss编号继续使用各自已有路线和入场逻辑。
- 所有新清理和隔离逻辑只在Boss Lab测试会话中启用，不改变正式游戏里的
  原生Boss房间、敌人生成或Boss战。
- 实机验收由策划执行；助手不自行启动游戏。

### 附加任务：测试BOSS房默认剑

- 进入普通测试BOSS房并把玩家放入竞技场后，每个活动玩家自动装备
  `EquipmentType.Sword`，等级`1`。
- 不需要拾取地面武器；装备后普通攻击、重击和武器UI使用同一原生
  `PlayerWeapon`路径。
- 该行为只在Boss Lab正常房间测试会话启用，正式游戏、主菜单和其他测试房功能
  不自动换武器。
- 双人时两个活动玩家都装备1级默认剑。
- 测试责任仍属于策划；助手只做构建与成品静态检查。

## 阻塞依赖

- 无（可立即开始）。

## 非目标

- 不通过全局Harmony修改`EnemyWormBoss`、`EnemySpawner`或正式敌人的生成/攻击。
- 不删除房间的墙体、灯光、地面、寻路、通路或门。
- 不删除或禁用`RoomLockController`/`EnemyBlocker`边界碰撞来规避空气墙。
- 不改变其他Boss的Prefab入场逻辑。
- 不以保留Boss召唤物为理由放过非目标Team2；测试房内这些单位会被隔离删除。
- 不写入正式存档。

## 约束

- 双输入永久基线；本次仍只处理测试环境的实体生命周期，不新增输入绑定。
- 当前阶段按策划要求继续优先键鼠；正式发布前仍需手柄回归。
- 工作区存在大量策划既有未提交改动；只修改本任务相关文件。
- 实机测试由策划执行，助手只实现、构建和准备验证步骤。

## 编号敌人身份预检

### `B69-001`莱蟋 / Leshy

- 图鉴序号：`B69-001`
- 测试命令：`boss 01`
- Addressable Key：`6b783899cfde47f43b6964ab677504c6`
- Prefab：
  `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Worm Boss.prefab`
- Prefab Bundle：`6fe4425ce1cde8989f5ddd4b1099d3a8.bundle`
- Prefab根对象PathID：`-9206984697890806764`
- 根对象：`Enemy Forest Worm Boss`
- 精确战斗组件PathID：`-6640516311496915061`
- `m_Script` PathID：`-1827447087715259629`
- MonoScript：`EnemyWormBoss`
- 命名空间：空
- 程序集：`Assembly-CSharp`
- 确认方法：`Preload()`、`BeginPhase1()`

### Boss 01自身短入场

- 组件PathID：`586756264429494866`
- `m_Script` PathID：`8386465956796608028`
- MonoScript：`WormBossIntro`
- 命名空间：空
- 程序集：`Assembly-CSharp`
- 原生`PlayRoutine`包含镜头、震动和延迟后`wormBoss.BeginPhase1()`；
  本次跳过该协程并直接调用精确的`EnemyWormBoss.BeginPhase1()`。

### Dungeon 1 Boss房莱蟋入场仪式

- Room Addressable Key：`c68d57ce4da341444827fd95d26b4c97`
- Room Prefab：
  `Assets/_Rooms/BossRoomAssets/Boss Room Dungeon 1_1 Assets.prefab`
- Room Bundle：`80f43ae81bdc228a5f42d2c3fe81b00b.bundle`
- 层级根：`INTRO RITUAL`
- GameObject PathID：`4022222992469949848`
- 精确组件PathID：`-5146080404361494354`
- `m_Script` PathID：`1755539676345665949`
- MonoScript：`WormBossIntroRitual`
- 命名空间：空
- 程序集：`Assembly-CSharp`

该层级包含：

- `Leader`：人类莱蟋。
- `Ritual Enemies`：5个仪式敌人。
- `Surrounding Enemies`：15个周围敌人。
- 血祭对象、粒子、地面符阵、治疗特效与环境陷阱。

因此删除`WormBossIntroRitual`所在GameObject即可一次性删除完整入场场景，
不需要按`Enemy (n)`显示名逐个匹配。

## 设计方案

- 在原生Boss房替换逻辑中，用房内精确类型
  `GetComponentsInChildren<WormBossIntroRitual>(true)`定位并销毁整个
  `INTRO RITUAL`根对象。
- 用房内精确类型`GetComponentsInChildren<EnemyWormBoss>(true)`定位原生莱蟋，
  优先通过其`MiniBossController`父对象删除完整原生`Boss`根。
- 保留现有`MiniBossController`和Team2清理，以继续移除原生小Boss。
- 所选测试Boss绑定后，在其测试会话根上挂载
  `BossLabEnemyIsolation`；该组件每帧扫描当前Boss房的Team2列表，立即
  禁用并销毁不在允许Health集合内的实体。
- 允许集合复制自所选测试BossPrefab当前实例的Health，不持有会在清理阶段
  被清空的外部列表引用。双生Boss的两个实例均允许。
- 原生房间和Boss清理完成后，先等待一帧，再中止玩家现有寻路，把每个活动
  玩家直接传到竞技场内。目标点优先采用中心下方4单位，若房间边界判定为房外，
  依次尝试上方、左方、右方和更近的下方；不修改边界碰撞。首次落位后等待
  `0.5s`再次校正，覆盖原生首次入房延迟寻路。
- 对`boss 01`，停止/禁用所选Prefab上的`BossIntro`，调用
  `EnemyWormBoss.Preload()`，待召唤资源至少加载一项后直接
  `BeginPhase1()`。
- 等待资源加载是为了避免原生`SpawnIE`在空列表上取随机项；不等待完整入场。
- 其他Boss仍启动各自原生`BossIntro.PlayRoutine(false)`。
- 第二次竞技场落位完成后，对每个活动玩家执行原生
  `PlayerWeapon.SetWeapon(EquipmentType.Sword, 1)`，强制武器状态并写入
  `currentWeaponLevel=1`。

## 已完成

- 已读取当前交接、长期决策、验证记录、BOSS任务和工程流程。
- 已从当前游戏catalog与Bundle完成`B69-001`的完整运行时身份链。
- 已确认`INTRO RITUAL`的实际`WormBossIntroRitual`类型及完整层级内容。
- 已确认当前BOSS2.1只清理小Boss和Team2实体，未清理该仪式层级。
- 已确认当前Prefab路线会主动启动`WormBossIntro`。
- 已确认原生莱蟋位于`Boss <- Enemy Forest Worm Boss`层级；`Boss`根带
  `MiniBossController`，`Enemy Forest Worm Boss`带`EnemyWormBoss`。
- 已实现原生莱蟋根、仪式根和所有非目标Team2的测试会话隔离。
- 实机日志确认玩家到达Boss房时仍在门外`(-7.88, 0.13)`，Boss中心为
  `(-0.07, 2.00)`；用户确认存在空气墙无法进入中央。
- 已实现测试专用玩家竞技场落位并保留原生门锁边界。
- 已实现第二段竞技场落位后为所有活动玩家装备`Sword`等级1。

## 修改文件

- `BloodyBattleBalance/TestRoom/BossLabController.cs`：在正常Boss房清理
  精确`WormBossIntroRitual`层级和原生`EnemyWormBoss`根；测试会话每帧隔离
  非目标Team2；房间就绪后将玩家放入竞技场；`boss 01`销毁自身`BossIntro`组件，等待
  `EnemyWormBoss`召唤资源后直接调用`BeginPhase1()`；所有活动玩家经原生
  `PlayerWeapon.SetWeapon`装备1级默认剑。
- `Tools/test-boss-lab-routes.ps1`：新增仪式精确类型查找、无入场直开阶段和
  召唤资源预载、原生莱蟋查找、测试会话Team2隔离组件和玩家竞技场落位的
  成品IL检查，并检查`ForceWeapons`和`SetWeapon(Sword, 1)`参数。
- `TASKS/BOSS-HANDOFF.md`、`TASKS/INDEX.md`、`HANDOFF.md`、
  `DECISIONS.md`、`GLOSSARY.md`、`VERIFICATION.md`、`WORKLOG.md`：更新任务
  状态、长期规则、领域词表、构建与下一步。

## 验证

- 构建：2026-11-22 21:21 Release通过；插件和patcher均`0 warnings /
  0 errors`；Harmony显式目标360。
- 静态：最终Boss Lab路由检查通过58个唯一序号、58个唯一Key、原生Boss房
  路线、精确`WormBossIntroRitual`与`EnemyWormBoss`清理、
  `EnemyWormBoss.Preload`与`BeginPhase1`调用、仅测试会话挂载的非目标
  Team2隔离组件、玩家竞技场落位与边界判定、默认剑`SetWeapon`调用与参数、
  房间完成。
- 插件SHA-256：
  `90F4ED6B393DFCBF6F870F4D98CF85B1B52A76B1BDBD3F73474428603795305E`；
  安装产物与`obj/Release`逐字节一致。
- patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`；
  安装产物与`obj/Release`逐字节一致。
- 实机：尚未执行；等待策划验收。
- 存档：仍沿用测试跑局临时的`AllowSaving=false`/`DisableSaving=true`；
  本任务不新增存档写入。
- TDD验收缝：`Tools/test-boss-lab-routes.ps1`；先要求装备方法存在，实施前按
  预期失败，实施后构建并通过。该检查不能替代实机攻击手感验收。

## 已知问题与风险

- `WormBossIntroRitual.Awake`会在房间加载时修改部分材质和环境对象；本任务在
  房间就绪后销毁整个层级，未证明所有已产生的全局材质副作用都会恢复。
- `EnemyWormBoss.Preload()`是异步加载；若超时，日志必须明确拒绝开战，
  不能冒险在空召唤列表上启动阶段。
- 测试会话会删除Boss主动召唤出的非目标单位，因此召唤类Boss的攻击压力不再
  等同于正式战斗；这是策划要求的“只有测试Boss”隔离语义。
- 若某个Boss把必需的阶段部件作为新的独立Team2实体运行时生成，它们也会被
  隔离；出现该情况时应为对应Boss增加明确的白名单，而不是放宽整个房间。
- 所有实现只位于Boss Lab代码；未新增全局Harmony目标，但不等于已完成正式版
  全局回归，测试后仍应做一次普通Boss房非回归检查。
- 玩家落点使用中心下方4单位的优先值；实际碰撞体、房间外形和Boss占位仍需
  策划实机确认，必要时再按截图微调。
- 实机画面、顶栏、受伤和阶段转换尚待策划确认。

## 下一步

1. 策划先输入`boss 27`，确认房间中没有任何原生莱蟋、仪式敌人、原生小Boss
   或额外Team2，只剩Amdusias。
2. 再输入`boss 01`，确认没有原生残骸或仪式层级，只有所选莱蟋立即开战，
   可移动、攻击、受伤且顶栏正常。
3. 确认玩家出生在中央竞技场内、四周边界仍存在；观察Boss召唤物是否立即被
   隔离，并反馈运行日志或截图。
4. 确认进入BOSS房后无需拾取，背包/角色已持有1级默认剑且可正常轻重击。

## 禁止重复

- 不按`Enemy (n)`等显示名逐个删除仪式敌人。
- 不把`WormBossIntroRitual`与`WormBossIntro`混为同一对象。
- 不在未调用`Preload()`或召唤资源为空时调用`BeginPhase1()`。
- 不删除房间墙体、灯光、地面、寻路、通路或门。
- 不为测试隔离添加全局Harmony生成拦截或修改正式游戏Boss玩法。
- 不把原生莱蟋本体与`INTRO RITUAL`视为同一个对象；两者都要删除。
