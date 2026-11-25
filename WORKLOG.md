# 3BMod 开发工作日志

最后更新：2026-11-20 21:22（Asia/Shanghai）

本文件保留最新阶段摘要。完整压缩前历史：
`docs/archive/2026-11-19-context-compression/WORKLOG.pre-compression.md`。

## 2026-11-20 21:22 - 确认35号2秒切换缓冲口径

- 策划确认35不同攻击切换的2秒按Spine动画缩放后的时间计算。
- 当前`WaitForScaledSeconds`实现正确，墙钟约3秒是1.5倍前摇与2/3时间倍率
  共同形成的预期表现；不改为墙钟固定2秒。
- CR2表中该项由“需策划决定”改为“静态通过”，工作簿SHA-256更新为
  `284B8E58B6A6A97118910C432C0CA9CED8E4A136C59034983A3CB02D97AB1077`。
- 本次没有代码变更，不需要重新构建；未启动游戏。

## 2026-11-20 19:43 - CR2小怪/武器审查与静态修复

- 固定`HEAD e668701/v0.2.1`；启动全源码指纹`25C9AD5E...B67A`。
- 审查小怪83个`.cs`、武器16个`.cs`，并回看CR1中相关保留项。
- 修复拳套/锁链把旧匕首流血Tick误认成原生重击，承伤类型只接受
  `Heavy/Melee`。
- 修复飞斧对象池弹体复用后旧`InstanceID`被永久排除；改为同帧去重。
- 修复39驱动和33最终尸体接管在血战关闭再开启时不重新建立。
- 修复3B66.3恢复函数`reason`编译错误，并保留Postfix/Finalizer恢复。
- 反编译枪械当前迭代器，确认伤害转译栈和`ldloc.1`等待参数匹配。
- Release构建0警告/0错误，Harmony 348；插件SHA-256
  `9C894DB040C59A66891A5894FBC0D5F23FF5AF575E6DF6582802649C925D6A65`。
- CR2表32条风险、8条静态修复、15条保留、2条待实机、1条需策划决定；
  工作簿SHA-256
  `6CA82AC75ED4FA4E1B3C3E80CE84F30BE84D353A800A6DA4FF472B834E3C4876`。
- 助手未启动游戏；所有结论待策划实机。

## 2026-11-20 12:29 - 正式房间自然屏障眼接入DVD

- 静态检索确认DVD控制器只由测试房和正式调试菜单显式刷怪添加，普通地牢自然
  生成链路从未调用，导致正式房间继续执行原版屏障眼AI。
- 新增`BarrierEnemy.Start`后置，按最低完整3眼闭合组识别，移除3个森林Scamp，
  用当前`RoomTransform.bounds`初始化DVD控制器。
- 测试房、显式`spawn barrier/dvd/eye`和非血战均不进入自然转换。
- 新增构建回归检查；修复前按预期失败，修复后
  `BarrierEnemy.Start -> DvdBarrierEyeGroup.Initialize`检查通过。
- Release构建0警告/0错误，Harmony目标348；插件SHA-256
  `AB3D4113446AFED0F0D5D0346615FB197F18BCACD7413BFA23BA56C437B423D6`。
- 新会话`purgatory-bloody-20261120-122923`已建立；助手未启动游戏。

## 2026-11-20 01:07 - 修复63/65反复钻地循环

- 正式流程日志确认前期单只钻地敌人为`Dungeon1_1`中的序号63，3B66.1强化已命中。
- 63/65原生没有投射物或环形尖刺，伤害来自钻地轨迹；`OnHit`会重选落点并重启
  `MoveRoutine`。
- 3B66.1扩大63落点到8-16格后，连续命中会反复打断出土，形成长期只钻地的观感。
- 新增63/65实例级受击回钻保护：出土后1.5秒内、以及两次回钻间隔不足2.5秒时
  临时抑制原生重新选点；离战和禁用恢复。
- 新增`3b66.3-runtime.log`，记录入地、破土、地面时长和受击放行/抑制原因。
- Release构建0警告/0错误，Harmony目标347；插件SHA-256
  `00506322754D1521AA13DBEB0C69ACE72BEF1E019A22DC0906AB2659EBEC2092`。
- 已建立复测会话`purgatory-bloody-20261120-010800`；助手未启动游戏。

## 2026-11-20 00:55 - 重建最终修复版复测会话

- 中间会话`purgatory-bloody-20261120-005324`尚未执行测试，已由最终构建会话
  `purgatory-bloody-20261120-005546`取代。
- 最终插件SHA-256
  `CABDC2DCB6F7B2FBE9839ECCE3FC29F81CAEE5A2292A41E1A767C112FEEA1A80`。

## 2026-11-20 00:54 - Alpha1.0多实例与弹体问题修复

- Alpha1.0日志证明血战与炼狱均激活；`100`蜈蚣有两个不同实例ID。
- 静态检查发现12个敌人模块缺少`(1/N)`批量后缀支持，只有`(Clone)`能被识别。
- 新增共享`EnemyTargetName.Normalize`并接入12个模块；修复前后检查
  分别为12个失败、全部通过。
- 血墙弹体启动预热80个导致70次`Projectile.OnEnable`空引用，已改为按需建池。
- 高速弹体遇到已销毁Collider时出现26次`OnRayEnter2D`空引用，已增加血战
  专用的无效碰撞器保护。
- Release构建通过，Harmony显式目标346；插件SHA-256
  `CABDC2DCB6F7B2FBE9839ECCE3FC29F81CAEE5A2292A41E1A767C112FEEA1A80`。
- 新会话`purgatory-bloody-20261120-005324`已建立，等待复测。

## 2026-11-20 00:06 - 恢复测试房配置并重建测试会话

- 恢复`EnableTestRoom=true`；血战难度`102`选项和血战总门控不受影响。
- 原会话`purgatory-bloody-20261119-235811`未执行测试，已由新会话
  `purgatory-bloody-20261120-000600`取代。
- 运行追踪、详细日志和暂停原型继续保持开启，等待血战难度炼狱一轮测试。

## 2026-11-19 23:58 - 准备血战难度炼狱一轮测试

- 明确玩法总门控仍为`DifficultyManager.PrimaryDifficulty == 102`，不把炼狱
  位置或普通难度当作总开关。
- 新增`PURGATORY-BLOODYBATTLE-TEST`及会话开始、日志分析工具。
- 配置为测试房关闭、运行追踪开启、详细日志开启、暂停原型开启。
- 建立会话`purgatory-bloody-20261119-235811`；空跑历史日志混入0行。
- 当前插件仍包含炼狱取消重入冷却，Harmony目标345。

## 2026-11-19 23:50 - 实现炼狱取消重入冷却

- 精确定位`Interaction_EnterEndlessMode`及冷却字段
  `DataManager.EndlessModeOnCooldown`。
- 对`CheckState`、`OnBecomeCurrent`、`GetLabel`、`OnInteract`四条入口在调用
  期间临时按无冷却执行，调用后恢复原字段，不永久修改存档。
- OnInteract在真实绕过冷却时写入`purgatory-no-cooldown-runtime.log`。
- Release构建与Harmony 345目标预检通过；插件SHA-256
  `C6786F3140B5A015DA4B1B067690D4503027279DA85FEFC47DA6323D7E0944A1`。
- 实机尚待策划完成一次炼狱并立即再次进入。

## 2026-11-19 23:45 - 回退炼狱与强制全开测试改动

- 删除`DUNGEON-LIVE-TEST`任务、会话脚本、炼狱门控和`EnableAllGameplay`。
- 配置恢复为测试前值：测试房开启、运行追踪开启、详细日志关闭、暂停原型开启。
- Release重新构建并安装；插件哈希恢复为
  `8DB95EF766B7557D141E1E6D7B9F358151C4CAAE9CF5FE1AE8B5CE4A169DC49D`，
  patcher哈希恢复为
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 反编译安装插件确认不存在炼狱门控或强制全开代码。
- 删除本次会话标记和分析汇总；原始功能运行日志保留。
- 小怪图鉴当前文件未被覆盖，保留用户23:10重新保存版本，SHA-256
  `93DB95730245E361F2CEA767879F6EEA33B27CEAF718A2E1B54EA7E2FB0463D4`。

## 2026-11-19 23:39 - 炼狱门控失败诊断并改为强制全开

- 首次炼狱日志证明插件已加载，但模式未激活。
- `FollowerLocation.Endless`只在传送/返回阶段稳定，不覆盖炼狱战斗；改用以
  `DungeonSandboxManager.Active`识别`Dungeon Sandbox`。
- 新增`EnableAllGameplay=true`：存档载入后的全部游戏场景强制开启3BMod玩法，
  主菜单仍关闭。
- Release构建与Harmony 341预检通过；安装插件反编译确认强制全开和炼狱识别
  均已接线。插件SHA-256
  `599B141191DEEE0DAA75AF56B7944B1F8403A2C0BCBC9F649A837ABF2F4DE0ED`。
- 新会话`purgatory-live-20261119-233944`等待实机。

## 2026-11-19 23:31 - 接入炼狱模式并完成Release

- 游戏内炼狱实际为`EndlessMode`；稳定运行时位置为`FollowerLocation.Endless`。
- 统一门控新增炼狱状态：任意难度进入炼狱启用全部3BMod，离开后按存档难度恢复。
- `Plugin.Update`每0.5秒同步位置状态；主菜单继续强制关闭。
- Release构建通过，插件和patcher均0警告/0错误，Harmony目标341。
- 安装插件反编译确认`PlayerFarming.Location == FollowerLocation.Endless`和
  更新轮询调用均存在；插件哈希
  `80F605F9508D23B7F11AE8758DEE04DDB72C9ACD0CF1FC5A5087A87A00D43FDC`。
- 新会话`purgatory-live-20261119-233105`已建立，等待策划实机。

## 2026-11-19 23:18 - 启动正式地牢连续战会话准备

- 新建`DUNGEON-LIVE-TEST`活动任务。
- 安装配置切换为测试房关闭、运行追踪开启、详细日志开启、暂停原型保留。
- 新建会话开始标记脚本和分析脚本；标记中包含配置、安装哈希和所有日志长度基线。
- 分析器会区分插件加载、血战激活、Harmony目标、错误、警告和配置不符，并生成
  Markdown、JSON及会话合并日志。
- 修正两次空跑发现的集合兼容性和日志基线问题后，历史日志混入0行。
- 助手未启动游戏；等待策划完成正式地牢连续战。

## 2026-11-19 22:36 - 3B30全量强化方案补全

- 在“单体强化效果”前加入“对外公告”列，保持原有111个小怪、外观图和
  数据字段整体右移。
- 同步3B84.0-3B95.0以及3B74.0、3B78.0的已验收强化；保持/建议项继续保留
  原状态，不写入上线公告。
- 69个已实现条目均有自然语言公告，数值变化使用“原值 → 新值”或原版倍数
  表述。
- 重新打开导出文件验证：24列标题、69条公告、111张外观图、汇总值
  111/10.6/50/40，公式错误0。
- 最终文件SHA-256
  `6B8F733D3110E9126713571114C1B8A2339431F61558BBF4DDA6CA683609FEFF`。

## 2026-11-19 22:18 - 关闭3B78.0、3B74.0、3B63.0并复核3B83.0

- 策划验收3B78.0：83尖刺对象池回收通过并关闭。
- 策划验收3B74.0：48双侧轴对称镜像弹道通过并关闭。
- 策划决定3B63.0不再继续：任务以未验收状态取消关闭，失败结论和实验诊断风险
  保留。
- 策划再次确认3B83.0关闭；该任务此前已于2026-11-15验收关闭。

## 2026-11-19 21:55 - 验收3B95.0

- 策划验收32每0.5秒恢复1%最大生命。
- 浮动血条与`Big_0..Big_4`繁殖外观在治疗时同步更新。
- 3B95.0关闭。

## 2026-11-19 21:41 - 3B95.0回血同步32外观

- 原生外观入口为`EnemyFleshSwarmer.UpdateMonsterScale`，根据HP比例选择
  `Big_0..Big_4`。
- 每次`Health.Heal`实际增加HP后调用该原生方法，并保留原生血条刷新。
- 最终Release插件SHA-256
  `8DB95EF766B7557D141E1E6D7B9F358151C4CAAE9CF5FE1AE8B5CE4A169DC49D`。

## 2026-11-19 21:33 - 修复3B95.0治疗血条不刷新

- `3b95.0-runtime.log`实际记录134次治疗，每跳增加0.32或0.36HP。
- 根因是`ShowHPBar`只监听受击，`Health.Heal`没有治疗事件。
- 治疗成功后调用原生`ShowHPBar.OnHit`刷新barInstant和Tween。

## 2026-11-19 21:18 - 实现3B95.0

- 32身份链：Key`f0f2cba5087914becbea355b7a328d28` ->
  `Enemy Fire Flesh Swarmer Breeder.prefab` -> MonoScript
  `-5827764952552063090` -> `EnemyFleshSwarmer / Assembly-CSharp`。
- 精确32每实例累计缩放时间，每0.5秒调用
  `Health.Heal(totalHP×1%)`；31不受影响。

## 2026-11-19 21:16 - 验收3B94.0

- 110死亡爆炸生成89改为上下左右各1个，共4个。

## 2026-11-19 21:07 - 3B94.0补充四向89

- 110存活期间持续把`DropOnExplosion.NumToSpawn`覆盖为4；原生等角公式输出
  右/上/左/下各1。
- `OnExplode`再次保障4个；禁用/离战/关闭恢复原生2。

## 2026-11-19 21:02 - 实现3B94.0

- 110身份链：Key`83e7c03f75840a442b59bb0af900c55d` ->
  `Enemy Forest Jellyfish Exploder Big Variant.prefab` -> `EnemyExploder`；
  死亡生成组件`DropOnExplosion`。

## 2026-11-19 21:00 - 验收3B92.1与3B93.0

- 61连续复活HP逐次减半，最低0.1。
- 49/50同类型死亡原生狼嚎与逐层群体强化。

## 2026-11-19 20:37 - 实现3B93.0

- 49：每层移动×1.2、出土恢复×0.85。
- 50：每层移动×1.1、攻击间隔÷1.2。
- 同类型死亡排队原生`DoHowlRoutine`，完成后重启`ActiveRoutine`。

## 2026-11-19 20:28 - 实现3B92.1

- 61首次复活保留原生值，后续按上次实际复活HP的50%递减，最低0.1。

## 2026-11-19 20:13 - 实现3B92.0

- 62死亡分裂数量临时设为原生+1，共4个61；Finalizer恢复。

## 2026-11-19 20:11 - 验收3B91.0

- 35六攻击前摇/动画拉长50%，不同攻击切换增加2秒Idle缓冲。

## 2026-11-19 19:54 - 验收3B90.0

- 42冲刺3000、冲锋后一次原生近战、召唤物少于2只补到4只；
  修复冲锋近战截断投掷的死循环。

## 更早历史

- 3B85-3B89、武器、测试房、Guardian/Hopper/Spider等记录见当前压缩归档。

## 2026-11-20 21:39 - BOSS1.0实现Boss血条阶段提示

- 反编译确认单栏`UIBossHUD`、双栏`DoubleUIBossHUD`及原生`Bar`字段；
  `HP Bar`约`665.79 × 32.48`，`Bar`四边铺满且没有遮罩。
- 建立21个Boss/HUD类型的自身生命阶段来源：固定字面量、Frog/Worm/Tentacle
  序列化阈值、Jelly Beholder轮次阈值、Warrior Trio状态阈值分别处理。
- 在`Play`后置中绑定单/双栏；阶段线作为`Bar`子UI显示，主条按原生红、
  `0.78/0.58/0.40`红逐级加深；中毒/冰冻保留原生绿/青。
- 纯规则测试首次发现多阶段生命低于第二道线仍返回第一阶段；改为累计穿过阈值
  后，1/2/3阶段区间测试通过。
- Release构建0警告/0错误，Harmony 350；新增HUD资源/字段静态检查通过；
  插件和patcher安装哈希与`obj/Release`一致。
- 插件SHA-256
  `62F9210EE843928C77F6AE6B970DF561E3146ACDBF97CA31DB28F1C8BE60BF94`。
- 实机：未执行；助手未启动游戏，等待策划反馈后才能验收。

## 2026-11-20 22:36 - BOSS1.0满血阶段色带优化

- 策划要求任何血量下都能直接读出Boss全部阶段，而不是只显示当前阶段整条颜色。
- 改为固定阶段色带：从右到左为原生亮红、`0.78/0.58/0.40`深红；满血时全部
  可见，低血时只保留对应左侧区间。
- 色带通过`RectMask2D`按原生`healthBar.fillAmount`裁切，与缩血/治疗动画同步。
- 每个阈值增加整数百分比标签，字体继承Boss名称TMP字体。
- 新增`85/40/20% -> 85-100/40-85/20-40/0-20%`连续色段测试。
- Release构建0警告/0错误，Harmony 350，全部静态检查与规则测试通过；插件
  SHA-256
  `756E1E5FBBE074B4CA170397AD30FCB1E5D8B93D941CD965805445765DA74D0C`。
- 实机未执行；标签字号、位置与色带对比仍需策划确认。

## 2026-11-20 22:50 - BOSS2.0评估Boss测试路线

- 只读解析3B69工作簿：58个唯一编号`B69-001..058`，命令两位值为`01..58`。
- 工作簿包含Prefab/Addressable信息，但没有地牢、层数、房间、Manager索引或
  变体选择字段，不能直接支撑精确的`boss x`。
- 当前spawn只实例化Prefab并挂放置保护，绕开MiniBoss/Leader Manager、Intro、
  RoomLock、Boss房镜头、音乐、奖励和原生死亡流程。
- 原生房间可通过`BiomeGenerator.GetBossRoom/BossCoords`及
  `CheatConsole.BossRoom(layer,dungeon)`进入，但后者依赖普通跑局。
- `DataManager.SetNewRun`会重置并增加`dungeonRun`及多种跑局统计，普通存档
  测试存在污染风险。
- Dungeon 1..4 Mini Boss房各仅4个Boss根，Dungeon 5/6各5个；多个表条目共享
  根并切换Juiced/NG+/Easy或特殊场景，进一步证明编号不是房间索引。
- 结论：原生房间直达有条件可行，但暂不实现通用`boss x`，先补58行路线映射并
  决定专用测试档/隔离容器策略。本轮未改代码、未构建、未启动游戏。

## 2026-11-20 23:05 - BOSS2.0提出隔离Boss Lab方案

- 比较spawn、普通地牢直达、Boss Rush、原生房间测试床和完整跑局五种路线。
- 推荐在现有测试房临时数据边界内加载原生Boss房和Manager，避免
  `DataManager.SetNewRun`污染普通存档。
- 设计`BossRouteCatalog`深接口及`boss xx`、`restart`、`phase next`、`freeze`、
  `invincible`、`damage n`测试动作。
- 引入`NATIVE/NATIVE-SCENE/HARNESS/PREVIEW`保真度标签，禁止将Prefab烟测
  冒充完整原生验收。
- 建议拆为路线清单、Boss Lab骨架、普通MiniBoss/主教、特殊Boss、手柄回归五个
  纵向切片。未修改运行时代码或安装产物。

## 2026-11-20 23:16 - BOSS2.0实现Boss Lab与58条指令

- 策划确认仅保留键鼠命令`boss 01..58`、`phase next`、`restart`；测试环境手柄
  内容整体延后。
- 新增58条`BossRouteCatalog`：05/06/07使用原生场景，25使用执行者房间Prefab，
  其余加载3B69精确Boss Prefab并在测试房隔离战斗台启动。
- Dorry/Brogy自动成对加载，并在激活前绑定`EnemyDual.partner`。
- `phase next`复用BOSS1.0阶段规则，通过原生`Health.DealDamage`跨过下一阈值。
- Release构建0警告/0错误，Harmony 350；58个唯一序号和58个唯一Key检查通过。
- 3B69原文件已备份；工作簿新增`测试指令序号`、`Boss指令`、`测试路线`三列，
  58行、58图片、4工作表保留，公式错误0。
- 工作簿SHA-256
  `72667894875A5AC6C130202971AA8A8AF8ADCF2F48C5B31760CE87C654F2F17D`；
  插件SHA-256
  `B51322EB2C918F6960A42F2FAF20FE08FDE860AEFBF93287F0D7D3DE34958C28`。
- 实机未执行；助手未启动游戏。

## 2026-11-20 23:20 - BOSS2.0收紧测试房命令面并最终构建

- 策划确认测试房便捷指令只保留`boss 01..58`、`phase next`、`restart`。
- 测试房输入处理在三条命令之外统一返回未知命令，旧`spawn`不能再作为测试房
  Boss测试入口；正式调试菜单的内部方法未作为本轮测试主线暴露。
- 重新执行Release：插件和patcher均`0 warnings / 0 errors`，Harmony 350；
  Boss HUD、阶段规则、DVD自然接线和58条路由静态检查全部通过。
- 插件SHA-256更新为
  `5902F702A1238B6AB4EF56B5E225E530D57C2FDD4A05A5060DBE932E327526AA`；
  patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与`obj/Release`逐字节一致；3B69仍为58行、58图片、4工作表，
  `W/X/Y`序号与指令列完整，公式错误0。
- `BossCatalogTable`和自动筛选均扩为`A6:Y64`，25个表内字段；原`A:V`
  单元格内容逐格比对无差异。工作簿SHA-256更新为
  `0B208CE92864523A34E3A74367C91AB42C43BF1AEBED09E570986E455E32B2B2`。
- 实机未执行；等待策划按键鼠测试步骤反馈。

## 2026-11-20 23:46 - 地牢切房黑屏开始分层诊断

- 策划报告游戏仍运行，在地牢内切换房间时出现黑屏；助手未启动或控制游戏。
- 当前安装插件与`obj/Release`哈希一致，确诊不是旧DLL未安装。
- BepInEx最后日志停在23:37:01且无异常堆栈；黑屏前处于血战熔岩蜗牛战斗。
- 23:37:04原生`OnBiomeLeftRoom`已触发，49/50与74.2都完成
  `roomChangeClear: cleared=0`，但之后没有新房间开始日志。
- 进程仍有响应并持续渲染：主线程和渲染线程接近满载，GPU 3D约46%；没有
  Application Hang、Unity崩溃、TDR或WHEA事件。
- 当前最可能停在房间切换的后半段，而不是插件崩溃或显卡掉驱动。新增
  `TASKS/DIAG-ROOM-BLACKSCREEN.md`记录假设，下一步先做插件关闭/启用对照。

## 2026-11-20 23:49 - 房间切换分阶段诊断构建完成

- 新增`Diagnostics/RoomTransitionDiagnostics.cs`，覆盖`MMTransition.Show`、
  房间坐标/方向切换、`ChangeRoomRoutine`、`BiomeRoom.Activate`、
  `SetColliderAndUpdatePathfinding`、`PlacePlayer`、`RoomBecameActive`和
  `ResumePlay`。
- 切换超过2秒仍未恢复时，每2秒记录一次阶段、持续时间、`IsPlaying`、
  `CanResume`、当前房间、场景和帧号，输出到BepInEx日志及
  `room-transition-black.runtime.log`。
- Release构建插件和patcher均`0 warnings / 0 errors`；Harmony显式目标360；
  Boss HUD、DVD自然接入与Boss Lab路由静态检查全部通过。
- 安装插件与`obj/Release`逐字节一致，SHA-256为
  `8B4923445E234CDA30DE1C13F775689346969EEA87967482C577D595C04A36FD`。
- 助手未启动新游戏；等待策划按原路线复现一次。

## 2026-11-21 01:00 - 血战跑图黑屏未复现与敌人覆盖审计

- 策划于00:18-00:51完成一轮血战跑图，经过多个普通房、Boss房和MiniBoss房；
  本轮没有再次黑屏。
- BepInEx共3256行，Error=0、Exception=0、Warning=4；房间切换诊断没有
  `heartbeat`超时记录，因此黑屏任务保持观察，不标修复。
- 新增`Tools/analyze-enemy-coverage.ps1`，把运行日志中的实际敌人与111行
  强化矩阵比对，并将MiniBoss单列。
- 审计结果：77条普通小怪在表格中为已实现/保持，34条仍未标记最终实现；
  该标记需与源码/任务对账，例如1/2屏障眼已有3B65.1代码。本轮实际参战
  33类普通敌人中，只有31、66、67匹配到建议方案而无实现。
- 66/67仅受共享3B36冲刺方向刷新和前摇保护影响，不能算专属方案完成。
- 本轮另遇5类MiniBoss：Bat、Diving Maggot、Mortar Hopper Variant、
  Scuttle Ringshot Turret和Scorpion；它们不属于普通小怪矩阵，Boss Lab不改
  战斗行为。
- `Enemy Forest Patrol`没有唯一矩阵映射；当前没有3B67逐实例命中，但也没有
  钻地落地观察，暂不按名称扩展目标。
- 完整报告：`outputs/ENEMY-COVERAGE/2026-11-21-current-run.md`。

## 2026-11-21 19:17 - 武器重击改动表按当前源码重写

- 策划指出旧表锤子仍写“33%秒杀”，与当前代码不符；核对当前武器源码后确认
  锤重击已改为原生半径360°跟随伤害、速度曲线约`0.4472s`归零时结束，以及
  33%概率把当前生命高于本次伤害的普通小怪压至`0.01`生命。
- 同时复核剑、匕首、斧头、枪、锁链、拳套的当前实现；更新7行中文改动和设计
  理念，并将锤子的简化描述同步为近死至`0.01`，避免表内前后矛盾。
- 表格结构扩为`A1:I8`：B列中文改动后新增C/D官方与宣传英译，G列中文设计
  理念后新增H/I官方与宣传英译；E/F原“其他平衡改动”和“简化描述”保留位置。
- 源工作簿`3BMod_武器重击改动.xlsx`与
  `outputs/3BMOD_WEAPON_HEAVY_LATEST/3BMod_武器重击改动.xlsx`逐字节一致，
  SHA-256
  `9F67B201F18F261C823EE6F27B2AAC24839FFDF7104F7A4A27F02AB37C6B0C37`；
  更新前原文件备份SHA-256
  `68E4B489FA79CADAB115D4274BA4C8F420F949409EFCB3CEF0665EFDEE7E5DC5`。
- 复核表头、7行武器、跟随列、四组英译非空、公式错误0和视觉渲染通过。
- 本次未改玩法代码、未重新构建、未启动游戏；仅为文档与翻译同步。

## 2026-11-21 19:25 - 恢复策划原文设计理念

- 策划明确指出不得改写“设计理念”；已将G列7行逐字恢复为原工作簿中的策划
  原文，只保留其后的官方本地化与宣传片风格英译。
- H/I列现严格依据原始“设计理念”翻译，不再使用前一轮按代码重新总结的版本。
- 重新保存并验证：表范围仍为`A1:I8`，源文件与交付副本逐字节一致，原设计
  理念7行逐项等于更新前备份，四组英文非空，公式错误0，视觉渲染通过。
- 更新文件SHA-256
  `67209C97C7E401FE1BF1A4DFE7AE063D6D90B450824DC4C98E73FBD1FA7DF054`。

## 2026-11-21 19:32 - 简化描述补充双语翻译

- 按策划要求，将“简化描述”列加入中英对照：F列保留中文原文，G/H列分别为
  官方本地化与宣传片风格英译。
- 同步后移现有“设计理念”组，原文仍逐字保留在I列，J/K列继续严格按原文翻译。
- 正式表扩为`A1:K8`；改动、简化描述、设计理念三组各自后接两列英文。
- 保存后复核表结构、7行武器、设计理念原文、三组六列英文非空、公式错误0、
  视觉渲染及源文件/交付副本一致性。
- 更新文件SHA-256
  `BC153A615B3A31B34A678EE54C6316BBA25A5332C69AF0F33EE53124C74B284F`。

## 2026-11-21 19:37 - 其他平衡改动补充双语翻译

- 按策划要求，在“其他平衡改动”列后新增官方本地化与宣传片风格英译。
- 枪的4条平衡内容已完整翻译：每发约0.6→1.2秒恢复、空弹与空弹重击收尾
  0.3秒、成功重击保留0.55秒收尾、空弹不清空/暂停恢复，以及成功开火保留
  已有恢复进度。
- 其余6把武器的“无。”同步使用英文占位；中文设计理念仍逐字保留。
- 正式表扩为`A1:M8`：重击改动、其他平衡改动、简化描述、设计理念四组各自
  后接两列英文。保存后复核组列、枪英译、原设计理念、公式错误0和视觉渲染，
  源文件与交付副本逐字节一致。
- 更新文件SHA-256
  `F9DDD98E8EE0E5EDAC6088F939877FC7AFD17A6AA99FCE08DCAAC528C222F23B`。

## 2026-11-22 16:30 - 3B96.0飞斧破弹原生撞墙表现

- 策划要求飞斧消除敌方子弹后，不再直接消失，而是播放原版子弹撞墙时的动画
  和音效。保留`3B14`离手至回程的完整接触/轨迹扫掠与无伤害破弹语义。
- 反编译`Projectile.OnRayEnter2D`确认墙体分支顺序：`EmitParticle(0.2f)`、
  `hitPrefab`、`SpawnChunks`、轻震、`arrow_hitwall`、`DestroyProjectile`。
  `CollideOnlyTargets && PerformanceMode`时原版只跳过前三项视觉，仍轻震、播音
  和回收。
- 不调用`EndOfLife()`，避免`ProjectileSplit.EndOfLife`虚分派生成子箭头；也不
  调用完整`OnRayEnter2D`，避免进入伤害、`SpawnLavaOnHit`和爆炸分支。
- 在`ThrownAxeEnemyBulletDestroyer`新增纯表现辅助方法，注册弹体扫掠与物理查询
  两条路径统一调用；反射表现若异常，记录一次警告后仍强制回收弹体。
- 新增成品静态检查并纳入构建，确认两端销毁调用、原生音效/粒子/命中图/碎屑/
  轻震/强制回收均存在，同时禁止`EndOfLife`、`ProjectileSplit`、
  `OnRayEnter2D`和`CreateExplosion`引用。
- Release重建：插件与patcher均0 warnings / 0 errors；Harmony显式目标360；
  飞斧撞墙表现、DVD、Boss HUD规则和Boss Lab路线检查通过。插件SHA-256
  `4CB6F27C40F72D4EB39C43784E5BC911A049B1DC1428133715B930BF92C1BAF4`，
  安装产物与`obj/Release`一致；patcher哈希不变。
- 实机未执行；助手未启动游戏。音效、粒子、命中图、性能模式、回程破弹和高速
  交叉命中待策划验证，不构成验收。

## 2026-11-22 16:38 - 3B96.0飞斧连续破弹视觉放大

- 策划首轮实机确认撞墙动画和音效已播放，同时指出原版大量子弹连续撞墙时会
  产生逐次增大的视觉反馈，飞斧路径没有该效果。
- 核对`Projectile.EmitParticle`：每次仅以`0.2f * HitFxScaleMultiplier`生成
  独立原生特效；整个`Assembly-CSharp`只在构造函数写入`HitFxScaleMultiplier`，
  没有运行期连击计数。原版增大是同一点多个独立特效短暂重叠，不是单个动画
  持续变大。
- 为适应移动飞斧，加入独立短连续命中窗口：0.45秒内每多破坏1发，
  命中粒子倍率与原生`hitPrefab`根缩放增加0.2倍，最高2.6倍；超过窗口、重投
  飞斧或离战时重置。`hitPrefab`每次按Prefab基础缩放重算，避免对象池复用后
  倍率跨弹累积。
- 更新静态检查，要求连续状态字段、`NextWallHitScaleMultiplier`、向量乘算和
  `Transform.localScale`写入均进入成品，同时继续禁止分裂和爆炸分支。
- 16:38 Release增量构建：插件与patcher均0 warnings / 0 errors；Harmony目标
  360；任务检查通过。插件SHA-256
  `EC1C82622D00002574FC6732FEE5652860434F4C4E8A38ABADDD803108516507`，
  安装产物与`obj/Release`一致。
- 连续放大幅度与重置窗口待策划复测；本轮助手未启动游戏。

## 2026-11-22 16:55 - 3B96.0验收关闭与上下文压缩

- 策划明确回复“3B96.0验收”，飞斧破弹原生撞墙动画/音效及连续命中放大按任务
  验收关闭。
- 长期武器基线与领域词表已写入：全程破弹；原生撞墙纯表现；`0.45s`连续窗口、
  每击`+0.2×`、最高`2.6×`；停顿、重投或离战重置；不造成伤害、爆炸或分裂。
- 已将压缩前主文档、任务索引、词表和3B96.0原文保存到
  `docs/archive/2026-11-22-context-compression/`；当前交接页将只保留活动任务、
  最近验收、构建、风险和精确下一步。
- 本次关闭未新增代码或重新构建；最终采用16:38连续放大版Release。

## 2026-11-22 17:31 - BOSS2.0首测无事件并加入分层诊断

- 策划实测输入`boss 27`后没有Boss、加载反馈或可见事件。
- `BepInEx/LogOutput.log`确认命令台打开、提交两次`boss 27`、随后关闭；
  没有`Boss Lab is not available`、Addressables失败或插件异常记录。
- 当前工程根目录`Player.log`是11月9日旧文件；Unity用户目录的当次日志被ACL
  拒绝读取，因此协程异常栈暂时不可见。
- 按项目无效果诊断分层，在`BossLabController`加入
  `ModDev/.test-captures/boss2.0-runtime.log`与BepInEx `[BOSS2.0]`日志：
  命令接受、协程启动、旧对象清理、路线加载、Addressables等待与状态、
  Prefab实例化、Health扫描、成功或异常栈。
- 17:31 Release构建安装完成：插件与patcher均0 warnings / 0 errors，
  Harmony 360；插件SHA-256
  `9FC4D9B79172781B1D4326E85252CC5F69C0B08597A74C46788F6C951B05CCE9`。
- 未启动游戏；等待策划用诊断版复测`boss 27`。

## 2026-11-22 17:35 - BOSS2.0定位测试房RoomLock空引用

- 经授权读取Unity用户目录本次`Player.log`，异常栈明确为
  `BossLabController.BindLoadedBosses -> RoomLockController.CloseAll`
  `NullReferenceException`；Prefab Addressables加载和实例化已在此之前完成。
- 原始日志复制到`ModDev/.test-captures/boss2.0-player.log`，SHA-256
  `D6AEA8B47C8301820F668DE73F3B134058FAAEC9141BC081F3DB94F6257F0DE1`。
- 反编译`RoomLockController.CloseAll`：无条件访问
  `BiomeGenerator.Instance.CurrentRoom`和`HUD_Manager.Instance`；隔离测试房
  没有完整房间宿主。该调用不属于Boss Prefab烟测所需。
- 在`test-boss-lab-routes.ps1`中加入Cecil回归，禁止
  `BossLabController.BindLoadedBosses`再次直接调用该原生方法；检查在旧成品上
  按预期失败。
- 移除调用后17:33 Release重建通过：插件和patcher均0 warnings / 0 errors，
  Harmony 360；路线检查变绿。插件SHA-256
  `78B869F823642ED1FAD00AAD52CE478A7E962B4423089E48BE39BD8A086AF1B0`，
  安装产物与`obj/Release`一致。
- 未启动游戏；等待策划复测`boss 27`。

## 2026-11-22 17:53 - BOSS2.1改走正常地牢Boss房

- 策划要求新任务BOSS2.1：从测试房输入`boss XX`后进入加载界面，在正常地牢
  Boss房而不是自制测试台生成所选Boss。
- 普通Boss使用原生`CheatConsole.BossRoom(1,1)`链，等待Dungeon 1 Boss房和
  `MiniBossManager`完成创建。
- 正常房就绪后禁用原生Mini Boss管理协程，移除原生Boss和房间内Team2敌人，
  在`GenerateRoom.RoomTransform`中心生成3B69精确Prefab。
- 移除Boss路径的`TestRoomSpawnPlacementGuard`；新增正常房间完成组件，全部
  所选Boss死亡后打开原生出口。
- 场景型05/06/07、执行者25和双生14-17保留各自特殊处理。
- 修复测试临时数据在`SetTutorialVariables()`后重新开启保存的问题；正常跑局
  开始和退出都明确保持无存档测试边界。
- 追加将`inTestRoom`与`bossNormalRoomSession`拆成互斥状态，进入正常Boss房后
  自动关闭测试房专用补丁门控。
- 同步禁止正式游戏调试菜单在BOSS2.1正常房间会话期间创建，避免第二套命令台
  和测试控件接管输入。
- 17:55 Release构建安装完成：插件和patcher均0 warnings / 0 errors，
  Harmony 360。插件SHA-256
  `D0F0286D84212892B1D9F9DB62697BC47E860A4A1927069EE212D521BD9F6077`。
- 未启动游戏；等待策划测试`boss 27`并检查`boss2.1-runtime.log`。

## 2026-11-22 18:04 - BOSS2.1移除CheatConsole依赖

- 首测日志显示`Boss 27`命令和原生`CheatConsole.BossRoom`方法均进入，但没有
  `running Cheat`，也没有加载或异常；根因是测试场景不存在`CheatConsole`，
  `CheatChainRunner`一直等待。
- 原始运行日志SHA-256
  `007ACB0172857D21C16C51F6EB1690A7860CB798AED33409CCED7EC90E28093E`。
- 改为直接调用`Inteaction_DoorRoomDoor.GetFloor(Dungeon1_1,false)`初始化
  临时普通跑局并设置`PlayerFarming.Location=Dungeon1_1`，通过原生
  `MMTransition`加载`Base Biome 1`。
- 场景加载后轮询`BiomeGenerator.Rooms`，读取`GetBossRoom()`坐标并调用
  `BiomeGenerator.ChangeRoom`进入Boss房；随后沿用MiniBoss替换流程。
- Release构建安装完成：插件和patcher均0 warnings / 0 errors，Harmony 360；
  成品检查确认原生地牢门初始化与Boss房切换。插件SHA-256
  `1E810ED41AF29AC7A5DB08EDC0B7BA679607BDC9939F88F324C3212139FD6947`。
- 未启动游戏；等待策划复测`boss 27`。

## 2026-11-22 18:12 - BOSS2.1修正Dungeon1场景名

- 第二次实测`boss 27`进入新存档基地。日志显示`PlayerFarming.Location`已设为
  `Dungeon1_1`，但`MMTransition`加载了错误场景`Base Biome 1`，随后基地场景
  把位置重置为Base，Boss房生成等待无法完成。
- 正常跑局历史日志确认Dungeon 1场景名是`Dungeon1`，不是`Base Biome 1`。
- 将正常Boss宿主场景改为`Dungeon1`；`test-boss-lab-routes.ps1`新增成品检查，
  必须包含`Dungeon1`且不得包含`Base Biome 1`。
- 18:11 Release构建安装完成：插件和patcher均0 warnings / 0 errors，
  Harmony 360。插件SHA-256
  `60B1ADACA1E1E5E8AAFBB65D720644506825E992E17DABF56698F3CEFDA26270`。
- 未启动游戏；等待策划再次复测`boss 27`。

## 2026-11-22 18:21 - BOSS2.1改为进入Mini Boss地图节点

- 第三次实测已正确进入Dungeon 1普通暗林，但仍停留在普通入口节点，没有进入
  Boss房。
- 运行日志确认`Dungeon1_1`位置和`Dungeon1`场景均正确，问题是普通地图首次
  生成时没有`IsBoss`房，`GetBossRoom()`返回零坐标。
- 反编译确认正常游戏通过`MapManager.EnterNode(mapNode)`处理MiniBossFloor，
  并用节点蓝图覆盖房间生成。
- 改为从`MapManager.Instance.CurrentMap`获取Boss/Leader/FinalBoss节点，优先
  调用`GetBossNode()`，然后执行原生`EnterNode`；随后等待MiniBossManager和
  房间生成。
- 成品检查新增`Map.Map.GetBossNode`和`Map.MapManager.EnterNode`，禁止回退到
  查询普通地图中的既有Boss房。
- 18:20 Release构建安装完成：插件和patcher均0 warnings / 0 errors，
  Harmony 360。插件SHA-256
  `1F4B65CE30472A93FE16573D7BC15995A6BAD75E18E9B60603DD865734B23F31`。
- 未启动游戏；等待策划再次复测`boss 27`。

## 2026-11-22 18:25 - BOSS2.1初始化缺失地图

- 第三次实测日志没有出现Boss节点选中，说明`MapManager`可能存在但没有
  `CurrentMap`，导致`GetBossNode()`无法执行。
- 增加原生`MapManager.GenerateNewMap()`回退：地图为空时先生成节点图，再读取
  Mini Boss节点并调用`EnterNode`。
- 若地图非空但没有Boss节点，也触发一次节点图重建。
- 地图等待期间每5秒记录`manager/currentMap/bossNode`状态，便于下一次直接
  区分地图未生成、地图无Boss节点和EnterNode未生效。
- 成品检查新增`MapManager.GenerateNewMap`引用。
- 18:26 Release构建安装完成：插件和patcher均0 warnings / 0 errors，
  Harmony 360。插件SHA-256
  `A47D245158E42D0473FF64FB95FD45DDBA0C9F19A00E897ED3142A2340EBA6C6`。
- 未启动游戏；等待策划再次复测`boss 27`。

## 2026-11-22 19:10 - BOSS系列交接与助手实机验证

- 用户将本轮Boss实测明确交给助手，随后要求终止本轮任务并压缩上下文。
- 在`BossLabController`增加正常房间等待、活动Boss状态和BossIntro类型探针；
  这些探针用于区分切房、玩家输入和Boss类型问题，不改变路由判定。
- 18:54 Release：插件和patcher均0 warnings / 0 errors，Harmony 360；
  路线、Boss HUD、DVD和飞斧检查通过。插件SHA-256
  `21C6EF5774750D9A44478C91DDA4C7290DDF619FC28B8C4019003446518AEEDE`；
  patcher保持`86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 19:01-19:07助手实机：`boss 27`从测试房进入Dungeon 1正常
  `Boss Room Dungeon 1_1`，生成`Boss Lab 27 Amdusias`和单Boss顶栏。
- 玩家状态从`Idle`进入`Moving`，坐标由`(5.10,4.67)`移动到
  `(7.37,5.21)`；正常Boss房内命令台可以重新打开。
- `restart`在19:05成功重新加载房间和Boss 27。
- `phase next`对27返回无生命阶段阈值；27的精确类`EnemyWormTurret`不在
  BOSS1.0登记表，不能据此测试阶段竖线或红色分段。
- 原始运行日志、房间追踪、BepInEx和Unity日志已复制到
  `.test-captures/boss2.1-agent-20261122-1907.*`；关键截图前缀
  `boss2.1-agent3-`。
- 启动期仍有`SkeletonAnimationLODGlobalManager.Update`与
  `TrapPoison.OnEnable`空引用日志；窗口曾短时显示“未响应”，最新一轮连续
  运行6分钟可更新、移动和重载。根因未证明，保留风险。
- 新增`TASKS/BOSS-HANDOFF.md`并更新`HANDOFF.md`、`BOSS1.0.md`、
  `BOSS2.0.md`、`BOSS2.1.md`、`VERIFICATION.md`和`TASKS/INDEX.md`。
- 本轮开发按用户要求停止；尚未获得策划验收。

## 2026-11-22 19:28 - BOSS2.2清除莱蟋Boss房入场场景

- 用户恢复BOSS系列，并要求删除Boss房中莱蟋的战前入场动画、场景敌人实体及
  相关内容。
- 新建`TASKS/BOSS2.2.md`。按编号敌人规则先完成
  `B69-001 -> Addressable Key -> Prefab -> m_Script -> 精确类/程序集`
  身份链，再修改实现。
- `B69-001`实际为
  `Enemy Forest Worm Boss.prefab`，根脚本
  `EnemyWormBoss / Assembly-CSharp`；同根短入场为
  `WormBossIntro / Assembly-CSharp`。
- Dungeon 1 Boss房资产中的`INTRO RITUAL`由
  `WormBossIntroRitual / Assembly-CSharp`标识。层级包含人类莱蟋、5个
  `Ritual Enemies`、15个`Surrounding Enemies`、血祭符阵、粒子和环境机关。
- 修改`BossLabController`：房间就绪后用精确类型
  `GetComponentsInChildren<WormBossIntroRitual>(true)`删除整个仪式层级。
- `boss 01`不再启动自身`BossIntro.PlayRoutine`；销毁自身`BossIntro`组件，
  调用`EnemyWormBoss.Preload()`，等待召唤资源至少一项加载后直接调用
  `EnemyWormBoss.BeginPhase1()`。
- 其他Boss仍保留各自原生Boss Intro；Boss自身的主动召唤机制不做改写。
- `test-boss-lab-routes.ps1`新增成品Cecil检查。首次Release编译本身
  0 warnings / 0 errors，但检查因迭代器外层只有状态机构造函数而误判；
  改为扫描嵌套MoveNext后重新通过。
- 19:26 Release最终通过：插件与patcher均0 warnings / 0 errors，
  Harmony 360；全部关联静态检查通过。
- 插件SHA-256
  `AB420C17956442339F5BC40C0E1388CE6121C9A1D12EC6C29C7F8930B2675CCD`；
  patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`；
  安装产物与各自`obj/Release`逐字节一致。
- 未启动游戏。等待策划用`boss 01`验证画面、初始实体、移动、攻击、受伤和
  顶栏，再用`boss 27`检查非回归。

## 2026-11-22 19:42 - BOSS2.2升级为测试Boss房完全隔离

- 策划进一步明确：测试Boss房除当前测试Boss外不得有任何敌人实体干扰，
  原生莱蟋必须完全删除；同时所有改动只能影响测试Boss流程，正式游戏不变。
- 资源层级复核确认原生莱蟋并非只在`INTRO RITUAL`内：独立战斗根为
  `Boss -> Enemy Forest Worm Boss`。`Boss`根带`MiniBossController`和
  `PlayerHealthTracker`，`Enemy Forest Worm Boss`带`EnemyWormBoss`、
  `WormBossIntro`和`Health`。
- `RemoveNativeBosses`新增`EnemyWormBoss`精确类型查找，优先删除其
  `MiniBossController`父根，同时保留既有仪式根和Team2清理。
- 新增`BossLabEnemyIsolation`。测试Boss绑定后只复制所选Boss初始Health作为
  白名单；组件每帧扫描当前Boss房`Health.team2`，立即禁用并销毁所有非目标
  实体。双生Boss的两个初始Health均允许。
- 组件只在`BossLabController.BindLoadedBosses`中挂载，没有新增Harmony目标，
  也没有正式游戏入口；正常Boss房不会创建该组件。
- `test-boss-lab-routes.ps1`新增`EnemyWormBoss`精确查找和
  `BossLabEnemyIsolation`仅由`BindLoadedBosses`挂载的成品IL检查。
- 首次构建程序集0 warnings / 0 errors，但检查仍按嵌套类型查找隔离组件而失败；
  实际组件为命名空间内类型。修正检查路径后重新构建通过。
- 19:41 Release最终通过：插件和patcher均0 warnings / 0 errors，Harmony
  显式目标360。插件SHA-256
  `67CA46CC1B3D1C512CC85561F49DCE3BC8BA8FA171EDAD18BBB2B4113B9EB9BC`；
  patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`；
  安装产物与各自`obj/Release`逐字节一致。
- 未启动游戏。测试时应先用`boss 27`确认房间只剩Amdusias，再用`boss 01`
  确认只有所选莱蟋；召唤类Boss的主动召唤物会被测试隔离删除。

## 2026-11-22 19:51 - BOSS2.2玩家竞技场落位

- 策划实测反馈：角色到达Boss房后位置为`(-7.88, 0.13)`，无法穿过空气墙进入
  Boss中心`(-0.07, 2.00)`。
- 复核房间资源确认四个`EnemyBlocker`位于North/South门的
  `RoomLockController`下；删除它们会破坏房间出口、门锁和边界，因此不采用
  删除空气墙方案。
- 在`BossLabController`新增`PlacePlayersInsideBossArena`：原生房间和敌人
  清理后等待一帧，中止玩家现有寻路，将活动玩家直接放入竞技场。
- 落点优先为Boss中心下方4单位；先用
  `RoomLockController.IsPositionOutOfRoom`检查，若判定房外则依次尝试上方、
  左方、右方和更近的下方。双人按1.5单位左右错开。
- 落位后执行`Physics2D.SyncTransforms()`并恢复Idle；实际位置和
  `outOfRoom`结果写入运行日志，便于策划报告继续定位。
- `test-boss-lab-routes.ps1`新增玩家落位方法、原生房内位置判定和物理同步的
  成品IL检查。
- 19:50 Release通过：插件与patcher均0 warnings / 0 errors，Harmony 360；
  插件SHA-256
  `F2E8957AAA9F6FF36D7AF24640762A4231DD30D4B47C05B90A6532FEFCFC2CD9`；
  patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`；
  安装产物与各自`obj/Release`逐字节一致。
- 未启动游戏。等待策划确认玩家实际进入中央、边界仍有效，并反馈新的
  `boss lab player placed inside arena`日志。

## 2026-11-22 19:52 - BOSS2.2玩家落位二次校正

- 复核`BiomeGenerator.PlacePlayer`确认原生首次入房会启动延迟`GoToAndStop`，
  可能在测试落位之后再次改写玩家位置。
- 在首次测试落位后等待`0.5s`再次中止寻路并执行竞技场落位，覆盖原生延迟
  入房流程；仍不删除任何边界碰撞。
- 19:52 Release最终通过：插件和patcher均0 warnings / 0 errors，Harmony
  360；插件SHA-256
  `E4325910DD1AE13FD8034541F77F7578F46D8B3B907F57063869239B32BBAC97`；
  安装产物与`obj/Release`逐字节一致。
- 未启动游戏。等待策划复测玩家是否进入中央且仍受房间边界约束。

## 2026-11-22 20:45 - BOSS2.3状态列补充二周目/NG+/Easy

- 策划要求在3B69表中注明Juiced为二周目限定，并解释同列NG+与EASY的触发条件。
- 工作簿没有独立“状态”列；实际语义列为`H列 形态/变体`。本次将H6改为
  `状态/触发条件`，只修改目标状态单元格。
- Juiced 12项：注明基础游戏击败待终冠主后进入`Layer2/_P2`房才出现。
- NG+ 5项：注明为DLC New Game+专属强化Prefab，不与基础游戏Layer2混用。
- Easy证据：
  - B69-037 Gusion Easy由`Dungeon 2 Story Room Leader 4.prefab`的
    `Enemy Rounds`直接引用，30HP、`isBoss=0`。
  - B69-049 Baalzebub Easy资源存在、30HP、`isBoss=0`，但当前Bundle
    `m_AssetGUID`扫描未定位正常房或剧情房触发，表中如实标记。
- 修改前逐单元格比较：仅H列20个变化，其中1个表头、5个NG+、12个Juiced、
  2个Easy；非目标差异0。
- 4个工作表、4个原生表、`A1:Y64`和58张图片保留；公式错误0；顶部与
  Dungeon 3区段渲染通过。
- 修改后工作簿SHA-256
  `02E90A923A9392DA68C3427554B8B8027C99D2B4C36DDAB5E7E0B673FCE316F5`。
- 修改前备份
  `outputs/BOSS2.2/3B69_status-trigger.pre-edit-backup.xlsx`，SHA-256
  `0B208CE92864523A34E3A74367C91AB42C43BF1AEBED09E570986E455E32B2B2`。
- 未启动游戏；等待策划查看表格标签和Easy说明。

## 2026-11-22 21:21 - BOSS2.2附加测试BOSS房默认剑

- 策划要求进入测试BOSS房后直接获得1级默认剑。
- TDD先扩展现有`test-boss-lab-routes.ps1`成品检查，要求存在
  `GiveBossLabDefaultSword`；实施前按预期因方法不存在而失败。
- `BossLabController`在第二次竞技场落位完成后遍历活动玩家，对每个玩家的
  原生`PlayerWeapon`停止攻击/重击协程、设置`ForceWeapons=true`，并调用
  `SetWeapon(EquipmentType.Sword, 1)`；同步设置`currentWeaponLevel=1`。
- 行为只在普通测试BOSS房会话执行；主测试房、正式游戏和非测试场景不自动换武器。
- 首次成品检查对`ForceWeapons`按属性setter匹配，但实际为公共字段；改为验证
  `PlayerWeapon::ForceWeapons`字段及`SetWeapon`前两个常量`Sword(0), 1`后通过。
- 21:21 Release通过：插件和patcher均0 warnings / 0 errors，Harmony 360；
  插件SHA-256
  `90F4ED6B393DFCBF6F870F4D98CF85B1B52A76B1BDBD3F73474428603795305E`；
  patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`；
  安装产物与各自`obj/Release`逐字节一致。
- 未启动游戏。等待策划确认角色自动持剑、武器外观、普通攻击、重击和HUD。

## 2026-11-22 21:58 - BOSS3.0原生遭遇启动器第一切片

- 策划确认采用原生遭遇启动器，并要求Dungeon 1通用BOSS房全部停用。
- 新建`TASKS/BOSS3.0.md`，定义小接口：
  `BossNativeRouteCatalog.TryGet`、`Kind`、`Fidelity`、`SceneName`和
  `PendingReason`。
- 新增`BossNativeRouteCatalog`：58条路线；01–07为`Scene/NativeScene`，
  08–58为`Pending/Unresolved`并带原因。01–04转到`Dungeon Boss 1..4`，
  05–07保留Wolf/Yngya/Dungeon Boss 5原生场景。
- `LoadRouteRoutine`改为只查询原生路线目录。场景路线进入
  `LoadNativeSceneRoute`；pending路线只报告错误，不spawn、不加载Dungeon 1通用房。
- `LoadPrefabRoute`与`LoadNormalDungeonBossRoom`添加DEPRECATED注释，保留迁移
  参考但不在执行路径；BOSS2.1/2.2任务标记弃用。
- 新增`Tools/test-boss-native-routes.ps1`并接入`build.ps1`。TDD先因
  `BossNativeRouteCatalog`不存在而红；实现后首次检查未识别迭代器状态机，改为
  检查编译器生成的`<LoadRouteRoutine>d__*`与`<LoadNativeSceneRoute>d__*`后转绿。
- 21:58 Release通过：插件和patcher均0 warnings / 0 errors，Harmony 360；
  插件SHA-256
  `3F82793BF9EEEFE9AAB821A6BA554777A063C7661D3E1B70AE4F1D4BBD1E559C`；
  patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`；
  安装产物与各自`obj/Release`逐字节一致。
- 未启动游戏。下一步先由策划测01、05和任一pending编号，再实现首个普通
  MiniBoss原生房适配器。

## 2026-11-22 22:52 - BOSS3.0 boss 01正确莱蟋战场

- 用户授权助手自行启动和操作游戏，报告`boss 01`进入武器/法术准备房。
- 首次复现确认`Dungeon Boss 1`已加载，但当前房为
  `Entrance Room Dungeon 1`；场景内两个普通Team2被错误当作成功。
- 检查场景序列化数据确认：`DungeonLocation=Boss_1`，`(0,1)`目标被错误
  指向`Executioner Mini Boss Room.prefab`；场景生成并缓存了该实例。
- `BossNativeRoute`增加原生`Location`和可选`BossRoomPath`；01–07分别映射
  `Boss_1..4`、`Boss_Wolf`、`Boss_Yngya`、`Boss_5`。
- `LoadNativeSceneRoute`在加载前强制临时存档禁用，并进入正确的原生Boss房。
- 首次替换只改`OverrideRooms`时仍被已缓存实例覆盖；第二次改用原生
  `Addressables_wrapper.InstantiateAsync`替换目标`BiomeRoom`。
- 首次玩家落位被原生`PlacePlayer`后续协程覆盖；第三次等待
  `PlayerFarming.AnyPlayerGotoAndStopping()==false`后再进入仪式触发区。
- `boss 01`成功条件从任意Team2收紧为激活、有生命值的精确
  `EnemyWormBoss`。
- 原生对白阻止无人值守流程；`BBB_AUTO_TEST_BOSS`匹配当前序号时仅测试模式
  自动推进原生对白，保留原登场协程与变身流程。
- 新增`BBB_AUTO_TEST_BOSS`游戏内自动入口，避免系统级模拟输入偶发不进入
  Unity主菜单；脚本截图改用`PrintWindow`。
- 22:50–22:52实机结果：正确房间、两段原生对白、莱蟋变身、顶栏、
  `active=True/healths=1/living=1`，玩家在中央进入受击和恢复状态。
- 22:49 Release通过；插件SHA-256
  `8CDE533B7CECAC568B88F875E8D9205DB329B264FC01DDC9D6620CB1AE1C6DE4`。
- 证据存档：`.test-captures/boss3.0-boss01-native-r9-20261122-2252.*`及
  `boss3.0-agent-boss01-r9-boss-01-*.png`。等待策划确认，不写“验收通过”。

## 2026-11-23 01:03-01:13 - BOSS3.1–3.6测试02–07

- 用户重启电脑后手动启动游戏并进入测试房；助手因后台窗口不可见，按用户
  确认依次读取`boss 02..07`运行日志，没有改写正式场景或正式存档。
- 发现Steam注册表路径错误对话框会阻止测试脚本启动游戏；重启Steam后，
  用户手工启动游戏继续。
- 测试脚本新增窗口有效性检查、游戏进程提前退出检测和无效尺寸截图保护。
- `boss 07`最终修复顺序为原生祭坛交互后
  `DeathCatController.Play()`、等待1秒、`StartPhase2()`；
  `EnemyDeathCatBoss`激活并持续攻击玩家，最终战技术链路跑通。
- `boss 02`在30秒旧等待窗口内先结束诊断，但实际Heket随后生成并战斗。
  为避免人工对白被误判，将`SceneBossTimeout`改为90秒。
- 旧`BossRoute.Kind`仍可能显示Prefab元数据，因此日志改为
  `catalogKind`，并新增`native route resolved`记录真实
  `Scene/NativeScene`、房间坐标和路径。
- 02–07当前轮均确认精确原生场景、Boss房、Boss类型、存活生命和玩家战斗；
  02–04使用对应原生仪式，05使用Wolf重资产与入场交互，06使用Yngya原生
  `Intro`，07使用原生最终战祭坛和DeathCatController。
- 运行快照：
  `.test-captures/boss3.1-3.6-native-20261123-0113.runtime.log`，SHA-256
  `589255A75309287AFEE490392F90C9250E1A6E95EEC0CD40341B6C9F32E40321`；
  BepInEx SHA-256
  `ADFE66FC0EC464F525245253694A71B29470ADABBD2C500CA62E26E28B4B9681`。
- 01:13 Release通过：插件和patcher均0 warnings / 0 errors，Harmony目标361；
  插件SHA-256
  `5C59080FC59D354D3F7FCE982B8D89475BE4E46B616766E41EB1A34793625FAD`；
  patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
  安装产物与各自`obj/Release`逐字节一致。
- 最终诊断修正尚未在重启后的游戏进程复测；不写策划验收通过。

## 2026-11-23 01:23-01:27 - BOSS3.6 07阶段选择

- 策划提出用`boss 07 1`/`boss 07 2`区分最终战两个测试入口。
- 核对`DeathCatController`确认原生第一战由祭坛`RefuseCallback`进入：
  `RefuseToKneelRoutine`启用Guardian1组件并播放其入场。
- 原生后续链路：
  `EnemyGuardian1`死亡 → `EnemyGuardian2`；
  `EnemyGuardian2`死亡 → `DeathCatClone`；
  `DeathCatClone`死亡 → `DeathCatBigTransform` → `EnemyDeathCatBoss`。
- `StartPhase2()`没有原生调用者，是测试快捷入口；本次保留给
  `boss 07 2`，不再作为第一阶段路径。
- 控制台解析新增仅针对07的第三参数；非法阶段数字被拒绝。
- `boss 07 1`运行时日志确认：
  `deathCatPhase=1`、原生拒绝回调、`EnemyGuardian1 active=True/healths=1`，
  玩家可移动并受击。
- 01:25 Release通过：插件与patcher均0 warnings / 0 errors，Harmony目标361；
  插件SHA-256
  `5698D4870A7B968C1C76D06DDB96BFDE0CED748C2F7C6D96BB67A965A3514026`。
- 第一阶段快照SHA-256
  `D85125EF00918E451B0D6350721C7EE7A0F9634CEB4F3E638B37F37044331FCB`；
  BepInEx快照SHA-256
  `3EDC61FFCDE8C8DE12CCD7293AC843936BD64E262A118B16F297DF0ED3B9312D`。

## 2026-11-23 01:31 - BOSS3.0–3.6策划验收与上下文压缩

- 策划明确回复“验收3.0~3.6”。
- `BOSS3.0`及`BOSS3.1..3.6`全部改为验收通过并关闭。
- 验收覆盖`boss 01..06`和`boss 07 1`；`boss 07 2`作为巨型最终形态
  快捷入口保留。
- 本轮不把退出、死亡、奖励、`restart`或08–58原生适配器误写为已完成，
  这些继续作为后续任务。
- 按项目规则建立新的压缩快照，保存验收时的完整任务、验证、工作日志与
  BOSS交接文档；当前`HANDOFF.md`改为面向下一会话的精简状态。

## 2026-11-23 12:17-12:20 - BOSS3.7剔除未使用Boss并重建56条编号

- 策划指出3B69第26项NonSpawner与第49项Baalzebub Easy未实际使用，要求
  从图鉴、命令和实际路线中剔除，并从后往前补全编号。
- 从I2本地化原文复核名称：`Dungeon1/MiniBoss1`为Amdusias，且
  `Mama Chaser Worm`的`FirstMiniBossIntro.DisplayName`直接引用该键；
  `Dungeon1/MiniBoss3`为Barbatos，Prefab描述为Burrowing Worm。
  原表27/28与31/32确实写反，Juiced变体也同步纠正。
- 记录原26/27/28/31/32/49的身份链：Addressable Key、Prefab根对象、
  MonoScript PathID、精确类与`Assembly-CSharp`。
- 主表删除两行并上移后续记录；表范围由`A6:Y64`收缩为`A6:Y62`，
  图片从58重建为56，编号和命令连续覆盖`01..56`。
- 原27/28重排为26/27巴巴妥司；原31/32重排为30/31安度西亚。
  其余后续条目依次前移；原B69-049之后补到B69-056。
- `资源审计`保留两个排除记录并改标“排除”，汇总改为收录56、排除10。
  `数据说明`同步小Boss 49项与实际使用口径。
- `BossLabController`删除NonSpawner与Easy路线，更新56条路由；
  `BossNativeRouteCatalog`改为56条；控制台帮助、范围校验、
  自动启动上限和未知命令提示统一为`boss 01..56`。
- `test-boss-native-routes.ps1`与`test-boss-lab-routes.ps1`改为56条；
  后者新增Barbatos/Amdusias指定Key及剔除Key不可路由检查。
- 12:17 Release通过：插件与patcher均0 warnings / 0 errors，Harmony 361；
  原生路线检查通过56条、01–07场景、08–56 pending。
- 插件SHA-256
  `65D3857EB145C2F1CD691034A9311B41935C70B6A00854017EEE288AF79E5642`；
  安装产物与`obj/Release`一致。patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 工作簿回读与聚焦渲染通过，SHA-256
  `FD356C4777ED2A2E9D39965E782C075BE5511F3F679EB74E7766C997CAF3C506`；
  修改前备份SHA-256
  `02E90A923A9392DA68C3427554B8B8027C99D2B4C36DDAB5E7E0B673FCE316F5`。
- 与备份逐单元格比较通过；删除行和指定编号/命令/名称/说明之外，
  非目标任务差异0。
- 未启动游戏；等待策划检查工作簿与测试房新命令范围。

## 2026-11-23 12:30-13:00 - BOSS3.8 08–56实机刷新审计

- 策划明确授权助手启动和控制游戏，测试`boss 08..56`。
- 启动阶段三次失败分别定位为：直接启动Steamworks未初始化、Steam窗口
  无标题、系统键鼠输入无法稳定送达Unity；均未产生Boss测试结论。
- 新增由`ModDev/.test-captures/boss3.8-auto-sweep.txt`一次性触发的
  测试检查缝。游戏进入测试房后，仍调用正式
  `TestRoomSpawnConsole.ExecuteCommand`逐条执行命令。
- 真实游戏共执行49条命令：
  - 49条提交并接受；
  - 49条返回显式`native route pending`；
  - 0个Boss刷新、0个原生Boss解析、0个场景或普通房切换；
  - `boss 57`、`boss 58`均被拒绝。
- 逐项证据：
  `.test-captures/boss3.8-refresh-20261123-1255.summary.csv`，
  SHA-256
  `0EBC4A6A5771F491376596FA5B8A99140BC5CD026F5DC2E22766C51D0273A42C`。
- 完整日志：
  `.test-captures/boss3.8-refresh-20261123-1255.bepinex.log`
  SHA-256
  `2237839B4BB463DD5CB71D976A773A3A73B58FA1EE24A402FB4FDBAD8E86B9E0`；
  `.test-captures/boss3.8-refresh-20261123-1255.runtime.log`
  SHA-256
  `0C7DA7D7C7302A9BA6AC10111A82F580F5B54E2E0EABE4832B148D396639963D`。
- 截图：
  `.test-captures/boss3.8-refresh-sweep-complete.png`
  SHA-256
  `46F893807A04C3427374DB58A7015B81C8083736B0B039EAD79650B7FEFCA45D`。
- 12:57 Release通过：插件和patcher均0 warnings / 0 errors，Harmony目标361；
  插件SHA-256
  `25E9A281B50822C7FD21FB94AFC6B318257CABE4EAEED2F4C2034A8E5D28277F`。
- 结论：命令和pending门控正常；08–56在原生适配器实现前不会刷新任何Boss。

## 2026-11-24 00:15-00:35 - 完成BOSS3.9 08–49刷新

- 资源审计发现7个条目在全部3421个Addressable bundle中Key和Prefab路径
  均0引用，源码也没有精确类或`Enemy`枚举触发入口：
  King of Lambs NG+、King Jailer NG+、Dorry、Dorry NG+、
  Brogy、Brogy NG+、Thoas NG+。
- 按BOSS3.7既有规则从工作簿和命令剔除，连续重排为49项、
  `boss 01..49`；保留49张图片并更新资源审计与数据说明。
- 自动测试入口改为主菜单`StartInput`直接启动，并修复启动后窗口句柄切换
  导致键盘输入无法送达的问题。
- LeaderRoom现在先生成当前DLC地图、加入最终Boss节点，再调用原生
  `BiomeGenerator.Regenerate`；Executioner路线成功。
- Zepar Variant通过原生Heket `SpawnMiniBosses`召唤，仅接受精确
  `EnemyHopperMortarMiniboss`。
- 全量实机首轮只发现新编号`boss 16`类名错误；根`Boss Rot 2`的Prefab
  字段唯一匹配`EnemyHole`，修正后单独通过并重跑全量。
- 最终真实游戏结果：42/42刷新成功、0 pending、0 incomplete。
- 证据前缀`boss3.9-refresh-20261124-002408`；runtime SHA-256
  `D305454EED700635EDF86213CEE36553A704063A7D3DF28BD94405BA55BE3DF7`，
  BepInEx SHA-256
  `FF55C358FD7E495C8C4208CEA4ED5F6BD1689B345F2BAC54062494B15E36E58D`，
  after截图SHA-256
  `22FC462F442988CD758367073E6A34A8612739B4B61836C0740CEBE92B7346C6`。
- 工作簿SHA-256
  `D4041D5C5243D77A2C843F92342AEE8D3C45E8DBC3CC094A39E286ADE22DD825`；
  Release插件SHA-256
  `CA59A0D8D56E2F76F95C3245B6FDBCC87461A8740143704213CAEC83B50FFA53`。
- 当前是助手技术验证，不是策划验收；生命周期与手柄回归仍待完成。

## 2026-11-24 21:08 - BOSS3.9上下文压缩

- `BOSS3.9`代码、49项图鉴、构建和08–49全量刷新审计已完成，没有待补路线。
- 交接状态设为“技术验证完成，待策划验收”，不把助手测试写成正式验收。
- 最近构建仍为00:35 Release；最近真实游戏刷新为00:31的42/42全量通过。
- 剔除前56项原表备份已复制到策划桌面：
  `C:\Users\lenovo\Desktop\3B69_BOSS原表.xlsx`，与工作区备份哈希一致。
- 后续只从策划对工作簿、生命周期或手柄的实际反馈建立新任务；不重复
  已通过的刷新映射，也不清理用户未提交改动。

## 2026-11-24 21:15-21:24 - 完成Tarot1.0全塔罗牌牌面导出

- 从当前`Assembly-CSharp.dll`重新解析104项`TarotCards.Card`与85项
  `DataManager.AllTrinkets`，确认正式塔罗范围。
- 以`TarotCards.Skin -> WeaponCard Card Front`映射从当前
  `resources.assets`内嵌纹理恢复85张原始牌面。
- 输出目录为`ModDev/Tarot/`，全部为以简体中文译名命名的RGBA PNG。
- 逐图回读通过：85个唯一文件名、85张透明图、无额外文件；尺寸等于原始图集
  矩形，PNG使用`78 01` zlib头和全stored Deflate块，没有压缩图像数据。
- 生成逐牌映射清单、回读校验报告和85图总览：
  - `ModDev/outputs/Tarot1.0/Tarot1.0.manifest.json`
  - `ModDev/outputs/Tarot1.0/Tarot1.0.verify.json`
  - `ModDev/outputs/Tarot1.0/Tarot1.0.contact-sheet.png`
- 新增可复现工具`ModDev/Tools/export-tarot-art.py`；`py_compile`通过。
- 技术验证完成，等待策划查看命名与牌面；未启动游戏，不读取或写入存档。
