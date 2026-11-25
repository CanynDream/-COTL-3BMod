# BOSS系列任务交接

最后更新：2026-11-24 21:08（Asia/Shanghai）

## 目标与当前状态

BOSS系列当前状态：

| 任务 | 状态 | 结论 |
|---|---|---|
| `BOSS1.0` | 已实现、静态通过，待实机 | 原生单/双Boss血条阶段线、百分比、固定红色阶段带已接入 |
| `BOSS2.0` | 历史规格 | 测试命令编号已由`BOSS3.7`压缩为56条 |
| `BOSS2.1` | 已弃用 | Dungeon 1通用房路线由BOSS3.0取代 |
| `BOSS2.2` | 已弃用 | 通用房清场、隔离、强制落位和默认剑仅作迁移参考 |
| `BOSS2.3` | 工作簿修改与回读通过，待策划查看 | 3B69状态列写明Juiced二周目、DLC NG+与Easy触发条件 |
| `BOSS3.0` | 验收通过，已关闭 | 01–07均进入精确原生场景和Boss |
| `BOSS3.7` | Release完成，待策划验证 | 剔除未使用26/49，连续编号为01–56；纠正Barbatos/Amdusias |
| `BOSS3.8` | 实机审计完成 | 08–56共49条均显式pending、0刷新；57/58拒绝 |
| `BOSS3.9` | 技术验证完成，待策划验收 | 剔除7个零引用Boss；08–49共42条全部刷新成功 |

策划已于2026-11-23明确验收`BOSS3.0–3.6`。`BOSS3.9`已完成当前
49项表与命令合并，并在真实游戏内完成`boss 08..49`全量刷新审计。

## 玩家与设计师已确认的要求

- 测试命令只保留`boss 01..49`、`boss 07 1|2`、`phase next`、`restart`；
  `boss 07`默认第一阶段。
- 测试环境只做键鼠开发验证；正式玩法的键鼠/手柄双输入基线不变。
- `boss XX`必须离开自制测试台，经加载界面进入正常地牢Boss房。
- 测试使用临时数据，不写正式存档。
- 血条在满血时就应显示全部阶段色带和切换血量；低血阶段逐级加深红色。
- BOSS3.0以原生场景、原生Boss房和原生Manager为准，不再使用Dungeon 1通用房。
- 01–07使用各自原生Boss场景；08–49使用对应原生MiniBoss、DLC特殊房和
  LeaderRoom，禁止回退通用房或直接spawn。
- 原生路线必须保留Boss入场、召唤、增援、换阶段和死亡流程。
- `Juiced`统一指基础游戏Layer2/`_P2`房二周目；`NG+`指DLC New Game+专属
  Prefab；`Easy`是简化遭遇Prefab，不直接等同于难度菜单自动替换。

## 序号与路线

- 序号来自`3B69_全小BOSS与大BOSS图鉴_推荐强化方案.xlsx`，当前为
  `B69-001..B69-049`的后两位，即`01..49`。
- 完整序号表、中文名、英文名、路线和资源映射见`TASKS/BOSS2.0.md`。
- 工作簿新增列为`测试指令序号`、`Boss指令`、`测试路线`，正式表范围
  `A6:Y55`。
- `05/06/07`走各自原生Boss场景；`18`走Executioner LeaderRoom；
  `29`走D2剧情Easy房；`32`走Heket原生MiniBoss召唤；其余条目使用
  D1–D6原生MiniBoss房、根索引和精确脚本校验。

## 本轮实机证据

### BOSS3.9：08–49全量刷新

- 7个零引用条目从表与命令剔除，当前连续编号为49项。
- 真实游戏42/42全部刷新成功，0 pending、0 incomplete。
- 关键专项：`18` Executioner、`29` Gusion Easy、`32` Zepar Variant、
  `16` Rot Diseased Bat均通过。
- 全量证据前缀`boss3.9-refresh-20261124-002408`；详见
  `TASKS/BOSS3.9.md`和`VERIFICATION.md`。

### BOSS3.8：08–56刷新审计

- 测试房内`boss 08..56`共49条均进入正式命令解析并被接受。
- 49条均返回`native route pending`，Boss刷新数0、场景切换0、
  普通房回退0。
- `boss 57`、`boss 58`均被拒绝。
- 保存逐项CSV、完整BepInEx/runtime日志和测试房截图。

2026-11-23策划验收：

- 策划明确回复“验收3.0~3.6”。
- `boss 01`：原生莱蟋战。
- `boss 02..06`：Heket、Kallamar、Shamura、Marchosias、Yngya。
- `boss 07 1`：原生拒绝下跪后进入`EnemyGuardian1`第一阶段。
- `boss 07 2`：保留巨型`EnemyDeathCatBoss`最终形态快捷入口。
- 对应任务文档已改为“验收通过，已关闭”。

2026-11-23 01:03-01:13，助手接策划已启动的测试房，依次验证`boss 02..07`：

- 02 Heket：`Dungeon Boss 2`、`Boss Room Dungeon 1_2`，
  `EnemyFrogBoss`以及玩家受击确认。
- 03 Kallamar：`Dungeon Boss 3`、`Boss Room Dungeon 1_3`，
  `EnemyTentacleMonster`为`healths=1, living=1`。
- 04 Shamura：`Dungeon Boss 4`、`Boss Room Dungeon 1_4`，
  `EnemySpiderMonster`以及后续`HitThrown`。
- 05 Marchosias：`Dungeon Boss Wolf`、`Boss Room Wolf`，重资产、
  `Wolf Intro Convo`和`EnemyWolfBoss`均正常。
- 06 Yngya：`Dungeon Boss Yngya`、`Boss Room Yngya`，
  `EnemyYngyaBoss`及玩家受击确认；本次未触发自动兜底。
- 07 The One Who Waits：`Dungeon Boss 5`、`Boss Room Dungeon 1_6`，
  `boss 07 1`走原生拒绝下跪分支并激活`EnemyGuardian1`；
  `boss 07 2`保留`DeathCatController.Play()+StartPhase2()`快捷入口。
- 第一阶段日志确认`EnemyGuardian1`为`healths=1, living=1`，玩家可移动并受击。
- 所有路线均记录`allowSaving=False, disableSaving=True`。
- 原始快照：
  `.test-captures/boss3.1-3.6-native-20261123-0113.runtime.log`，
  SHA-256
  `589255A75309287AFEE490392F90C9250E1A6E95EEC0CD40341B6C9F32E40321`。
  BepInEx快照SHA-256
  `ADFE66FC0EC464F525245253694A71B29470ADABBD2C500CA62E26E28B4B9681`。
- 02使用旧30秒等待窗口时先报过一次`native boss missing`，实际Boss随后
  正常生成。最终构建已将该测试窗口延长到90秒，并拆分
  `catalogKind`/`native route resolved`诊断。

2026-11-22 22:50-22:52，助手按用户明确授权自动运行`boss 01`：

- 加载`Dungeon Boss 1`后先到准备房；测试适配器将玩家地点设为`Boss_1`。
- 场景`(0,1)`缓存的Executioner房被替换为原生
  `Assets/_Rooms/Boss Room Dungeon 1_1.prefab`。
- 原生`BiomeGenerator.ChangeRoom(0,1)`完成落位后，玩家被放入
  `WormBossIntroRitual`触发区中央；墙体、门锁和边界未删除。
- 原生对白两段自动推进完成，`EnemyWormBoss`随后激活。
- 日志确认`type=EnemyWormBoss, active=True, healths=1`；后续探针为
  `healths=1, living=1`，玩家位于竞技场内并进入战斗受击状态。
- 正确截图：
  `.test-captures/boss3.0-agent-boss01-r9-boss-01-225134s.png`、
  `.test-captures/boss3.0-agent-boss01-r9-boss-01-225144s.png`、
  `.test-captures/boss3.0-agent-boss01-r9-boss-01-225159s.png`。
- 日志与哈希：
  - runtime：`boss3.0-boss01-native-r9-20261122-2252.runtime.log`，
    SHA-256 `79F33D9EDED2C1FBA3E9BA1C5BF4DF05C10E40BF20E3AD39062F6458B6F6A7D3`
  - BepInEx：`boss3.0-boss01-native-r9-20261122-2252.bepinex.log`，
    SHA-256 `848AD764DF411B77FDC07869B274AAEE34CC067F4BB027301F82E03493F93118`
  - room trace：`boss3.0-boss01-native-r9-20261122-2252.room-trace.log`，
    SHA-256 `3B8D6D5ADECA99A7A736A5B2A699AD897535F00849C957F6C9330E1245CF0CDC`

以下为前一阶段BOSS2.1实机记录：

> 旧58号编号仅用于历史证据，不可映射到BOSS3.7的01–56新编号。

2026-11-22 19:01-19:07，助手按用户明确授权启动并操作游戏测试。

- `boss 27`命令被接受；加载`Dungeon1`并选中`MiniBossFloor`节点。
- 正常房间资源确认为
  `Assets/_Rooms/Boss Room Dungeon 1_1.prefab`。
- 原生Mini Boss清理后，在房间中心生成
  `Boss Lab 27 Amdusias`，Health扫描数1。
- Boss顶栏显示`Amdusias / Amdusias`。
- 玩家状态从`Idle`进入`Moving`，坐标由`(5.10, 4.67)`移动到
  `(7.37, 5.21)`，证明镜头和角色操作没有永久锁死。
- 命令台在正常Boss房内可重新打开。
- `restart`在19:05重新加载Boss房并再次生成Boss 27。
- `phase next`对Boss 27提示
  `No health-driven phase threshold was found for boss 27`。
  这不是路线故障：Boss 27的精确类为`EnemyWormTurret / Assembly-CSharp`，
  不在BOSS1.0登记的生命阶段类型表中。

截图：

- `ModDev/.test-captures/boss2.1-agent3-boss-27-190157s.png`
- `ModDev/.test-captures/boss2.1-agent3-boss-27-190205s.png`
- `ModDev/.test-captures/boss2.1-agent3-boss-27-190213s.png`
- `ModDev/.test-captures/boss2.1-agent3-console.png`
- `ModDev/.test-captures/boss2.1-agent3-phase-result.png`

日志：

- `ModDev/.test-captures/boss2.1-agent-20261122-1907.runtime.log`
- `ModDev/.test-captures/boss2.1-agent-20261122-1907.room-trace.log`
- `ModDev/.test-captures/boss2.1-agent-20261122-1907.bepinex.log`
- `ModDev/.test-captures/boss2.1-agent-20261122-1907.player.log`

日志SHA-256：

- runtime：`0222B682A5F025FDCF87B828A5B11D3338FCDCCEBD44DFB3A4C1FD0AD1D3A77B`
- room trace：`9FFA1407053C8F8072BFCA1B49B3CA41D8C433CB545ACBCAAC19DFABDAC1CD05`
- BepInEx：`8AD45D0A416FA693EA7CD0B17C474C23CAC662C5F82A6A403CBA43F047F68156`
- Unity Player：`C0E9ABA721CF08C7FDFB1F19F2EB8FC50039FABF05FD4EC795C19BAF1E65E275`

## 当前构建

- Release：2026-11-24 00:35。
- 插件与patcher均`0 warnings / 0 errors`；Harmony显式目标361。
- 插件SHA-256：
  `CA59A0D8D56E2F76F95C3245B6FDBCC87461A8740143704213CAEC83B50FFA53`。
- patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与各自`obj/Release`逐字节一致。
- 原生路线检查通过49条、01–07精确场景、08–49全量原生路线；
  `BOSS3.9`实机确认42条命令全部刷新成功。
- 工作簿回读：4个工作表、4个表格、49行、49张图；
  `BossCatalogTable=A6:Y55`；公式错误0。
- 工作簿SHA-256：
  `D4041D5C5243D77A2C843F92342AEE8D3C45E8DBC3CC094A39E286ADE22DD825`。
- BOSS3.0成品检查继续确认：
  `LoadRouteRoutine`调用`BossNativeRouteCatalog.TryGet`，且不再调用旧通用房。
- 当前版本在`BossLabController`中保留正常房间和活动Boss的2秒诊断探针；
  它帮助确认状态与坐标且只用于开发测试，发布清理时应移除或大幅降频。

## 未完成与风险

- `BOSS1.0`尚无用“确实存在生命阶段”的Boss做实机视觉验收。
  Boss 27没有阶段阈值，不能用来验证竖线或红色分段。
- 应优先测试`boss 25`（`EnemyBruteBoss`，66%/33%）以及一个单栏、
  一个双栏、一个动态字段Boss。
- 已剔除无触发引用的Dorry/Brogy及5个NG+条目。
- `Esc`退出正常Boss测试跑局并恢复原`DataManager`尚未完整实机核对。
- `boss 01–07`已由助手技术验证，退出、死亡、奖励和剧情状态仍未回归。
- 08–49刷新已全部实机通过；原生战斗生命周期回归仍待完成。
- 临时存档状态夹具、退出恢复和手柄入口尚未实现。
- 当前快照存在短时窗口“未响应”和启动期
  `SkeletonAnimationLODGlobalManager`/`TrapPoison`空引用日志；19:01实机
  连续运行6分钟并恢复操作，没有证明为本路线的永久卡死，但不能当作已修复。
- 正式发布前必须关闭测试入口、原型和运行追踪，并完成手柄回归。

## 下一会话的精确下一步

1. 策划查看49项图鉴和移除审计。
2. 在真实游戏中回归`boss 08..49`的死亡、奖励、退出和`restart`。
3. 继续补`boss 01–07`同类生命周期回归。
4. 发布前完成手柄和测试诊断清理。

## 禁止重复

- 不把Boss生成到旧3BMod自制测试台。
- 不把`spawn`重新作为Boss完整测试入口。
- 不把Dungeon 1通用Boss房作为任何Boss的回退路线。
- 不把`Phase Next`/`restart`接到pending原生路线上。
- 不从显示名猜测Boss阶段；阈值必须来自当前实际Health实例的原生阶段来源。
- 不按`Enemy (n)`逐个删除莱蟋仪式敌人；必须删除精确
  `WormBossIntroRitual`所在层级。
- 不把删除仪式层级当成已完成莱蟋清理；原生`EnemyWormBoss`与`Boss`父根
  也必须删除。
- 不通过删除空气墙、门锁或房间碰撞来解决玩家无法进入中央的问题。
- 不在`EnemyWormBoss`召唤资源为空时调用`BeginPhase1()`。
- 不以Boss 27没有阶段线为BUG；该类型没有登记自身生命阶段。
- 不把本轮助手实机通过写成策划验收。
