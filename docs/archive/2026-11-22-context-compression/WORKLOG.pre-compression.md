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
