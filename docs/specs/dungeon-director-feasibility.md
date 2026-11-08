# 地牢全房间配置与动态导演系统静态可行性评估

状态：静态分析完成，未给任务编号

分析时间：2026-11-06 12:29（Asia/Shanghai）

## 结论

这项需求整体属于**高难度、跨子系统工程**，不建议作为单个任务一次完成。

如果目标是“让正式地牢的每个随机房间都采用新的敌人组合、资源节奏，并加入
类似《求生之路》的房间内动态刷怪”，推荐拆成四条独立路线：

1. 运行时遭遇配置层；
2. 房间级动态导演 MVP；
3. 地形／障碍物规则层；
4. 全地牢覆盖与导演调参。

在当前代码上，**运行时集中改写房间生成结果**比手工修改约 1,500 个遭遇
Prefab 可行得多。现有 `EnemyRoundsRandom` 已经有按敌人分数生成波次的能力，
可显著降低导演系统 MVP 的工作量；但固定出生点数量、房间完成条件、A* 更新、
奖励选择和对象池生命周期仍是主要风险。

## 代码与资源现状

### 1. 地牢不是固定房间列表

- `MMBiomeGeneration.BiomeGenerator` 使用随机游走生成房间图。每个
  `BiomeRoom` 使用同一个 `GenerateRoom` Prefab，再按独立房间种子生成内部布局。
- `BiomeGenerator.NumberOfRooms` 默认值为 `20`；代码还会生成入口、出口、
  关键路径、锁与钥匙、Boss、故事房和动态特殊房。
- `GenerateRoom.CreatePaths()` 根据房间四向连接创建路径，并额外把 1-2 个
  路径标记为 encounter（若 `CreateOnlyOneEncounterRoom=false`）。
- `GenerateRoom.GeneratePath()` 通过 `IslandPiece` 的
  `IslandConnector` 拼接地形，因此房间实际形状由随机岛块组合决定。
- `GenerateRoom.Generate()` 的顺序是：创建起始岛块和路径 → 合成碰撞体 →
  生成装饰 → 初始化岛块遭遇 → 更新碰撞与 A*。任何结构性地形修改都必须
  在这条顺序中找到正确时机，否则会出现地面与碰撞体不一致、敌人无法寻路或
  门／出口被堵死。

依据：

- `MMBiomeGeneration.BiomeGenerator.GenerateRoutine()` token `0x060075AA`
- `MMBiomeGeneration.BiomeGenerator.CreateRandomWalk()` token `0x060075AC`
- `MMRoomGeneration.GenerateRoom.Generate()` token `0x06007688`
- `MMRoomGeneration.GenerateRoom.CreatePaths()` token `0x06007693`
- `MMRoomGeneration.GenerateRoom.GeneratePath()` token `0x060076AC`

### 2. 房间内容资产规模

当前 Addressables Catalog 中：

- `Assets/_Rooms/*.prefab`：`265` 个。
- `Assets/src/MMGeneration/Room Generation/Island Pieces/*.prefab`：`1,643` 个。
- 其中 `Encounters Dungeon 1-6/*.prefab`：`1,507` 个。
- 按文件名粗略分类，约 `1,141` 个是战斗／遭遇文件，约 `366` 个是装饰、
  No Combat 或 NG+ 变体；最终实际运行覆盖面仍需工具统计引用关系。
- 各秘境地牢遭遇文件数量：

| 地牢 | 遭遇相关 Prefab |
| --- | ---: |
| Dungeon 1 | 240 |
| Dungeon 2 | 208 |
| Dungeon 3 | 249 |
| Dungeon 4 | 292 |
| Dungeon 5 | 268 |
| Dungeon 6 | 250 |

这些 Prefab 中包含直接摆放的敌人、陷阱、障碍物、出生特效和宝箱。例如抽样
`Encounters Dungeon 1/Combat 5x9/2_1.prefab`，其根节点内直接包含多种 Chaser
Worm、Flying Worm、SmashableBlock、DestructableDecoration 和 Chest。

因此，“人工修改每个房间的小怪配置”实际上不是只改 20 个房间，而是要覆盖
大量可随机组合的遭遇资产，并持续检查哪些资产会被各层地牢、NG+ 和特殊房间
引用。

### 3. 已存在敌人评分／波次基础

- `EnemyRounds` 支持固定轮次、固定敌人引用、位置和延迟。
- `EnemyRoundsRandom` 已具备更接近导演系统的数据模型：
  - `EnemySet` 每只敌人带 `Score`；
  - `Round` 有 `TargetScore`、`MinEnemyScore`、`MaxEnemyScore`；
  - 有 `MinEnemies`、`MaxEnemies`；
  - `GetEnemyRound()` 会按目标分数随机凑出敌人列表；
  - 使用 `DifficultyManager.GetEnemyRoundsScoreOffset()` 调整难度预算。
- 敌人统一注册到 `Health.team2`，`EnemyRoundsBase.OnEnemySpawned` 和
  `RoomLockController` 事件可用于追踪战斗。
- `EnemySpawner` 已封装对象池、出生动画、音效和敌人激活，可直接复用。

这说明不需要从零发明“按分数选择敌人”的底层算法，主要新增的是跨房间的
强度状态、节奏控制、动态预算和安全出生策略。

### 4. 现有随机遭遇的硬限制

- `EnemyRoundsRandom.SetEnemyPositions()` 会把本轮敌人数量与一组固定
  `spawnPointSets.Positions.Length` 做精确匹配；如果没有同数量的点组，会输出
  `POSITION SET ... DOESN'T EXIST` 并无法正确放置。
- 因此，动态导演不能简单地把任意数量敌人塞进现有波次。必须有新的出生点
  分配器，支持从 A* 可走区域、房间边缘、门后方或预标记点中选点，并验证
  与玩家距离、视线和可达性。
- `Interaction_Chest` 和 `RoomLockController` 参与房间完成与奖励揭示。
  动态生成敌人必须注册进现有战斗／宝箱敌人集合，否则可能在导演仍准备刷怪
  时提前开门或发奖励。

### 5. 地形和资源已有可改写入口

- 每个 `IslandPiece` 使用 `PolygonCollider2D` 保存地面轮廓，并可用
  `SpriteShapeController` 生成视觉形状。
- `GenerateRoom` 会把所有岛块合成为 `CompositeCollider2D`，随后更新 A*。
- 房间路径生成阶段已通过 `EncounterWillBeEnemyOrResource` 在战斗遭遇和资源
  岛块之间选择。
- `RandomResource` 在 `Awake()` 时按权重选择一个资源 Prefab。
- `Interaction_Chest` 在开启时按 `ChestRewards`、宝箱等级和
  `DungeonModifier` 选择奖励；现有 `DungeonModifier` 是整轮地牢的单次修饰，
  不是动态导演。

依据：

- `MMRoomGeneration.IslandPiece.InitIsland()` token `0x060076CE`
- `MMRoomGeneration.GenerateRoom.GetEncounterIslandListByDirection()` token
  `0x0600769E`
- `RandomResource.PlaceRandom()` token `0x060057B4`
- `Interaction_Chest.SelectReward()` token `0x06003C47`
- `RoomLockController.RoomCompleted()` token `0x06005A34`

## 分项难度

以下是单人对当前代码已有熟悉度下的工程相对估计，不含新美术、音乐、关卡美术
返工和最终数值打磨时间。

| 范围 | 核心工作 | 难度 | 粗略工程量 | 主要风险 |
| --- | --- | --- | ---: | --- |
| 仅统一敌人组成和资源权重 | 运行时按秘境／层数／房间覆盖敌人池和资源概率 | 中 | 3-7 工程日 | 组合分布和原有特殊房兼容 |
| 房间内动态刷怪 MVP | 房间计时、玩家状态、敌人预算、最多若干波、冷却和上限 | 中高 | 2-4 周 | 出生位置、提前清房、性能 |
| 完整导演系统 | 压力上升／回落、特殊敌人节奏、补给补偿、失败保护、调参 | 高 | 5-10 周 | 平衡、可预测性、长期测试 |
| 非结构性地形修改 | 覆盖物、掩体、可破坏物、陷阱区，不改变主可行走轮廓 | 中 | 1-2 周 | 碰撞、遮挡、出生点冲突 |
| 结构性地形修改 | 改 PolygonCollider、裂谷、墙体和 A* 可走区域 | 高 | 3-6 周 | 连接器、寻路、门与奖励可达性 |
| 人工修改全部 265／1,507 资产 | 逐 Prefab 重摆敌人、地形、陷阱和奖励 | 极高 | 2-4+ 人月 | 上游更新、覆盖率、回归成本 |
| 正式版 L4D 风格完整方案 | 上述内容全部落地并覆盖合作、手柄、存档和回归 | 极高 | 需要一个独立阶段 | 跨系统耦合和调参量 |

粗略判断：

- **敌人池静态重构**：容易到中等。
- **动态刷怪 MVP**：中等偏难，是目前最值得先做的部分。
- **动态资源投放**：中等；经济上限和“缺什么补什么”比生成本身更难。
- **所有房间结构地形重做**：困难，工作量远大于敌人配置。
- **逐 Prefab 人工覆盖**：难度最高，不建议作为第一方案。

## 推荐路线

### 第一阶段：只做运行时配置层

新增一个房间内容策略模块，在 `BiomeGenerator.OnRoomActive` 或
`GenerateRoom.OnGenerated` 后应用：

- 每个秘境、楼层和房间类型的敌人种类权重；
- 敌人数量／威胁预算；
- 资源岛块和宝箱奖励权重；
- 特殊房、Boss、小 Boss、故事房白名单。

只改运行时实例，不复制或重写 Addressables 资源。优点是无需新建 Unity
资源工程，也不会直接破坏原 Prefab。

### 第二阶段：房间内导演 MVP

MVP 只做四个输入：

- 当前玩家生命比例；
- 房间战斗持续时间；
- 已击杀敌人和当前存活敌人数；
- 玩家资源紧缺程度。

只做四个输出：

- 下一波敌人预算；
- 波次间隔；
- 敌人类型偏向；
- 小型资源补偿。

必须设置硬上限和冷却，不能无限追补。出生点必须经过 A* 可达、与玩家最小
距离和视线检查。

### 第三阶段：地形规则而非全房间手工改造

优先实现可复用的房间修饰器，例如增加掩体、可破坏物、危险区和收窄一侧通道。
这些修饰器只操作生成后的房间边界与安全区域，并显式触发碰撞和 A* 更新。
只有验证过的特殊战斗房才做手绘布局。

### 第四阶段：全地牢覆盖

按六个地牢分别接入，先普通战斗房，再特殊房，再 Boss 前置房。只有数据和
实机回归稳定后才扩展到 NG+、DLC、合作模式和手柄。

## 主要技术风险

1. **房间提前完成**：动态敌人未加入现有宝箱／门锁统计时，房间可能提前
   判定清空。
2. **敌人不可达**：随机出生点可能跨墙、落入关闭区域或离玩家过近。
3. **固定点组不匹配**：`EnemyRoundsRandom` 的出生点组按精确人数匹配，不能
   直接支持任意导演预算。
4. **地形与 A* 不一致**：只改 SpriteShape 或只改 PolygonCollider 会造成视觉
   与寻路不一致。
5. **资源经济失控**：低血量补偿若叠加宝箱、掉落和特殊遗物，会破坏难度。
6. **非确定性**：不使用房间种子、玩家状态快照和具名随机流时，合作、复现和
   日志分析都会困难。
7. **对象池污染**：敌人、特效、资源与临时状态必须在房间切换时完全清理。
8. **全资产改动的上游升级风险**：游戏更新会改变 Prefab、Addressables 键、
   脚本布局和资源 GUID。

## 不建议的方案

- 不建议直接复制并逐个修改全部 `_Rooms` 和 `Encounters` Prefab。
- 不建议用全局 `Health.DealDamage` 或全局敌人数量乘区伪装导演系统。
- 不建议在房间开门后继续无条件刷怪，除非同时接管房间完成和奖励逻辑。
- 不建议直接复用 `EnemyRoundsRandom` 的固定出生点数组承载任意动态波次。
- 不建议在所有房间同时修改结构地形后才开始实机测试。

## 待策划决定

在拆正式任务前需要确定：

1. 目标是“重排现有内容”还是“新增手工设计房间”。
2. 导演系统只控制普通战斗房，还是也控制特殊房、小 Boss 前置房。
3. 是否要求同一地牢种子可完全复现同一导演结果。
4. 资源补偿按生命、金币、食物、材料还是武器状态判断。
5. 地形改造允许改变房间轮廓，还是只允许增加房间内障碍物。

## 证据限制

- 本报告是静态代码、Assembly-CSharp、Addressables Catalog 和抽样 Prefab
  分析，没有启动游戏。
- `EnemyRoundsRandom` 在各房间 Prefab 中的实际使用覆盖率尚未逐个资产统计。
- “手工改所有房间”的工期高度依赖是否需要新建 Unity 资源导出／重打包流程；
  当前 `ModDev` 只有运行时插件和 preloader patcher 构建，没有完整资源
  AssetBundle 生产链。
