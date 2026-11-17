# 3BMod 验证记录

最后更新：2026-11-15 15:02（Asia/Shanghai）

本文件是当前构建、近期验收和风险索引。压缩前完整证据：
`docs/archive/2026-11-12-context-compression/VERIFICATION.pre-compression.md`。

## 状态定义

- **已通过/已验收**：策划确认实机结果或指定交付物验收。
- **部分通过**：只覆盖部分场景或存在已知子问题。
- **未验证**：现有证据不能确认。

## 3B79.0序号54十字架闪电（已验收关闭）

- 策划原请求写作`3B78.0`；因该编号已用于83尖刺对象池修复，本次独立记录为
  `3B79.0`。
- 身份：54，Key`e59ba62578863de408965069c031b7b8`，Prefab路径
  `Assets/Prefabs/Enemies/DLC/Enemy Winter Lightning Tracker.prefab`。
- Canonical Prefab位于`798d719e2c270f152dc6053d7e48fb9b.bundle`；根对象
  `Enemy Winter Lightning Tracker`PathID`4052354249935691906`。
- 根行为组件PathID`-7689953577971782799`，`m_Script`为FileID`1`、
  PathID`-2435129480752225141`。
- MonoScript位于`3fcca9a4bda8ced84b8818f970eef896.bundle`，精确解析为
  `EnemySummonerLightning`、命名空间空、`Assembly-CSharp`。
- 原生`DoLightningStrike`落雷同时调用`Explosion.CreateExplosion`和
  `LightningRingExplosion.CreateExplosion`；Prefab中心Indicator世界边长约
  `1.62`，扩散环目标最大半径`6.5`。
- 新增精确54驱动，在原生瞄准Indicator可见时克隆8个同尺寸副圆圈，上下左右
  各2个；副圆圈跟随原生中心移动。
- 原生中心即时`Explosion.CreateExplosion`返回后，按中心Indicator边长派发
  8个同参数原生即时爆炸；不调用`LightningRingExplosion`，副圆圈无扩散环。
- 添加线程内递归保护，防止副圆圈爆炸再次进入派发。
- 敌人禁用、血战关闭和插件关闭时销毁副圆圈；对象池再次启用时重建。
- 运行追踪写入`ModDev/.test-captures/3b79.0-runtime.log`，可区分目标
  `OnEnable`、驱动创建、十字架创建、strike拒绝和完整派发。
- 2026-11-15 13:39 Release构建：插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标268项通过；成品IL确认交叉机制引用
  `EnemySummonerLightning`和`Explosion.CreateExplosion`，不引用
  `LightningRingExplosion.CreateExplosion`。
- 安装插件SHA-256：
  `C9D40B1D22C1DF6A89D2EEDB77C9707830FB1595AC03E0432D583111A288DB76`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致。
- 首轮实机由策划完成：十字架机制已生效，但横向/纵向各多了2个圆圈。2026-11-15
  13:39将臂长`4->2`后重新构建。
- 2026-11-15策划完成修正版实机复测并确认`3B79.0`验收通过。

## 3B80.0序号56顺序符文与首道扩散闪电（已验收关闭）

- 身份：56，Key`47aad7887d787ed46a1799a73e4e4fd2`，Prefab路径
  `Assets/Prefabs/Enemies/DLC/Enemy Winter Quad Lightning Summoner.prefab`。
- Canonical Prefab位于`c6b33e91dc362ec85a9d8300e715a0f6.bundle`；根对象
  `Enemy Winter Quad Lightning Summoner`PathID`-6830620649455410620`，
  Transform PathID`-4398220651649376790`且`m_Father=0`。
- 根行为组件PathID`5631035751953985247`，根`m_Script`为FileID`1`、
  PathID`1700042611844101314`；MonoScript精确解析为
  `EnemyQuadLightning`、命名空间空、`Assembly-CSharp`。
- Prefab的`directionalArrows[0..3]`对应四个`Aiming`方向预警；
  `runes`对应含`RuneParticle_01..08`的符文圆粒子。
- 原生`LightningAttack(BeamPattern)`在同一帧创建四条方向束；横纵方向数组为
  `up/down/right/left`，斜向为`NE/SE/SW/NW`。
- 新实现只替换精确56的`LightningAttack`启动：横纵按`[0,2,1,3]`，即
  上、右、下、左顺时针；斜向按`[0,3,2,1]`，即右上、左上、左下、右下
  逆时针。每次只点亮当前方向预警。
- 首道保持原生总前摇`1.0s`，后续每道立即切换预警并等待`0.25s`后释放，
  四道方向束的释放间隔均为`0.25s`。
- 每道继续调用五次原生`ArrowLightningBeam.CreateBeam`形成原生5层厚度；
  长度`10`、宽度`0.75`、束持续`0.5s`、束前摇`0.5s`、阵营和Owner沿用原生。
- 仅第一道放电时在56当前位置调用一次`LightningRingExplosion`：扩张速度
  `5.0`、最大半径`6.5`、玩家伤害`1.0`、Owner为56；后三道不重复生成。
- 敌人禁用、血战关闭和插件关闭时停止自定义协程并关闭全部方向预警。
- 2026-11-15 14:10 Release构建：插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标271项通过；成品IL确认机制引用精确`EnemyQuadLightning`、
  `ArrowLightningBeam.CreateBeam`、`LightningStrikeAttack`和
  `LightningRingExplosion.CreateExplosion`。
- 安装插件SHA-256：
  `9D193B997A1CDA2A4F6B2F575D7AA4082B157D8E764BFBD894EDC21C41C38444`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致。
- 首轮实机由策划完成：方向序列、`0.25s`间隔和首道唯一AOE均生效；反馈
  扩散速度偏慢。2026-11-15 14:10将扩张速度`1.0->5.0`后重新构建。
- 策划完成扩散速度修正版复测并确认`3B80.0`验收通过。

## 3B81.1序号53远程避战参数调整（已放弃，代码回退）

- 迭代3B81.0：移动速度改为原生`MaxChaseSpeed × SpeedMultiplier`，并在每次
  安全距离寻路前将`maxSpeed`恢复为原生`MaxChaseSpeed`。
- 避战紧急区改为`<3.0`或`>6.0`；攻击安全区`3.0-5.5`；游荡和重新定位
  目标半径均为`4.0-5.5`。
- 原生`LightningRingAttackState`触发冷却改为固定`7.0s`，不修改Prefab字段。
- 首轮实机日志保存为`ModDev/.test-captures/3b81.1-runtime.log`。日志证明：
  补丁已进入`ChaseTargetState.Update`，且出现`WanderHold/WanderMove`；问题
  不是补丁未加载。
- 日志中连续三次`native ring attack started`时间戳为
  `14:35:31.833`、`14:35:47.480`、`14:36:01.782`，实际间隔
  `15.647s`和`14.302s`；7秒门槛后仍被“必须刚好处于WanderHold”拖住。
- 追击观感根因：Hold只设置`CURRENT_STATE=Idle`，没有把Spine从原生
  `attack-move`切换回`idle`。
- 游荡不足根因：`WanderMove`因玩家移动每`0.2s`重选点并重置终点期限，
  长时间无法进入Hold。
- 修复版为空闲/移动模式显式播放`IdleAnimation`或
  `ElectrifiedMovingAnimation`，同步Idle/Moving状态。
- 游荡路径只在无路径或无进展时刷新；重新定位仍按玩家移动刷新。
- 攻击改为独立`NextRingAttackAt`计时，7秒到期且距离在`3.0-5.5`内即可从
  任一安全区移动状态切入原生闪电环，不再要求刚好处于Hold。
- 受击、死亡、禁用、离战和插件关闭继续执行3B81.0清理规则；受击保留原生击退。
- 第二轮实机追加日志证明：高命中期间`reason=hit`在数十毫秒到数百毫秒内重复，
  每次命中都重置游荡状态并清空路径，是“实际不游荡”的直接原因。
- 同一日志在`2.96-3.01`之间反复切换`Reposition/WanderHold`，内边界缺少滞回。
- 该轮12个有效攻击间隔均约为`7.000-8.440s`，7秒冷却门槛本身正常；旧会话与
  新会话之间出现一次`500.634s`间隔，属于两次测试会话拼接，不是单次CD。
- 修复版命中只清除当前路径目标，不再重置安全区模式；受击期间依赖原生
  `DisableForces`暂停，恢复后继续游荡。
- 重新定位退出区增加滞回为`3.4-5.4`，紧急区仍为`<3.0`/`>6.0`，攻击安全区
  仍为`3.0-5.5`。
- 新增最多12次命中来源日志和每次换点的`wander target/reposition target`
  起止坐标，后续可直接区分玩家连续攻击、自我伤害和路径未移动。
- 第三轮实机坐标日志确认命中来源全部为`PlayerPrefab(Clone)`的
  `Melee/Heavy`，没有闪电环误伤；高频命中是玩家实际攻击。
- 53坐标确实变化，例如`(993.49,1001.34)->(990.37,1000.88)`，但路径目标
  每`0.2-0.6s`重选，持续折返，观感仍是追击而非游荡。
- 另记录`(994.13,1000.47)`连续约5秒坐标不变，同时每`0.2s`重设路径；
  说明频繁路径覆盖会导致原生命令无法稳定执行。
- 修复版将游荡目标改为当前位置附近的随机步进`1.0-2.4`格，并限制终点仍
  处于玩家周围`4.0-5.5`。
- 路径刷新冷却`0.6s`、玩家移动刷新阈值`1.5`；重新定位连续`1.2s`无进展
  进入`Pinned`并停止`0.8s`后重试。Hold边界增加`0.35s`宽限。
- 2026-11-15 14:56 Release构建：插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标275项通过；另有1个运行时预检的私有嵌套目标。
- 安装插件SHA-256：
  `3258C2514DBE53A28847543F097E5A60B4CE580990DC8484F96B9B598D3D049F`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致；修复版未启动游戏，等待策划复测
  高命中下实际路径游荡、命中来源和约7秒攻击间隔。
- 2026-11-15策划明确放弃3B81系列；控制器源码、插件初始化/关闭、难度切换
  和项目编译项全部删除。53恢复完整原生追踪。

## 3B81.0序号53远程避战型安全距离（已放弃，代码回退）

- 身份：53，Key`b1f856bad41526440b6805d62d8c199e`，Prefab路径
  `Assets/Prefabs/Enemies/DLC/Enemy Winter Lightning Cross.prefab`。
- Canonical Prefab位于`c6b33e91dc362ec85a9d8300e715a0f6.bundle`；根对象
  `Enemy Winter Lightning Cross`PathID`234387891370259255`，
  Transform PathID`-4839924168838206661`且`m_Father=0`。
- 根行为组件PathID`-4527796117162731972`，根`m_Script`为FileID`1`、
  PathID`1837448306910529083`；MonoScript精确解析为
  `EnemyLightningCross`、命名空间空、`Assembly-CSharp`。
- Prefab原生值：`AttackDistance=1.5`、`AttackCooldown=1.0`、
  `TriggerDistance=4.5`、`MaxChaseSpeed=0.1`、
  `LightningExpansionSpeed=5.0`。
- 原生私有`ChaseTargetState.Update`每`0.2s`追向玩家，并在距离`<=1.5`时
  切入`LightningRingAttackState`；原生闪电环最大半径`6.5`，具备远程攻击能力。
- 直接复用3B45.0已验收安全距离参数：紧急区`<2.25`或`>5.75`、
  舒适区`2.75-5.25`、重新定位退出区`3.25-4.75`、游荡带`3.0-4.8`。
- 新增精确53控制器，手工Harmony Prefix接管
  `EnemyLightningCross+ChaseTargetState.Update`；只在血战、精确53、玩家目标、
  存活、非受击和`Idle/Moving`时控制，否则执行原生更新。
- 安全区内使用原生`givePath`、墙体探针、随机游荡和无进展重试；在Hold且原生
  攻击冷却完成时，通过反射切入私有`LightningRingAttackState`。
- 不修改53的`AttackDistance`、攻击动画、闪电环伤害、扩张速度或全局状态机。
- 受击、死亡、禁用、离战和插件关闭时清除临时路径、速度和安全距离状态。
- 运行追踪写入`ModDev/.test-captures/3b81.0-runtime.log`。
- 2026-11-15 14:23 Release构建：插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标275项通过；另有1个运行时预检的私有嵌套目标
  `EnemyLightningCross+ChaseTargetState.Update`。Mono.Cecil确认
  `parent`字段、`LightningRingAttackState`、`SimpleStateMachine.SetState`、
  `GetCurrentState`和`lastAttackTimestamp`均存在。
- 安装插件SHA-256：
  `406D8BA855ED5E61188B2D6FBDA408AA14C51F1520A15A4EA4D381E23D5D7DAD`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致；尚未启动游戏，等待策划验证后撤、
  安全区游荡、远程闪电环攻击和恢复清理。

## AI任务暂停状态

- `3BAI2.3`停在第七修正版：已构建、未复测、未验收。
- 当前安装插件SHA-256：
  `9D193B997A1CDA2A4F6B2F575D7AA4082B157D8E764BFBD894EDC21C41C38444`。
- 当前安装版已回退3B81系列，`3BAI2.3`运行代码没有变化。
- 最近真实游戏测试针对上一安装版
  `904949C6803F5ED6867DD6E04DDDCA344C39C5BADA7F69A86013C7A25B3D61D2`。
- 恢复AI任务时从`TASKS/3BAI-HANDOFF.md`继续；当前优先处理`3BXX`系列。

## 3BAI2.3 AIGoat远程弹体移动优先避弹（七轮失败，第七修正版待复测）

- 2026-11-14 23:05完成首版远程弹体规划器：统一采集活动`Projectile`与
  `TennisBall`，预测线性、转向/追踪和网球三类运动。
- 规划周期`0.03s`，预测视野至少`0.75s`；移动候选为16方向×两档速度，
  用AI/弹体相对线段连续判距并检查测试房边界。
- 存在安全移动时直接移动且不请求翻滚；只有安全移动数为0时才评估16方向
  翻滚，且实际起滚仍由原生状态与`DodgeDelay`决定。
- 重新开放`GetDodgeButtonDown/Held`两个输入接口；其余40个按钮继续屏蔽。
- 规划器不读取敌人序号，不包含索敌、攻击、近战/AOE识别或伤害拦截。
- 2026-11-14 23:12首轮实机日志保存为
  `.test-captures/3bai2.3-runtime.pre-fix1.log`。
- 首轮日志记录了16次待机、9次安全移动、11次翻滚和7次最小伤害回退；
  连续出现`Move -> None -> Roll`，证明移动承诺被“停止安全”覆盖。
- `ArrowTurrets(Clone)`和`ArrowTurretsDogTurret 2(Clone)`共记录5次命中事件，
  均`rawDamage=0.0`、`hpDamageEvents=0`；只证明空间碰撞/受击回调，
  不能写成真实HP损失。
- 首次Coop生成曾记录`isGoat=False`；已改为等待新加入的`IsGoat=true`玩家。
- 48测试中单次AI Tick最大`35.2337ms`；已加入威胁宽相位过滤并移除无安全解
  时的第二次全候选扫描。
- 修复版加入移动承诺、`CanMove`控制状态门槛、原生剩余`DodgeDelay`、
  `0.03s`规划周期和命中时刻诊断。
- 23:33第二轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix2.log`；
  出现`rollSafe=0`仍执行`LeastDamageRoll`、边界`threatId=-1`混入子弹风险、
  单段移动持续约`1.89s`，首次生成仍出现`isGoat=False`。
- 第二轮53次决策变化中10次为翻滚，其中8次为`rollSafe=0`的
  `LeastDamageRoll`。
- 第二轮13次命中中6次是97近战本体、7次是炮塔投射物；全部`rawDamage=0`、
  `hpDamageEvents=0`。
- 第二修正版删除`LeastDamageRoll`，拆分子弹/边界碰撞，加入安全翻滚时机门槛、
  `0.18s`移动承诺上限、回退方向粘性和Coop山羊晚初始化归一化。
- 23:47第三轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix3.log`；
  `LeastDamageRoll`和错误山羊身份已消失，但移动候选仍按完整`0.75s`检查，
  `DelayRollMovement`与待机约每`0.03s`互换。
- 第三轮27,230帧中`rollDecisions=5`、`dodgeStarts=5`、`hitEvents=2`；
  两次均为炮塔投射物空间碰撞，`rawDamage=0`、`hpDamageEvents=0`。
- 第三修正版将移动候选窗口改为`0.18s + 2物理步`，翻滚窗口改为实际入口与
  时长；延迟翻滚移动增加3物理步最小执行承诺，并增加命中前最后决策日志。
- 00:00第四轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix4.log`；
  仅2次Roll、10次命中，命中前多数为
  `lastMoveSafe=0,lastRollSafe=0,lastReason=LeastDamageMovement`。
- 根因是普通`Projectile`在原生`Dodging`期间会忽略碰撞，而规划器仍将翻滚
  期间的弹体重叠算作失败；第四修正版只检查起滚前与翻滚结束后的普通弹暴露，
  `TennisBall`仍全程检查，并删除`DelayRollMovement`。
- 00:11第五轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix5.log`；
  20次Roll决策、23次实际起滚，但仍有12次零伤害炮塔命中。
- 第五轮命中前均为`moveSafe=0,rollSafe=0`；标准`0.3s`翻滚无完整安全窗口。
  第五修正版在标准无解时评估按住到原生`DodgeMaxDuration=0.5s`的延长翻滚。
- 00:26第六轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix6.log`；
  多次`SafeMovement, moveSafe=32`后待机并贴墙往复，命中均为零伤害碰撞。
- 第六修正版增加墙体探针：移动距离取
  `max(2×角色半径, 最大移速×0.18s)`，并对候选末位置/探针离墙距离加分，
  决策日志输出位置和`wallClearance`。
- 00:33第七轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix7.log`；
  墙体探针生效但安全候选仍偏好更近墙方向，5次命中均为零伤害碰撞。
- 第七修正版将离墙裕量作为安全候选首要比较项；差距超过`0.12`时优先更靠
  房间内部的方向，待机/无解分支也记录真实离墙距离。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标265项通过。
- 安装插件SHA-256：
  `1512C87A9243DE98ABC599AFAF1FD7C96DC4F28500341B253F4DA9FEA4D99A3D`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 成品确认规划器、威胁快照、移动输入和翻滚按下/按住补丁存在；旧行为树、
  危险缓存和AI伤害拦截类型仍不存在。
- 第七修正版未启动游戏；等待策划先验证墙角脱困，再验证交叉弹。

## 3BAI2.2 AIGoat移动专用干净基线（已验收关闭）

- 2026-11-14 22:48按策划要求停用AIGoat全部战斗与自动避险代码，只保留移动、
  生成/关闭、生命和基础诊断。
- 旧控制器、行为树、危险缓存整体置于`#if false`；活动控制器不包含索敌、
  攻击、翻滚、连段、武器维护、危险扫描或伤害拦截。
- 主移动轴继续使用`SetMovement`/`StopMovement`；非移动按键在输入源层对
  AIGoat返回未按下。生成后默认静止，等待后续避弹算法驱动。
- 保留`AI hit event`和`AI HP loss`；移动专用`Runtime summary`只报告帧时间、
  命中事件、真实HP损失和累计损失。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标263项通过。
- 安装插件SHA-256：
  `DD450AACC3D32351A0AAA396B802F08A7B553B03DD033F1CA1F9DEF03C60661A`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致；成品只剩移动专用AIGoat控制器，
  旧行为树、危险缓存和伤害拦截补丁类型均不存在。
- 2026-11-14策划确认生成、关闭、静止、按键隔离和真实HP损失验收通过。

## 3BAI2.0 AIGoat斧头版（已构建待实机）

- 2026-11-14 22:03策划决定放弃AIGoat重击格挡方案，不继续修补输入锁存、
  看门狗或格挡特效。
- AIGoat改为生成时装备1级斧，并以`0.5s`周期维持斧头；外部换武器后恢复为
  斧。玩家剑重击强化不受影响。
- 已删除AIGoat中的`SwordHeavyAttackMechanic`依赖、重击输入与看门狗、
  重击格挡伤害分支、格挡特效、`AI sword`日志、剑挥清弹补丁和对应统计。
- 近战威胁恢复为行为树接触前翻滚：攻击窗口内`ColliderEvents`、激活的
  `DamageCollider`和近距离敌方攻击状态都进入“躲碰撞攻击/躲近战”。
- 直接敌方近战伤害不再从`Health.DealDamage`入口取消；预测失败时允许正常
  受伤。投射物同样保留接触前翻滚策略。
- 重击按键补丁仅用于阻止玩家物理输入传到AIGoat，不代表AIGoat执行重击。
- 2026-11-14 22:03 Release构建成功；插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标278项通过。
- 安装插件SHA-256：
  `BF8EEB526784E005D02ED063B78ED071BD7FA24E1DD83FB996544B18901411FC`。
- 安装插件与`obj/Release`逐字节一致；成品IL中AIGoat控制器与行为树对
  `SwordHeavyAttackMechanic`、`RecordBlockedEnemyMelee`和
  `Swipe.DamageProjectiles`的引用均为0。
- 尚未启动游戏；等待策划验证斧头攻击、近战翻滚、97、100和48。

### 已撤销方案历史证据

- 21:25的97日志中4只97冲刺本体曾被剑格挡；反向弹同时受到Health拦截和AI
  剑挥清除。后续已移除投射物伤害入口拦截。
- 21:51重击格挡测试出现`heavyBlockRequests=1065`、`swordBlocks=2504`并
  停在`Attacking, charging=False`。该日志证明方案的输入与特效问题；22:03
  已整体撤回，不再作为当前行为定义。

- 2026-11-14 16:57最新实机日志保存为
  `.test-captures/3bai2.0-runtime.pre-fix5.log`，共150行。
- 目标过滤已生效：日志选择100根Health和48，未再选择`unit=False`的
  `Spine GameObject (Chaser)`子节点。
- 第一段汇总：`normalAttacks=45`、`comboFollowups=0`、`hazardDodges=175`、
  `dodgeStarts=161`、`comboRolls=0`、`hitEvents=19`、
  `hpDamageEvents=0`。过度躲避确实存在，且攻击连段未正常推进。
- 帧时间：`avgFrameMs=4.87`、`maxFrameMs=152.05`、
  `framesOver25Ms=50`、`framesOver50Ms=43`；AI Tick平均`0.0071ms`，
  最大`5.9271ms`。
- 最终17:00修复版取消100攻击动画的宽泛触发，将投射物窗口收紧到`0.22s`，
  迫击炮距落点`2.5`内触发，并在伤害结算前执行AI专用即时翻滚。
- 2026-11-14 16:44第四轮日志保存为
  `.test-captures/3bai2.0-runtime.pre-fix4.log`，共84行。
- `Target changed`确认100的`Spine GameObject (Chaser)`子节点为
  `unit=False`；上一版取消UnitObject门槛导致AI把这些分节/轨迹当作敌人追近。
- 48仍出现2次命中，原始伤害0、HP不变。旧投射物逻辑只按最近一发选择垂直
  方向，没有评估同一扇形内其他弹道。
- 最新版恢复“独立UnitObject战斗单位”通用门槛，48炮塔仍符合；
  对全部当前Projectile使用16个候选方向预测整段翻滚，选择碰撞最少、
  最小间距最大的方向。
- 每个敌方Health子树缓存`ColliderEvents`；攻击窗口启用的动态触发器按Bounds
  进入“躲碰撞攻击”，覆盖100体节尖刺，不依赖`DamageCollider`。
- 取消“看到任意攻击动画就闪避”的宽泛规则。100前摇期间可继续攻击；
  `Projectile`预测窗口收紧到`0.22s`，迫击炮在距落点`2.5`单位内触发。
- 新增AI专用结算前即时闪避：`Health.DealDamage`即将作用于AI时，取消本次
  结算并按来源反方向请求翻滚。仅处理敌方伤害，玩家来源和ForceKill不拦截。
- Runtime summary新增`imminentEvasions`；前12次记录来源和方向。
- 2026-11-14 16:36第三轮日志保存为
  `.test-captures/3bai2.0-runtime.pre-fix3.log`，共71行。
- 日志确认AI为`9999/9999`、`GodMode=None`、无永久invincible/untouchable。
- 毒区识别和`dodgePending=True`均出现，但等待起滚期间仍继续攻击，造成
  “在毒里打空气”。
- 48炮塔短时间产生7次`HitThrown`命中事件；旧版每帧清空`untouchable`
  删除了原生受击短暂保护，导致重复命中和快速连续受伤。
- 最新版在`dodgePending`期间增加“等待翻滚”最高优先级，停止选敌/攻击；
  生成后不再持续清空`untouchable`，保留原生受击保护。
- 可攻击目标排除invincible、untouchable、ImmuneToPlayer和Projectile类；
  目标变化前20次记录名称、HP、Inanimate/UnitObject和碰撞体半径。
- 目标半径改为优先Health自身碰撞体，避免炮塔装饰子碰撞体造成远距离空挥。
- 2026-11-14 16:17第二轮日志保存为
  `.test-captures/3bai2.0-runtime.pre-fix2.log`，共88行。
- 48身份链及Prefab Health字段确认其为Team2、`InanimateObject=1`；旧选敌
  的`!InanimateObject`过滤是AI不攻击48的直接原因。
- 日志12次命中事件来源为序号4、`Tennis Ball`和`Trap Poison(Clone)`，
  记录均为`damage=0.0`且AI状态为`Attacking`。这是结算前命中记录，不能证明
  实际HP下降；测试房可能不扣血。
- 最新版将日志拆成`hitEvents`与`hpDamageEvents/hpDamageTaken`，前12次伤害
  同时记录攻击来源、flags、AI状态、HP前值和真实HP差值。
- 按策划要求，AI山羊生命固定为`9999`，`DamageModifier=1`、
  `GodMode=None`、`invincible=false`、`untouchable=false`；AI专用立即伤害
  免伤补丁已移除。
- 选敌不再要求`UnitObject`或排除`InanimateObject`；所有存活Team2 Health
  都可成为目标。攻击距离改为目标非Trigger碰撞体表面距离，并加入1.5格目标粘性。
- 2026-11-14 15:49首轮AI2.0实机确认三个问题；原始日志保存为
  `.test-captures/3bai2.0-runtime.pre-fix1.log`。
- 首轮生成：`10×4`、`3×2`、`4×8`、`48`、`55×4`。运行汇总：
  `normalAttacks=77`、`comboRolls=28`、`comboFollowups=5`，
  说明23次攻击后摇取消没有成功起滚/接刀，和罚站反馈一致。
- 首轮帧时间：`avgFrameMs=4.20`、`maxFrameMs=133.66`、
  `framesOver25Ms=9`、`framesOver50Ms=6`、`avgAiTickMs=0.0043`、
  `maxAiTickMs=3.8071`；AI逻辑不是主要整帧峰值。
- 罚站根因：先停止攻击协程，再发送一帧翻滚输入；该输入被原生
  `DodgeDelay`或`RecoverFromAttack`门槛拒绝后，状态可停在
  `Attacking/CanBreak`或攻击动画末尾。
- 修复为持续翻滚请求，直到原生状态真正进入`Dodging`；成功起滚后才清除请求。
  增加`0.75s`卡死守护，超时退出`CanBreak`等待并恢复移动。
- 第二轮AI日志：`躲子弹4`、`躲近战55`、`躲预警圈13`、`待命14`，
  行为识别已生效；同时产生383行AI状态Info日志。
- 2026-11-14 15:20用户报告掉帧的日志已保存为
  `.test-captures/3bai1.1-runtime.log`：共442行，`[3BAI1.1]`383行，
  `[3BAI2.0]`0行，0 Error、1条主菜单按钮时序Warning。
- 同轮生成记录为`spawn 10 4`一次、`spawn 3 2`五次。当时安装的AI2.0 DLL
  时间戳为15:30，晚于该日志，故报告结果属于AI1.1，不是AI2.0回归。
- 性能假设：0.05s危险扫描周期执行4次`FindObjectsOfType`，近战判断重复
  查询Spine，行为切换无条件Info输出，造成GC和主线程I/O压力。
- 直线弹体改用原生`Projectile.Projectiles`静态列表。
- `MortarBomb`/`KnockableMortarBomb`预警使用OnEnable/OnDisable注册表；
  AI生成时只做一次活动对象重建。
- 每个敌人缓存`UnitObject`、DamageCollider数组和SkeletonAnimation，后续
  0.05s危险检查不再调用全局对象搜索或组件树查找。
- 行为动作每种只记录一次Info，目标变化只在Verbose开启时构造字符串。
- 动画名改为大小写不敏感查找，不再每帧调用`ToLowerInvariant`；死亡/未激活
  敌人不会创建组件缓存。
- 普通攻击进入`CanBreak`或`RecoverFromAttack`时请求侧向翻滚；翻滚开始
  0.04s后允许在Dodging状态请求下一次普通攻击，实现后摇取消连击。
- AI专用闪避冷却为`0.30s`，与原生翻滚收尾时长对齐。
- `TrapPoison`、`TrapLava`使用生命周期注册；毒池在碰撞体出生动画完成前也按
  世界边界提前规避。
- `TennisBall.TennisBalls`纳入感知；普通弹体预测半径`10`、危险带`1.45`、
  预测窗口`1.0s`。
- AI关闭时写一条`Runtime summary`，记录整帧平均/最大值、超过25ms/50ms
  的帧数、AI Tick平均值/最大值、普通攻击/后续接刀/危险闪避/后摇翻滚、
  实际起滚、卡死救援、命中事件、真实HP损失事件和累计HP损失。
- Release构建`0 warnings / 0 errors`；Harmony显式目标277项通过。
- 插件SHA-256：
  `3A84C831A02A9824479D7E930CC6BD0445D1D033D0C64620630DD8E30B2BB490`。
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装插件与`obj/Release`逐字节一致；未启动游戏。
- 待验证：危险请求次数较175显著下降、Target只选择`unit=True`独立单位、
  100前摇仍攻击、48可被攻击且实际掉血、
  AI为`9999/9999`但保留仅限受击后的原生短暂保护、
  `hitEvents=0`、`hpDamageEvents=0`、`comboRescues=0`。

## 3BAI1.1 AI Goat行为树战斗原型（近战/预警/全房间待复测）

- 新增最小行为树运行时和响应式优先级：
  躲弹 -> 攻击 -> 接近敌人 -> 跟随。
- 敌我感知以`Health.team2`为数据源，只选择激活、可受伤且带`UnitObject`的
  敌人；选敌频率`0.20s`，弹体扫描`0.08s`。
- AI 山羊在测试房自动装备1级剑并设置`PlayerWeapon.ForceWeapons=true`；
  关闭时恢复原值。
- 虚拟输入新增普通攻击与闪避；重击按下/保持固定为`false`，AI不施法、
  不拾取、不交互。
- 攻击和闪避请求安排到下一帧且只持续一帧，避免重复启动原生攻击协程。
- 测试房菜单显示AI当前行为：跟随、接近敌人、攻击、攻击中或躲子弹。
- 动作变化、目标变化、首次攻击请求和首次闪避请求写入`[3BAI1.1]`日志。
- Release构建`0 warnings / 0 errors`；Harmony显式目标268项通过。
- 插件SHA-256：
  `AEBE0E3E6B4890FB9C8C97C29382A8199037325825F246A60D789712EBAF8D89`。
- 安装插件与`obj/Release`逐字节一致；未启动游戏。
- 首轮实机日志确认选敌、接近、剑攻击和跟随正常；全场只出现1次躲子弹与
  首次闪避请求。
- 根因：原`CanRequestDodge()`只允许`Idle/Moving`，攻击状态中的威胁全部被
  门槛拒绝；不是原生翻滚补丁失效。
- 强化版检测到威胁时先调用`PlayerWeapon.StopAttackRoutine()`，允许从
  `Attacking/SignPostAttack/RecoverFromAttack/ChargingHeavyAttack`进入闪避。
- 扫描间隔改为`0.05s`、半径`7`、危险带`1.25`、预测窗口`0.80s`、冷却
  `0.55s`。
- 强化版Release构建`0 warnings / 0 errors`；插件SHA-256
  `E02A9DF7561444DA174D5527DF7D708EBABE6A5B02B3414925842315190FED2F`。
- 2026-11-14 15:04第二轮日志：子弹闪避动作12次，近战/预警圈闪避0次；
  因无目标回队产生44次“跟随”。
- 闪避感知扩展为：迫击炮预警圈 -> 敌方DamageCollider -> 近战攻击状态 ->
  直线Projectile。
- 预警圈读取`MortarBomb.TargetWarning`和
  `KnockableMortarBomb.TargetWarning`世界边界并保留安全边距。
- 近战碰撞器只接受已启用、非IgnorePlayer且父级Health为Team2的
  DamageCollider；近战状态覆盖前摇、攻击、蓄力和反击前摇。
- 近身`CustomAnimation`中动画名含attack/charge/impact/close-combat时也判定为
  近战威胁，覆盖序号10 `grunt-attack-charge2`前摇。
- 删除跟随叶子、玩家距离门槛和8格战斗拴绳；目标为测试房可行走边界内
  全部有效敌人，无目标时原地待命。
- 新版Release构建`0 warnings / 0 errors`；插件SHA-256
  `7B3B52808B8D11DC02CFDEA8662FF3536CE9FC8BE91B8ADE2EBCC1F8B8557BDB`。
- 待复测：近战前摇/碰撞器闪避、预警圈离开、全房间追敌、无敌人待命和离房清理。

## 当前构建

- 开发基线：`3BAI2.3` + `3B62.0` + `3B63.0`诊断 + `3B64.0` + `3B65.0` +
  `3B66.1` + `3B66.2` + `3B67.0` + `3B68.0` + `3B71.1` + `3B72.0` +
  `3B73.0` + `3B73.1` + `3B74.0` + `3B74.1` + `3B74.2` + `3B74.3` +
  `3B75.0` + `3B75.1` + `3B76.0` + `3B77.0` + `3B78.0` + `3B79.0` +
  `3B80.0`。
- 最后Release：2026-11-15 15:02；插件与patcher均`0 warnings / 0 errors`。
- Harmony显式目标271项通过；另含动态输入目标。
- 安装插件/patcher分别与`obj/Release`逐字节一致。
- 安装插件SHA-256：
  `9D193B997A1CDA2A4F6B2F575D7AA4082B157D8E764BFBD894EDC21C41C38444`
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`

## 3B76.0序号47碎甲后咬中反甲（已验收关闭）

2026-11-13 23:42完成实现与Release构建，尚未启动游戏。

- 身份：47 `Enemy Swordsman Wolf`，Key
  `96acd1e904126f647a80ab2af49b748b`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Swordsman Wolf.prefab`，根MonoScript
  `EnemySwordsmanWolf / Assembly-CSharp`。
- 原生碎甲入口确认为`OnDieEarly`：头盔飞出并销毁，皮肤切到
  `Wolf_Berserk`，开启狂暴、放大Spine并回满原生生命。
- 精确跟踪原生碎甲周期；`OnDamageTriggerEnter`只记录撕咬接触和伤害入队。
- 原生伤害以`dealDamageImmediately=false`进入`Health.damageEventQueue`，
  再由`Health.Update`用`dealDamageImmediately=true`实际结算。现在只在
  `Health.DealDamage`立即结算中确认“攻击者是精确47、目标玩家且HP下降”
  后执行反甲。
- 咬中后立即设置`health.HP=health.totalHP`并刷新HP条；同周期只消费一次。
- 咬中帧立即恢复满血、`Wolf_Swordsman`、普通速度/体型并关闭狂暴粒子。
- 穿甲时只调用原生`SimpleSpineFlash.FlashFillRed(1f)`，在47身上播放
  碎甲时的红白闪光，并重启47自带`rageParticle`全部子粒子0.7秒；
  反甲阶段不创建或播放任何飞出的头盔。
- 反甲完成后可再次触发原生碎甲和下一个反甲周期。
- 只过滤精确`Enemy Swordsman Wolf`，不处理`Enemy Swordsman Bell`及测试Prefab。
- Harmony相关5个精确目标；显式总计258项。成品包含
  `EnemySwordsmanWolf.OnEnable/OnDisable/OnDieEarly/OnDamageTriggerEnter`
  和`Health.DealDamage`。
- 安装插件SHA-256：
  `8E46FBF2E855786240150B626D577B63776F93C26F889FE242D3296276EFD035`。
- 运行日志：`.test-captures/3b76.0-runtime.log`。
- 首轮实测：碎甲与首次咬中回血触发；重击倒地造成短暂禁用，旧逻辑错误
  清空碎甲周期并恢复穿甲；咬中反甲协程完成但独立头盔视觉不可见。
- 修复：存活狂暴对象的短暂禁用不再清空周期；反甲视觉继承47角色layer，
  排序层置于角色上方10级，并增加可见性诊断和原生白光反馈。
- 旧日志：`.test-captures/3b76.0-runtime.pre-fix1.log`。
- 00:14曾改为独立头盔向外飞散特效；策划确认该方案仍错误。
- 00:19移除反甲头盔对象及所有移动/旋转/淡出表现，只在咬中穿甲时调用
  47身体原生的`FlashFillRed(1f)`碎甲闪光。前版日志保留为
  `.test-captures/3b76.0-runtime.pre-body-effect.log`。
- 00:24日志确认`bodyFlash=true`进入，但材质闪光在测试设置下不可见。
- 00:26增加47原生`rageParticle`全部子粒子短时重启0.7秒，保证身体位置
  有可见粒子爆发；旧日志保留为
  `.test-captures/3b76.0-runtime.pre-body-particle.log`。
- 00:37策划反馈存在未命中/未实际扣血仍反甲。00:38为
  `OnDamageTriggerEnter`增加HP前后快照，只有`afterHP < beforeHP`才消费
  反甲周期；没有扣血时记录`bite contact without HP loss`并保留周期。
- 旧日志保留为`.test-captures/3b76.0-runtime.pre-hp-gate.log`。
- 00:43正常地牢日志显示全部同步撕咬接触均为HP不变
  （`7->7`、`5->5`、`3->3`），但玩家随后实际从`7->5->3`；确认
  伤害在延迟队列结算，同步快照错位。
- 00:46改为监听`Health.DealDamage`实际结算，仍严格核对精确47攻击者与
  玩家HP下降。失败日志保留为
  `.test-captures/3b76.0-runtime.pre-deferred-damage.log`。
- 待验证：碎甲后未实际扣玩家血不反甲、实际扣血后满血穿甲与身体粒子、
  同周期不重复、再次碎甲循环、Bell变体隔离和离战清理。
- 2026-11-14 12:47策划确认实机验收通过，任务关闭。验收版本为上述延迟伤害
  实际结算版，安装插件SHA-256
  `8E46FBF2E855786240150B626D577B63776F93C26F889FE242D3296276EFD035`。

## 3B78.0序号83尖刺动画生命周期修复（已构建待实机）

- 图鉴序号83 `Enemy Forest Burrowing Spiker Worm Variant`，Key
  `2b11a445229cd2843a1a364908f82788`，根Prefab为
  `Assets/Prefabs/Enemies/Dungeon 3/Enemy Forest Burrowing Spiker Worm Variant.prefab`，
  根MonoScript`EnemyWormTurret / Assembly-CSharp`。
- 尖刺Prefab Key`610b7e08a728c654187c7ed6682af5ed`，路径
  `Assets/Resources_moved/Enemies/Dungeon 1/Enemy Forest Burrowing Spiker Worm Trail Swamp Variant.prefab`。
- 原生`SpawnTrails()`会设置
  `SimpleSpineDeactivateAfterPlay.RecycleOnComplete=true`；
  `GetSpawnSpike()`没有设置。尖刺Prefab序列化值为`false`，导致对象池复用
  时完成动画后可能残留可见状态。
- 83专用生成路径现在获取尖刺根上的生命周期组件并设置
  `RecycleOnComplete=true`；不全局修改该组件，不改变尖刺布局、伤害或时序。
- 已核对CR1差异：该文件相对`v0.2.0`只有`Debug.Log`到
  `Plugin.DebugLog`的日志门控，尖刺生命周期问题不是CR1逻辑修改造成的冲突。
- Release构建0警告0错误；Harmony显式目标278项通过。
- 安装插件SHA-256：
  `DD96579756BD19B865215EC0572F78352216C0FD9664FBE9082B25572C030AE7`，
  与`obj/Release`逐字节一致。
- 待验证：83连续攻击结束后无尖刺残留、对象池能够再次复用、普通轨迹尖刺
  和序号63不受影响。

## 3B77.0序号51自爆炸弹随机闪电替换（已验收关闭）

- 图鉴序号51 `Enemy Winter Exploding Dog`，Key
  `0b446540f56e52a4c985434b6394e0ef`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Winter Exploding Dog.prefab`。
- Prefab根MonoScript为`EnemyDog`，命名空间为空，程序集
  `Assembly-CSharp`；根组件字段确认`DiveBomb=1`、`DeathBombsToFire=3`。
- 原生自爆后炸弹入口为`EnemyDog.OnDie`；`DeathBombPrefab`实际指向
  `Assets/Prefabs/Enemies/Misc/Mortar Normal Bomb.prefab`。
- 每个自爆周期实例化3颗`MortarBomb`并调用原生`MortarBomb.Play`。
- 飞行闪电炸弹为Key`4f42214ca5e1b8747935a3a6a50e318e`对应的
  `Assets/Prefabs/Enemies/Misc/Mortar Lightning Bomb.prefab`；根
  MonoScript为`LightningRingMortar : MortarBomb / Assembly-CSharp`。
- 新增51专用`EnemyDog.OnDie`上下文，按`DeathBombsToFire`随机选择槽位。
- 选中槽位实例化原生`LightningRingMortar`，完整转交普通炸弹的发射起点、
  飞行时长、队伍、音效和父节点参数；另外两颗继续原生播放。
- 首次实现曾使用原地`BombLightning`，实机显示它直接出现在落点且无飞行动画。
  根因是该类没有`MoveRock`飞行阶段；现已停用该路线。
- 只过滤精确`Enemy Winter Exploding Dog`；49、50、55等其他
  `EnemyDog`变体不受影响。
- 51自爆同栈导致其他`EnemyDog`死亡时，外层槽位上下文在对方`OnDie`期间
  暂停，避免误计数或替换。
- Release构建0警告0错误；Harmony显式目标261项通过。新增
  `EnemyDog.OnEnable/OnDie`和`MortarBomb.Play`。
- 安装插件SHA-256：
  `F7B57FC9CD89678A00EE4AE0E139E9C3F2E093CB16B480A98747FC96BE1B`，
  与`obj/Release`逐字节一致。
- 待复测：闪电炸弹从起点完整飞行到落点、落地后原版AOE、每次2普通+1闪电、
  随机槽位和狗类变体隔离。
- 2026-11-14 19:25策划确认验收通过，任务关闭。

## 3B75.1序号57三种翻滚（已验收关闭）

2026-11-13 22:46完成实现与Release构建；22:49策划首轮实机未生效。
22:51完成目标名过滤修复并重新构建。

- 近战：精确`<CloseCombatAttack>d__20.MoveNext()`完成后触发`roll`。
- 投弹：`DoThrowMortar`登记本轮请求，`MortarBomb.Play`携带57 Health Owner
  时触发，避免原生投弹协程4秒尾段造成延迟。
- 逃离：57在Idle且玩家进入4单位范围时远离翻滚。
- 只有逃离触发写入`NextEscapeRollTime=Time.time+6`；近战/投弹触发不写入。
- 翻滚使用0.35秒固定目标点`Rigidbody2D.MovePosition`插值，目标距离2单位；
  随后0.30秒`roll-stop`。从开始到收势结束保持无敌，期间屏蔽新的近战和投弹。
- 插件初始化、血战开关、退出清理和目标实例过滤均已接线。
- 成品精确目标包含`EnemyScuttleSwiper.OnEnable/OnDisable`、
  `EnemyScuttleScout.CloseCombatAttack/ShouldMortar/DoThrowMortar`、
  `MortarBomb.Play`及`<CloseCombatAttack>d__20.MoveNext()`、
  `<DoThrowMortar>d__29.MoveNext()`。
- 首轮运行日志：模块初始化和57实例启用正常，`AfterMelee`补丁进入，
  但对象名`#57 Enemy Winter Scout`被身份门槛拒绝；根因是归一化未处理
  `#57 `前缀。原日志保留在
  `.test-captures/3b75.1-runtime.pre-fix.log`。
- 修复版归一化兼容`#57 `，拒绝日志拆分为具体模块/血战/身份/状态原因。
- 22:53复测确认三种翻滚均触发。逃离完成后的日志只显示6秒CD跳过，
  未再出现近战或投弹触发，说明原生其他行为停滞。
- 22:58优化版增加`ActiveRoutine`心跳快照与自动重启；完成翻滚后刷新目标和
  `IdleWait`。旧运行日志保留在
  `.test-captures/3b75.1-runtime.pre-optimization.log`。
- 23:05复测确认watchdog恢复原生AI有效，但每次翻滚实际距离仅
  `0.54-0.55`。Prefab线性阻尼为10，旧击退速度方案无法定距。
- 23:06改为固定起终点的`MovePosition`插值；旧日志保留在
  `.test-captures/3b75.1-runtime.pre-distance-fix.log`。
- 23:10-23:11最新日志审计：26次翻滚开始/完成一一配对，原生AI重启、
  拒绝和停止均为0；State、目标、IdleWait和MortarTimer持续正常。
  未发现异常冻结；4-4.6秒空档与待机、投弹冷却和投弹尾段相符。
- 翻滚距离23/26次为2.00；`0.11 / 1.60 / 1.79`三次受障碍/碰撞截停。
- Release构建`0 warnings / 0 errors`；显式目标253项通过；安装插件与
  `obj/Release`逐字节一致，SHA-256
  `B968F444D76D3851F46BE7D331BA672BE4D90956B57423E21BEC7DA13F6930E0`。
- 运行日志路径：`ModDev/.test-captures/3b75.1-runtime.log`。
- 验收：4单位逃离、2单位位移、全程无敌、原生行为恢复和6秒CD通过；
  策划已确认任务关闭。

## 3B75.0序号57美术资源静态审计（已验收关闭）

2026-11-13完成序号57 `Enemy Winter Scout`的主骨架、皮肤、当前动画和
候选闪避动画审计；策划已确认调查完成，任务关闭。未改玩法、未构建、
未启动游戏。

- 身份：57，Key`9b4c7cbafb099284da7a6d87c0312f66`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Winter Scout.prefab`，根MonoScript
  `EnemyWinterLightningScout / Assembly-CSharp`。
- 主Spine：`Human Enemy / Human.skel`，`Human_Atlas / Human.atlas`，
  纹理页`Human.png`（4096×2048）；默认皮肤`Wolf_Scout`，带盾皮肤
  `Wolf_Scout_Shield`。
- 共享骨架含38个皮肤、109个动画。57当前调用`idle`、`run`、
  `grunt-attack-charge2`、`grunt-attack-impact2`、`throw-bomb`，并由
  `HeadDirectionManager`在轨道1调用四向`Directions/direction-*`姿势。
- 当前未调用的重点资源：`roll`0.3333s、`roll-back`0.3333s、
  `roll-stop`0.5s、`dodge`0.5s、`dodge-attack-anticipate`1.3333s。
- `roll`/`roll-stop`被多种原生人类敌人用于移动位移收势；`dodge`/
  `dodge-attack-anticipate`由`EnemySwordsman.DodgeIE`用于受击闪避；
  `roll-back`在当前反编译程序集中没有直接调用点。
- `Wolf_Scout`皮肤按动作采样均得到10个可见槽位和非零边界；带盾皮肤
  为11个可见槽位，额外显示`Weapons/SmallShield`。
- `EnemyHasShield`配置为一层50%、二层100%刷新盾牌皮肤；57当前受击
  直接回`idle`，没有调用`hurt-front/back`。
- 死亡使用独立静态Sprite Prefab
  `Assets/Prefabs/Enemies/Dead Bodies/Dead Body - Wolf Scout.prefab`；
  预警图标使用独立`warning-icon_SkeletonData.asset`播放
  `warn-start/warn-stop`。
- 证据：`.test-captures/3b75.0-spine/action-report.json`（109项完整动画
  清单）、`Human.skel.skel`、`Human.atlas`。骨架SHA-256
  `CBF8857ACF0F2A039E7EB8EDA8E3328A61C2AEAC8DACB4F311AD3B284B4CDFD5`，
  Atlas SHA-256
  `6B98EA95B7EDD629F12D5793A123C11D734B0443E1D3709168DA5DDA6E67C9BC`。
- 结论：57确有未使用的翻滚和闪避资源，可在`Wolf_Scout`皮肤下播放；
  是否采用及具体行为需策划另立实现任务。

## 3B74.3测试房Boss地板替换（已撤回关闭）

2026-11-13 22:00根据策划反馈撤回Boss地板方案，恢复上一版方格地板并通过
助手实机验证。

- Boss Prefab内`Spriteshapes Ground`只有5个边界`SpriteShapeRenderer`；
  `Room Back Sprite`背景补齐后仍未达到可接受的正式Boss房间观感。
- 已删除Boss背景层、动态材质、按Boss地板渲染边界重定位出生点和镜头的逻辑。
- 已恢复64×64程序化方格地板、`Floor Tile n`生成和退出时
  `floorRoot`/Sprite/Texture销毁。
- 恢复`Ground/sortingOrder=1/z=0`排序。
- 不新增Harmony目标，总计仍为247项。
- 助手实机日志：生成288片方格，范围`(24.26, 47.74, 0.00)`，
  `sortingLayer=Ground`、`sortingOrder=1`、`z=0`；无异常。
- 证据：`.test-captures/3b74.3-reverted-floor.png`。

## 3B74.2序号55围攻半径与狼群死亡强化（已验收关闭）
## 3B74.2序号55围攻半径与狼群死亡强化

2026-11-13完成狼嚎定身、换房清BUFF和+15%速度修复；策划确认验收。

- 身份：55 `Enemy Winter Pack Dog`，Key
  `63b8ac9c9b1f843daab45ba68b8ba2b8`，根MonoScript
  `EnemyDogPack / Assembly-CSharp`。
- 原生`CircleRadius=3`、`PackCircleSpeed=2`、攻击调度5秒。
- 半径按50%扩大至4.5。
- 多只55同场时，每死亡1只，其余55停止围攻移动并逐个按队列播放原生
  `DoHowlRoutine`；结束后恢复围攻并应用`PackCircleSpeed × 1.15^层数`。
- 精确`PickNewAttackingDog`在层数大于0时使用`5 × 0.80^层数`，其余过滤和
  随机选狗逻辑沿用原生。
- 换房事件清除全部累计速度和层数，但保留`CircleRadius=4.5`。
- 若换房发生在狼嚎期间，停止当前狼嚎协程并恢复围攻，避免下一房间沿用定身。
- Harmony目标新增4项后总计247项通过。
- 日志写入`ModDev/.test-captures/3b74.2-runtime.log`。
- 验收：狼嚎定身、强化累计、换房清BUFF、半径保留和离战恢复通过，任务关闭。

## 3B74.1测试房“开关Object”按钮（已验收关闭）

2026-11-13 18:53构建完成；策划确认按钮、数字6和对象切换通过。

- 测试房菜单底部新增原生`MMButton`，点击与主键盘/小键盘数字6调用同一
  `TestRoomController.ToggleTestObjects`。
- 统一控制近战假人`dummyRoot`、远程假人`rangedDummyRoot`和包含7把武器的
  `pickupRoot`。
- 使用根对象`SetActive`切换并保留同一批对象；武器拾取后的延迟重建会应用
  当前隐藏状态。
- 正式地牢调试菜单不创建该按钮；对象未创建时按钮自动不可用。
- 不新增Harmony目标，总计仍为243项。
- 验收：两个假人、全部武器、武器重建隐藏状态和正式菜单隔离通过，任务关闭。

## 3B74.0序号48轴对称镜像弹道

2026-11-13 18:38构建完成，尚未实机验证。

- 身份：48 `Trap Wolf Turret`，Key
  `6be4bf000527c7341beffa3495bd85ac`，Prefab
  `Assets/Prefabs/Enemies/DLC/Trap Wolf Turret.prefab`，根MonoScript
  `EnemyWolfTurret / Assembly-CSharp`。
- 当前Pattern每轮30发、间隔0.05秒、`rowAngle=180`、`AlternateShots=true`；
  原生每次攻击只生成当前侧别曲线。
- Patch精确`EnemyWolfTurret.SpawnArrowPair`，先执行原生当前侧，再翻转
  `AlternateShotSide`执行原生镜像侧；新增弹道的生成偏移和曲线角度均取反。
- 两条弹道复用原生Projectile Prefab、目标位置、Owner、ParentSpine、Team、
  AttackFlags、速度、伤害、曲线和动画。
- Harmony目标新增1项后总计243项通过。
- 日志写入`ModDev/.test-captures/3b74.0-runtime.log`。
- 待验证：同轮双曲线、镜像轴对称、原参数一致、玩家包围感和离战恢复。

## 3B73.1序号41火焰与迫击炮落火（已验收关闭）

2026-11-13 00:02完成近战还原优化；策划确认验收。

- 身份：41 `Enemy Lava Snail Big`，Key
  `81958f02a5d0de3478562f1459337e41`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Lava Snail Big.prefab`，根MonoScript
  `EnemyLavaSnailBig / Assembly-CSharp`。
- 40/41共享火焰生命周期机制已泛化；41路径、近战和迫击炮生成的`TrapLava`
  均取消原生寿命并在精确41 `OnDie`时清理。
- 目标射击替换协程保留原17颗、动画、音效、散布和冷却，并补齐每颗
  `GrenadeBullet`的41 Owner；轰炸30颗沿用原生Owner。
- `GrenadeBullet.DoCollision`后仅对41炮弹生成落火，Prefab取自41
  `LavaTrail`，与路径火焰同尺寸。
- `GrenadeBullet.OnEnable`清空池中上一轮Owner，避免池复用后继承41归属。
- 已删除41 `MeleeAttackRoutine`覆盖，近战恢复原生单次行为。
- Harmony目标新增4项后总计242项通过。
- 日志写入`ModDev/.test-captures/3b73.1-runtime.log`，记录迫击炮落火。
- 验收：41火焰生命周期、迫击炮落火、原生近战恢复和其他来源隔离通过，
  任务关闭。

## 3B73.0序号40路径火焰持续到该40死亡或合体（已验收关闭）

2026-11-12首轮实机后完成两项修复；策划确认验收。

- 身份：40 `Enemy Lava Snail`，Key
  `a80546ec19e24f243a96d6d4ad2b0388`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Lava Snail.prefab`，根MonoScript
  `EnemyLavaSnail / Assembly-CSharp`。
- 路径生成器：40子对象`LavaTrail`，调用`TrapLava.CreateLava`；Prefab
  `Trap Lava Big`根类`TrapLava / Assembly-CSharp`，默认寿命`7.5s`。
- `AreaBurnTick.SetOwner`后仅识别拥有者为精确`EnemyLavaSnail`的火焰实例，
  将实例`lifetime`设为`-1`并挂接内部标记。
- 精确`EnemyLavaSnail.OnDie`和`StartMerge`后停止该40全部路径火焰伤害，
  调用原生`DespawnLava`淡出回收，同时关闭该40的`LavaTrail`生成器。
- 首轮日志记录696次火焰登记，死亡时请求清理625片，无error/exception；
  实际问题是`DisableDamage`会停用火焰根对象，导致1秒视觉动画瞬间跳过。
- 修复版死亡清理改为只禁用`ColliderEvents`组件，保持火焰根对象激活；
  合体双方40在`StartMerge`时分别清理旧火焰。
- 41、其他40和其他来源`TrapLava`不进入本机制；池回收恢复原生寿命。
- 保留原生换房清理，并在离战/插件关闭时清理登记火焰。
- Harmony目标新增3项后总计238项通过。
- 日志写入`ModDev/.test-captures/3b73.0-runtime.log`，记录register、
  ownerClear、despawn和clearAll。
- 验收：死亡清除恢复原生淡出，合体不再永久残留；任务关闭。

## 3B72.0序号28五连炸弹与砸地引爆（已验收关闭）

2026-11-12构建与实机日志验证完成；策划确认高强爆占比、多28同步集中爆炸和
随机落点被原生投掷校准拉近均为设计内表现，任务验收关闭。

- 身份：28 `Enemy Bulb Lamb`，Key
  `346c8af64d6ba4e4a867f03c02a6fd2d`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Bulb Lamb.prefab`，根MonoScript
  `EnemyBulbLamb / Assembly-CSharp`。
- 炸弹：GameObject`Mortar BulbLamb Organ`，Bundle
  `8255217b7ddb25794dc92dc804ee9f40.bundle`，根类
  `KnockableMortarBomb / Assembly-CSharp`。
- 替换原生`ShootProjectileRoutine`：先播放一次攻击动画与音效，等待原生
  `delayBeforeShot`前摇结束后，同帧生成5颗炸弹，修复动画时序倒置。
- 首轮实机反馈五连落点过于规律。22:54改为每颗炸弹在28自身5单位圆内独立
  随机采样，保留最小间距0.8单位；测试房跳过主岛落点收敛。
- 每颗在`SpawnBomb`前写入独立`Random.Range(0f,10f)`落地后爆炸延迟，调用后
  恢复原值。
- 28实例`slamBombSpawnCount 1->0`，砸地不再额外生成炸弹。
- 28生成的炸弹添加内部标记；在砸地实际落地时点仅筛选带标记且已经落地的
  存活炸弹，调用原生`DelayedExplodeCharge`立即引爆。仍在飞行的炸弹不被
  强制引爆，避免落地前出现瞬爆伤害。
- 每个28挂接5秒周期组件；无攻击动画且计时到期时启动原生砸地，任意砸地都会
  重置周期。
- 强制爆炸期间避免当前砸地协程被`OnProjectileDestroyed`提前结束；非28炸弹
  不带标记，不会被引爆。
- 8个28/炸弹相关Harmony目标通过预检：`OnEnable`、`OnDisable`、`AttackSlamRoutine`、
  `CleanupAttackState`、`ShootProjectileRoutine`、
  `ClampProjectileTargetPosition`、`SpawnBomb`、`Explosion.CreateExplosion`。
- 首轮`3b72.0-runtime.log`证明砸地曾强制引爆生成后仅0.217-0.378秒的空中
  炸弹，而原生轨迹为0.75秒；22:54版本增加落地状态门槛。
- 炸弹日志写入`ModDev/.test-captures/3b72.0-runtime.log`，记录spawn、land、
  explode、落点距28距离、砸地跳过的空中炸弹数和`forced=true/false`。
- 待验证：随机落点分布与5单位上限、砸地不引爆空中炸弹、同帧五发、
  0-10秒随机延迟、无砸地新弹、5秒周期、非28隔离和性能。
- 2026-11-12 22:57-22:58日志审计：新版本285次spawn、285次land、285次
  explode一一配对，无重复实例，无错误/异常；120颗空中炸弹在19次砸地中被
  跳过。所有被强爆的251颗均已有落地记录，强制引爆时距落地至少0.045秒，
  未复现空中提前爆炸。
- 同一日志显示251/285（88.1%）炸弹由砸地强爆，自然计时仅34颗；多只28
  同步砸地时曾在约40ms内连续引爆23颗。落点距离为2.507-4.999单位，无越界；
  但原生投掷校准后部分同组落点最近仅约0.25单位，最小间距下限0.8未在最终
  落点中保持。以上作为待策划判断的平衡与可读性风险，不写成任务失败。

## 3B71.1序号27回旋镖血液轨迹

2026-11-12构建完成，尚未实机验证。

- 身份：27 `Enemy Boomerang Hopper`，Key
  `4aa72eafc7b0b824a879ff5bd0e4d4ec`，Prefab
  `Assets/Prefabs/Enemies/DLC/Enemy Boomerang Hopper.prefab`，根MonoScript
  `EnemyBoomerangHopper / Assembly-CSharp`。
- 回旋镖：Key`7e299b084c44c634eafc5905e7809d88`，Prefab
  `Assets/Prefabs/Enemies/Weapons/Arrow Boomerang Hopper.prefab`，根类
  `Projectile / Assembly-CSharp`。
- 成品Harmony目标为`EnemyBoomerangHopper.ThrowBoomerang`；通过精确
  `currentBoomerang`字段取得投掷物。
- 轨迹每`0.20s`且至少移动`0.40`格生成一片血液区；每片沿用原生
  `TrapPoison`碰撞/毒伤，寿命`4s`、缩放`1.10`。
- 视觉复制`Goop Blood/Graphics`并只作用于27生成的实例；池复用时恢复原生
  毒区视觉、寿命与缩放。
- Release构建0警告0错误，Harmony显式目标226项通过，安装DLL与构建产物一致。
- 首次实机未生效；BepInEx日志确认插件、测试房和`spawn 27`成功，但详细
  3B71.1层级缺失。
- 21:38诊断版本新增独立`3b71.1-runtime.log`，区分插件初始化、27 OnEnable、
  ThrowBoomerang前/后、资源加载、轨迹Update、岛内门槛和首次生成。
- 21:39-21:41复测日志确认补丁、资源、轨迹全部进入，失败原因为测试房坐标
  `(993.5, 996.5)`被`BiomeGenerator.PointWithinIsland`拒绝。
- 21:42修复版在测试房改用`TryGetWalkableBounds`，正常地牢保留原生岛内判断；
  构建0警告0错误，Harmony显式目标227项，安装DLL与产物一致。
- 2026-11-12 21:45测试房复测：27 OnEnable、ThrowBoomerang、资源与轨迹均正常；
  第一片血池成功生成于`(994.74, 997.01)`，寿命`4s`、缩放`1.10`，但画面
  不可见。
- 同日正常地牢复测：血液轨迹显示正常，策划明确验收。
- 最终原因：`ObjectPool.Spawn`使用`transform.localPosition = position`；
  原生`TrapPoison.CreatePoison`之后会把世界坐标重新写回，本实现遗漏该步。
  测试房父节点约在`(1000,1000)`，血池实际被放到约`(1994,1997)`而离开镜头。
  正常地牢父节点接近原点，所以正式玩法显示正常。
- 按策划要求停止修改，任务验收关闭。

## 3B71.0持续伤害区域静态调查（已验收关闭）

2026-11-12完成，未修改可执行代码，无需构建，未启动游戏。策划已确认调查
结论与可行性评估可验收。

- 原生毒区：Key`3044224ac38fd07418983f78e09ccbfd`，Prefab
  `Assets/Prefabs/Enemies/Misc/Trap Poison.prefab`，Bundle
  `c6b33e91dc362ec85a9d8300e715a0f6.bundle`，根类
  `TrapPoison / Assembly-CSharp`；进入`AddPoison`，离开`RemovePoison`。
- 原生熔岩区：Key`72cf3cf581c1a054a80ade1222497052`，Prefab
  `Assets/Prefabs/Enemies/Misc/Trap Lava Big.prefab`，Bundle同上，
  根类`TrapLava`，伤害组件`AreaBurnTick`。
- 血液地面`Goop Blood`：Key`decbf02db0606f645a666ce9e8984940`，Prefab
  `Assets/Prefabs/Enemies/Misc/Goop Blood.prefab`，Bundle
  `758080a3e6090e4ce9c0f490781df6b5.bundle`，类
  `GoopBlood / Assembly-CSharp`；Prefab无Collider，类无触发或伤害入口，
  当前反编译代码无生成调用点。
- 血墙：Key`af75796259a5d9a4986342276377e0eb`，Prefab
  `Assets/Prefabs/Structures/Other/Blood Wall.prefab`；由26号
  `EnemyBloodWaller`生成，并通过子对象`ColliderEvents`调用`DealDamage`。
  它是敌人攻击形成的可破坏墙，不是血液池。
- 结论：没有原生持续伤害血液地面区；复用毒区/熔岩区的碰撞与逻辑并替换
  `Goop Blood`视觉子树可行，但会继承毒或燃烧玩法语义。详细证据见
  `TASKS/3B71.0.md`。

## 3B69/70系列交付验收

2026-11-12策划确认以下图鉴与推荐强化方案交付物通过。验收不表示推荐强化
已经实现；具体实现须另立任务。

### 3B69.0大Boss/小Boss图鉴

- 7个大Boss、51个小Boss，共58项；4个工作表、4个筛选表、58张外观图。
- 资源审计66行；Addressable Key唯一，公式错误0项。
- 交付SHA-256：
  `B5834DE6DC5EE9254B6016D15186CBE757C32C1C3A2EFA9AE9CD8AD3F4438CC4`。

### 3B70.0毛纺图鉴

- 当前菜单31项：玩法/能力15、纯外观15、山羊形态1；另列4个休眠定义。
- 4个工作表、4个筛选表、31张真实图标；公式错误0项。
- 交付SHA-256：
  `594BED256F414F4777F2D642A13A9FD9AB8AE5CDCDF35B63C497CC72538392FB`。

### 3B70.1塔罗图鉴

- 104项代码定义，其中85项正式图鉴、19项非正式定义。
- 主表`A6:R110`，B列90张真实卡面；14项无可用卡面保持空白。
- 4个工作表、4个筛选表、90个图片对象；公式错误0项。
- 交付SHA-256：
  `6F0F2F290BAFE9165434772CF2F1A0007080A877DE2646E82895E8F8AE18B3E7`。

### 3B70.2圣物图鉴

- 85个`RelicType`值中，72个有实际`RelicData`资产并进入主图鉴。
- 普通38、祝福6、诅咒5、腐化8、合作5、DLC火焰/冰霜10。
- 主表`A6:Q78`，72张真实图标；资源审计85行、21条推荐方案。
- 公式错误0项，原生媒体文件72个。
- 交付SHA-256：
  `88C869C30A60E1BE78A2EC240BC51C864CF6AC5B649860B2D1DEFEAB40A7FC94`。

## 其他近期验收

- `3B68.0`已通过：10前摇`0.5s`、炸弹组冷却`2.5s`、每组5颗、间隔`0.3s`、
  投掷动画`0.4s`。
- `3B67.0`已通过：69落地`0.01x`反比例恢复、`0.3s`结束、重叠重算。
- `3B66.2`已通过：64弹数16、GravSpeed`-9.6`、MoveSpeed`6`、Arc`30°`。
- `3B66.1`已通过：63距离`8-16`、等待`1s`、尖刺碰撞`0.8-2.8s`；
  65在玩家当前位置出土、等待`1.5s`。
- `3B65.0`已通过：正式地牢调试菜单、100%暴击与spawn控制台。
- `3BAI1.0`已通过：测试房AI山羊生成、关闭和约两格跟随。
- `3B62.0`已通过：70每轮5颗/速度9；71每轮24颗/15°；玩家命中不中断本轮。
- `3B60.2/3B60.3`已通过：100体节生命、毒区、命中退出与5秒逐节再生。

## 关键身份链

- 63：Key`4d3dd14b9706744a598560d205293075`，Prefab
  `Enemy Forest Burrowing Spiker Worm`，根类`EnemyWormTurret / Assembly-CSharp`。
- 64：Key`8c7b00f74009f4214b15fef408c9dcd8`，Prefab
  `Enemy Forest Burrowing Worm`，根类`EnemyWormTurret / Assembly-CSharp`。
- 65：Key`1e0c7395c2afd204896e220c1de4b2fa`，Prefab
  `Enemy Forest Burrowing Worm Chaser`，根类同上。
- 63/65共用`Enemy Forest Burrowing Spiker Worm Trail`；64使用原生
  `GrenadeBullet`射击流程。

## 当前风险

- `3B72.0`未实机：同帧五发负载、0-10秒随机爆炸、5秒周期砸地时序和性能未确认。
- `3B71.1`已验收：正常地牢可见且可用；测试房坐标偏移原因已查明但不修复。
- `3B71.1-DIAG`运行日志与诊断路径仍在，发布前需统一清理。
- `3B64.0`未实机：游戏原生难度即时变化，3BMod功能快照需重载存档后更新。
- `3B63.0`已终止、未验收：测试房土堆/尖刺可见性问题仍未解决。
- 63长尖刺受玩家约1秒无敌限制；持续站在同一段中不会连续扣血。
- 65远端目标每帧校正，可能出现加速/终点修正观感，且无额外A*绕障。
- 100仍受`EnablePausedEnemyPrototypes=true`控制。
- `EnableRuntimeTraces=true`产生大量日志，发布前需关闭并清理临时诊断。
- 正式调试菜单和测试房是开发功能，发布前必须屏蔽。
- 手柄导航、提示、焦点和物理设备回归尚未统一完成。

## 测试准备

- `EnableTestRoom=true`
- `EnableRuntimeTraces=true`
- `EnablePausedEnemyPrototypes=true`
- `EnableVerboseRuntimeLogs=false`

玩法测试由策划执行；助手不自行进入测试房、生成敌人、操作角色或读写正式存档。
