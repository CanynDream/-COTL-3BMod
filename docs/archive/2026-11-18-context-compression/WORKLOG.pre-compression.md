# 3BMod 开发工作日志

最后更新：2026-11-18 00:57（Asia/Shanghai）

本文件只保留最新阶段摘要。压缩前完整历史：
`docs/archive/2026-11-17-context-compression-2/WORKLOG.pre-compression.md`。
需要实现细节时按任务号、类名或日志名检索，不整篇加载。

## 2026-11-18 00:57 - 验收3B89系列

- 最新`3b89.0-runtime.log`共198行，SHA-256
  `0ECE0DA4D38759792C5A830133AAE71769B01F233605F46652F3804DF84500CC`。
- 同一61无重生间隔为`4.211/4.852s`，2个重生中为`3.027/3.780s`；
  均值`4.532→3.404s`，墙钟间隔下降约`24.9%`。
- 日志确认每次攻击的重生数量和倍率状态正确；实际墙钟还包含攻击动作、移动和
  原生随机延迟，因此不直接等于纯倒计时倍率。
- 血池复活与全灭路径均记录`nativeFade=True`，验证已进入原生淡出。
- 策划明确“生效则关闭”条件成立；`3B89.0`、`3B89.1`验收关闭。

## 2026-11-18 00:52 - 审查61攻击间隔日志

- 当前`3b89.0-runtime.log`共110行，SHA-256
  `4EA600A42856D7DF92C1621C1CD9FDA5F489BE322DC093D13ED6C139F18C3C72`。
- 攻击记录中只有1条`count=2`的`sincePrevious=3.241s`、1条`count=1`的
  `8.249s`和1条`3.453s`，且不是同一61的前后对照。
- 最新血池淡出测试段没有新的`attack started`记录，也没有`count=0`基线。
- 结论：倍率和攻击日志已进入运行时，但现有样本不足以证明实际墙钟间隔按25%
  缩短；3B89.0/3B89.1保持待实机，不关闭。

## 2026-11-18 00:46 - 修复61重生血池瞬间消失

- 策划反馈血池无消失动画。最新`3b89.0-runtime.log`共75行，确认每只重生61
  均成功生成独立1.5倍持久血池，问题发生在移除阶段。
- 旧清理直接`Recycle()`，绕过`TrapPoison.DespawnPoison`的原生
  `despawnDuration`缩放淡出。
- 新清理先禁用碰撞并调用原生`DespawnPoison`，再由血池组件等待
  `despawnDuration`后对象池回收；复活、全灭、禁用和关闭路径统一走淡出。
- 2026-11-18 00:46 Release构建成功、00:48确定性重建，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标317项。
- 安装插件SHA-256
  `547674AB15BF2C65B0A0CBAB78593F5DC7B2BAF61DB2F08D0E43F205ADE3879B`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与`obj/Release`逐字节一致；等待策划复测，本轮没有启动游戏。

## 2026-11-18 00:37 - 3B89.1攻击实测日志与重生大血池

- 首轮体感无法辨认61间隔变化；将重生区间从短暂的
  `MyState==Resurrecting`修正为非永久`OnDie`到该61 `Health.HP>0`复活。
- 每次`FightPlayer`记录`time`、`sincePrevious`、重生中数量、有效间隔倍率、
  `AttackDelay`和`MaxAttackDelay`，可直接从日志计算攻击间隔。
- 每只死亡进入重生的61在死亡位置生成一滩1.5倍`TrapPoison + Goop Blood`
  大血池，寿命设为持久，不使用普通血池4秒寿命。
- 该61复活时仅移除自己的血池；全部61永久死亡时通过
  `TryKillAllWoodmen`后置移除全部血池。
- 2026-11-18 00:37 Release构建成功、00:40确定性重建，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标317项。
- 安装插件SHA-256
  `6A5CC448F14E406621375628309C994BED76E469288B9300C067A4E0F3181FC0`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与`obj/Release`逐字节一致；等待策划实机，本轮没有启动游戏。

## 2026-11-18 00:25 - 构建3B89.0序号61重生攻击压力

- 完成序号61身份链：Key`177e9c3993fd77a40ad92e3d9bd1fe73` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Woodman.prefab` -> MonoScript
  `5397164334856654184` -> `EnemyWoodman / Assembly-CSharp`。
- 确认重生状态为`MyState==Resurrecting (2)`，攻击节奏由私有
  `AttackDelay`和`MaxAttackDelay`逐帧递减。
- Prefab原生攻击随机范围为`0.5-2s`和`4-6s`，重生等待Easy10秒、Harder7.5秒；
  本任务只改变实际倒计时速度。
- 每有1个其他普通61处于重生，普通61攻击间隔降为原生75%；2/3个为50%/25%，
  4个及以上按0间隔处理。62 Woodman Big不参与。
- 2026-11-18 00:25 Release构建成功、00:27确定性重建，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标313项。
- 安装插件SHA-256
  `C5817A876C2B7DA8D540F62DED990EFACB80C75C453BA679F6CCBC8D360F259D`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与`obj/Release`逐字节一致；等待策划实机，本轮没有启动游戏。

## 2026-11-18 00:05 - 验收3B87并构建3B88.0

- 策划明确验收3B87系列；3B87.0、3B87.1、3B87.2全部关闭。
- 完成序号30身份链：Key`6b0d5a0b7d250b04994957f78e561912` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Dog Mage.prefab` -> MonoScript
  `1030942073794865232` -> `EnemyDogMage / Assembly-CSharp`。
- Prefab原生值确认`numAvalanchesLine=7`、`numAvalanchesCircle=3`、
  `LineChasesPlayer=true`；`LineLightningAttack`迭代器逐个生成
  `LightningStrikeAttack`并重算玩家方向。
- 3B88.0精确把30直线跟踪闪电字段设为10，圆形字段保持3；OnDisable、离战和
  插件关闭恢复原始值，多只30的批量名称后缀可识别。
- 2026-11-18 00:05 Release构建成功、00:07确定性重建，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标312项。
- 安装插件SHA-256
  `C723A3957D5049297B8512556522230EFB683F8683F58C80BF763B350319266A`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与`obj/Release`逐字节一致；等待策划实机，本轮没有启动游戏。

## 2026-11-17 23:42 - 修复批量39只有第一个获得强化

- 策划反馈同场多个39中只有第一个有强化。日志显示`23:39`批量生成的10个39
  全部执行`OnEnable`并创建强化驱动，因此不是插件或Harmony漏装载。
- 测试房批量命名格式为`#39 Enemy Lava Ignitor (n/N)`。强化驱动在重命名前
  已挂到全部实例，但后续精确名称校验未移除` (n/N)`，只有先前单独生成的
  单实例能通过并进入`PounceOnTarget`强化。
- 名称归一化新增纯数字`(实例/总数)`后缀剥离，同时保留前缀、Clone处理和
  精确目标类要求；`target component enabled`与`pounce prepared`日志增加名称。
- 样本检查确认`(1/10)`、`(10/10)`、`[39]`与`(Clone)`组合均归一为
  `Enemy Lava Ignitor`。
- 2026-11-17 23:42 Release构建成功、23:43确定性重建，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标309项。
- 安装插件SHA-256
  `B25F673C3048B763D2D0C48DCC23003E1D9299B727B1FB4A7FF8B125592EE70C`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与`obj/Release`逐字节一致；等待策划复测，本轮没有启动游戏。

## 2026-11-17 23:34 - 修复3B87.2平滑轨迹被原生Tween拉向圆心

- 策划反馈39环绕约1/4圈后沿半径笔直飞向当前圆心。
- 日志`23:32`复现：39先到达半径约5，随后位置相对玩家的距离持续下降并接近
  圆心；问题不是角度换算。
- 根因是平滑逻辑从原生Tween当帧修改后的39位置继续计算，原生Tween持续向
  自己的飞行终点下拉；最大0.2单位/帧的环绕修正无法抵消。
- 修复为在`PounceOnTarget` Prefix记录真实起飞位置，维护独立
  `smoothedOrbitPosition`；LateUpdate在独立状态上平滑追击并完整覆盖原生
  Tween结果。
- 飞行射击日志新增`playerDistance`，可直接检查半径是否持续塌缩。
- 2026-11-17 23:34 Release构建成功、23:35确定性重建，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标309项。
- 安装插件SHA-256
  `90CA7B21FCCD01385E8D7DBA9AA5A8CE08E9ED0640248ED149DA9F92F69B0D28`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与`obj/Release`逐字节一致；等待策划复测，本轮没有启动游戏。

## 2026-11-17 23:28 - 3B87.2平滑入场并提高射击频率

- 策划最终要求39开始环绕时不得瞬移，需要平滑进入；保留玩家实时圆心和
  半径5.0，不恢复固定圆心。
- LateUpdate改为`Vector3.MoveTowards`、最大追加速度12追向当前玩家对应的
  环绕点，第一帧移动受帧间隔限速，不再直接写圆上坐标。
- 飞行射击间隔由`0.2s`改为`0.1s`；按下一次计划时间累加，避免每次从当前帧
  重新计时造成长期漂移。弹速继续为2.5，地面仍为1秒/速度3。
- 23:26测试段作为修改前基线：2次半径5.0飞行、30发飞行弹，30/30发均为
  `spawnDelta=0.0000`。当前完整日志214行，SHA-256
  `C72C7EEABD6A65268679483C1D1EC038ECFB12F36DED9D25B9E7A11C4FC2DFA0`。
- 2026-11-17 23:28 Release构建成功、23:30确定性重建，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标309项。
- 安装插件SHA-256
  `943F85E659021C3AA2260FA27C4542936F01460F12D4573CA3CFA41F61AB940B`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与`obj/Release`逐字节一致；等待策划复测，本轮没有启动游戏。

## 2026-11-17 23:21 - 回退3B87.2环绕入场并保留弹体修复

- 策划更正上一轮问题1：目标行为是39开始环绕时直接瞬移到环绕点，不再要求
  固定圆心、平滑入场或在环绕点附近徘徊。
- 回退23:10的`CaptureOrbitCenter`、固定`orbitCenter`和
  `Vector3.MoveTowards`；恢复玩家实时圆心和每帧直接写入半径5环绕点。
- 保留弹体出生位置修复：移动后射击、对象池激活前写入39当前世界坐标。
- 23:18修复版测试段包含3次半径5.0飞行、43发飞行弹；43/43发均为
  `spawnDelta=0.0000`。当前完整日志168行，SHA-256
  `7B63B93599B37E24F945183655B71376685F0C02321F076F1E3F2402151AD775`。
- 2026-11-17 23:20 Release构建成功、23:21确定性重建，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标309项。
- 安装插件SHA-256
  `830A5743ECB444FD696BF8EE6CE6A0389F61CE6798892526DFE9D0E0BFB04354`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与`obj/Release`逐字节一致；等待策划复测，本轮没有启动游戏。

## 2026-11-17 23:10 - 修复3B87.2起飞瞬移与弹体出生位置

- 首轮`3b87.2-runtime.log`共105行，半径均为5.00、射击间隔约0.2秒；SHA-256
  `5B55896EE5234907E3FBDED1DD5D15E762609388CB21C8C0F9B6B68624BF94C0`。
- 策划反馈起飞时瞬移、39持续追踪玩家、飞行弹出生位置错误。
- 根因一是LateUpdate每帧直接写“玩家当前位置 + 半径5”，既在起飞帧瞬移，
  又持续跟随玩家；修复为起飞时捕获一次固定圆心，并使用
  `Vector3.MoveTowards`、最大速度12平滑进入轨迹。
- 根因二是`ObjectPool.Spawn(prefab, parent)`先在父对象局部零点激活，再写
  世界坐标；修复为带位置的重载，在激活前用`InverseTransformPoint`定位，
  并将射击移到LateUpdate移动之后。
- 子弹日志新增`position`和`spawnDelta`，可直接核对是否从当前39位置生成。
- 60 FPS、3.15秒飞行的数值检查中，旧日志起飞距离`0/1.5/2.37/4.92`
  首帧移动仅`0.200/0.200/0.200/0.183`单位，最终均进入半径5轨迹。
- 2026-11-17 23:10 Release构建成功、23:11确定性重建，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标309项。
- 安装插件SHA-256
  `B795C7EDF2A325F7225565D9D445A1CF3C0CD7D7B5DB7486617039AE89A044E4`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与`obj/Release`逐字节一致；等待策划复测，本轮没有启动游戏。

## 2026-11-17 22:58 - 3B87.2固定大半径并增加飞行射击

- 3B87.1首轮实机日志确认精确39普通飞行`3.15s`、约`3.66s`落地；日志
  `3b87.1-runtime.log`共46行，SHA-256
  `453C33DE2330DAAE02F7BD85DE578043ECCCCA8635FE0E5F9F0ABAC510704D93`。
- 首测发现环绕半径仍取起飞距离，出现`1.50/2.37/4.35/4.92`，不满足“统一
  大半径”要求。
- 3B87.2将普通和二次腾空分支统一固定为`LargeOrbitRadius=5.0`。
- 环绕阶段新增每`0.2s`向最近玩家发射1枚原生ArrowTurrets，飞行弹速`2.5`、
  `SpeedMultiplier=1`、不追踪、不爆炸；地面熄火射击保持`1s/速度3`，两者互斥。
- 2026-11-17 22:57首次Release、22:59确定性重建，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标309项。
- 插件SHA-256
  `DB071D3F5F12B40266C6B6459FDE7887BAE3A67AB539B872C45EFFA10DE204BC`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与`obj/Release`逐字节一致；等待策划联合复测，本轮没有启动游戏。

## 2026-11-17 22:40 - 第二次上下文压缩

- 归档压缩前`HANDOFF`、`DECISIONS`、`VERIFICATION`、`WORKLOG`、`GLOSSARY`、
  任务索引、3B86/3B87任务和AI交接全文。
- 当前文档改为“最近验收摘要 + 当前任务 + 未完成风险”结构。
- 压缩当时3B87.0为“日志满足标准、待策划确认”，没有擅自关闭。
- 当前安装构建仍为22:16 Release，插件SHA-256
  `6CEC4C4A0CDC7BFA93C83C78F43DC7D40F1D4AB2D5DFAEA2A4B24F3E8A727441`。

## 2026-11-17 22:22 - 3B87.0最终日志核验

- 锁血测试实例共8次玩家进入39接触范围。
- 6次`hitAccepted=True`；2次`False`时玩家`untouchable=True`，属于连续受击的
  原生无敌保护。
- 所有扑击均正确关闭飞行伤害并在落地恢复，无飞行阶段玩家命中。
- 最后有效测试段截至22:21，171行，SHA-256
  `5CA5DA8B358D522B08D2484FA0F4BCDCAC1AC6BDD443BE045FFB009234F219F0`。
- 22:29-22:30启动又向同一文件追加4行到175行；当前文件SHA-256
  `47C2110B222487DB9F8513DB21D58FA4C178359F22C034420B63D7AD096BA3E4`。
  追加段只有插件初始化和子弹Prefab加载，没有新测试，不改变结论。
- 日志满足技术验收标准，等待策划明确确认。

## 2026-11-17 22:42 - 验收3B87.0

- 策划明确验收`3B87.0`：39贴地点燃触碰、飞行阶段无碰撞伤害、未点燃每1秒
  发射1枚速度3子弹。
- 锁血测试以`DealDamage result=true`判定受击；最终日志8次接触中6次命中，
  其余2次均因原生`untouchable`无敌帧拒绝。
- 3B87.0关闭，不再修改已验收行为。

## 2026-11-17 22:48 - 构建3B87.1飞行环绕

- 新任务明确撤销3B87.0的点燃永久触碰、碰撞关闭拦截、立即承伤和接触诊断。
- 保留39未点燃每1秒速度3原生ArrowTurrets射击。
- 新增精确`PounceOnTarget` Prefix：普通分支原生飞行1.05秒，二次腾空分支
  1.85秒；飞行启动后Spine timeScale降为三分之一，使实际阶段延长到300%。
- 飞行时LateUpdate以玩家当前位置为圆心、起飞距离为半径覆盖39位置；
  时长结束或落地后停止覆盖并恢复timeScale，交还原生下降和落地。
- 2026-11-17 22:46 Release构建成功，插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标309项通过。
- 安装插件SHA-256
  `69967B4641F08F65AB43CED8952E0CD485B537387933CBF099671F7DF398178A`；
  patcher SHA-256
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品插件不再引用39接触相关目标，仅保留OnEnable/OnDisable/PounceOnTarget。
- 等待策划实机验证普通/二次腾空飞行、环绕跟随和落地，本轮没有启动游戏。

## 2026-11-17 20:40 - 3B86系列验收

- 策划验收`3B86.0`：33当前头节死亡只杀该段，下一存活段接替；仅最后段死亡
  时生成尸体。
- 策划验收`3B86.1`：33完整冲刺周期从10节100%线性缩短到1节50%，逐节加快。
- 两个任务关闭，详细实现和构建证据在对应任务与压缩前日志中。

## 2026-11-17 16:00 - 3B85系列验收

- `3B85.0-3B85.4`全部验收关闭。
- 完成26血池、五连弹、环墙轮换、敌伤边界和禁止连续环形墙。
- 最终性能验证为232面墙/1160发子弹，旧路径逐帧墙过滤63593次归零。
- 完整构建、日志哈希和边界在3B85任务及历史工作日志中。
