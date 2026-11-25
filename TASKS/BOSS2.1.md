# BOSS2.1：正常地牢Boss房直达

状态：历史实现；通用Dungeon 1 Boss房路线已由BOSS3.0弃用

最后更新：2026-11-22 19:10（Asia/Shanghai）

## 目标

在3BMod测试房输入`boss XX`后离开测试房，通过游戏加载界面进入正常地牢Boss
战环境，并在其中生成所选Boss。

## 验收标准

- `boss 01..58`从测试房命令台触发原生加载界面。
- 普通Boss进入Dungeon 1原生Mini Boss房，不再进入测试房战斗台。
- 房间内只保留所选Boss，不保留原生Mini Boss；Boss可正常移动、攻击和死亡。
- `05/06/07`使用各自原生Boss场景；`25`使用执行者房间资产中的精确Boss。
- `phase next`和`restart`在正常Boss环境中继续可用。
- 退出测试跑局后恢复原`DataManager`；测试期间不写入正式存档。

## 阻塞依赖

- 原`CheatConsole.BossRoom`路线因测试场景不存在CheatConsole已证伪；当前改走
  原生地牢门与`BiomeGenerator`，不依赖作弊控制台。
- `Boss 07`是场景内嵌Boss，不能按普通敌人Prefab加载。
- `Boss 25`的Addressable对象是执行者房间资产，必须从资产中解析
  `EnemyBruteBoss`子对象。

## 非目标

- 不把普通Boss房替换成各自最精确的原生章节/层数房间；本任务先固定使用
  Dungeon 1 Boss房作为正常战斗宿主。
- 不执行Boss奖励、招募和正式跑局完成统计。
- 不在正式存档或普通玩家跑局中开放该入口。
- 不在测试房战斗台继续修复或验收Boss机制。

## 约束

- 测试入口按策划决定只使用键鼠。
- 助手不启动游戏；实机由策划执行。
- 测试跑局沿用测试房的无存档临时`DataManager`，退出后恢复原数据。
- 修改编号Boss前必须记录图鉴序号到精确运行时身份的预检证据。

## 身份预检

- 58条Boss名单、Canonical Prefab、行为类和Addressable Key来自已验收的
  `3B69.0`资源审计；当前工作簿58个Key唯一。
- `3B69.0`已完成58个根`MonoScript`、行为类、攻击协程和序列化字段回读，
  本任务不改变Boss行为类，只改变宿主环境。
- 首个实机目标`Boss 27`：
  - 图鉴序号：`B69-027`
  - Addressable Key：`8a996d6de67a84eb3ba6ccef8755e42c`
  - Prefab：`Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Burrowing Worm Miniboss.prefab`
  - MonoScript PathID：`1545112743410473352`
  - 精确类/程序集：`EnemyWormTurret / Assembly-CSharp`
- `Boss 05/06`根脚本分别为`EnemyWolfBoss`、`EnemyYngyaBoss`，走原生场景。
- `Boss 07`是`Dungeon Boss 5`场景内嵌`EnemyDeathCatBoss`，走原生场景。
- `Boss 25`的Key指向`Executioner Mini Boss Room Assets.prefab`，其中精确
  战斗实体为`Enemy Forest Brute Miniboss`，根脚本`EnemyBruteBoss`。

## 设计方案

- 命令进入`BossNormalRoomSession`，先冻结测试房交互并保留DDOL命令台。
- 普通Boss通过`Inteaction_DoorRoomDoor.GetFloor(Dungeon1_1,false)`初始化
  原生临时跑局，加载`Dungeon1`后读取`CurrentMap.GetBossNode()`并调用
  `MapManager.EnterNode`，由Mini Boss节点生成并进入Boss房。
- 原生房间加载完成后禁用原生`MiniBossManager`，清理其Mini Boss根，再把所选
  Prefab生成在`GenerateRoom.RoomTransform`中心。
- 所选Boss使用原生Health、移动和攻击组件；测试层只负责加载、HUD、重载和
  阶段跳转。
- 所选Boss全部死亡后打开原生房间门；不触发奖励、招募或存档写入。
- 场景型Boss使用现有`MMTransition`原生场景路线。

## 已完成

- 已复核BOSS2.0首测异常来自测试房`RoomLockController.CloseAll`空引用。
- 已确认原生Boss房入口、58条Boss资源映射和特殊Boss宿主差异。
- 首测发现测试房没有`CheatConsole`，原生`BossRoom`链会无限等待；已改为
  直接调用原生地牢门初始化与Boss房坐标切换。
- 等待原生`MiniBossManager`完成选择后停止其协程、禁用管理组件并移除原生
  Mini Boss和房间内Team2敌人。
- 所选Boss实例化在`GenerateRoom.RoomTransform`中心，使用原生场景碰撞与镜
  头；不再添加`TestRoomSpawnPlacementGuard`。
- 普通Boss、Dorry/Brogy双生和`Boss 25`子对象均走同一正常房间宿主。
- 所选Boss全部死亡后通过`RoomLockController.OpenAll()`打开房间出口，并标记
  当前房间完成，不触发奖励或招募。
- `05/06/07`仍使用各自原生场景；`restart`可重新加载，`phase next`继续读取
  当前正常房间内Boss Health。
- 测试房在正常Boss会话期间隐藏自制菜单，只保留DDOL命令台；Esc仍可打开退出
  提示并恢复原主存档数据。
- `inTestRoom`与`bossNormalRoomSession`为互斥状态；进入正常Boss房后测试房
  专用补丁门控全部关闭。
- 修复测试临时数据在`SetTutorialVariables()`后重新开启保存的问题，明确再次
  设置`AllowSaving=false`和`DisableSaving=true`。

## 修改文件

- `BloodyBattleBalance/TestRoom/BossLabController.cs`：
  正常Boss房等待、原生Boss替换、普通房间生成和完成逻辑。
- `BloodyBattleBalance/TestRoom/TestRoomController.cs`：
  正常Boss会话输入、测试菜单退出和临时存档保护。
- `BloodyBattleBalance/TestRoom/TestRoomSpawnConsole.cs`：
  BOSS2.1命令诊断标识。
- `Tools/test-boss-lab-routes.ps1`：
  成品检查原生Boss房调用、禁止测试放置Guard和确认房间出口完成。

## 验证

- 构建：2026-11-22 18:54 Release；插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标360。
- 成品检查：58个序号/Key唯一；存在原生地牢门`GetFloor`与
  `BiomeGenerator.ChangeRoom`调用；Boss路径不含
  `TestRoomSpawnPlacementGuard`；房间完成引用`RoomLockController.OpenAll`。
- 插件SHA-256：
  `21C6EF5774750D9A44478C91DDA4C7290DDF619FC28B8C4019003446518AEEDE`；
  安装产物与`obj/Release`一致。
- 实机（助手，2026-11-22 19:01-19:07）：`boss 27`进入Dungeon 1正常
  `Boss Room Dungeon 1_1`，生成`Boss Lab 27 Amdusias`，Health数1，
  Boss顶栏显示；玩家从`Idle`进入`Moving`，坐标由`(5.10,4.67)`移动到
  `(7.37,5.21)`，证明镜头与键鼠操作恢复。
- 实机：正常Boss房内命令台可重新打开；`restart`在19:05成功重建房间和
  Boss 27。
- 实机：`phase next`对27返回“无生命阶段阈值”。27的精确类
  `EnemyWormTurret / Assembly-CSharp`不在BOSS1.0登记表，行为符合当前设计。
- 证据：`TASKS/BOSS-HANDOFF.md`；本轮截图和四份原始日志均在
  `ModDev/.test-captures/boss2.1-agent3-*`或
  `boss2.1-agent-20261122-1907.*`。
- 运行诊断：`ModDev/.test-captures/boss2.1-runtime.log`。
- CheatConsole等待问题原始Unity日志：
  `ModDev/.test-captures/boss2.1-player-cheat-chain.log`。
- 基地重载问题Unity日志：
  `ModDev/.test-captures/boss2.1-player-base-reload.log`。
- 普通节点问题Unity日志：
  `ModDev/.test-captures/boss2.1-player-normal-dungeon.log`。
- 最新地图未初始化问题Unity日志：
  `ModDev/.test-captures/boss2.1-player-node-missing.log`。
- 存档：代码明确禁用保存；尚未实机退出并核对原`DataManager`恢复。

## 已知问题与风险

- 原生Boss房生成会先创建一次原生Mini Boss，再被所选Boss替换；本轮确认
  清理和HUD绑定成功，但死亡事件、奖励和退出清理仍需逐项验收。
- 第三次测试已确认`Dungeon1`场景正确，但普通节点地图没有`IsBoss`房；现已
  改为直接进入当前地图的Mini Boss节点。
- 若临时地图尚未生成，先调用`MapManager.GenerateNewMap()`；后续读取失败时
  每5秒输出地图和节点状态。地图存在但没有Boss节点时也会重建一次。
- 特殊Boss依赖房间内嵌对象或剧情场景，不能套用普通Prefab路径。
- 当前实现仍调用`MapManager.GenerateNewMap()`、`AddNodeToPath()`并手工
  设置`OverrideRooms`后`Regenerate`；虽然本轮通过，仍应评估是否改成完全
  原生节点入口，减少地图状态模拟。
- 启动期存在`SkeletonAnimationLODGlobalManager.Update`和
  `TrapPoison.OnEnable`空引用日志；曾观察到短时“未响应”，最新一轮连续运行
  6分钟正常。根因未证明，不能写成已修复。

## 下一步

1. 策划确认本轮`boss 27`助手实机证据是否满足BOSS2.1验收。
2. 下一次授权测试先做Esc退出后的原存档恢复，再测`boss 05/14/25`特殊路线。
3. BOSS1.0优先用`boss 25`验证66%/33%阶段线和逐级红色带。

## 禁止重复

- 不再把Boss生成在3BMod自制测试台。
- 不直接调用测试房不存在的`RoomLockController.CloseAll`。
- 不把原生房间的Mini Boss与所选Boss同时保留。
- 不写入正式存档。
