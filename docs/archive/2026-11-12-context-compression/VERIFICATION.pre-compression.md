# 3BMod 验证记录

最后更新：2026-11-12 19:32（Asia/Shanghai）

本文件保留当前构建和近期验收索引；完整旧证据见
`docs/archive/2026-11-11-context-compression/VERIFICATION.pre-compression.md`。

## 状态定义

- **已通过**：有策划实机验收或指定等效证据。
- **部分通过**：只覆盖部分场景或存在已知子问题。
- **未验证**：现有证据不能确认。

## 当前构建

- 开发基线：`3B62.0` + `3B63.0`诊断 + `3B64.0` + `3B65.0` +
  `3B66.1` + `3B66.2` + `3B67.0` + `3B68.0`。
- 最后Release：2026-11-12 00:06。
- 插件与patcher：`0 warnings / 0 errors`。
- Harmony预检：225项显式目标通过。
- 安装插件SHA-256：
  `56FE2F9997231317255F42C64C1F67A30E8EB22C3429A5824D2E9B912ECF6FFE`
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`
- 安装插件/patcher分别与`obj/Release`逐字节一致。

## 近期验收

- `3B68.0`已通过：10前摇0.5s、炸弹组冷却2.5s、每组5颗、间隔0.3s、
  投掷动画0.4s。
- `3B67.0`已通过：69落地`0.01x`反比例恢复、`0.3s`结束和重叠重算。
- `3B66.2`已通过：64弹数16、GravSpeed-9.6、MoveSpeed6、Arc30°，距离不变。
- `3B66.1`已通过：63距离8-16、等待1s、尖刺碰撞0.8-2.8s；
  65在玩家当前位置出土、等待1.5s。
- `3B65.0`已通过：正式地牢调试菜单、100%暴击和spawn控制台可用。
- `3BAI1.0`已通过：测试房AI山羊生成、关闭和两格跟随。
- `3B62.0`已通过：70五点/速度9；71双倍圈弹/15°；玩家命中不中断本轮。
- `3B60.2/3B60.3`已通过：100体节生命、毒区、尖刺命中退出和5秒逐节再生。

## 3B70.2 全圣物图鉴与推荐强化方案

**已完成，待策划确认**

- 以`EquipmentManager.RelicData`实际加载的72个`RelicData`资产为主图鉴；
  `RelicType`共85个值，其中`None`是占位，另12个非空枚举没有资产。
- 分类：普通38、祝福6、诅咒5、腐化8、合作5、DLC火焰/冰霜10。
- 每项记录获取/解锁、详细效果、充能阈值、一次性规则、伤害类型、
  触发范围、代码证据、推荐强化、影响、风险和真实图标。
- 从Addressables bundle中的`_Atlas_Relics`导出并嵌入72张真实图标；
  主表范围`A6:Q78`。
- 推荐方案含6项P0、14项P1和2项P2规则，共21条待确认提案。
- P0口径差异：召魔师之指（受诅咒）实际2-3只强力恶魔；拉普拉斯之骰普通版
  基础治疗只有半颗红心；化兽装置实际选择高生命目标；塔恰克之关节持续6秒；
  赫凯特之喉净化后文字13秒但代码10秒；殒落同胞毛皮实际为每名冻死教徒+4。
- Artifact Tool原生回读：4个工作表、4个筛选表、72项唯一圣物、72张图片、
  85行唯一枚举审计；顶部统计与分类一致，公式错误0项。
- 原生XLSX表范围：主表`A6:Q78`、推荐方案`A5:H26`、
  资源审计`A5:L90`、数据说明`A5:C34`；媒体文件72个。
- 完成主表顶部/P0详情/中段/DLC底部、推荐方案、资源审计顶部/底部和
  数据说明渲染检查。
- 交付哈希：
  `88C869C30A60E1BE78A2EC240BC51C864CF6AC5B649860B2D1DEFEAB40A7FC94`。
- 正式副本：
  `ModDev/3B70.2_全圣物图鉴_全量强化方案.xlsx`。
- 本任务未修改程序集、未启动游戏、未读写正式存档；推荐强化未实现，
  不代表已验收。

## 3B70.1 全塔罗牌图鉴与推荐强化方案

**已完成，待策划确认（已追加塔罗牌图片列）**

- 以`TarotCards.Card`的104项定义为基础，确认85项进入
  `DataManager.AllTrinkets`正式图鉴/抽取体系，19项为武器/咒术展示、
  冬季定义或遗留枚举。
- 分类结果：普通51、腐化10、合作5、DLC-羊蹄山13、
  DLC-腐化变异6、武器卡6、咒术卡7、遗留定义6。
- 核对最高等级、抽取权重、中文基础/+1/+2描述、触发范围、
  Spine Skin和关键触发代码；主表104项`A:R`，除图片列外关键列无空值。
- 从`resources.assets`的WeaponCard骨架与图集导出90张真实卡面并嵌入B列；
  14项无直接卡面映射，按要求保持空白。剩余表格列自动右移，主表范围
  `A6:R110`，其他工作表不因图片列改变。
- 发现并记录6项P0卡面/实现差异：下界之礼、神圣咒术、
  诱惑的命运、虚假之眼、反叛者获胜、无尽长夜。
- Artifact Tool原生导入回读：4个工作表、4个筛选表、104项唯一枚举，
  正式图鉴85项，90个图片绘图对象，14项空白图片条目，公式错误0项。
- 推荐方案与资源审计的值、公式均与图片列追加前一致；数据说明仅更新
  卡面来源、90/14数量和列名说明4个单元格。
- 主表顶部/无图条目/腐化段/DLC底部及数据说明更新区域均完成渲染检查。
- 交付哈希：
  `6F0F2F290BAFE9165434772CF2F1A0007080A877DE2646E82895E8F8AE18B3E7`。
- 正式副本：
  `ModDev/3B70.1_全塔罗牌图鉴_全量强化方案.xlsx`。
- 14项无可用WeaponCard卡面的定义：Dagger、Axe、Blunderbuss、Hammer、
  Fireball、Tripleshot、EnemyBlast、ProjectileAOE、Vortex、MegaSlash、
  Gauntlet、ImmuneToProjectiles、GoopDamage、DoubleCoins；均未制作占位图。
- 本任务未修改程序集、未启动游戏、未读写正式存档；推荐强化未实现，
  不代表已验收。

## 3B70.0 毛纺图鉴与推荐强化方案

**已完成，待策划确认**

- 当前`Player Upgrades Menu`正式白名单31项：15项玩法/能力、15项纯外观、
  1项山羊角色形态；10/13/677/680单列为休眠/遗留定义。
- 已核对金毛纺增伤、舍近求远、病缠黑心、命运、脆弱坚毅、咒术圣战、
  狂战士、热诚之恩、跛行之踵、拉陶披风、牛仔、殷亚和死亡之神的静态逻辑。
- 舍近求远文案称咒术2x，但`GetCursesDamageMultiplier()`对2号返回1.0，
  已作为P0口径冲突记录，不宣称现状已2x。
- 死亡之神当前唯一可确认的1000号分支在
  `Interaction_ConsumeFollower.SetHearts`：`BlackHeart+=4`，即2颗可见黑心；
  其它复活入口尚未逐一验证。
- 31个菜单图标全部读取成功。山羊1003的CAB位于
  `18ea63788e02ba13c11efede084882b9.bundle`，没有使用替代外观。
- `Ghost Familiar`精确Prefab为Wander+Decoy、`hardMaxSpeed=2`、
  `lifetime=-1`、Health 99999。
- Artifact Tool原生导入回读：4个工作表、4个筛选表、31张图片；
  汇总31项（玩法15、外观15、角色形态1），公式错误0项。
- 主表顶部/底部、推荐方案、资源审计顶部/底部和数据说明均完成渲染检查。
- 交付哈希：
  `594BED256F414F4777F2D642A13A9FD9AB8AE5CDCDF35B63C497CC72538392FB`。
- 正式副本：
  `ModDev/3B70_全毛纺图鉴_全量强化方案.xlsx`。
- 本任务未修改程序集、未启动游戏、未读写正式存档；推荐强化未实现，
  不代表已验收。

## 3B69.0 图鉴与推荐强化方案

**已完成，待策划确认**

- 正式图鉴58项：7个大Boss、51个小Boss；资源审计合计66项
  （64个文件名候选+Executioner与Death Cat两个房间/场景内嵌Boss）。
- 排除8个非战斗/辅助对象：4个轨迹、冬狼登场笼、腐化洞口、
  冬雷球体与旋转器。
- 主表记录中文名、英文名、区域、类型、行为类、基础生命、基础伤害、
  移动/站位、完整攻击方式、节奏/参数、阶段、特殊机制、强化建议、
  预期影响、风险、Prefab、Addressable Key和Bundle。
- 数据基于当前安装`Assembly-CSharp.dll`
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`
  与`catalog.json`
  `DE05001300F23EBA5735CC76453D447F6D94BB0CCE9BD760810335661BC8C475`。
- 从33套Spine 3.8.99数据渲染58张可用缩略图；Doogler使用同角色普通
  小怪渲染，待终冠主使用官方成就图作风格化兜底，均在说明页注明。
- Artifact Tool原生导入回读：4个工作表、4个筛选表、58张图片；
  58个关键业务单元格组无空值，58个Addressable Key唯一。
- 公式错误扫描0项；主表顶部/底部、推荐方案、资源审计和数据说明均完成
  渲染检查。
- 交付哈希：
  `B5834DE6DC5EE9254B6016D15186CBE757C32C1C3A2EFA9AE9CD8AD3F4438CC4`。
- 本任务未修改程序集、未启动游戏、未操作正式存档；推荐强化方案是提案，
  不代表已实现或用策划实机验收。

## 3B67.0静态与构建证据

- 序号69 -> Key`86588f5aa223b4663ae443ca97af1d17` ->
  `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Patrol Worm.prefab`。
- 根GameObject`6486557270211002500`；根脚本组件
  `8225966530168629835`；MonoScript`-4290209327937486783` ->
  `m_ClassName=EnemyPatroller, m_AssemblyName=Assembly-CSharp,
  m_Namespace=''`。
- 原生`EnemyPatroller.DiveMoveRoutine`在落地时设置`land`动画并调用
  `ShakeCameraForDuration(0.4f, 0.5f, 0.3f, true)`；生成协程为
  `EnemyPatroller+<DiveMoveRoutine>d__53`，其`<>4__this`指向精确实例。
- 成品补丁为`<DiveMoveRoutine>d__53.MoveNext`后缀和
  `PlayerController.Update`后缀；只接受名称
  `Enemy Forest Patrol Worm`的实例，并检测`land`边沿。
- `PlayerController.Update`仅在`Moving`状态把本帧`vx/vy`和玩家移动动画
  时间倍率按反比例曲线缩放，避免原生目标速度多帧平滑吃掉短debuff。
- 曲线为`p=elapsed/0.3`、`k=5`、`raw=1/(1+kp)`、端点归一化后
  `multiplier=1-0.99*(raw-1/6)/(5/6)`；采样为
  `0s=0.01x`、`0.03s≈0.41x`、`0.06s≈0.60x`、`0.15s≈0.86x`、
  `0.30s=1.00x`。
- 重叠落地从最新落地重新开始曲线，不乘算叠加。离战和关闭调用清理。
- 2026-11-11 23:22 Release构建插件与patcher均`0 warnings / 0 errors`；
  安装插件与`obj/Release`逐字节一致，长度`611840`。
- 插件SHA-256：
  `4D6F6A9A87F60F347B351385930B8EF691992E192C87F5857C9CF43AA3C1EB3C`。
- 2026-11-11策划确认验收。

## 3B68.0身份、静态与构建证据

- 序号10 -> Key`ebadba0ec637b44e0b25310eda9ee183` ->
  `Assets/Prefabs/Enemies/All/Enemy Forest Scout.prefab`，bundle
  `758080a3e6090e4ce9c0f490781df6b5.bundle`。
- 根GameObject`-8413744274568517040`；根脚本组件
  `-1375904628556667254`；MonoScript`9116436605732268421` ->
  `m_ClassName=EnemyScuttleScout, m_AssemblyName=Assembly-CSharp,
  m_Namespace=''`。
- Prefab原生值：`SignPostCloseCombatDelay=1.0`、`MortarDelay=5.0`、
  `MortarShotsToFire=1`、`timeBetweenShots=1.0`、`bombDuration=1.0`。
- 成品按精确Prefab名称实例设置`0.5 / 2.5 / 5 / 0.3`；补丁
  `EnemyScuttleSwiper.OnEnable/OnDisable`过滤精确`EnemyScuttleScout`，
  并记录`CloseCombatAttack`和`DoThrowMortar`入口。
- `DoThrowMortar`生成协程为`EnemyScuttleScout+<DoThrowMortar>d__29`；成品
  补丁其`MoveNext`，通过`<>4__this`过滤精确10，并把`<Duration>`局部从
  `1.0s`改为`0.4s`。
- 原生`DoThrowMortar`按新弹数循环、每颗仍调用原生`MortarBomb.Play`，
  整组完成后使用新`MortarDelay=2.5s`。
- 2026-11-11 23:53 Release构建插件与patcher均`0 warnings / 0 errors`；
  安装插件与`obj/Release`逐字节一致，长度`619008`。
- 插件SHA-256：
  `56FE2F9997231317255F42C64C1F67A30E8EB22C3429A5824D2E9B912ECF6FFE`。
- 策划一度反馈视觉每组约6颗；后续复测确认无问题并验收。

### 3B68.0六颗问题结论

- 现有`3b68.0-runtime.log`的volley入口均记录`shots=5`；相邻volley起点约
  `5.97s`，与5颗、动画0.4s、间隔0.3s、组冷却2.5s的约6秒周期一致。
- `MortarBomb.Play`逐颗诊断记录15个volley；14个完整组全部
  `playIndex=1..5`，没有第6次Play；第6个volley因敌人禁用只投1颗。
- 结论：主循环严格生成5颗，第6个视觉对象是手持/残留投掷动画造成的计数
  误差，不是额外炸弹。
- 临时`[DEBUG-3B68-SPAWN]`已移除；最终清理构建0警告0错误，225项显式
  Harmony目标通过，插件哈希恢复为
  `56FE2F9997231317255F42C64C1F67A30E8EB22C3429A5824D2E9B912ECF6FFE`。
- 2026-11-12策划复测确认无问题并验收3B68.0。

## 关键身份链

- 63：Key`4d3dd14b9706744a598560d205293075`，Prefab
  `Enemy Forest Burrowing Spiker Worm`，根MonoScript
  `EnemyWormTurret / Assembly-CSharp`。
- 64：Key`8c7b00f74009f4214b15fef408c9dcd8`，Prefab
  `Enemy Forest Burrowing Worm`，根PathID`-6362593670144427771`，
  MonoScript`EnemyWormTurret / Assembly-CSharp`。
- 65：Key`1e0c7395c2afd204896e220c1de4b2fa`，Prefab
  `Enemy Forest Burrowing Worm Chaser`，MonoScript同上。
- 63/65共用`Enemy Forest Burrowing Spiker Worm Trail`；64使用原生
  `GrenadeBullet`射击流程。

## 当前风险

- `3B64.0`尚未实机：游戏原生难度即时变，3BMod功能快照延迟到重载存档。
- `3B63.0`已终止、未验收：测试房土堆/尖刺可见性仍未解决。
- 63长尖刺伤害受玩家约1秒无敌限制；持续站在同一段中不会连续扣血。
- 65每帧更新目标端点，远端由SmoothStep和终点赋值产生加速/修正观感。
- 正式调试菜单和测试房是开发功能，发布前必须屏蔽。
- `EnableRuntimeTraces=true`会产生大量日志；发布前关闭并清理。
- `EnablePausedEnemyPrototypes=true`当前启用3B48/49/60原型门控，发布前处理。
- 100主根血条仍为12；尾节再生和毒区负载留待总回归。
- 手柄导航、提示、焦点和物理设备回归未完成。

## 测试准备

- `EnableTestRoom=true`
- `EnableRuntimeTraces=true`
- `EnablePausedEnemyPrototypes=true`
- `EnableVerboseRuntimeLogs=false`
- 玩法测试由策划执行；助手不自行进入测试房或操作正式存档。
