# 3BAI2.0：超人类 AI 行为基线与后摇取消

状态：AIGoat斧头版实机测试进行中，尚无结果

最后更新：2026-11-14 22:12（Asia/Shanghai）

## 目标

把 AI Goat 调整为不依赖玩家的斧战斗单位：自主索敌、移动和攻击；近战危险时
通过接触前翻滚规避；投射物只在接触前预测翻滚，预测失败时正常受伤；每次
普通攻击都在可取消窗口用翻滚结束并迅速接刀。AIGoat不使用剑或重击格挡。

## 验收标准

- AI 不再跟随玩家；攻击测试房可行走区域内全部有效敌人，无敌人时待命。
- 本阶段只适配斧；AI生成后强制装备1级斧，并在外部换武器后`0.5s`内恢复。
- AIGoat不得引用剑强化、重击格挡、格挡反馈或AI剑挥清弹逻辑。
- 敌方近战攻击状态、攻击窗口`ColliderEvents`或激活的近战伤害碰撞器覆盖
  AI时，AI会在受伤前翻滚离开；直接近战不在伤害入口自动取消。
- `MortarBomb`/`KnockableMortarBomb` 的预警圈覆盖 AI 时，AI 会翻滚出圈。
- 直线敌方`Projectile`按弹道预测命中时，AI 会翻滚规避。
- 毒池出生、生效和焚毁区域覆盖 AI 时，AI 会提前离开；不使用普通
  `Projectile` 的网球攻击也必须进入危险感知。
- 48等固定炮塔、召唤结构及大型敌人必须和移动敌人使用同一套选敌/攻击规则。
- AI山羊默认生命为`9999`，关闭`GodMode/invincible/untouchable`；日志必须
  同时报告命中事件与真实HP损失。
- AI 每次普通攻击完成判定后，会立即请求翻滚取消攻击后摇，并在翻滚后迅速
  发起下一次普通攻击，形成肉眼可见的连续攻击循环。
- 投射物不得在`Health.DealDamage`入口被取消；AI必须在弹体接触前预测并翻滚，
  预测失败时允许正常受伤。
- 诊断必须分别显示武器、伤害拦截入口、预测闪避次数、实际HP损失和后摇
  取消/接刀次数，不能只用“没有掉血”推断能力生效。
- 高频危险扫描不再每`0.05s`调用多次`FindObjectsOfType`；使用原生静态
  弹体列表、危险组件注册表和每敌人组件缓存。
- 默认运行不再为每次行为变化写Info日志；保留生成/关闭、首次攻击/闪避和
  首次危险类型日志，其余改用Verbose门控。
- AI关闭时输出一条运行汇总，包含平均/最差帧时间、超过25ms/50ms的帧数、
  AI自身Tick平均/最大耗时、普通攻击、后摇取消、后续接刀和危险闪避次数。
- 每次普通攻击都不得因后摇取消失败而永久停在`Attacking/CanBreak`或
  `RecoverFromAttack`；汇总中的`comboDodgeStarts`应与`comboRolls`接近，
  `comboRescues`应保持为0。
- 新版本在测试房复测时无明显持续掉帧或周期性卡顿；任何剩余卡顿必须给出
  可区分的扫描、日志或GC证据。

## 阻塞依赖

- 无；继承`3BAI1.0`生命周期和`3BAI1.1`行为树基线。

## 非目标

- 本任务暂不削减超人类能力，不进行最终平衡。
- 不实现战术指令、升级、正式血战入口或正式UI。
- 不覆盖所有特殊Boss脚本；若发现未覆盖危险源，先补充识别再列入超人类基线。

## 约束

- 当前仍只在测试房开发，键鼠优先，双输入留待最终适配。
- 不启动游戏；由策划执行性能和行为实机测试。
- 不清理或回退现有未提交改动。

## 2026-11-14 22:03 撤回AI剑重击格挡并改用斧

- 策划决定放弃AIGoat使用剑重击格挡，不再继续修补重击输入、粒子或看门狗。
- AIGoat生成时装备1级`EquipmentType.Axe`；每`0.5s`检查一次武器，外部变化后
  恢复为1级斧。
- 删除AIGoat的`SwordHeavyAttackMechanic`依赖、重击按键生成、重击保持、
  输入看门狗、剑格挡伤害分支、格挡特效、剑挥清弹补丁和对应统计。
- 行为树将`ColliderEvents`、`DamageCollider`和近战攻击状态重新放回危险
  闪避分支，不再进入重击格挡。
- `TryResolveIncomingDamage`识别直接敌方接触后放行真实伤害；近战只依赖提前
  翻滚，未成功起滚时允许掉血。
- 重击按键补丁仅抑制玩家输入传到AIGoat，AI没有重击行为。
- 玩家剑重击强化代码不属于AIGoat，保持不变。

## 性能诊断假设

- 每个危险扫描周期调用`MortarBomb`、`KnockableMortarBomb`、`DamageCollider`、
  `Projectile`四次`FindObjectsOfType`，会分配数组并制造GC压力。
- 每个近战状态判断都调用`GetComponentInChildren<SkeletonAnimation>()`，
  即使没有`CustomAnimation`也会重复查找。
- 行为状态每次变化写Info日志，当前一轮测试生成383行AI日志，放大主线程I/O。
- 旧日志没有帧时间戳，不能把同屏敌人特效、60发弹幕和AI逻辑导致的掉帧进一步
  分开；只能确认旧版有高频Info写入，不能仅凭日志证明它是唯一卡顿来源。

## 本轮日志审计

- 策划报告的实机日志位于
  `.test-captures/3bai1.1-runtime.log`，最后写入时间`15:20:44`。
- 该日志共442行；`[3BAI1.1]`383行，`[3BAI2.0]`0行，0 Error、1条主菜单按钮
  时序Warning。
- 日志中的AI行为统计：`攻击中131`、`攻击72`、`接近敌人61`、`躲近战55`、
  `待命14`、`躲预警圈13`、`躲子弹4`。
- 同一轮生成为`spawn 10 4`一次、`spawn 3 2`五次；这是旧日志中的同屏规模。
- AI2.0优化版DLL直到`15:30`才构建，晚于本轮日志，因此这轮掉帧证据属于
  AI1.1，不能作为AI2.0验收结果。

## 2026-11-14 15:49 AI2.0首轮实机问题

- 原始日志保存为`.test-captures/3bai2.0-runtime.pre-fix1.log`，共83行。
- 同轮生成：`10×4`一次、`3×2`、`4×8`、`48`、`55×4`各一次。
- 运行汇总：`normalAttacks=77`、`comboRolls=28`、`comboFollowups=5`。
  28次后摇翻滚请求中只有5次真正接刀，和策划看到的攻击后罚站一致。
- 帧时间不是本轮主要问题：`avgFrameMs=4.20`、`maxFrameMs=133.66`，
  超过25ms共9帧、超过50ms共6帧；`avgAiTickMs=0.0043`、
  `maxAiTickMs=3.8071`。
- 根因1：旧版先调用`StopAttackRoutine()`，再发送仅一帧的翻滚输入。若该帧被
  原生`DodgeDelay`或`RecoverFromAttack`输入门槛拒绝，攻击协程已经停止，
  角色可停在`Attacking/CanBreak`或攻击动画末尾。
- 根因2：危险感知只覆盖敌人组件、迫击炮和普通`Projectile`，没有注册
  `TrapPoison`、`TrapLava`等地面伤害区域。
- 根因3：序号4的`TennisBall`不在`Projectile.Projectiles`中，且用立即伤害
  绕过原生翻滚免伤；快速/曲线弹体的旧预测半径和窗口也偏短。

### 序号48目标过滤身份预检

| 项目 | 证据 |
|---|---|
| 图鉴序号 | 48，`Trap Wolf Turret` |
| Addressable Key | `6be4bf000527c7341beffa3495bd85ac` |
| Prefab | `Assets/Prefabs/Enemies/DLC/Trap Wolf Turret.prefab` |
| Bundle | `c6b33e91dc362ec85a9d8300e715a0f6.bundle` |
| 根GameObject PathID | `-8872214695990797051` |
| 根MonoScript PathID | `1759357612248982285` |
| 精确类 | `EnemyWolfTurret : UnitObject / Assembly-CSharp` |
| 根Health PathID | `5655139875576217377` |

Prefab序列化Health字段确认：`team=2`、`InanimateObject=1`、
`invincible=0`、`ImmuneToPlayer=0`、`_totalHP=10`。因此48可被玩家
攻击，但被AI的`!candidate.InanimateObject`通用过滤错误排除。修复只移除
“固定物体一律不是敌人”的错误假设，仍要求目标具有存活Health和UnitObject。

## 2026-11-14 16:17 第二轮问题

- 原始日志保存为`.test-captures/3bai2.0-runtime.pre-fix2.log`，共88行。
- AI没有攻击48；身份链和Prefab字段确认48根Health为Team2且
  `InanimateObject=1`，被目标过滤排除。
- 日志出现12次`AI took damage`，来源全部为序号4、`Tennis Ball`和
  `Trap Poison(Clone)`，记录值均为`damage=0.0`，状态均为`Attacking`，
  当时没有待处理闪避。
- 旧日志记录的是结算前回调，不能证明真实HP下降；且测试房可能不扣血量。
  因此将指标拆为`hitEvents`（命中事件）和`hpDamageEvents`（真实HP下降）。
- 策划要求AI最大生命改为`9999`并关闭AI无敌，用于暴露真实受伤。

## 2026-11-14 16:36 第三轮问题

- 原始日志保存为`.test-captures/3bai2.0-runtime.pre-fix3.log`，共71行。
- `AI health configured: hp=9999/9999, godMode=None, invincible=False,
  untouchable=False`已正常出现。
- 毒区已被识别并产生`dodgePending=True`，但后续帧仍继续进入攻击分支，
  表现为在毒区里攻击空气。
- 48的`ArrowTurretsDogTurret`在短时间内连续产生7次命中事件，状态从
  `Attacking`进入`HitThrown`；原始伤害仍为0，HP保持9999。
- 根因1：待起滚期间没有封锁攻击。闪避请求仍在等待原生`DodgeDelay`/
  受击恢复时，行为树继续选敌和攻击。
- 根因2：活动期间每帧强制清空`untouchable`，把原生受击后的短暂保护也删除，
  导致炮塔连发造成密集重复命中/硬直。

## 2026-11-14 16:44 第四轮问题

- 原始日志保存为`.test-captures/3bai2.0-runtime.pre-fix4.log`，共84行。
- `Target changed`显示AI反复选择
  `Spine GameObject (Chaser) (2/4/5/6/8)`，这些Health的`unit=False`，
  是100的身体分节/轨迹节点，不是独立战斗单位。AI因此将它们当成敌人追近，
  表现为把毒区/分节视作目标并挥空。
- 48仍出现2次短时间命中，原始伤害为0、HP不变；发生前AI处于`Attacking`。
  旧版按最近一发选择垂直方向，可能躲开一发却撞入同一扇形中的其他弹道。
- 追加反馈：100体节尖刺碰撞仍会伤害AI。
- 策划要求AI只在敌方伤害判定即将生效的瞬间闪避，不能因看到前摇就长期
  停止攻击。

### 序号100尖刺身份预检

| 项目 | 证据 |
|---|---|
| 图鉴序号 | 100，`Enemy Forest Millipede` |
| Addressable Key | `c6e791362774af745a149a8e8ada9ec3` |
| Prefab | `Assets/Prefabs/Enemies/Dungeon 4/Enemy Forest Millipede.prefab` |
| 根MonoScript | `EnemyMillipedeSpiker : EnemyMillipede : UnitObject / Assembly-CSharp` |
| 尖刺入口 | `EnemyMillipedeSpiker.Attack -> EnemyMillipede.EnableDamageColliders` |
| 伤害回调 | `EnemyMillipede.OnDamageTriggerEnter(Collider2D)` |

原生尖刺由根下各体节的`ColliderEvents`组成，攻击时启用约`0.1s`后关闭，
不使用`DamageCollider`。因此AI现有`DamageCollider`扫描不会发现尖刺。

## 2026-11-14 16:57 最新实机基线

- 原始日志保存为`.test-captures/3bai2.0-runtime.pre-fix5.log`，共150行。
- 目标日志只选择`unit=True`的100根对象和48，不再选择
  `Spine GameObject (Chaser)`子节点；UnitObject过滤修复有效。
- 第一段完整汇总：`normalAttacks=45`、`comboFollowups=0`、
  `hazardDodges=175`、`dodgeStarts=161`、`comboRolls=0`、
  `hitEvents=19`、`hpDamageEvents=0`、`hpDamageTaken=0`。
- 帧时间：`avgFrameMs=4.87`、`maxFrameMs=152.05`、
  `framesOver25Ms=50`、`framesOver50Ms=43`；`avgAiTickMs=0.0071`、
  `maxAiTickMs=5.9271`。
- 175次危险闪避请求对45次攻击，证明旧版把100攻击前摇长时间视为危险，
  导致过度躲避；最终版已取消该宽泛条件，改为尖刺碰撞窗口和伤害结算瞬间。
- 48产生4次命中事件且`hpDamageEvents=0`，仍需用最终版多弹道预判和即时
  伤害拦截复测。

## 2026-11-14 17:27 剑格挡能力需求

策划明确当前 AI 目标：

1. 不受玩家影响自由移动、攻击。
2. 只制作剑的适配逻辑，拥有100%使用剑格挡近战伤害的能力。
3. 凶猛攻击；每次普通攻击都用翻滚取消攻击后摇，最大化输出。
4. 超人类反应；在攻击造成伤害前的瞬间翻滚躲避。

实现边界：

- 近战伤害以敌方攻击来源、`Health.AttackTypes` 和非远程攻击类型联合识别；
  剑格挡在伤害结算入口取消该次敌方近战伤害，并播报格挡计数与反馈。
- `DamageCollider`、攻击窗口`ColliderEvents`继续负责提前近战翻滚；剑格挡是
  预测失败或来不及起滚时的100%最终兜底，不替代主动闪避。
- 敌方非近战伤害由现有预测优先处理；结算前拦截作为超人类反应的最后安全层。
- 当前只验证剑；其他武器不在本次AI适配范围。

## 2026-11-14 21:25 97弹体诊断与重击需求

- 4只97的反向弹出现消失但AI不掉血；日志保存为
  `.test-captures/3bai97-runtime.log`。
- 日志中4条`AI sword block`来自97冲刺本体的近战接触；总结为
  `damageIntercepts=777`、`swordBlocks=83`、`imminentEvasions=694`、
  `hitEvents=0`、`hpDamageEvents=0`。
- 根因1：97反向弹进入`Health.DealDamage`时被通用结算前拦截取消，弹体仍按
  原生碰撞流程销毁。
- 根因2：AI挥剑时原生`Swipe.DamageProjectiles()`会清除穿过剑刃的敌方弹体。
- 策划明确：直接取消投射物伤害错误；必须在接触前翻滚。剑格挡属于
  “重击格挡近战”的强化能力，普通持剑不得自动格挡。

## 2026-11-14 21:51 重击粒子堆叠与输入活锁

- 策划反馈AI重击时粒子很多并卡死；日志为`BepInEx/LogOutput.log`。
- 第一段测试汇总：`normalAttacks=21`、`heavyBlockRequests=1065`、
  `swordBlocks=2504`、`hitEvents=0`、`hpDamageEvents=0`。
- 重击请求连续出现`state=Attacking, charging=False`；后续两次测试也停在
  该状态并只产生受击事件，证明AI没有进入`DoingHeavyAttack`。
- 根因1：行为树每帧都把`heavyAttackRequestFrame`重置到下一帧。若行为树先于
  `PlayerWeapon.Update`执行，原生输入读取帧会被不断向后推，形成输入饥饿/
  攻击状态活锁。
- 根因2：测试假人的持续接触每帧进入伤害结算。旧版每帧调用格挡反馈，
  `BiomeConstants.HitFX_Blocked`持续生成粒子，并把有效格挡计数放大到2504。
- 日志没有记录C#异常堆栈，不能把本问题写成已证实的线程死锁。
- 修复1：重击按下请求锁存到原生读取帧后再允许重试；`0.35s`内仍未进入
  重击时，记录看门狗Warning、清除重击请求并翻滚脱离。
- 修复2：`RecordBlockedEnemyMelee`返回本次蓄力是否首次有效格挡；只有首次
  格挡播放格挡火花/音效并写入强化状态，持续接触仍逐帧免伤但不堆特效。
- 新增`AI heavy charge started`、`Heavy block input watchdog triggered`和
  `heavyBlockInputRescues`诊断。

## 已完成

- 2026-11-14 22:03撤回AIGoat剑重击格挡，装备与维护武器改为1级斧。
- AIGoat源码和成品程序集中不再引用`SwordHeavyAttackMechanic`、
  `RecordBlockedEnemyMelee`或`Swipe.DamageProjectiles`。
- 近战危险回到行为树提前翻滚；直接近战伤害不再由Health入口取消。
- Release构建0警告0错误，Harmony显式目标从279项降为278项。

### 已撤回剑方案历史

- 2026-11-14 15:20：建立任务并完成最新日志性能审计。
- 热路径不再调用`FindObjectsOfType`：直线弹体使用原生
  `Projectile.Projectiles`；迫击炮预警使用`MortarBomb`/`KnockableMortarBomb`
  OnEnable/OnDisable注册表；危险碰撞器和Spine按敌人首次建档并缓存。
- 预警注册表只在AI生成时扫描一次当前活动对象，之后由组件生命周期维护。
- 行为日志改为每种动作仅首次写Info；目标变化降为Verbose，消除本轮测试
  383行状态日志造成的主线程I/O压力。
- 新增普通攻击后摇取消：当AI进入`RecoverFromAttack`，或处于`Attacking`且
  `PlayerWeapon.CurrentAttackState=CanBreak`时，立即向侧面翻滚。
- 后摇翻滚后`0.04s`起允许在原生`Dodging`状态请求下一次普通攻击，形成
  翻滚取消后摇的连续攻击循环。
- 危险优先级仍为预警圈 -> 近战伤害碰撞器 -> 近战状态/攻击动画 -> 直线弹体。
- 2026-11-14 15:30 Release构建成功；插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标272项通过。
- 2026-11-14 15:35完成性能量化收口：动画名判断改为大小写不敏感查找，不再
  每帧创建小写字符串；无效/死亡敌人不再进入组件缓存；目标变化Verbose日志
  只在开关开启时构造字符串；AI关闭时清理迫击炮注册表。
- 每次打开AI后重置统计，关闭AI时写一条`Runtime summary`。该汇总不逐帧
  写日志，可区分AI Tick开销和整帧开销。
- AI专用闪避冷却从`0.55s`收紧到原生翻滚收尾时长`0.30s`，满足超人类基线中
  “危险持续存在时可连续翻滚”的要求。
- 2026-11-14 15:59修复后摇罚站：不再提前停止攻击协程；闪避请求会持续
  保持到角色真正进入`Dodging`，设置翻滚朝向后再清除移动输入。
- 新增`combo`状态守护：普通后摇翻滚请求超过`0.75s`仍未起滚时，退出
  `CanBreak`等待并恢复移动，避免永久罚站；汇总记录`comboRescues`。
- 新增`TrapPoison`与`TrapLava`生命周期注册。毒池在碰撞体出生动画尚未启用
  时也按世界边界提前规避；火区读取`AreaBurnTick`子碰撞体。
- 新增`TennisBall.TennisBalls`感知；普通弹体预测半径`7->10`、危险带
  `1.25->1.45`、预测窗口`0.80s->1.00s`。
- 15:59版曾增加仅针对测试房AI山羊的`Health.DealDamage`翻滚免伤补丁；
  16:35按要求关闭AI无敌并移除该补丁。AI血量
  设置为`9999`，`DamageModifier=1`、`GodMode=None`、`invincible=false`、
  `untouchable=false`；活动期间持续维持该策略。
- 选敌允许48这类`InanimateObject`炮塔，但要求目标具有独立`UnitObject`；
  拒绝100的`Spine GameObject (Chaser)`等无UnitObject子节点。攻击距离按
  目标非Trigger碰撞体表面计算。
- 目标选择增加1.5格粘性，减少不同敌人移动速度导致的频繁换目标。
- `OnDamaged`记录`hitEvents`和原始伤害/攻击flags；`OnHPUpdated`记录
  `hpDamageEvents`与`hpDamageTaken`，前12次输出真实HP前后值和来源。
- 2026-11-14 16:39增加“等待翻滚”高优先级分支：`dodgePending=true`期间
  不再选敌、接近或攻击，直到真正进入`Dodging`或请求清除。
- 保留原生受击短暂保护：仅在生成时关闭`untouchable`，不再每帧强制清空；
  AI仍无`GodMode`和永久`invincible`。
- 可攻击目标增加过滤：排除`invincible`、`untouchable`、`ImmuneToPlayer`、
  `Projectile`和`ProjectileGhost`；目标变化前20次记录名称、HP、
  Inanimate/UnitObject与碰撞体半径。
- 目标半径优先读取Health自身碰撞体，其次UnitObject碰撞体，最后子碰撞体，
  避免炮塔的雕像/装饰子碰撞体放大攻击距离。
- 2026-11-14 16:47实现16方向多弹道规避：对全部当前`Projectile`预测相对
  轨迹、最近距离和碰撞数，选择整段翻滚中碰撞最少且安全间距最大的方向。
- 2026-11-14 16:49把每个敌方Health子树的`ColliderEvents`纳入危险扫描。
  攻击窗口内启用的体节尖刺、接触触发器会按世界Bounds触发“躲碰撞攻击”；
  这是100体节`ColliderEvents`伤害链的通用接入。
- 2026-11-14 17:00取消“任意攻击动画即闪避”的宽泛触发；尖刺前摇期间仍可
  正常攻击。预测改为即将命中才触发：普通弹体窗口收紧为`0.22s`，迫击炮
  仅在飞行体距落点`2.5`单位内触发，地面区域安全边距收紧为`0.20`。
- 新增AI专用`Health.DealDamage`结算前即时闪避：敌人伤害即将落到AI时取消
  本次结算，按攻击来源反方向立即请求翻滚，并记录`Imminent damage evaded`。
  非敌人来源、玩家来源和`ForceKill`不拦截。
- 汇总新增`dodgeStarts`、`comboDodgeStarts`、`comboRescues`、
  `hitEvents`、`hpDamageEvents`和`hpDamageTaken`。前12次命中记录来源、
  类型、flags和状态；前12次真实HP下降记录来源和HP差值。
- 2026-11-14 17:29新增剑专用AI适配：生成时和运行期都维持1级剑；外部换武器
  后最多`0.5s`内恢复为剑。
- 17:29版曾在普通持剑期间无条件拦截近战；该行为已由21:39主动重击版替代。
- 17:29版曾在非近战伤害进入结算入口时取消并请求翻滚；21:36起投射物伤害
  已改为直接进入原生结算，预测失败时正常受伤。
- 运行汇总新增`damageIntercepts`和`swordBlocks`；配置日志新增
  `AI sword guard configured`，可区分补丁未进入、剑未装备、近战分类拒绝和
  实际格挡。
- 行为树同点危险的默认脱离方向改由AI自身朝向决定，战斗路径不再读取玩家朝向；
  玩家关系只保留在生成时的初始落点。
- 2026-11-14 21:36移除投射物Health层兜底拦截：`Projectile`、`Bullet`、
  `TennisBall`等远程来源直接进入原生伤害结算，预测失败即正常受伤。
- 测试房AI挥剑时跳过`Swipe.DamageProjectiles()`，不允许剑挥清除敌方弹体，
  确保97弹必须通过接触前翻滚规避。
- 2026-11-14 21:39实现AI重击格挡输入：近战危险时发送一次重击按下并保持
  蓄力；仅`IsChargingSwordHeavy`成立时在结算入口格挡，普通持剑不再免伤。
- 近战重击优先于普通攻击；`dodgePending`等待期间不会误按重击。
- 2026-11-14 21:46在重击格挡分支停止移动，防止上一帧的追击方向持续影响
  重击朝向；成功格挡会调用`RecordBlockedEnemyMelee`，让AI重击复用原生
  “格挡后必暴击”状态，而不是单独复制一套免伤。
- 2026-11-14 21:54修复重击请求逐帧覆盖造成的活锁；增加0.35秒输入看门狗
  翻滚，并将格挡反馈限制为每次蓄力一次。
- 汇总新增`projectilePassThroughs`、`swordProjectileClearSuppressions`和
  `heavyBlockRequests`、`heavyBlockInputRescues`；配置日志标明
  `meleeBlock=heavy-charge-only, projectilePolicy=precontact-dodge`。

## 修改文件

- `BloodyBattleBalance/TestRoom/TestRoomAiGoatDangerCache.cs`：迫击炮预警组件
  生命周期注册表与一次性活动对象重建。
- `BloodyBattleBalance/TestRoom/TestRoomAiGoatBehaviorTree.cs`：缓存敌人
  UnitObject/DamageCollider/Spine；近战危险接入接触前翻滚，不再包含重击
  格挡节点。
- `BloodyBattleBalance/TestRoom/TestRoomAiGoatController.cs`：普通攻击CanBreak
  检测、翻滚取消、9999生命策略、真实HP伤害日志、运行汇总和计数；新增剑专用
  的内容已删除，当前维持1级斧；直接近战放行真实伤害，非直接接触仍保留
  结算前兜底翻滚。
- `BloodyBattleBalance/BloodyBattleBalance.csproj`：纳入危险缓存源码。
- `TASKS/3BAI2.0.md`、`TASKS/3BAI3.0.md`、`TASKS/INDEX.md`：修复证据、
  能力型泛化规格和任务索引。

## 验证

- 构建：2026-11-14 22:03 Release成功；插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标278项通过。
- 插件SHA-256：
  `BF8EEB526784E005D02ED063B78ED071BD7FA24E1DD83FB996544B18901411FC`。
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品IL确认AIGoat控制器和行为树中剑重击类、格挡状态写入与剑挥清弹调用
  均为0；装备与维护调用使用`EquipmentType.Axe`。
- 安装插件/patcher与各自`obj/Release`逐字节一致。
- 实机：22:03斧头版尚未启动游戏。
- 存档：测试房使用临时数据，不涉及正式存档。

## 已知问题与风险

- “所有敌人伤害行为”需要持续按危险源类别补全；未知自定义视觉预警不能因未覆盖
  而静默忽略，应在日志中保留首次未识别危险信息。
- 后摇翻滚必须准确发生在普通攻击判定后，不能取消攻击本体。
- 极端连续翻滚可能产生动作抖动或输入饥饿，需要实机确认。
- 本版只完成静态性能去分配；实际帧率改善仍需策划在相同生成规模下实机确认。
- 预警圈只覆盖原生`MortarBomb`和`KnockableMortarBomb`；特殊Boss自己的
  telegraph脚本尚未进入统一危险源注册。
- `0.30s`闪避冷却与原生翻滚收尾对齐；如果实机出现连续翻滚视觉抖动，应先
  检查方向重选和危险边界，不要直接恢复长冷却掩盖问题。
- 当前地面危险只接入`TrapPoison`和`TrapLava`；其他陷阱需要按实际伤害类型
  继续注册，不能用一个无名白名单宣称“所有陷阱已覆盖”。
- 测试房可能仍存在自身免伤/特殊伤害结算；以`AI HP loss`是否出现及HP差值
  为真实伤害证据，`AI hit event`只表示攻击接触。
- 待起滚期间AI会进入“等待翻滚”，视觉上应停止攻击和接近；若仍未起滚，
  需查看目标日志和受击状态，不应通过继续攻击掩盖。
- 当前只适配斧；斧的多数普通攻击、后摇接刀和接触前近战翻滚尚未实机验证。
- AIGoat不得重新引用剑重击、格挡反馈或`Swipe.DamageProjectiles`补丁。
- 直接近战现在允许真实受伤；若出现`AI HP loss`，应按敌攻击窗口和翻滚状态
  检查漏判，不得重新用伤害入口自动取消。
- 玩家重型按键仍被屏蔽，避免物理输入误触发AIGoat攻击。

## 下一步

1. 完全重启后确认`AI health configured`与`AI weapon configured: weapon=Axe`；
   先用近战敌人验证斧攻击、后摇翻滚和近战接触前翻滚。
2. 补测48、100、毒区/火区、10只90和4只97；关闭AI后检查
   `Runtime summary`中的`imminentEvasions`、`comboRolls`、`comboFollowups`、
   `projectilePassThroughs`、`hitEvents`和`hpDamageEvents`。
3. 若仍有漏闪或接刀失败，分别检查危险类型、`Dodging`是否真正开始与
   `comboRescues`，不得合并成“AI未生效”。

## 禁止重复

- 不用提高扫描频率来掩盖漏检。
- 不为每次行为切换写默认Info日志。
- 不在Attack Begin或前摇阶段提前取消导致普通攻击本体失效。
