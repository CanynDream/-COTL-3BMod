# 3BAI2.1：远程弹体的“移动优先”AI避弹算法

状态：方案已由`3BAI2.3`实现首版，待实机验证

最后更新：2026-11-14 23:01（Asia/Shanghai）

## 目标

为AIGoat建立一套可解释、可验证的远程弹体威胁模型与避弹决策算法：
先用连续移动改变AI与弹道的相对关系，只有不存在足够安全的移动解时，最后才
选择翻滚。

本轮只交付算法、原理、取舍和评估，不写正式实现。

## 验收标准

- 明确区分当前“到达危险阈值后选一个翻滚方向”的做法与完整避弹规划。
- 给出一个可计算的多弹道危险判定，能够覆盖直线、角度递增、追踪和
  `TennisBall`四类当前已知远程运动。
- 给出移动候选、翻滚候选、安全判定、评分和最后兜底的完整决策顺序。
- 明确“移动安全时不得使用翻滚”的优先级，并保留无安全解时的翻滚路径。
- 对候选算法做成本、覆盖率、可解释性和实现复杂度比较，给出推荐方案。
- 记录静态证据、未知项、需要量化的参数以及后续实现前必须补的诊断。

上述标准只验收文档交付，不授权实现，也不代表任何实机效果已通过。

## 阻塞依赖

- 无；本任务可以先于`3BAI2.0`当轮实机结果独立审阅。

## 非目标

- 本任务不实现代码、不改行为树、不构建、不启动游戏。
- 本任务暂不解决近战、迫击炮落区、毒区、火区和其他AOE的统一避让。
- 不通过伤害结算入口取消远程伤害，不增加无敌、闪避帧或清弹捷径。
- 不按敌人序号、显示名或具体Boss写避弹分支。
- 不在本轮确定最终手感参数；参数必须有测量来源。

## 约束

- 方向由策划决定：移动优先，翻滚最后。
- 保留项目已有的弹道预测和翻滚请求抽象，不让具体敌人身份进入决策。
- 只改测试房AIGoat的原型行为；正式接入和双输入回归属于后续任务。
- 不覆盖或回退当前未提交工作。
- 不把“算法能找到一条路线”直接写成“游戏中一定不会受伤”。

## 结论摘要

推荐采用**移动优先的滚动时域避弹器**
（Move-First Receding-Horizon Evasion，暂称`MF-RHE`）：

1. 用统一的“运动威胁快照”读取全部当前远程弹体。
2. 对每条弹道按实际运动类型生成短时轨迹。
3. 用膨胀圆体与连续扫掠求最先接触时间、最小间距和危险区间。
4. 先枚举受角色速度、转向响应、边界与障碍约束的连续移动方案。
5. 只要存在满足安全裕量的移动方案，就选择其中路径代价最低者，不翻滚。
6. 只有没有任何安全移动方案，或剩余时间已不足以让移动生效时，才模拟并
   选择翻滚方案。
7. 决策保持短时承诺，只有当前方案失效或出现新的紧急接触时才提前重算，
   以避免左右抖动。

这套方案吸收了速度障碍、动态窗口和滚动时域控制的结构，但不直接照搬：
最终接触时间、运动禁止区和翻滚路径必须按本游戏已反编译的实际更新顺序
计算。

## 当前实现的静态事实

### 现有远程威胁分支

`TestRoomAiGoatBehaviorTree.cs`中的当前链路是：

1. 每`0.05s`扫描一次。
2. `Projectile.Projectiles`中的弹体先按当前`Angle`和
   `Speed * SpeedMultiplier`当作匀速直线。
3. 只有预计在`0.22s`内命中静止AI，或距离已小于`1.45`时，才进入危险集合。
4. 在16个圆周方向上评估一次固定长度翻滚。
5. 用`最小间距 - 碰撞数 * 1.45 + 轻微远离威胁中心`选择方向。
6. 一旦选出方向，行为树立即停止移动并请求翻滚。

`TennisBall`走单独分支，按`nav.forward`的当前朝向和距离触发。

### 当前实现的结构性缺口

| 缺口 | 具体表现 | 后果 |
|---|---|---|
| 没有移动候选 | 一旦判定危险，只调用停走和翻滚 | 无法先侧移、绕开或穿过弹幕空隙 |
| 阈值与动作能力脱节 | `0.22s`是固定值，没有与输入延迟、转向和翻滚起步比较 | 可能过早抖动，也可能来不及起滚 |
| 点对点近似 | AI和弹体都按点来计算，`1.45`是混合半径 | 碰撞体大小不同的弹体无法统一处理 |
| 候选视野不完整 | 第二层评估仍只接纳“当前会命中静止AI”的弹体 | 本来不命中、但会在移动后命中的弹体不会进入比较 |
| 快速翻滚模型失真 | 整个翻滚按恒定`max(6, DodgeSpeed*1.2)`直线位移预测 | 与原生先`1.2x`再回落到`DodgeSpeed`的速度曲线不一致 |
| 只检查终点边界 | `IsInsideTestRoom(endPosition)`只验证翻滚终点 | 路径中途可能穿墙或出界 |
| 忽略运动模型 | 只读取当前`Angle`，没有`AngleIncrement`、转向、噪声和追踪 | 曲线、追踪弹可能被错误预测为安全 |
| 无承诺机制 | 每次扫描重新求最优方向，没有方向粘性 | 对称弹幕中容易左右来回切换 |
| 翻滚不是通用免伤 | `TennisBall`用立即结算路径，绕过普通投射物的`Dodging`门槛 | 不能把“已进入翻滚”等同于对全部远程攻击免疫 |

## 原生机制的静态证据

### 翻滚能力

从`Assembly-CSharp.dll`反编译的`PlayerController`与`PlayerFarming`确认：

- `DodgeSpeed`默认`12`，`DodgeDuration`默认`0.3s`，
  `DodgeMaxDuration`默认`0.5s`，`DodgeDelay`默认`0.3s`。
- 真正进入`Dodging`时，初始速度是
  `DodgeSpeed * 1.2 * DodgeDistanceMultiplier * dodgeDistanceTrinket`。
- 翻滚期间速度不再保持恒定；`Dodging`更新中会把速度逐渐插值回`DodgeSpeed`。
- 翻滚会停止攻击协程、调用`ForgiveRecentDamage()`并设置新的`DodgeDelay`。
- `DodgeRoll()`有状态前提；`SignPostAttack`、`RecoverFromAttack`等状态可能
  暂时不能起滚，因此避弹算法必须同时考虑“什么时候能真正进入翻滚”。

所以，任何安全窗口都不能只写“距离小于某个值就滚”，而应至少考虑：

`威胁接触时间 > 翻滚输入到进入Dodging的延迟 + 实际翻滚路径所需时间`

### 弹体运动

`Projectile.FixedUpdate()`确认原生弹体包含以下状态：

- 匀速直线与加速/减速：`Speed`可在运行时变化。
- 角度递增：每个物理步执行`Angle += AngleIncrement`。
- 追踪：`homeInOnTarget`或`temporaryHomeInOnTarget`时调用
  `TurnTowardsTarget()`。
- 角噪声：`angleNoiseAmplitude`和`angleNoiseFrequency`会改变实际方向。
- 物理碰撞采用弹体半径内的圆形重叠检测。
- 普通`Projectile.OnRayEnter2D()`明确排除
  `CURRENT_STATE == Dodging`的目标。

`TennisBall.FixedUpdate()`确认：

- 始终读取`targetUnit`，每步朝目标`LookAt`并用`turnSpeed`插值转向。
- 速度会叠加`volleyBurst`，并随后续回球继续提高。
- 命中时直接调用`targetUnit.DealDamage(..., true, Melee, ...)`。
- `Health.DealDamage()`只在`dealDamageImmediately == false`时检查目标是否为
  `Dodging`；`TennisBall`传入`true`，因此绕开了这项常规翻滚判定。

结论：`Dodging`对普通`Projectile`是重要的运行时门槛，但对立即结算类远程
攻击不能当作通用免伤。避弹规划仍要以空间上真正离开危险区域为准。

### Unity物理能力

Unity官方文档把`Physics2D.CircleCast`定义为：用圆形对场景碰撞体进行扫掠，
返回首先接触的碰撞体。这一能力适合检查移动候选和翻滚候选是否会撞墙，
但它不会自动替我们预测其他动态弹体的未来轨迹。

因此，本方案采用：

- 对动态弹体：自行预测时间轨迹并做连续几何判定。
- 对静态墙体和房间边界：使用物理扫掠或等价的连续路径检查。

## 威胁快照

避弹模块的输入不读取敌人身份，只读取统一威胁数据：

```text
ThreatSnapshot
  Id
  Position
  Velocity
  Radius
  MotionKind
  MotionParameters
  OwnerTeam
  IsAlive
  Uncertainty
```

归一后的`MotionKind`：

| 类型 | 代表 | 预测方法 |
|---|---|---|
| 匀速直线 | 大多数普通箭与子弹 | 解析求最近点与接触时间 |
| 变速直线 | 加速、减速弹 | 按已知加速度分段或复用原生逐步推进 |
| 角速度变化 | `AngleIncrement`弹道 | 使用原生角度更新顺序逐步模拟 |
| 主动追踪 | `homeInOnTarget`、`TennisBall` | 在候选AI路径上闭环模拟转向 |
| 噪声弹道 | `angleNoise*` | 预测中保留已知噪声包络并扩大不确定半径 |
| 需要实例特判的行为 | 回旋镖、重生弹、特殊Boss | 先作为未分类威胁报告，不静默跳过 |

`Radius`应由角色有效碰撞半径、弹体有效半径和额外安全裕量组成：

```text
R_i = r_ai + r_projectile_i + m_safety_i
```

不能继续用同一个`1.45`混合半径代表所有组合。`m_safety_i`按可信度区分：
直线弹最低，追踪与噪声弹更高，未知弹道取保守上限并记录一次诊断。

## 连续危险判定

### 直线弹的解析解

设AI与弹体的相对位置为`q`、相对速度为`v = v_ai - v_projectile`，
膨胀半径为`R`，在恒定速度近似下：

```text
a = dot(v, v)
b = 2 * dot(q, v)
c = dot(q, q) - R * R
```

若`c <= 0`，当前已经重叠；否则解二次方程：

```text
discriminant = b*b - 4*a*c
```

- `discriminant < 0`：本次预测窗口内不会接触。
- `discriminant >= 0`：进入危险区间的时间为
  `(-b - sqrt(discriminant)) / (2a)`，离开时间为较大根。

同一算法也能给出最近点时间：

```text
t_closest = clamp(-dot(q, v) / dot(v, v), 0, horizon)
clearance = length(q + v * t_closest) - R
```

这比“当前方向横向偏差小于固定值”更完整，因为它同时考虑AI移动和弹体运动。

### 曲线与追踪弹的闭环预测

对非线性弹体，不为每种弹体复制一套公式，而是在规划的固定物理步长上执行：

1. 先用原生当前状态初始化。
2. AI按候选移动路径推进。
3. 弹体按反编译得到的更新顺序执行速度、转向、噪声和位置更新。
4. 每步用膨胀圆体判距。
5. 相邻两个采样点之间再做线段最近点检查，避免低帧率下穿模漏判。

追踪弹的预测必须使用候选AI路径作为每一帧目标。否则，用AI当前位置预测后
再选一个横向移动方向，会系统性低估追踪弹的转弯命中风险。

### 安全窗口不能是固定反应距离

每条威胁都可算出首个危险接触时间`t_hit`。规划时使用的视野应能覆盖两类动作：

```text
move_horizon =
  move_input_delay
  + steer_response_time
  + time_to_clear_threat
  + time_step_guard

roll_horizon =
  dodge_entry_delay
  + predicted_roll_duration
  + time_step_guard
```

每项都来自运行时参数或测量，不使用`0.22s`这类尚未与角色动作能力关联的
常数。开始防御的时机由“还需多少时间才能脱离危险”反推，而不是由距离或
固定倒计时猜测。

## 候选动作空间

### 移动候选

移动候选不是只保留“远离威胁中心”一个方向。推荐每轮生成：

- 当前移动方向。
- 朝战斗目标的方向。
- 每条主要威胁碰撞锥两侧的切线方向。
- 在期望方向附近保留一组固定角偏移，例如
  `0°, ±22.5°, ±45°, ±67.5°, ±90°, ±112.5°, ±135°, 180°`。
- `100%`、`70%`、`40%`三档移动速度；仅在已安全时考虑停止。

再用角色的动态窗口裁剪不可执行动作：

- 不能超过当前可达到的最大移动速度。
- 不能超过短线转向与加速能力允许的横向变化。
- 不能让候选路径穿过墙体或离开可行走区域。
- 已处于攻击或恢复状态时，要计入取消攻击所需响应。

候选角偏移是确定性的搜索网格，不是“随机试方向”。最终选择只依据仿真结果。

### 翻滚候选

翻滚只在移动候选全部失败后加入。翻滚方向至少包含：

- 每个主要碰撞锥的两侧切线方向。
- 当前候选安全间隙的中心方向。
- 在安全间隙附近细化的角度样本。
- `16`方向作为最低基线；狭窄弹幕下可提高到`24/32`，但必须有性能上限。

翻滚路径必须按实际曲线模拟：

1. 记录本次请求到真正进入`Dodging`的延迟。
2. 使用原生初始速度和逐步回落速度。
3. 检查整段路径，而不是只检查终点。
4. 检查翻滚终点是否仍有新的碰撞锥覆盖。
5. 检查完整翻滚期间会不会撞墙或被边界截停。

## 决策评分

推荐使用“先硬约束，再软评分”，避免用一个大而神秘的加权分数掩盖危险。

### 第一层：硬安全

一个候选`c`在规划视野`H`内安全，必须满足：

```text
for every threat i:
  no intersection between candidate path and expanded threat path
  and minimum clearance >= m_safety_i

for every static obstacle:
  swept candidate path does not intersect

for room bounds:
  entire candidate path remains inside walkable area
```

### 第二层：移动优先

```text
safeMoves = all movement candidates satisfying hard safety

if safeMoves is not empty:
    choose best safe move
    do not consider roll
```

在安全移动内部按以下顺序选择：

1. 更大的剩余安全裕量。
2. 更少的攻击取消与更短的控制中断。
3. 更接近当前战斗目标方向，减少纯逃离导致的输出损失。
4. 更小的方向与速度变化，减少抖动。
5. 与上一轮选择一致者优先，形成方向粘性。

### 第三层：翻滚兜底

```text
if safeMoves is empty:
    evaluate roll candidates with the same hard safety test

if safeRolls is not empty:
    choose the roll with maximum clearance, then shortest escape time
```

翻滚启动仍需通过原生状态门槛。若当前不能起滚，但很快可以起滚，则保持
最小风险的移动并等待可起滚时刻；不能把“请求已发出”当作“翻滚已成功”。

### 第四层：无完全安全解

若移动和翻滚都没有完全安全解：

1. 选择预计受伤次数最少、首次受伤时间最晚的方案。
2. 再比较预计伤害与攻击中断成本。
3. 记录`No collision-free evasion`和涉及的威胁ID、类型、时间、间距。
4. 允许正常受伤；不得在伤害结算入口偷偷取消。

这不是失败后随手选方向，而是在可证明无解时选择代价最小的可解释结果。

## 推荐算法伪代码

```text
DecideEvasion(agent, projectiles, walkability, controlState):
    threats = BuildSnapshots(projectiles, agent)
    threats = FilterByPlanningHorizon(threats)

    currentAction = ContinueCurrentControl()
    if IsHardSafe(currentAction, threats, walkability):
        return currentAction

    moveCandidates = BuildFeasibleMoveCandidates(agent, threats)
    safeMoves = [m for m in moveCandidates
                 if IsHardSafe(m, threats, walkability)]
    if safeMoves is not empty:
        return BestMove(safeMoves, previousDecision, combatGoal)

    rollCandidates = BuildRollCandidates(agent, threats)
    safeRolls = [r for r in rollCandidates
                 if IsHardSafe(r, threats, walkability)
                 and CanEventuallyEnterDodging(controlState)]
    if safeRolls is not empty:
        return BestRoll(safeRolls, previousDecision)

    return LeastDamageFallback(moveCandidates + rollCandidates, threats)
```

其中`IsHardSafe`必须使用同一条连续扫掠判据；移动方案和翻滚方案不能各自
使用不同宽松程度，否则“移动优先”会变成只是偏好而非可靠优先级。

## 承诺与去抖

只在每个AI Tick重新挑“当前最高分”会产生两种常见错误：

- 左右两个对称安全方向分数交替领先，角色原地抖动。
- 刚向一侧移动一次，下一帧又因威胁中心变化选择另一侧，反而进入弹幕。

推荐规则：

1. 选定动作后至少保持到下一物理步完成和首个输入生效。
2. 只要当前动作仍在硬安全集合内，就给予明显的连续性优势。
3. 当前动作首次变得不安全时立即重算，不受普通重算周期限制。
4. 新弹体预计接触时间小于当前动作的安全上限时立即重算。
5. 同一组对称威胁用“上一轮方向”作为决胜项，不引入随机数。

## 典型场景推演

| 场景 | 旧方案风险 | `MF-RHE`预期 |
|---|---|---|
| 单发直线弹横穿AI | 到`0.22s`后翻滚 | 提前横向移动，通常完全不翻滚 |
| 48双侧镜像弹道 | 只围绕会命中的单发选择方向，容易进入另一侧 | 同时预测双侧膨胀路径，优先寻找可通过的移动走廊 |
| 两条交叉弹 | 远离两弹中心的平均方向未必安全 | 直接判每条候选路径的首次接触，拒绝交叉点 |
| 靠近墙角的斜向弹 | 可能朝安全几何方向滚入墙 | 连续移动与翻滚全路径均检查墙体和边界 |
| 轻微微调即可避开的偏移弹 | 可能提前停攻击并翻滚 | 选择小角度改向，保持攻击或接近 |
| `TennisBall`追踪 | 只按当前朝向直线预测，可能误判安全 | 对候选移动闭环模拟追踪，必要时最后翻滚并检查真实空间间距 |
| 环形或扇形封路 | 单方向远离无法找到窄缝 | 比较所有候选走廊；无移动走廊才选翻滚 |
| 多个弹体同时逼近 | 当前固定冷却和单方向评分容易重复起滚 | 统一评分、方向承诺、只在真正紧急时改向 |

## 候选算法评估

| 方案 | 原理 | 优点 | 缺点 | 判断 |
|---|---|---|---|---|
| 最近威胁反向 | 远离威胁中心 | 最简单、最便宜 | 多弹道、追踪、墙角失效严重 | 只适合应急提示 |
| TTC垂直侧移 | 计算接触时间，向弹道法线移动 | 单发直线弹效果好 | 多威胁冲突、边界与追踪差 | 可作为移动候选之一 |
| 速度障碍VO | 把会导致碰撞的相对速度集合从可选速度中扣除 | 对直线弹解析、清楚、适合多威胁 | 需补加速度、转向、离散动作和曲线弹 | 作为核心几何基础 |
| 动态窗口DWA | 在当前可达速度窗口内采样，按安全与目标评分 | 天然尊重速度/加速度限制，易移动优先 | 需要好的轨迹预测与代价参数 | 作为移动层骨架 |
| 滚动时域优化 | 每次只执行短段，下一帧重算 | 对动态弹幕适应强，可组合多种动作 | 计算量和抖动需治理 | 作为外层控制 |
| 时空A*/MPC | 在时间展开网格中求长时最优路径 | 可处理复杂障碍与长期规划 | 实现、CPU和调参成本过高 | 本阶段不做 |
| 强化学习 | 从数据学习闪避策略 | 理论上可学复杂行为 | 数据、可解释性、回归稳定性不足 | 不适合作为首个可验证版本 |

推荐组合不是“再训练一个AI”，而是：

**VO式危险几何 + DWA式动态可行速度 + 滚动时域重算 + 最后翻滚兜底。**

这能保留可解释性：每次行动都可以回答“哪条弹、何时接触、候选是否安全、
为什么没走而是滚”。

## 性能设计

不能在每帧对所有弹体做全量高精度搜索。建议：

1. 威胁快照缓存`Projectile`/`TennisBall`的半径和运动类型，只在状态变化时
   重建。
2. 每`0.03-0.05s`做一次常规规划，物理步优先使用上一方案；接触时间越过
   紧急门槛时立即插入重算。
3. 先用直线解析式快速筛选，按首次接触时间保留最紧急的前若干威胁；曲线和
   追踪弹再做闭环模拟。
4. 移动候选先做8方向粗筛，再在最佳安全区间细化；不要始终跑32方向全精度。
5. 所有临时列表、威胁数组和距离结果复用固定缓冲区，避免每帧GC。
6. 记录规划次数、候选数、模拟步数、耗时分位数和无解次数，用数据决定是否
   扩大候选集。

首版性能目标暂定为：单AI规划平均不高于`0.2ms`、`p95`不高于`0.5ms`，
且常规规划不产生逐帧托管分配。该数字是实现验收目标，不是当前实测结论。

## 需要先量化的参数

以下不能凭经验直接写死，必须先由诊断或静态数据确定：

| 参数 | 用途 | 证据来源 |
|---|---|---|
| AI有效碰撞半径 | 计算膨胀半径 | 当前角色`CircleCollider2D` |
| 各类弹体有效半径 | 计算膨胀半径 | Prefab碰撞体、刷新时缓存 |
| 输入到实际移动响应 | 预测移动生效时间 | AI请求帧、速度/方向变化日志 |
| 请求到`Dodging`延迟 | 判断翻滚是否来得及 | `dodgePending`到 `Dodging`时间戳 |
| 原生翻滚速度曲线 | 精确模拟路径 | `PlayerController`参数和实测采样 |
| 各类曲线/追踪弹参数 | 闭环预测 | 原生字段和实际发射实例 |
| 安全裕量 | 吸收物理步和模型误差 | 静态几何计算加最小实机标定 |

只有当上述参数可读取和记录后，算法才具备“不是猜参数”的实现条件。

## 验证设计

实现阶段首轮不要直接生成大量敌人。先按能力等价类验证：

1. 单发直线弹：应优先移动，移动可行时不出现翻滚请求。
2. 多枚平行弹：应选择最宽安全走廊，不得只根据最近一发。
3. 48双侧镜像弹：必须同时评估两侧弹道，输出左右/前后移动或必要翻滚。
4. 交叉弹与扇形弹：移动路径必须避开所有预测轨迹。
5. 靠近墙边的斜向弹：移动与翻滚全路径不得越界。
6. 变速/角度递增弹：预测轨迹必须与实际转向方向一致。
7. `TennisBall`：必须按追踪路径和立即结算语义处理。
8. 攻击中遭遇弹体：先判断现有攻击状态能否移动；必要时取消攻击，翻滚仍为
   最后手段。
9. 环形封路：没有移动走廊时才会进入翻滚。
10. 无可行解：允许真实受伤，同时必须留下可解释失败诊断。

建议输出以下决策字段，便于实机核对：

```text
decision=Move|Roll|Wait|NoSafeSolution
reason=ClearPath|NoMoveCorridor|RollDeadline|UnknownThreat
threatIds
timeToContact
predictedMinClearance
candidateDirectionsEvaluated
selectedDirection
moveSafeCount
rollSafeCount
```

最终验收仍须由策划根据真实游戏表现确认；本次只验收算法文档。

## 已知风险

- 预测得再准也受帧步长、物理更新顺序和角色输入延迟影响，因此必须有连续
  扫掠和不确定裕量。
- `TennisBall`的立即结算路径不能依赖`Dodging`免伤，空间上未离开仍可能受伤。
- 追踪弹若每帧重新读AI位置，闭环预测会放大候选分支；需要限制预测步数并
  保证轻量。
- 只优先移动可能降低短时DPS；最终评分必须让移动候选保留战斗目标倾向，但
  防御安全高于攻击。
- 过度保守会频繁离开攻击范围；安全裕量必须可观测、可调、可回归。
- 未知特殊弹道不能默认安全；应记录一次未分类诊断，并使用保守模型。
- 目前没有游戏运行数据，不能声称任何场景已避开或已达到性能目标。

## 建议实施切片

后续实现拆成独立任务，不在本任务直接写代码：

1. `3BAI2.1.1`：统一远程威胁快照与直线弹连续碰撞判定。
2. `3BAI2.1.2`：移动候选和移动优先决策；翻滚保持现有兜底。
3. `3BAI2.1.3`：曲线、追踪、噪声弹的闭环预测。
4. `3BAI2.1.4`：翻滚路径精确模拟和最后兜底。
5. `3BAI2.1.5`：10场景静态/实机矩阵、性能与失败诊断收口。

## 需策划确认

1. 是否接受“VO几何 + 动态窗口 + 滚动时域”的推荐方向。
2. 移动安全但会远离敌人时，威胁解除后是否立即回切目标，还是保留更长的
   安全移动保持时间；两种选择都不提前翻滚。
3. 未知远程弹道默认采用“保守移动，仍无解才翻滚”还是更高的不确定裕量。
4. 是否把“10个远程威胁等价场景”作为实现任务的固定验收矩阵。

## 参考资料

外部资料只用于算法结构对照；游戏适配结论以本仓库反编译和静态审计为准。

- Fiorini, P.; Shiller, Z. *Motion Planning in Dynamic Environments Using
  Velocity Obstacles*. IJRR, 1998.
  DOI: [10.1177/027836499801700706](https://doi.org/10.1177/027836499801700706)
- Fox, D.; Burgard, W.; Thrun, S. *The Dynamic Window Approach to Collision
  Avoidance*. IEEE Robotics & Automation Magazine, 1997.
  DOI: [10.1109/100.580977](https://doi.org/10.1109/100.580977)
- van den Berg, J.; Guy, S.; Lin, M.; Manocha, D.
  *Reciprocal n-Body Collision Avoidance*. 2011.
  DOI: [10.1007/978-3-642-19457-3_1](https://doi.org/10.1007/978-3-642-19457-3_1)
- Unity Technologies. *Physics2D.CircleCast*.
  [官方文档](https://docs.unity3d.com/ScriptReference/Physics2D.CircleCast.html)

论文书目信息于2026-11-14通过Crossref核对。未把外部论文的机器人场景参数
直接当作本游戏参数。

## 当前状态

- 已完成静态代码审计、原生机制核对和算法比较。
- 首版由`3BAI2.3`实现：远程威胁快照、连续预测、移动优先、翻滚兜底和诊断。
- 当前仍只覆盖远程弹体；近战、AOE、障碍物和最终手感尚未实现。
- 未启动游戏，未产生实机验收证据。
