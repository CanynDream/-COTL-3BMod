# BOSS3.9：08–49原生Boss刷新路线

状态：技术验证完成，待策划验收；08–49共42条命令已在真实游戏内
全部刷新成功，0 pending、0 未刷新、0 失败

最后更新：2026-11-24 21:08（Asia/Shanghai）

## 目标

让`boss 08..49`离开测试台，经对应原生地牢、原生MiniBoss房间和原生
`MiniBossManager`刷新目标Boss，并覆盖连续编号后的全部42个条目。

## 验收标准

- 08–49每个编号都能定位到对应原生地牢、MiniBoss房间、Assets Prefab根、
  根索引和精确`MiniBossController`行为脚本。
- 每个编号的命令都能进入对应原生房间并由`MiniBossManager`选择目标根，
  不使用Dungeon 1通用房回退或直接spawn Prefab冒充原生路线。
- 批量刷新审计中42条命令均达到`Refreshed=True`，Boss行为类型与图鉴条目一致。
- 保存可按编号复核的日志、截图和路线映射；技术测试不写成策划正式验收。

## 阻塞依赖

- 无；策划已明确授权助手在本任务自主启动和操作游戏测试。

## 非目标

- 不在本任务重做Boss平衡强化或生命阶段HUD。
- 不恢复已弃用的通用Boss房和Prefab替换宿主。
- 不把Juiced的`_P2`资源条件冒充普通Layer1路线，也不把DLC NG+资源
  冒充普通DLC路线。

## 约束

- 编号敌人身份链必须为
  `图鉴序号 -> Addressable Key -> Prefab -> m_Script -> 精确类/程序集`。
- 运行时必须使用游戏原生Boss房与Manager；加载后保留原生入场、召唤、
  阶段和死亡流程。
- 全程关闭存档写入，使用测试房临时数据。
- 当前阶段键鼠优先，但路线实现不得形成永久键鼠专用交互。
- 不覆盖用户未提交改动或历史测试证据。

## 已完成

- BOSS3.8实机确认08–56共49条命令均被接受，但均返回
  `native route pending`，刷新数0，场景切换0，通用房回退0。
- 已定位直接原因：`BossNativeRouteCatalog`把08–56登记为
  `Pending/Unresolved`，`LoadRouteRoutine`只分发`Scene`。
- 已确认原生`MiniBossManager.Start()`从MiniBoss房间Assets Prefab的子层级
  收集`MiniBossController`，并由`CheatConsole.ForcedMiniBossIndex`在
  `Start()`前强制选中根索引。
- 已确认房间资产和Assets资产的Addressable Key按D1–D6及普通/`_P2`区分。
- 已读取D1–D6 MiniBoss Assets的实际根顺序、根名称、脚本类与Health：
  - D1：`Amdusias -> Valefar -> Barbatos -> Agares`。
  - D2：`Gusion -> Eligos -> Zepar -> Bathin`。
  - D3：`Baalzebub -> Saleos -> Haborym -> Astaroth`。
  - D4：`Focalor -> Vephar -> Hauras -> Allocer`。
  - D5：`Abas -> Thoas -> Winter Lightning Cross -> Witness Ipos`。
  - D6：`King of Lambs -> Rot Diseased Bat -> King Jailer -> Pet Guardian
    -> Witness Mammon`。
- 已把D1–D4普通/`_P2`和D5/D6标准MiniBoss的28个编号接入
  `MiniBossRoom`分发；加载时校验Manager选中的根名称和精确行为类。
- 真实游戏抽查：
  - `boss 26`：D1，`Boss Burrow Worm` / `EnemyWormTurret`，1个Health。
  - `boss 37`：D2，`Boss Egg Hopper` / `EnemyHopperAOE`，1个Health。
  - `boss 44`：D3，`Boss Charger` / `EnemyJellySpawner`，1个Health。
  - `boss 52`：D4，`Boss Spider Jump` / `EnemySpiderJumpMiniboss`，
    1个Health。
  - `boss 08`：D5，`Boss Dog 1` / `EnemyDogMiniboss`，2个Health
    （原生Intro与战斗根）。
  - `boss 10`：D6，`Boss Rot 1` / `EnemyLambKing`，1个Health。
- 已确认`Dungeon 2 Story Room Leader 4`的
  `EnemyRoundsRandom.enemySets`直接引用Gusion Easy
  `a524f9dd2ff2b354db51123d7e309e6b`；该房是`boss 36`的原生特殊房候选。

## 修改文件

- `ModDev/TASKS/BOSS3.9.md`：任务范围、身份链、构建与实机记录。
- `ModDev/BloodyBattleBalance/TestRoom/BossNativeRouteCatalog.cs`：
  D1–D6标准原生MiniBoss路线、根索引和精确脚本校验。
- `ModDev/BloodyBattleBalance/TestRoom/BossLabController.cs`：
  原生MiniBoss场景/房间加载、Manager选择校验与加载状态。
- `ModDev/BloodyBattleBalance/TestRoom/TestRoomController.cs`：
  自动化刷新在没有场景切换时逐条等待路线结束。
- `ModDev/Tools/audit-boss-miniboss-routes.py`及
  `find-boss-reference-rooms.py`：MiniBoss根与特殊房资源审计。

## 验证

- 失败信号：BOSS3.8的49条命令全部`Refreshed=False`且
  `NativeRoutePending=True`。
- 构建：2026-11-23 20:45，Release插件与patcher均为
  `0 warnings / 0 errors`；Harmony显式目标361。
- 实机：2026-11-23 21:04–21:10，D1–D6各抽查1条，均
  `kind=MiniBossRoom`、`fidelity=NativeRoom`、根名/类匹配、
  `active=True`、`Refreshed=True`。
- 证据目录：`ModDev/.test-captures/`，文件前缀包括
  `boss3.9-refresh-20261123-210411`、`210526`、`210635`、
  `210750`、`210905`；`boss 26`证据为
  `boss3.9-refresh-20261123-205811`。
- 存档：所有路线进入前设置`AllowSaving=false`、`DisableSaving=true`。

## 已知问题与风险

- MiniBoss根索引代表Assets Prefab内的`MiniBossController`顺序，不是3B69
  编号或楼层编号；必须逐个解析，不能按序号猜测。
- DLC普通/NG+、D1–D3普通/`_P2`、D5/D6 Witness等资源条件不同。
- 已覆盖DLC特殊房、Warrior Trio、Gusion Easy、Zepar Variant、
  Executioner和Vephar Splitter。
- 7个无触发引用的条目已从图鉴和命令剔除：King of Lambs NG+、
  King Jailer NG+、Dorry、Dorry NG+、Brogy、Brogy NG+、Thoas NG+。
- D5 Abas当前可解析到2个Health，测试进度审计应允许原生Intro/战斗双根，
  但仍必须确认战斗根为精确类。

## 下一步

1. 策划实机查看连续编号、移除项和刷新表现。
2. 回归死亡、奖励、退出、重开和`restart`生命周期。
3. 发布前完成手柄导航与提示适配。

当前没有待补充的路线或代码阻塞；若策划反馈某条生命周期异常，再从对应编号
建立新的最小复现，不重新猜测或改写已通过的刷新映射。

## 最终技术验证

- `boss 16`：`Boss Rot 2` / `EnemyHole`，修正了错误的
  `EnemyRotHoleMiniboss` 路线类名。
- `boss 18`：Dungeon6 LeaderRoom，`EnemyBruteBoss` / 3 Health。
- `boss 29`：D2 Story Room Leader 4，`EnemyHopperAOE` / 1 Health。
- `boss 32`：Dungeon Boss 2，Heket 原生召唤
  `EnemyHopperMortarMiniboss` / 1 Health。
- 全量证据：`boss3.9-refresh-20261124-002408.runtime.log`、
  `.bepinex.log`、`.summary.csv`、`-after.png`。
- 全量结果：`CommandsTested=42`、`PendingNoRefresh=0`、
  `Refreshed=42`、`Incomplete=0`。
- Release：2026-11-24 00:35，插件与patcher均为
  `0 warnings / 0 errors`；插件SHA-256
  `CA59A0D8D56E2F76F95C3245B6FDBCC87461A8740143704213CAEC83B50FFA53`。

## 禁止重复

- 不把`boss 08..49`继续留在显式pending后宣称任务完成。
- 不把显示名相近的类当成目标Prefab的MonoScript。
- 不使用Dungeon 1通用房回退、直接Prefab spawn或自制测试台。
- 不把静态检查或助手技术测试写成策划验收通过。
