# BOSS3.7：剔除未使用Boss并重建56条编号

状态：Release与静态验证完成，待策划实机验证新编号

最后更新：2026-11-23 12:20（Asia/Shanghai）

## 目标

从3B69图鉴与Boss测试入口中剔除未实际使用的`B69-026`和`B69-049`，
把剩余条目连续重排为`B69-001..B69-056`、`boss 01..56`，并修正
巴巴妥司与安度西亚及其Juiced变体的名称对应。

## 验收标准

- `Boss图鉴`保留56个实际使用条目，图片数量同步为56。
- 主表与`Boss指令`连续覆盖`B69-001..B69-056`、`boss 01..56`，无缺号、重号。
- `Boss图鉴`不再包含原26 NonSpawner与原49 Baalzebub Easy；两者的
  Addressable Key也不再出现在任何测试路线中。
- 原`B69-027/028`显示为巴巴妥司；原`B69-031/032`显示为安度西亚。
- 01–07原生场景、`boss 07 1|2`和控制台解析保持不变。
- Release构建、路线静态检查和工作簿回读通过。

## 阻塞依赖

- 无。

## 非目标

- 不改Boss实际战斗参数、Prefab或游戏资产。
- 不实施08–56的原生场景适配器。
- 不启动游戏；实机验收由策划执行。

## 约束

- 当前阶段键鼠优先；正式玩法双输入基线不变。
- 保留未提交改动，不清理或回退工作树。
- 编号敌人修改前列明资源身份链。

## 身份链

| 原编号 | 操作 | Addressable Key | Prefab | `m_Script` -> 精确类/程序集 |
|---|---|---|---|---|
| B69-026 | 剔除 | `9ad9f21be1f54424d94ac8e462b94a42` | `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Burrowing Worm Miniboss NonSpawner.prefab` | `1545112743410473352` -> `EnemyWormTurret / Assembly-CSharp` |
| B69-027 | 改名并前移为26 | `8a996d6de67a84eb3ba6ccef8755e42c` | `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Burrowing Worm Miniboss.prefab` | `1545112743410473352` -> `EnemyWormTurret / Assembly-CSharp` |
| B69-028 | 改名并前移为27 | `af9b42b53cc52ba4d998fbf938f3d418` | `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Miniboss Juiced Burrowing Worm.prefab` | `-1392779398691282599` -> `EnemyJuicedBurrowingMiniBoss / Assembly-CSharp` |
| B69-031 | 改名并前移为30 | `f17a3ec2f2b0e46deac4755b2aa8085b` | `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Miniboss Mama Chaser Worm.prefab` | `8899961678997487008` -> `EnemySpawningEnemies / Assembly-CSharp`；另有`EnemyShootGrenadeBullet`、`EnemyScuttleSwiper` |
| B69-032 | 改名并前移为31 | `1ced43bf6289a48428c6c14ac994dce6` | `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Miniboss Juiced Worm.prefab` | `5476748486117057673` -> `EnemyJuicedWormMiniboss / Assembly-CSharp` |
| B69-049 | 剔除 | `4ea288d975333a54eb755e7d75677e00` | `Assets/Prefabs/Enemies/Dungeon 3/Enemy Forest Spiker Miniboss - Easy.prefab` | `-1093597836616720824` -> `EnemyJellySpikerMiniBoss / Assembly-CSharp` |

## 名称证据

- `NAMES/MiniBoss/Dungeon1/MiniBoss1`
  (`Amdusias/安度西亚`) 绑定的Prefab为
  `Enemy Forest Miniboss Mama Chaser Worm`，由
  `FirstMiniBossIntro.DisplayName`直接引用。
- `NAMES/MiniBoss/Dungeon1/MiniBoss3`
  (`Barbatos/巴巴妥司`) 的条目标注Prefab为
  `Enemy Forest Burrowing Worm Miniboss`。
- 因此原表把两组名字写反；Juiced变体必须随基础Prefab一并纠正。

## 未使用证据

- `B69-026`：NonSpawner，30基础生命、`isBoss=0`，无正常房触发；
  全Addressables序列化引用审计未找到入口。
- `B69-049`：Spiker Easy，30基础生命、`isBoss=0`；既有审计与本次全量
  AssetReference扫描均未找到正常房或剧情房引用。
- 对照`B69-037` Hopper Easy仍由`Dungeon 2 Story Room Leader 4`引用，保留。

## 已完成

- 读取交接、决策、验证、工程流程与3B69当前结构。
- 完成26/27/28/31/32/49的Prefab、行为类、Addressable Key与本地化名称复核。
- 3B69主表删除26/49，后续条目前移并连续重排为001–056；图片重建为56张。
- 原27/28改为Barbatos；原31/32改为Amdusias；旧名称只保留在历史记录。
- 资源审计将两个目标标为“排除”，数据说明同步为49个小Boss。
- 路线目录、控制台、原生路线检查均改为56条；旧两个Key不再可路由。

## 修改文件

- `3B69_全小BOSS与大BOSS图鉴_推荐强化方案.xlsx`
- `BloodyBattleBalance/TestRoom/BossLabController.cs`
- `BloodyBattleBalance/TestRoom/BossNativeRouteCatalog.cs`
- `BloodyBattleBalance/TestRoom/TestRoomSpawnConsole.cs`
- `Tools/test-boss-native-routes.ps1`
- 项目交接、决策、验证、索引、词表和工作日志。

## 验证

- 构建：2026-11-23 12:17 Release；插件与patcher均0 warnings / 0 errors；
  Harmony显式目标361。
- 静态路线：56条唯一索引/Key；01–07场景；08–56 pending；
  BOSS26/27=Barbatos，30/31=Amdusias。
- 工作簿：4个工作表、4个表格、56行、56张图；表范围`A6:Y62`；
  编号/命令连续唯一；公式错误0；聚焦渲染通过。
- 与备份逐单元格比较仅出现预期变更；非目标任务差异0。
- 插件SHA-256：
  `65D3857EB145C2F1CD691034A9311B41935C70B6A00854017EEE288AF79E5642`。
- 工作簿SHA-256：
  `FD356C4777ED2A2E9D39965E782C075BE5511F3F679EB74E7766C997CAF3C506`。
- 备份SHA-256：
  `02E90A923A9392DA68C3427554B8B8027C99D2B4C36DDAB5E7E0B673FCE316F5`。
- 实机：未启动游戏；等待策划验证帮助文本、拒绝58、08 pending和01–07回归。

## 已知问题与风险

- 旧编号只保留在历史日志与历史验收记录中，不能映射到新命令号。
- 08–56仍未接入原生场景适配器。

## 下一步

1. 策划重新打开3B69，查看56行、名称与图片。
2. 在测试房验证`boss 01..56`范围、`boss 58`拒绝与08 pending。
3. 策划反馈后再标记验收或补后续差异。

## 禁止重复

- 不按显示名推断行为类。
- 不把原26/49的资源Key继续保留为命令或测试路线。
- 不把Juiced/NG+历史证据误判为未使用。
- 不启动游戏代替策划实机验收。
