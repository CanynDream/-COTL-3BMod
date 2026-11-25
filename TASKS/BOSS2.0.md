# BOSS2.0：Boss测试路线与原生房间直达评估

状态：命令、序号与路线保留；完整Boss测试宿主已由BOSS2.1取代，等待策划验收

最后更新：2026-11-22 19:10（Asia/Shanghai）

## 目标

比较“直接spawn Boss Prefab”和“进入Boss原生房间后开始战斗”两类测试方式，
确认能否以3B69表中的两位Boss编号实现`boss x`直达命令。

## 验收标准

- 明确spawn路线会绕开哪些原生Boss生命周期和测试语义。
- 证明当前游戏内是否存在可复用的原生Boss房进入链路。
- 确认3B69的58个编号能否唯一映射到地牢、层数、房间、遭遇索引和形态变体。
- 给出`boss x`可以实施、需要补数据或不可实施的明确结论。
- 不启动游戏；不读取或写入正式存档。

## 阻塞依赖

- `boss x`若要求覆盖全部58条，必须补齐“表编号 -> 房间路线 -> 遭遇索引 -> 变体
  选择”的数据映射。
- 原生路线会改变普通跑局状态；必须由策划决定使用一次性存档、专用测试档，
  还是只在隔离测试容器中加载原生房间。

## 评估阶段非目标（后续已由策划授权实现）

- 初始评估不改Boss攻击、血量或Prefab；后续仅新增Boss测试路由与3B69
  指令列，仍不改Boss玩法和资产。
- 不把“房间已加载”写成“Boss行为已验证”。
- 不让`boss x`静默回退到Prefab spawn。
- 不在普通存档上自动开始新跑局。

## 约束

- 策划明确指定全部Boss测试只使用键鼠；测试环境的导航、提示、焦点和实体手柄
  回归整体延后，不影响正式玩法输入中立架构。
- 测试责任属于策划；助手只做静态检查、构建和测试准备。
- 正式存档保护优先于测试便利性。
- 只有精确房间与遭遇均确认后，才允许写`boss x`路线代码。

## spawn路线风险

当前测试房的`spawn <index>`走
`TestRoomController.SpawnEnemyAtPlayerRoutine`：

- 通过Addressables加载单个Prefab，并在玩家位置`Instantiate`。
- 只额外挂`TestRoomSpawnPlacementGuard`；没有创建原生Boss房生命周期。
- 不经过`MiniBossController.IntroRoutine`、`MiniBossManager.Play`、
  `OtherMinibossManager.Play`或`DungeonLeaderMechanics.OnInteraction`。
- 不保证`RoomLockController`、门、镜头、Boss音乐、奖励箱、Boss登场动画和
  `EnemiesToTrack`在原生时机初始化。
- 测试房会移除门和部分场景物件；Boss可能依赖固定出生点、场地边界、房间根
  或专用场景管理器。
- DLC剧情Boss、双生Boss、最终战、三眼房间和阶段换对象Boss尤其容易只生成
  “可攻击Prefab”，而缺少原生战斗编排。
- 在普通地牢直接spawn会污染原生清房、击杀、掉落、跑局统计和后续节点状态，
  且可能影响后来保存的跑局数据。

结论：spawn适合单Prefab攻击/命中烟测，不适合作为Boss阶段、登场、奖励和
完整战斗循环的验收环境。

## 原生房间路线证据

当前`Assembly-CSharp.dll`
SHA-256 `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`
确认：

- `Interaction_BossPortal.ChangeRoom`和
  `Interaction_TempleBossDoor.ChangeRoom`最终调用
  `BiomeGenerator.ChangeRoom(BossCoords.x, BossCoords.y)`；
  对`Boss_1..Boss_4`特殊情况下调用`BiomeGenerator.ChangeRoom(0, 1)`。
- `PlayerRelic.TeleportToBossRoom`优先使用
  `BiomeGenerator.GetBossRoom()`并调用`BiomeGenerator.ChangeRoom`。
- 这些入口只在“当前已生成地牢”内跳转到已存在的Boss房，不能把任意3B69
  编号转换成跨地牢Boss。
- `CheatConsole.BossRoom(layer, dungeon)`存在完整开发链：
  `SETDUNGEONnLAYERx -> LOADDn -> N -> NODELAST -> BOSSROOM`，
  每步等待5秒，说明可在开发档从指定地牢层直接启动Boss房。
- `MiniBossManager.Start`默认按
  `BossEncounters[GameManager.CurrentDungeonLayer - 1]`选择Mini Boss。
- `CheatConsole.ForcedMiniBossIndex`可在该Manager启动前强制选择索引。
- `DungeonLeaderMechanics`负责主教类大Boss交互与战斗入口；
  `DeathCatRoomManager`、`YngyaRoomManager`、`OtherMinibossManager`等还有
  各自独立流程，不能用同一个MiniBoss索引代表全部Boss。

结论：原生房间路线技术上成立，但不能只实现“传送到一个通用Boss房”。

## 3B69编号审计

只读副本SHA-256
`B5834DE6DC5EE9254B6016D15186CBE757C32C1C3A2EFA9AE9CD8AD3F4438CC4`。

- `Boss图鉴`有58条唯一编号`B69-001..B69-058`。
- 按“仅保留后两位数字”规则，命令取值范围应是`01..58`，显示时保留前导零。
- 表中已有：区域、Prefab路径、行为类、Addressable Key、Bundle。
- 表中没有：地牢编号/层数、房间路径、Map节点、Manager索引、形态选择字段。
- `资源审计`同样只有Prefab、行为类、生命和Addressable信息，没有房间路线。

房间结构进一步证明编号不是一一对应房间：

- Dungeon 1 Mini Boss房资源只有4个Boss根，却对应表内9个基础小Boss形态。
- Dungeon 2有4个Boss根，对应表内10个基础形态。
- Dungeon 3有4个Boss根，对应表内9个基础形态。
- Dungeon 4有4个Boss根，对应表内5个相关条目。
- Dungeon 5 / 6 Mini Boss房各有5个根；DLC表条目还包含独立剧情房、
  NG+、双生、见证者和特殊场景Boss。
- `B69-025`是执行者场景内嵌Boss；`B69-007`是最终战场景内嵌Boss。
- `B69-005` Wolf、`B69-006` Yngya有独立Boss场景；不能按普通
  `MiniBossManager.BossEncounters`索引进入。

所以编号`B69-026/027/028`可能共用“钻地蠕虫”根并切换NonSpawner/基础/Juiced，
并非三个独立房间。`B69-031/032`、`B69-033/034`等同类情况也会让
`ForcedMiniBossIndex`只选中同一根，无法仅靠编号决定具体变体。

## 存档与状态风险

- `GameManager.NewRun`调用`DataManager.SetNewRun`。
- `DataManager.SetNewRun`会增加`dungeonRun`，重置跑局房间、击杀、伤害、
  招募、遗物和Boss倍率等运行状态。
- 普通地牢直达不是只读测试；后续保存可能把测试跑局、击杀和进度写回存档。
- `CheatConsole.CheatAccepted`还会写入`DataManager.CheatHistory`。
- `CheatConsole.BossRoom`依赖正式跑局和`CheatChainRunner`，不能视为存档隔离。
- 因此直接对所有Boss开放`boss x`，即使在测试房内发起，也可能离开隔离环境。

## 路线可行性结论

| 目标 | 结论 | 原因 |
|---|---|---|
| 当前地牢内跳到已存在的Boss房 | 可行 | `BiomeGenerator.GetBossRoom`/`BossCoords`原生链路 |
| 指定地牢和层数启动Boss房 | 条件可行 | `CheatConsole.BossRoom`存在，但会重置普通跑局 |
| 用B69的两位编号指定精确Boss | 当前不可通用 | 表缺少房间/层/Manager索引/变体映射 |
| 在测试房加载单Boss Prefab | 可行但低保真 | 绕开房间、Intro、Boss Manager和奖励流程 |
| 最终战、Yngya、Wolf、执行者等特殊Boss | 需逐条路线 | 场景/剧情管理器不同，不能统一按MiniBoss索引 |

最终判断：原生房间直达是正确方向，但“`boss 01..58`一条命令覆盖全部Boss”
在当前数据基础上不能安全实施。直接硬编码猜测会把房间、变体或存档状态做错。

## 便捷测试方案比较

| 方案 | 速度 | 原生完整度 | 存档风险 | 适用结论 |
|---|---|---|---|---|
| 测试房直接spawn Prefab | 最快 | 低 | 无正式存档风险 | 只做命中、弹体、血条烟测 |
| 普通地牢`CheatConsole.BossRoom` | 中 | 高 | 高 | 仅限一次性/专用测试档 |
| Boss Rush / Sandbox | 快 | 中 | 低 | 不能稳定指定全部Boss，需改选择逻辑 |
| 测试房实例化原生房间+原生Manager | 中 | 高 | 低 | 推荐主路径，需逐Boss路线适配 |
| 完整跑局顺序直达 | 慢 | 最高 | 高 | 只做发布前总回归 |
| 自制模拟房间+原Prefab | 快 | 中低 | 低 | 可作为缺路线时的临时预览，不代替验收 |

## 推荐方案：隔离Boss Lab

目标是让策划从主菜单或现有3BMod测试菜单直接选择`BOSS x`，进入一个专门的
开发测试容器。该容器不调用`DataManager.SetNewRun`，不增加普通跑局统计。

建议分为三层：

1. **BossRouteCatalog**
   用58行数据把B69编号映射到路线适配器。接口只需暴露：
   `CanLoad(id)`、`Load(id)`、`Name(id)`和`Fidelity(id)`。
   内部负责房间Key、场景、Manager、索引和变体的差异。

2. **原生路线适配器**
   - 普通MiniBoss：加载对应`MiniBoss Room Dungeon N`和
     `MiniBoss Room Dungeon N Assets`，禁用其它Boss根，设置实际Manager索引。
   - 主教/Leader：加载对应Boss房与`DungeonLeaderMechanics`。
   - Wolf/Yngya/最终战/执行者：使用各自场景或剧情入口，不套用MiniBoss数组。
   - 双生Boss：同时绑定两个Health和`DoubleUIBossHUD`。
   - NG+/Juiced/Easy：显式选择变体条件，不按数组位置猜测。

3. **Boss测试控制条**
   策划确认只保留以下命令：
   - `boss 01..58`：加载指定Boss；07可追加`1|2`选择原生第一战或
     最终形态快捷入口。
   - `restart`：销毁当前测试容器并重新加载同一编号。
   - `phase next`：把Boss生命设到下一原生阈值上方并调用正常受击入口，
     由原生阶段代码完成切换。

测试期间仍以 `Esc` 关闭命令台并恢复游戏时间。命令反馈会显示加载中、错误、
当前Boss或阶段切换结果。

### 保真度标签

- `NATIVE`：房间、Boss、Manager、Intro和死亡流程均为原生。
- `NATIVE-SCENE`：通过原生场景/剧情入口加载，但可能跳过前置剧情。
- `HARNESS`：原生房间和Manager存在，但宿主是隔离测试容器。
- `PREVIEW`：仅实例化Prefab，明确不能用于完整验收。

`boss x`若没有`NATIVE`或`NATIVE-SCENE`路线，应明确提示保真度，不能静默把
`HARNESS`或`PREVIEW`显示成原生战斗通过。

### 存档安全

首选Boss Lab运行在现有测试房的临时`DataManager`边界内。若某Boss依赖
`GameManager.NewRun`、场景切换或正式跑局字段，则：

1. 先在一次性测试档中验证；
2. 记录哪些原生字段被读取/修改；
3. 退出时恢复快照或丢弃测试档；
4. 未证明恢复前不向普通存档提供该入口。

## 已实现

- 58条`BossRouteCatalog`，命令序号固定为`01..58`；
  序号、Addressable Key均有自动唯一性检查。
- `BossLabController`接入测试房DDOL控制器，不调用普通跑局
  `GameManager.NewRun`/`DataManager.SetNewRun`。
- 测试房顶部提示和输入处理只保留三条命令；旧`spawn`输入会被明确拒绝。
- `boss 01..58`支持三种路线：
  - `05/06/07`通过原生Boss场景加载。
  - `25`实例化执行者原生房间Prefab。
  - 其余实例化表中精确Boss Prefab，在测试房隔离战斗台启动。
- Dorry/Brogy（14-17）自动成对加载，并在激活前绑定`EnemyDual.partner`，
  避免单只Prefab的伙伴空引用。
- `restart`复用当前序号和路线重建。
- `phase next`使用BOSS1.0的精确生命阶段来源，调用原生`Health.DealDamage`
  跨过下一阈值；仅对存在健康阶段阈值的Boss生效，其他Boss会明确提示。
- 3B69工作簿原始文件已备份并新增：
  - `W6=测试指令序号`
  - `X6=Boss指令`
  - `Y6=测试路线`
- `BossCatalogTable`与筛选范围已扩为`A6:Y64`，新增三列属于正式表格字段。
- 原工作簿四个工作表、58张图片、原有数据和冻结窗格保留。

## Boss序号

| 指令 | Boss | 路线 |
|---|---|---|
| `boss 01` | 莱蟋 / Leshy | 隔离测试台 |
| `boss 02` | 赫凯特 / Heket | 隔离测试台 |
| `boss 03` | 凯拉鰢 / Kallamar | 隔离测试台 |
| `boss 04` | 沙穆拉 / Shamura | 隔离测试台 |
| `boss 05` | 马可西亚斯 / Marchosias | 原生场景 |
| `boss 06` | 殷亚 / Yngya | 原生场景 |
| `boss 07` | 待终冠主 / Narinder | 原生场景 |
| `boss 08` | 阿巴斯 / Abas | 隔离测试台 |
| `boss 09` | 梅斯托尔三兄弟 / Warrior Trio | 隔离测试台 |
| `boss 10` | 羔羊之王 / King of Lambs | 隔离测试台 |
| `boss 11` | 羔羊之王 NG+ | 隔离测试台 |
| `boss 12` | 典狱长之王 / King Jailer | 隔离测试台 |
| `boss 13` | 典狱长之王 NG+ | 隔离测试台 |
| `boss 14` | 多莉 / Dorry | 隔离测试台，成对 |
| `boss 15` | 多莉 NG+ / Dorry NG+ | 隔离测试台，成对 |
| `boss 16` | 布罗基 / Brogy | 隔离测试台，成对 |
| `boss 17` | 布罗基 NG+ / Brogy NG+ | 隔离测试台，成对 |
| `boss 18` | 托阿斯 / Thoas | 隔离测试台 |
| `boss 19` | 托阿斯 NG+ / Thoas NG+ | 隔离测试台 |
| `boss 20` | 宠卫 / Pet Guardian | 隔离测试台 |
| `boss 21` | 见证者因波斯 / Witness Ipos | 隔离测试台 |
| `boss 22` | 见证者玛门 / Witness Mammon | 隔离测试台 |
| `boss 23` | 腐化病蝠 / Rot Diseased Bat | 隔离测试台 |
| `boss 24` | 冬雷十字 / Winter Lightning Cross | 隔离测试台 |
| `boss 25` | 行刑者 / The Executioner | 原生房间Prefab |
| `boss 26` | 安度西亚 NonSpawner | 隔离测试台 |
| `boss 27` | 安度西亚 / Amdusias | 隔离测试台 |
| `boss 28` | 安度西亚 Juiced | 隔离测试台 |
| `boss 29` | 华利弗 / Valefar | 隔离测试台 |
| `boss 30` | 华利弗 Juiced | 隔离测试台 |
| `boss 31` | 巴巴妥司 / Barbatos | 隔离测试台 |
| `boss 32` | 巴巴妥司 Juiced | 隔离测试台 |
| `boss 33` | 见证者亚加雷斯 / Witness Agares | 隔离测试台 |
| `boss 34` | 见证者亚加雷斯 Juiced | 隔离测试台 |
| `boss 35` | 埃力格斯 / Eligos | 隔离测试台 |
| `boss 36` | 埃力格斯 Juiced | 隔离测试台 |
| `boss 37` | 古辛 Easy / Gusion Easy | 隔离测试台 |
| `boss 38` | 古辛 / Gusion | 隔离测试台 |
| `boss 39` | 古辛 Juiced | 隔离测试台 |
| `boss 40` | 桀派变体 / Zepar Variant | 隔离测试台 |
| `boss 41` | 桀派 / Zepar | 隔离测试台 |
| `boss 42` | 桀派 Juiced | 隔离测试台 |
| `boss 43` | 见证者巴钦 / Witness Bathin | 隔离测试台 |
| `boss 44` | 见证者巴钦 Juiced | 隔离测试台 |
| `boss 45` | 塞列欧斯 / Saleos | 隔离测试台 |
| `boss 46` | 塞列欧斯 Juiced | 隔离测试台 |
| `boss 47` | 哈拜利 / Haborym | 隔离测试台 |
| `boss 48` | 哈拜利 Juiced | 隔离测试台 |
| `boss 49` | 巴力西卜 Easy / Baalzebub Easy | 隔离测试台 |
| `boss 50` | 巴力西卜 / Baalzebub | 隔离测试台 |
| `boss 51` | 巴力西卜 Juiced | 隔离测试台 |
| `boss 52` | 见证者亚斯塔录 / Witness Astaroth | 隔离测试台 |
| `boss 53` | 见证者亚斯塔录 Juiced | 隔离测试台 |
| `boss 54` | 弗卡洛 / Focalor | 隔离测试台 |
| `boss 55` | 威沛 / Vephar | 隔离测试台 |
| `boss 56` | 威沛分裂体 / Vephar Splitter | 隔离测试台 |
| `boss 57` | 豪拉斯 / Hauras | 隔离测试台 |
| `boss 58` | 见证者亚洛瑟 / Witness Allocer | 隔离测试台 |

## 推荐实施顺序

1. 先新增58行路线映射，至少包含：
   `B69编号 -> 路线类型 -> 地牢/层数 -> 房间资产 -> Manager索引 -> 变体条件`。
2. 对普通Boss优先加载原生房间和原生Manager，在隔离运行中强制遭遇；
   不直接spawn根Prefab。
3. 对Wolf/Yngya/最终战/执行者等特殊Boss使用各自场景或剧情入口，不允许
   套用普通MiniBoss逻辑。
4. 任何`boss x`命令先校验完整路线；未映射时明确失败，禁止静默spawn回退。
5. 在一次性存档或专用测试档验证跑局统计、击杀、奖励和退出后的存档状态。

## 修改文件

- `BloodyBattleBalance/TestRoom/BossLabController.cs`：
  58条路由、Prefab/场景加载、双生绑定、restart和phase next。
- `BloodyBattleBalance/TestRoom/TestRoomSpawnConsole.cs`：
  `boss/phase next/restart`键鼠命令。
- `BloodyBattleBalance/TestRoom/TestRoomController.cs`：
  Boss Lab生命周期与测试房边界。
- `BloodyBattleBalance/BloodyBattleBalance.csproj`：新源码接线。
- `Tools/generate-boss-route-catalog.py`：从3B69生成C#路线数据。
- `Tools/add-boss-command-columns.py`：给工作簿增加指令列。
- `Tools/test-boss-lab-routes.ps1`：58序号、Key、场景路线检查。
- `build.ps1`：构建后执行Boss Lab路由检查。
- `TASKS/BOSS2.0.md`、`TASKS/INDEX.md`、`HANDOFF.md`、`WORKLOG.md`。
- `3B69_全小BOSS与大BOSS图鉴_推荐强化方案.xlsx`：W/X/Y三列。

## 验证

- 修复版构建：2026-11-22 17:33 Release，插件和patcher均
  `0 warnings / 0 errors`；Harmony显式目标360。
- 路由：58个唯一序号、58个唯一Addressable Key；
  `05/06/07`原生场景标记检查通过。
- 工作簿：4个工作表、58张图片保留；`W/X/Y`覆盖58行；
  序号唯一`01..58`，`BossCatalogTable`和自动筛选均为`A6:Y64`，公式错误0。
- 工作簿SHA-256：
  `0B208CE92864523A34E3A74367C91AB42C43BF1AEBED09E570986E455E32B2B2`。
- 备份：
  `outputs/BOSS2.0/3B69_全小BOSS与大BOSS图鉴_推荐强化方案.pre-BOSS2.0-backup.xlsx`，
  SHA-256
  `B5834DE6DC5EE9254B6016D15186CBE757C32C1C3A2EFA9AE9CD8AD3F4438CC4`。
- 修复版插件SHA-256：
  `78B869F823642ED1FAD00AAD52CE478A7E962B4423089E48BE39BD8A086AF1B0`；
  安装产物与`obj/Release`一致。
- 实机：旧测试台空引用已修复；后续由BOSS2.1改为正常地牢Boss房。
- 助手于2026-11-22 19:01-19:07按用户明确授权复测`boss 27`：命令、
  正常房间、Boss生成、移动、命令台和`restart`均通过。详细证据转移至
  `TASKS/BOSS-HANDOFF.md`与`TASKS/BOSS2.1.md`。
- 存档：Boss Lab复用测试房临时`DataManager`，`AllowSaving=false`；
  未读取或写入正式存档。

## 已知问题与风险

- 2026-11-22首测`boss 27`的`Player.log`异常栈确认：
  `BindLoadedBosses -> RoomLockController.CloseAll`空引用，Prefab加载已在
  异常前完成。原始日志留档
  `ModDev/.test-captures/boss2.0-player.log`。
- 反编译确认`CloseAll`无条件访问`BiomeGenerator.Instance.CurrentRoom`和
  `HUD_Manager.Instance`，测试房不存在这些完整原生宿主，故移除调用。
- `test-boss-lab-routes.ps1`加入成品Cecil检查；若测试台再次调用
  `RoomLockController.CloseAll`则构建失败。该检查先红后绿。
- 诊断版新增`boss2.0-runtime.log`，记录命令接受、协程启动、清理、路线、
  Addressables状态、Prefab实例化、Health扫描和协程异常。
- 复测时先输入一次`boss 27`；若仍无Boss，把
  `ModDev/.test-captures/boss2.0-runtime.log`交给助手分析。
- 除`05/06/07/25`外，`boss xx`当前加载精确Prefab并在隔离测试台启动，
  保真度为`HARNESS`；不宣称等同完整原生房间验收。
- `05/06/07`场景路线、执行者房间Prefab、双生成对Boss及阶段跳转尚未实机。
- `phase next`只对BOSS1.0已证实的健康阶段Boss生效；脚本阶段、同伴死亡阶段
  或换对象阶段会明确提示没有生命阈值。
- `restart`在原生场景路线会重新加载场景；第一次实机需确认测试房DDOL命令台
  在场景切换后仍能打开。
- 工作簿延展正式表格会影响筛选快捷按钮，但已核对25个表格字段、58张图片和
  原单元格内容；仍待策划在Excel中做一次人工视觉确认。

## 下一步

1. 不再继续测试旧隔离战斗台；BOSS2.0作为命令和58条映射规格保留。
2. 后续实机统一按BOSS2.1正常地牢Boss房路线执行。
3. 尚未实机的场景、双生、执行者、阶段跳转和退出恢复在BOSS交接文档跟踪。

## 禁止重复

- 不把`spawn <table index>`继续当作Boss完整战斗测试。
- 不用`MiniBossManager`数组位置直接代替B69编号。
- 不在没有映射的情况下按名字模糊匹配Boss或房间。
- 不将普通跑局直达加入正式存档工作流。
