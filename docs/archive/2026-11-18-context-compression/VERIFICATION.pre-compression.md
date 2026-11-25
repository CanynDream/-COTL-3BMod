# 3BMod 验证记录

最后更新：2026-11-18 00:57（Asia/Shanghai）

本文件保留当前构建、近期验收、待验证项和风险。压缩前完整证据：
`docs/archive/2026-11-17-context-compression-2/VERIFICATION.pre-compression.md`。

## 状态定义

- **已验收关闭**：策划明确确认实机结果。
- **日志满足/待确认**：技术证据已满足任务标准，但仍等待策划明确验收。
- **已构建待实机**：构建和静态证据完成，仍需策划测试。
- **暂停/未完成**：当前不继续验证。

## 当前构建

- Release：2026-11-18 00:48 Asia/Shanghai；确定性重建复现相同哈希。
- 插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标317项通过。
- 安装插件SHA-256：
  `547674AB15BF2C65B0A0CBAB78593F5DC7B2BAF61DB2F08D0E43F205ADE3879B`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致。

## 3B89.0/3B89.1（已验收关闭）

- 序号61身份链：Key`177e9c3993fd77a40ad92e3d9bd1fe73` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Woodman.prefab` -> 根MonoScript
  `5397164334856654184` -> `EnemyWoodman / Assembly-CSharp`。
- 完整重生区间从非永久`OnDie`开始，直到该61 `Health.HP>0`复活；原生
  `MyState==Resurrecting`仅作漏检回退。
- 攻击倒计时`AttackDelay`和`MaxAttackDelay`按
  `deltaTime×Spine.timeScale`递减。
- 实现按实时重生中普通61数量将其他普通61攻击倒计时加速：1个为75%间隔，
  2个50%，3个25%，4个及以上视为0间隔。
- 62 Woodman Big、重生时间、重生生命比例和随机延迟范围均不改。
- 每次`FightPlayer`记录`time`和`sincePrevious`，可直接计算攻击间隔。
- 每只死亡进入重生的61在死亡位置生成独立持久大血池：原生`TrapPoison`
  伤害、`Goop Blood`视觉、缩放1.5、无4秒自然寿命。
- 61复活时移除自己的血池；`TryKillAllWoodmen`全灭时移除全部血池。
- 首轮日志确认池生成正常，但清理直接对象池回收，导致瞬间消失无动画。
- 修复后先调用原生`TrapPoison.DespawnPoison`禁用碰撞并缩放到0，等待
  `despawnDuration`后再对象池回收。
- Release：2026-11-18 00:46首次构建、00:48确定性重建；
  插件和patcher`0 warnings / 0 errors`；
  Harmony显式目标317项。
- 安装插件SHA-256：
  `547674AB15BF2C65B0A0CBAB78593F5DC7B2BAF61DB2F08D0E43F205ADE3879B`。
- 成品IL确认五个Harmony目标：`Update/OnDie/TryKillAllWoodmen/OnDisable/`
  `FightPlayer`；持久血池寿命参数为`float.MaxValue`。
- 最新`3b89.0-runtime.log`共198行，SHA-256
  `0ECE0DA4D38759792C5A830133AAE71769B01F233605F46652F3804DF84500CC`。
- 同一61无重生间隔为`4.211/4.852s`，2个重生中为`3.027/3.780s`；
  均值`4.532→3.404s`，实际墙钟下降约`24.9%`。墙钟仍包含攻击动作、移动和
  随机延迟。
- 复活和全灭血池清理均记录`nativeFade=True`；策划已验收3B89系列。

## 3B88.0（已构建待实机）

- 序号30身份链：Key`6b0d5a0b7d250b04994957f78e561912` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Dog Mage.prefab` -> 根MonoScript
  `1030942073794865232` -> `EnemyDogMage / Assembly-CSharp`。
- Prefab原生值确认：`numAvalanchesLine=7`、
  `numAvalanchesCircle=3`、`LineChasesPlayer=true`。
- 精确跟踪入口为`EnemyDogMage.LineLightningAttack`；迭代器把
  `numAvalanchesLine`复制到`SpawnCount`后逐个生成`LightningStrikeAttack`。
- 实现将每个精确30实例的`numAvalanchesLine`设为10，圆形攻击保持3；
  OnDisable、离战和插件关闭时恢复原始字段。
- Release：2026-11-18 00:05首次构建、00:07确定性重建；
  插件和patcher`0 warnings / 0 errors`；
  Harmony显式目标312项。
- 安装插件SHA-256：
  `C723A3957D5049297B8512556522230EFB683F8683F58C80BF763B350319266A`。
- 安装产物与`obj/Release`逐字节一致；成品IL确认三个Harmony目标精确为
  `EnemyDogMage.OnEnable/OnDisable/LineLightningAttack`，仅反射
  `numAvalanchesLine`，未引用`numAvalanchesCircle`。
- 实机未测试；直线10个跟踪闪电、圆形仍3个待策划验证。

## 3B87.2（已验收关闭）

- 3B87.1首轮实机确认300%飞行和落地正确，但半径随起飞距离变化：日志出现
  `1.50/2.37/4.35/4.92`。
- 3B87.2将精确39所有飞行分支固定为大半径5.0。
- 策划最终要求起飞不得瞬移；当前保留玩家实时圆心和半径5，通过
  `Vector3.MoveTowards`、最大速度12平滑追赶动态环绕点。
- 23:32实机发现约1/4圈后39沿半径飞向圆心；根因是平滑逻辑使用原生Tween
  刚修改的位置作为下一帧起点，Tween持续向自身飞行终点下拉。
- 修复版用Prefix记录真实起飞位置并维护独立`smoothedOrbitPosition`，
  LateUpdate完整覆盖原生Tween结果。
- 多实例修复：批量刷怪名称为`#39 Enemy Lava Ignitor (n/N)`，旧名称校验在
  重命名后拒绝除第一个单实例以外的39；现在会剥离纯数字批次后缀。
- 环绕期间每`0.1s`向最近玩家发射1枚原生ArrowTurrets，`Speed=2.5`、
  `SpeedMultiplier=1`、不追踪、不爆炸。
- 弹体出生位置修复保留：在对象池激活前使用39当前世界坐标，并在LateUpdate
  移动之后射击。
- 环绕结束、落地或异常清理后停止飞行射击；未点燃地面状态继续每1秒速度3。
- Release：2026-11-17 23:42多实例名称后缀修复版、23:43确定性重建；
  插件和patcher
  `0 warnings / 0 errors`；Harmony显式目标309项。
- 安装插件SHA-256：
  `B25F673C3048B763D2D0C48DCC23003E1D9299B727B1FB4A7FF8B125592EE70C`。
- 安装产物与`obj/Release`逐字节一致；成品IL确认
  `LargeOrbitRadius=5`、`FlightShotIntervalSeconds=0.1`、
  `FlightProjectileSpeed=2.5`、`OrbitCatchUpSpeed=12`，地面仍为`1s/3`；
  成品IL确认`Vector3.MoveTowards`、对象池带位置生成和
  `SetPositionAndRotation`路径。
- 问题复现日志当前322行，SHA-256
  `9355A8250289B5E2861D49DA45CECD0D269F8EEEAAC02B8354365C198552526E`；
  `23:32`记录到39约1/4圈后玩家距离持续下降并接近圆心。
- 多实例日志当前691行，SHA-256
  `D6EEA6F345EE7D3C5FD2D78B1F47035F1B26C208FC75A3FBF188535E3551BA5A`；
  10个批量39均创建驱动，但只有第一个单实例进入强化。
- 策划已明确验收3B87系列；全部39强化、动态半径、0.1秒射击与弹体当前位置
  通过实机。

## 3B87.1（已验收关闭，由3B87.2完成）

- 撤销3B87.0点燃状态的永久触碰、关闭拦截、立即承伤和接触诊断补丁，碰撞伤害
  恢复原生规则。
- 保留精确39未点燃每`1.0s`发射1枚原生ArrowTurrets、`Speed=3`的功能。
- 新增`PounceOnTarget` Prefix记录普通/二次腾空分支；起飞关闭`circleCollider`
  后开始环绕。
- 飞行时保存Spine timeScale并除以3，使原生飞行计时和移动Tween达到`300%`；
  LateUpdate以玩家当前位置为圆心、初始距离为半径覆盖位置。
- 延长时长结束后停止位置覆盖并恢复timeScale，由原生下降、落地、落地伤害和
  后续AI流程接管。
- Release：2026-11-17 22:46；插件和patcher`0 warnings / 0 errors`；
  Harmony显式目标309项。
- 安装插件SHA-256：
  `69967B4641F08F65AB43CED8952E0CD485B537387933CBF099671F7DF398178A`。
- 成品插件不再引用3B87.0的`SetOnFire`、`SetExtinguised`、
  `ColliderEvents.SetActive`、`OnDamageTriggerEnter`或39接触的
  `Health.DealDamage`；仅保留`OnEnable/OnDisable/PounceOnTarget`三个39补丁。
- 首轮实机日志确认普通飞行`3.15s`、落地约`3.66s`；后续半径问题由3B87.2
  完成。策划已验收3B87系列。
- 首测日志`3b87.1-runtime.log`共46行，SHA-256
  `453C33DE2330DAAE02F7BD85DE578043ECCCCA8635FE0E5F9F0ABAC510704D93`。

## 3B87.0（已验收关闭，碰撞改造由3B87.1替代）

- 序号39 `Enemy Lava Ignitor`，Key
  `c2e9fae740ea549eb806725ffe6d3b5e`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Lava Ignitor.prefab`。
- 精确类`EnemyLavaIgnitor / Assembly-CSharp`；根MonoScript PathID
  `-5080363283915145884`。
- 点燃、存活且`circleCollider.enabled`时永久保持原生触碰伤害；起飞/飞行、
  熄灭、死亡和禁用时关闭。扑击落地后由驱动恢复触碰。
- 未点燃每`1.0s`发射1枚原生ArrowTurrets；`Speed=3`、
  `SpeedMultiplier=1`、Damage1，不追踪、不爆炸。
- 原生触碰原为延迟队列路径。当前精确39接触改为原生`Health.DealDamage`
  立即结算，并保留贴地、点燃、存活、无敌、不可触碰和Dodging门槛。
- 测试房锁血时以`DealDamage result=true`作为命中；HP差值为0不算失败。
- 最终日志8次玩家接触中6次`hitAccepted=True`；另2次均为
  `untouchable=True`无敌帧拒绝。扑击飞行阶段无玩家命中。
- 最后有效测试段截至22:21：171行，SHA-256
  `5CA5DA8B358D522B08D2484FA0F4BCDCAC1AC6BDD443BE045FFB009234F219F0`。
- 当前离线日志因22:29-22:30启动追加为175行，SHA-256
  `47C2110B222487DB9F8513DB21D58FA4C178359F22C034420B63D7AD096BA3E4`；
  追加段没有碰撞/射击测试。
- 技术日志满足标准，策划已明确实机验收；点燃永久触碰部分已由3B87.1撤销。

## 3B86系列（已验收关闭）

- `3B86.0`：33当前头节死亡只杀该段，下一存活段原生接替。首段/中间段无尸体；
  最后段位置生成一次原生尸体。策划已验收。
- `3B86.1`：完整冲刺周期从10节100%线性缩短到1节50%，中间逐节加快；预测原生
  `Children`预警后反算`CurrentMoveFrequency`。策划已验收。
- 身份链、构建哈希和诊断细节见`TASKS/3B86.0.md`、`3B86.1.md`及归档。

## 3B89系列（已验收关闭）

- `3B89.0`：61重生数量驱动其他普通61攻击加速；同实例对照日志确认实际墙钟
  间隔下降。
- `3B89.1`：每只重生61在死亡位置留下1.5倍持久大血池，攻击日志可量化；
  血池使用原生淡出后回收。

## 3B85系列（已验收关闭）

- 26每面实际血墙生成27同款血池；大型/近身/直线墙对敌造成25%最大生命，普通
  环形墙不造成该敌伤。
- 小型环形墙每面5发中心偏移`-30°`、速度`2/3/5/7/10`；弹体绕过26墙碰撞但仍
  命中玩家和普通地形。
- 新一轮环墙忽略原生数量上限，逐面清理同实例上一轮小型墙；环形墙不能连续释放。
- 两次实机共232面墙、1160发子弹；旧逐帧墙过滤63593次，新路径为0。
- 完整日志哈希、性能测量和边界见`TASKS/3B85.*`与归档。

## 其他近期验收

- `3B84.0-3B84.1`：43固定瞬移/召唤、影怪无热诚、50%换位和单次强制续战。
- `3B83.0`：34低血回钻、分段治疗、满血重新武装和原生Snap出土。
- `3B82.0-3B82.1`：36/37血肉合流、实时落点、1.5秒蛋、70%37概率和血条刷新。
- `3B79.0/3B80.0`：54十字架闪电、56顺序符文与首道扩散AOE。
- `3B75.0-3B77.0`：57翻滚、47复甲、51闪电炸弹。
- `3B71.0-3B74.2`：27血液区域、28五连炸弹、40/41持久火区、48镜像弹道和55狼群强化。
- 更早验收参数按任务编号检索。

## 待实机/未完成

- `3B88.0`：30直线跟踪闪电10个、圆形攻击仍3个，已构建待实机。
- `3B78.0`：83尖刺对象池回收，已构建待实机。
- `3B74.0`：48双侧镜像弹道，已构建待实机。
- `3B63.0`：63/64/65/83土堆贴图与渲染诊断，已构建待实机。
- `3B64.0`：难度选择在回主界面重载后切换血战快照，暂缓。
- `CR1`：修复后待实机；`CR2`未启动。
- `ENEMY-ENHANCEMENT-MATRIX`：补至3B83.0，待策划确认。
- `3BAI2.3`：远程避弹第七修正版未复测；AI整体暂停，见`TASKS/3BAI-HANDOFF.md`。

## 当前风险

- 测试配置仍为`EnableTestRoom=true`、`EnableRuntimeTraces=true`、
  `EnablePausedEnemyPrototypes=true`；发布前必须关闭并清理诊断。
- 手柄导航、提示、焦点、字形和物理设备回归尚未完成。
- 3B88.0依赖原生`LineLightningAttack`迭代器把`numAvalanchesLine`复制到
  `SpawnCount`；字段已在类/IL/Prefab三层确认，但仍需实机确认10个落点。
- 30直线闪电提高后同屏`LightningStrikeAttack`数量增加，需观察对象池和帧率。
- 61规则采用线性累计，4个及以上重生中61会立即完成当前攻击倒计时；需实机
  确认攻击密度和62排除。
- 61持久血池使用原生TrapPoison伤害，1.5倍缩放；需确认复活单池清理、全灭
  全池清理及视觉尺寸。
- 26多实例、合作模式、墙伤窗和各阵营接触未逐项覆盖。
- 3B78/3B74/3B63仍需实机；CR1仍有待测修复。
- AI墙角、近战/AOE/毒区/火区和迫击炮落区仍未通过。
- 工作树含11个未暂存修改文件、32个未跟踪文件和策划资料，禁止清理或批量提交。

## 证据入口

- 当前压缩：`docs/archive/2026-11-17-context-compression-2/README.md`。
- 上一份压缩：`docs/archive/2026-11-17-context-compression/README.md`。
- 运行日志：`ModDev/.test-captures/`。
- 详细历史：按关键词搜索`WORKLOG.md`或归档。
