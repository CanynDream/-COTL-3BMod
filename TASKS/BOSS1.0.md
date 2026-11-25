# BOSS1.0：Boss血条阶段刻度与逐阶段红色

状态：Release构建完成，静态验证通过，等待策划实机

最后更新：2026-11-22 19:10（Asia/Shanghai）

## 目标

在血战中，为原生单Boss和双Boss顶部血条添加准确的阶段分界竖线、百分比标签
和从满血起就可见的逐级加深红色阶段色带。

## 验收标准

- 仅对原生攻击阶段由自身生命阈值触发的Boss显示阶段竖线、标签和色带。
- 每条竖线位于原生阶段判断使用的归一化生命位置，不从显示名或通用50%规则猜测。
- 满血时同时看见全部阶段；低血阶段在左侧呈最深红，高血阶段在右侧呈原生亮红。
- 每道分界线直接标注对应生命百分比，使阶段数和切换血量无需进入阶段后才能读出。
- 色带随当前可见血条填充裁切，缩血/治疗tween期间不与条体错位。
- 单Boss `UIBossHUD` 与双Boss `DoubleUIBossHUD` 都能显示、切换和清理。
- 非血战、玩法关闭和插件关闭时不添加竖线，并把原生血条颜色交还游戏。
- 新增内容为纯被动HUD，不引入键鼠或手柄专属操作，不改变战斗输入。
- 不写正式存档；实机验收由策划执行。

## 阻塞依赖

- 无（可立即开始）。

## 非目标

- 不修改Boss攻击方式、生命值、阶段阈值或阶段触发顺序。
- 不把攻击阶段与召唤物、同伴死亡、脚本换阶段混为同一条自身生命刻度。
- 不为普通敌人漂浮血条、玩家血条、符文条或召唤物血条添加阶段线。
- 不新做血条Prefab，不替换原生美术和字体。
- 不把“补丁已安装”或“构建成功”写成实机通过。

## 约束

- 本功能是原生HUD的被动提示，不新增输入；键鼠和手柄看到相同信息。
- 只记录当前开发阶段键鼠实机；手柄最终适配阶段仍须检查缩放、裁切和可读性。
- 退出血战、玩法禁用和插件关闭必须立即移除竖线并恢复红色。
- 不覆盖用户已有未提交改动。

## 原生HUD身份与调用链

本任务不在图鉴序号上强化某个编号敌人，因此不触发编号敌人的
`序号 -> Addressable Key -> Prefab m_Script` 前置；但不以显示名替代精确类型。
已从当前 `Assembly-CSharp.dll`
SHA-256 `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`
反编译确认：

- 单Boss顶栏：`UIBossHUD.Play(Health, string)` 从
  `Resources/Prefabs/UI/UI Boss HUD` 创建，字段 `healthBar` 为
  `UnityEngine.UI.Image`。
- 双Boss顶栏：`DoubleUIBossHUD.Play(Health, string, Health, string)` 从
  `Resources/Prefabs/UI/Double UI Boss HUD` 创建，字段 `healthBar1/2`
  为 `UnityEngine.UI.Image`。
- `MiniBossController.OnEnable/IntroRoutine` 调用
  `UIBossHUD.Play(EnemiesToTrack[0], Name)`；因此具体阶段必须从该实际
  `Health` 所在组件层级识别，不能只看控制器名称。
- 单栏原生普通颜色目标为 `Color.red`；中毒/冰冻分别临时使用绿/青色。

## 原生生命阶段证据

只登记精确类中存在的自身生命阶段判断。固定分数来自反编译字面量；带序列化字段
的阈值在运行时读取实际实例值，避免Prefab覆盖后刻度错误。

| 精确类 | 原生方法/字段 | 正常化阶段分界 |
|---|---|---|
| `DeathCatClone` | `Update`：`phase == 1` 且生命低于50% | `0.50` |
| `EnemyBruteBoss` | `Update`：`totalHP * 0.66/0.33` | `0.66, 0.33` |
| `EnemyDogMiniboss` | `IsReadyForNextBossPhase`：`totalHP * 0.5` | `0.50` |
| `EnemyFrogBoss` | `OnHit`：`p2HealthThreshold/p3HealthThreshold` | 运行时字段 |
| `EnemyJellyBeholder` | `ShouldStartSpawnEnemies`：每轮 `beholderHealthThresholdToTriggerRound` | 运行时列表 |
| `EnemyJellySpikerMiniBoss` | `Update`：`totalHP * 0.66/0.33` | `0.66, 0.33` |
| `EnemyJuicedBurrowingMiniBoss` | `MoveRoutine`：生命低于50% | `0.50` |
| `EnemyJuicedMaggotMiniBoss` | `Update`：生命低于50% | `0.50` |
| `EnemyJuicedMortarHopperMiniboss` | `Update`：生命低于50% | `0.50` |
| `EnemyLightningMiniboss` | `Update`：生命低于50% | `0.50` |
| `EnemyMaggotMiniBoss` | `Update`：生命低于`totalHP / 3` | `0.333333` |
| `EnemyMillipedePoisonerMiniboss` | `Update`：`totalHP * 0.6/0.3` | `0.60, 0.30` |
| `EnemySpiderMonster` | `OnHit`：生命不高于50% | `0.50` |
| `EnemyTentacleMonster` | `OnHit`：`p2HealthThreshold` | 运行时字段 |
| `EnemyWolfBoss` | `phase2/3/4Threshold`：`totalHP * 0.85/0.4/0.2` | `0.85, 0.40, 0.20` |
| `EnemyWolfGuardianMiniboss` | `nextPhaseHealthVal`：每次减`totalHP * 0.33` | `约0.67, 0.34` |
| `EnemyWormBoss` | `OnHit`：`p2HealthThreshold/p3HealthThreshold` | 运行时字段 |
| `EnemyYngyaBoss` | `Phase1/2/3IE`：生命比例`0.8/0.6/0.4` | `0.80, 0.60, 0.40` |
| `WarriorTrioManager` | `CombatRoutine`：`states[i].hpPercentage` | 运行时列表 |

明确排除：同伴死亡、摧毁眼睛、换Prefab、手动重置`totalHP`或召唤物清空才会
进入的阶段。它们不是该血条上的自身生命阈值，不能绘制虚假生命刻度。

## 推荐界面参数

- 竖线位于血条填充可用的完整横向矩形内，不随当前`fillAmount`裁掉。
- 竖线使用深红描边加暖白色内芯，避免后续深红底色吞掉提示。
- 阶段色带从右到左按生命区间固定为原生红及`0.78/0.58/0.40`红亮度；
  左侧代表低血阶段，右侧代表高血阶段，不引入紫、橙或绿色。
- 每条分界线显示`85%`等整数百分比；百分比来自当前实例的真实阈值，不从
  固定模板推算。
- 中毒/冰冻期间保留原生绿/青提示；异常状态结束后恢复完整阶段色带。

## 已完成

- 已读取交接、长期决策、验证记录、当前任务索引和工程流程。
- 已反编译确认单/双Boss HUD、原生血条字段、原生红色和动态阶段阈值来源。
- 已建立只读阶段来源矩阵，并区分自身生命阶段与脚本/同伴阶段。
- 已实现`UIBossHUD.Play`与`DoubleUIBossHUD.Play`后置接线；登记19个阶段Boss
  与2个HUD类型，动态字段从当前实例读取。
- 已在原生`Bar`矩形内生成深红描边加暖白内芯的竖向阶段线，不随当前
  `fillAmount`裁切。
- 已实现原生红、`0.78`红、`0.58`红、`0.40`红四档阶段色，并保留中毒/冰冻
  原生绿/青反馈。
- 已实现血战门控、热关闭、HUD重绑定、对象销毁与插件关闭清理。
- 纯规则测试先发现阶段索引只识别第一道线；修复后覆盖1/2/3阶段生命区间。
- 已优化为满血可读的固定阶段色带：低生命段最深、高生命段最亮，色带按
  当前可见`fillAmount`裁切，不再只给整条血条涂当前阶段颜色。
- 已为每个原生阈值添加百分比标签；标签字体继承Boss名称TMP字体。
- 已新增连续色段测试，`85/40/20%`生成`0-20/20-40/40-85%`三个低血色段，
  连同`85-100%`构成四个阶段。

## 修改文件

- `BloodyBattleBalance/UI/BossHealthPhaseHud.cs`：阶段识别、单双HUD装饰、
  红色阶段色与生命周期清理。
- `BloodyBattleBalance/GameModes/BloodyBattleDifficulty.cs`：血战热开关接线。
- `BloodyBattleBalance/Plugin.cs`：插件关闭清理。
- `BloodyBattleBalance/BloodyBattleBalance.csproj`：加入HUD源码。
- `Tools/verify-boss-health-phase-hud.ps1`：原生类型、字段和两个补丁的静态核验。
- `Tools/test-boss-health-phase-rules.ps1`：阈值规范化、阶段索引和红色档位测试。
- `build.ps1`：构建后自动执行上述检查。
- `TASKS/BOSS1.0.md`、`TASKS/INDEX.md`：任务范围与状态。

## 验证

- 构建：2026-11-20 22:36 `build.ps1 -Configuration Release`通过；插件和
  patcher均`0 warnings / 0 errors`；Harmony显式目标350。
- 静态：`verify-boss-health-phase-hud.ps1`通过21个Boss/HUD类型、2个
  `Play`后置和动态阈值字段检查；目标为`UIBossHUD.Play`与
  `DoubleUIBossHUD.Play`。
- 单元：`test-boss-health-phase-rules.ps1`通过阈值去重排序、`0.66/0.33`
  的三阶段区间、`85/40/20%`连续色段及四档纯红颜色；该测试不能替代游戏
  HUD视觉验收。
- UI资源：单/双Boss `HP Bar`为约`665.79 × 32.48`；`Bar`本身四边铺满，
  组件层级没有遮罩，竖线作为`Bar`子UI可覆盖完整血槽。
- 安装：插件与`obj/Release`逐字节一致，SHA-256
  `756E1E5FBBE074B4CA170397AD30FCB1E5D8B93D941CD965805445765DA74D0C`；
  patcher保持`86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 实机：2026-11-22在正常Dungeon 1 Boss房显示Boss 27顶栏，但
  `EnemyWormTurret`没有登记的健康阶段阈值，因此不能用于验证阶段线或色带。
- 实机：尚无存在实际生命阶段的Boss证据；优先测试`boss 25`
  （`EnemyBruteBoss`，66%/33%）。
- 存档：设计为纯运行时HUD，不写存档；实机时确认无存档相关提示。

## 已知问题与风险

- 字段型阈值可能在Prefab上覆盖类默认值，因此实现必须读取当前实例。
- 中毒/冰冻会暂时覆盖阶段色彩，这是保留原生异常状态反馈的预期行为。
- 多血条或脚本换对象Boss没有单一自身生命阶段时，不应强行添加刻度。
- 当前构建开启测试配置，实机时需确认测试入口不影响正式Boss显示。
- 色带跟随原生可见填充量裁切，但原生闪白条仍保留独立动画；实机需确认深浅
  对比、竖线粗细和文字遮挡。
- 百分比标签沿用Boss名称字体；若原生字体在该字号下过糊，需要按实机截图调整
  字号或位置，当前不能仅凭静态构建宣称可读性通过。

## 下一步

1. 用`boss 25`确认满血时可见66%/33%两条线和三段色带。
2. 再测一个单栏动态字段Boss、一个双栏Boss，以及`phase next`跨阈值。
3. 验证缩血/治疗、中毒/冰冻和退出清理；未反馈前保持待验收。

## 禁止重复

- 不按显示名或“所有Boss都是50%”推断阶段。
- 不把Boss阶段机制接入普通小怪统一血条逻辑。
- 不在没有策划实机反馈时标记验收通过。
