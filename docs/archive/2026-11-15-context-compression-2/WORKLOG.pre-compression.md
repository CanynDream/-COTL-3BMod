# 3BMod 开发工作日志

最后更新：2026-11-15 15:02（Asia/Shanghai）

本文件只保留近期历史；本次压缩前全文见
`docs/archive/2026-11-12-context-compression/WORKLOG.pre-compression.md`。

## 2026-11-15 15:02 - 回退并放弃3B81系列

- 策划明确要求回退3B81系列所有改动，放弃序号53这一版远程避战强化。
- 删除`EnemyLightningCrossRangedMechanic`，并移除插件初始化/关闭、难度切换
  和项目文件中的全部接入。
- 删除当前长期决策中的53远程避战规则及相关术语；任务文档保留为已放弃历史。
- 重建后Harmony显式目标恢复271项，插件SHA-256与3B80.0验收基线完全一致：
  `9D193B997A1CDA2A4F6B2F575D7AA4082B157D8E764BFBD894EDC21C41C38444`。
- patcher哈希仍为
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`一致；未启动游戏。

## 2026-11-15 14:56 - 修复3B81.1路径折返与同点重设

- 第三轮实机坐标日志确认命中来源全部为`PlayerPrefab(Clone)`的
  `Melee/Heavy`，没有闪电环误伤；53确实发生过位移。
- 真正问题是路线目标每`0.2-0.6s`重选，53在安全区不断折返；另有一次
  同一坐标约5秒不变但每`0.2s`重设路径，导致观感仍是追击且无游荡。
- 游荡改为在当前坐标附近随机步进`1.0-2.4`格，新位置必须仍在玩家周围
  `4.0-5.5`游荡带内。
- 路径刷新冷却改为`0.6s`、玩家移动阈值`1.5`；连续`1.2s`无进展进入
  `Pinned`，停止`0.8s`后换方向。Hold边界增加`0.35s`宽限。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标275项通过。
- 安装插件SHA-256：
  `3258C2514DBE53A28847543F097E5A60B4CE580990DC8484F96B9B598D3D049F`；
  与`obj/Release`一致。patcher哈希不变并与产物一致。
- 未启动游戏；等待策划复测不攻击/持续攻击两种场景。

## 2026-11-15 14:48 - 修复3B81.1高命中重置与边界抖动

- 第二轮实机日志确认：14:44:35至14:45:20出现大量高频`reason=hit`，每次命中
  都清空安全距离模式和路径，导致53无法完成实际游荡。
- 日志还显示距离在`2.96-3.01`间快速切换`Reposition/WanderHold`。
- 该轮12个有效攻击间隔约为`7.000-8.440s`，7秒攻击门槛已正常；日志中的
  `500.634s`是旧、新两次测试会话拼接，不是单次战斗冷却。
- 命中处理改为只清除当前路径目标，不重置安全区模式；原生`DisableForces`
  期间暂停控制，恢复后继续游荡。
- 重新定位退出区改为`3.4-5.4`形成内边界滞回；紧急区和攻击区参数不变。
- 新增最多12次`enemy hit observed`攻击来源/类型日志，以及每次换点的
  `wander target/reposition target`起止坐标。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标275项通过。
- 安装插件SHA-256：
  `342A3164E9CA705C25505A52ADCF018864662E38D4F4DB0E2B460B0FCCE990F7`；
  与`obj/Release`一致。patcher哈希不变并与产物一致。
- 未启动游戏；等待策划复测高命中下实际游荡和攻击来源。

## 2026-11-15 14:39 - 修复3B81.1追击动画与攻击CD延迟

- 首轮实机日志`3b81.1-runtime.log`证明补丁已接管追踪，并出现
  `WanderHold/WanderMove`；不是补丁未加载。
- 日志攻击时间戳为`14:35:31.833`、`14:35:47.480`、`14:36:01.782`，
  实际间隔`15.647s`和`14.302s`。
- 追击观感根因：Hold只设置`CURRENT_STATE=Idle`，未切换Spine动画，原生
  `attack-move`一直循环。
- 游荡不足根因：玩家移动触发`WanderMove`每`0.2s`重选点并重置终点期限。
- 攻击延迟根因：7秒已到期后仍要求刚好处在WanderHold，额外等待游荡周期。
- 修复为空闲/移动显式播放`idle/attack-move`并同步Idle/Moving状态。
- 游荡路径只在无路径或`0.4s`无进展时刷新，不再因玩家移动重置终点。
- 攻击采用独立`NextRingAttackAt`；7秒到期且处于`3.0-5.5`即可从任一安全区
  移动状态停下并切入原生闪电环。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标275项通过。
- 安装插件SHA-256：
  `D04318FBA12D4291674AEECD1B3715011959366D5888C1CDA83F526CDDC2663B`；
  与`obj/Release`一致。patcher哈希不变并与产物一致。
- 未启动游戏；等待策划复测Hold动画、可见游荡和7秒攻击间隔。

## 2026-11-15 14:33 - 构建3B81.1远程避战参数调整

- 53避战移动速度改为原生`MaxChaseSpeed × SpeedMultiplier`，安全距离寻路前
  将`maxSpeed`恢复为`MaxChaseSpeed`。
- 紧急区改为`<3.0`或`>6.0`；攻击安全区`3.0-5.5`；游荡和重新定位半径
  均为`4.0-5.5`。
- 原生闪电环攻击间隔改为固定`7s`；不修改Prefab冷却字段。
- 受击保留原生击退；死亡、禁用、离战和插件关闭继续清理临时控制。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标275项通过，
  另有1个手工预检私有嵌套目标。
- 安装插件SHA-256：
  `C68BF68E47F135D6C9B96E4292B4AA49124FC78AB508EABACE33F96A080D097B`；
  与`obj/Release`一致。patcher哈希不变并与产物一致。
- 未启动游戏；等待策划验证原生速度、距离边界和7秒攻击间隔。

## 2026-11-15 14:23 - 验收3B80.0并构建3B81.0

- 策划确认`3B80.0`扩散速度修正版验收通过并关闭。
- 新任务`3B81.0`：序号53的跟踪逻辑改为远程避战型，直接套用3B45.0已验收
  安全距离模块。
- 完成53身份链：Key`b1f856...` -> Canonical Bundle`c6b33...` ->
  根MonoScript`1837448306910529083` -> `EnemyLightningCross /
  Assembly-CSharp`。
- 原生私有`ChaseTargetState.Update`每`0.2s`追向玩家，距离`<=1.5`切换到
  `LightningRingAttackState`；闪电环最大半径`6.5`。
- 新实现直接复用3B45.0参数：紧急`2.25/5.75`、舒适`2.75/5.25`、
  重新定位退出`3.25/4.75`、游荡`3.0/4.8`。
- 手工Harmony Prefix精确接管`ChaseTargetState.Update`；只在血战、精确53、
  玩家目标、存活、非受击和`Idle/Moving`时控制，否则执行原生。
- 安全区保持Hold且原生冷却结束时，通过反射切入原生
  `LightningRingAttackState`，不复制或修改闪电环攻击。
- 受击时清除安全距离状态但保留原生击退速度；死亡、禁用、离战和插件关闭时
  清除路径、速度和安全距离状态。
- 新增`3b81.0-runtime.log`诊断。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标275项通过，
  另有1个手工预检私有嵌套目标。
- 安装插件SHA-256：
  `406D8BA855ED5E61188B2D6FBDA408AA14C51F1520A15A4EA4D381E23D5D7DAD`；
  与`obj/Release`一致。patcher哈希不变并与产物一致。
- 未启动游戏；等待策划验证后撤、安全区游荡、远程闪电环和恢复清理。

## 2026-11-15 14:11 - 修正3B80.0首道扩散速度

- 策划完成3B80.0首轮实机：方向序列、`0.25s`间隔和首道唯一AOE均生效；
  问题只剩扩散闪电速度偏慢。
- 首道`LightningRingExplosion`的扩张速度由闪电地雷参数`1.0`改为原生闪电环
  常用参数`5.0`；最大半径`6.5`、玩家伤害`1.0`和首道唯一触发规则不变。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标271项通过。
- 安装插件SHA-256：
  `9D193B997A1CDA2A4F6B2F575D7AA4082B157D8E764BFBD894EDC21C41C38444`；
  与`obj/Release`一致。patcher哈希不变并与产物一致。
- 未启动游戏；等待策划复测首道扩散速度。

## 2026-11-15 14:03 - 验收3B79.0并构建3B80.0

- 策划确认`3B79.0`验收完毕并关闭。
- 新任务`3B80.0`：56横纵四道符文顺时针、斜向四道逆时针逐道点亮并放电，
  每道间隔`0.25s`，每轮首道放电时在56当前位置生成一次扩散闪电AOE。
- 完成56身份链：Key`47aad7887d787ed46a1799a73e4e4fd2` -> Canonical Bundle
  `c6b33...` -> 根MonoScript`1700042611844101314` ->
  `EnemyQuadLightning / Assembly-CSharp`。
- 原生`LightningAttack(BeamPattern)`同帧释放四向；新实现只接管精确56该协程，
  横纵顺序为上、右、下、左，斜向为右上、左上、左下、右下。
- 首道保留原生`1.0s`总前摇；后续每道激活预警后等待`0.25s`释放。
  每道仍生成5层原生`ArrowLightningBeam`。
- 仅首道调用一次`LightningRingExplosion`，位置为56当前坐标，扩张速度`1.0`、
  最大半径`6.5`；后三道没有扩散环。
- 保留原生中心落雷、动画、符文粒子、方向束音效和首次重震。
- 禁用、离战和插件关闭时停止自定义协程并关闭四道方向预警。
- 新增`3b80.0-runtime.log`诊断。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标271项通过。
- 安装插件SHA-256：
  `07DCC6E194874DCEEC4AFCDE4991DFAABF6430AFF3189DD2E6FF38C12383B56E`；
  与`obj/Release`一致。patcher哈希不变并与产物一致。
- 未启动游戏；等待策划验证顺序、间隔、首道AOE和清理。

## 2026-11-15 13:40 - 修正3B79.0十字架臂长为2

- 策划完成首轮实机：54十字架机制已生效，但原实现上下左右各4个圆圈偏多。
- 按策划验收口径将臂长`ArmLength 4->2`，现为中心上下左右各2个，整体横向5个、
  纵向5个；副圆圈总数为8个。
- 副圈仍只执行原生中心即时爆炸参数，不生成扩散环；中心原生扩散AOE不变。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标268项通过。
- 安装插件SHA-256：
  `C9D40B1D22C1DF6A89D2EEDB77C9707830FB1595AC03E0432D583111A288DB76`；
  与`obj/Release`一致。patcher哈希不变并与产物一致。
- 未启动游戏；等待策划复测5横5竖形状及8个副圆圈即时判定。

## 2026-11-15 13:28 - 构建3B79.0序号54十字架闪电

- 策划原请求编号为`3B78.0`，与现有83尖刺回收任务冲突；独立任务记录为
  `3B79.0`。
- 按策划提示定位并核实`EnemySummonerLightning`：54 Prefab根MonoScript为
  `EnemySummonerLightning`、`Assembly-CSharp`，不是按显示名称推断。
- 身份链：Key`e59ba62578863de408965069c031b7b8` ->
  `Enemy Winter Lightning Tracker.prefab` -> Canonical Prefab Bundle
  `798d...` -> 根MonoScript Bundle`3fcca...` -> 精确类。
- 原生落雷先执行`Explosion.CreateExplosion(LightingRadius=3)`立即判定，再执行
  `LightningRingExplosion.CreateExplosion`扩散环。中心Indicator世界边长约
  `1.62`，四格延伸恰好接近扩散环最大半径`6.5`。
- 新增精确54驱动：原生瞄准圈可见时克隆8个同尺寸Indicator，固定为上下左右
  各4个，并跟随原生中心移动。
- 在原生中心立即爆炸Postfix派发8个同参数即时爆炸；以线程内递归保护阻止再次
  进入派发，不调用扩散环。副圆圈因此只有落雷瞬间判定。
- 雷击、禁用、离战和插件关闭时销毁副圆圈；对象池再启用时重建。
- 新增`3b79.0-runtime.log`，记录目标OnEnable、驱动、十字架创建、strike拒绝
  和完整派发。
- Release插件和patcher均`0 warnings / 0 errors`；Harmony显式目标268项通过。
- 安装插件SHA-256：
  `CDD508390F9864379916C8135321D59D9D7BE5564165E79A64C6E7BDCA3E71EC`；
  与`obj/Release`一致。patcher哈希不变并与产物一致。
- 未启动游戏；等待策划验证十字架外观、即时伤害、中心扩散环和生命周期清理。

## 2026-11-15 13:04 - 暂停AI任务并压缩交接

- 策划要求暂停当前AI任务，转回`3BXX`系列。
- `3BAI2.3`冻结在第七修正版：已构建、未复测、未验收。
- 当前安装插件SHA-256：
  `1512C87A9243DE98ABC599AFAF1FD7C96DC4F28500341B253F4DA9FEA4D99A3D`。
- 最近真实游戏测试仍针对上一安装版`904949C6...B3D61D2`；安装中的
  `1512C87A...`墙角评分改动没有任何实机结果。
- 人类输入示教训练方案已由策划明确放弃。
- 暂停前完整文档保存至`docs/archive/2026-11-15-context-compression/`。
- 重写`TASKS/3BAI-HANDOFF.md`为恢复摘要，重写`HANDOFF.md`为3BXX优先入口。
- 未修改AI运行代码，未构建，未启动游戏。

## 2026-11-15 00:34 - 提高3BAI2.3离墙优先级

- 第七轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix7.log`。
- 新增位置/离墙日志确认AI在多个安全方向中仍偏向靠近墙角的方向。
- 墙体探针阻止穿墙，但弹道间距权重`2.0`远高于离墙奖励`0.20`，导致安全时
  仍优先大弹道空隙而进入墙角。
- 安全移动和翻滚候选现先比较离墙裕量，差距超过`0.12`时直接选择更靠内部者；
  接近时才比较弹道与连续性。离墙权重提高到`1.0`。
- 待机/无解分支补写真实`WallClearance`，不再把未知显示为0。
- Release插件和patcher均`0 warnings / 0 errors`，Harmony显式目标265项通过。
- 安装插件SHA-256：
  `1512C87A9243DE98ABC599AFAF1FD7C96DC4F28500341B253F4DA9FEA4D99A3D`；
  patcher哈希不变，安装产物与`obj/Release`一致。
- 未启动游戏；等待墙角场景复测。

## 2026-11-15 00:28 - 修复3BAI2.3墙角无效移动

- 第六轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix6.log`。
- 策划反馈AI反复贴墙角做无效移动；日志出现多段
  `SafeMovement, moveSafe=32`后下一轮待机，并继续选择靠墙方向。
- 根因：移动从静止加速时，0.18s模拟位移很小，逐步边界检查允许朝墙输入；
  实际持续输入被墙体挡住，又因停止路径安全而反复切换。
- 移动候选新增墙体探针，长度为`max(2×角色半径, 最大移速×0.18s)`；
  探针越界直接计边界碰撞。
- 候选评分新增实际末位置/探针离墙裕量，安全条件相近时优先向房间内部移动。
- 决策日志输出AIGoat位置和`wallClearance`，下一次墙角测试可直接确认离墙趋势。
- 策划明确放弃采集人类输入训练方案，不实现示教数据管线。
- Release插件和patcher均`0 warnings / 0 errors`，Harmony显式目标265项通过。
- 安装插件SHA-256：
  `904949C6803F5ED6867DD6E04DDDCA344C39C5BADA7F69A86013C7A25B3D61D2`；
  patcher哈希不变，安装产物与`obj/Release`一致。
- 未启动游戏；等待墙角与交叉弹复测。

## 2026-11-15 00:15 - 为3BAI2.3增加原生最大时长翻滚

- 第五轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix5.log`。
- 翻滚能力确认恢复：20次Roll决策、23次实际起滚，入口延迟约`6-19ms`。
- 本轮仍有12次炮塔投射物空间命中，全部原始伤害0、无真实HP损失。
- 命中前均为`moveSafe=0,rollSafe=0`；标准`0.3s`翻滚已无完整安全窗口。
- 规划器在标准翻滚无解时，额外评估按住翻滚到原生`DodgeMaxDuration=0.5s`。
- 控制器在真正进入`Dodging`后按住翻滚按钮到计划时长；标准短滚安全时仍优先短滚。
- 决策和起滚日志增加`rollDuration/holdDuration`。
- Release插件和patcher均`0 warnings / 0 errors`，Harmony显式目标265项通过。
- 安装插件SHA-256：
  `90BC9FC26F70B34625AB2CE66D9889B91E796EB2D3DD8C9298516C0293373D69`；
  patcher哈希不变，安装产物与`obj/Release`一致。
- 未启动游戏；等待复测标准/延长翻滚与命中变化。

## 2026-11-15 00:01 - 按原生Dodging门槛修正3BAI2.3翻滚安全

- 第四轮实机日志保存为`.test-captures/3bai2.3-runtime.pre-fix4.log`。
- 策划反馈AI几乎不翻滚；日志仅2次Roll、10次命中，命中前多数
  `lastReason=LeastDamageMovement,lastMoveSafe=0,lastRollSafe=0`。
- 根因：普通`Projectile`在目标`Dodging`状态下由原生碰撞代码直接忽略，
  规划器却仍把翻滚期间的弹体重叠算为失败，导致密集弹幕中错误地没有安全翻滚。
- 普通弹翻滚判定改为只检查起滚前和翻滚结束后的空间暴露；`Dodging`有效期内
  忽略普通弹。`TennisBall`仍全程空间检查。
- 删除`DelayRollMovement`；无安全移动且存在安全翻滚时立即请求翻滚。
- `RollEvaluationHorizon`保持入口延迟、翻滚时长和2物理步结束保护。
- Release插件和patcher均`0 warnings / 0 errors`，Harmony显式目标265项通过。
- 安装插件SHA-256：
  `FF396F4E08DD0DD830665BD95AE4A2C3681EA62F2A3E73F53CD2C19486611DA6`；
  patcher哈希不变，安装产物与`obj/Release`一致。
- 未启动游戏；等待策划先测单敌少量直线弹，再测两只70交叉弹。

## 2026-11-14 23:49 - 对齐3BAI2.3移动/翻滚规划窗口

- 第三轮实机日志保存为`.test-captures/3bai2.3-runtime.pre-fix3.log`。
- `LeastDamageRoll`和首次生成错误身份已消失，前两项修复有效。
- 日志出现`DelayRollMovement -> None`约每`0.03s`互换；延迟翻滚的移动没有
  最小执行承诺，实际角色无法形成有效横移。
- `moveSafe=0`但`rollSafe=10~12`：移动候选仍用完整`0.75s`路径检查，而实际
  移动只有`0.18s`，导致短移动能躲却被错误排除、转而依赖翻滚。
- 27,230帧汇总：`rollDecisions=5`、`dodgeStarts=5`、`hitEvents=2`，
  两次均为炮塔投射物空间碰撞，原始伤害0且无HP损失。
- 移动候选改为`0.18s + 2物理步`；翻滚候选改为入口延迟+翻滚时长+2物理步。
- `DelayRollMovement`和最小伤害移动增加3物理步/约`0.08s`最小执行承诺。
- 普通决策日志20条上限之外，独立记录前20次Roll；命中日志加入最后决策原因、
  年龄、原始/有效威胁数及`moveSafe/rollSafe`。
- Release插件和patcher均`0 warnings / 0 errors`，Harmony显式目标265项通过。
- 安装插件SHA-256：
  `F2BAA53C879F9F1C63981CC65D51DDA2A712B51BAF3C1205C00CDCDFC05CE107`；
  patcher哈希不变，安装产物与`obj/Release`一致。
- 未启动游戏；等待先测单敌直线弹，再测横竖交叉弹。

## 2026-11-14 23:41 - 修正3BAI2.3无效翻滚与长距离移动

- 第二轮实机日志保存为`.test-captures/3bai2.3-runtime.pre-fix2.log`。
- 策划反馈AI在子弹无威胁时翻滚、躲弹后异常移动较远；日志确认单次移动从
  `69.662s`持续到`71.551s`，约`1.89s`，移动承诺缺少时限。
- 日志大量出现`reason=LeastDamageRoll, rollSafe=0`，证明没有安全翻滚仍会
  请求翻滚；53次决策中10次翻滚有8次属于该非法路径。已删除该路径，
  只有`rollSafe>0`才允许Roll决策。
- `threatId=-1`来自边界越界却混入通用碰撞数。现将子弹碰撞与边界碰撞分开，
  并只在接触进入翻滚入口窗口时选择安全翻滚；否则先使用延迟伤害的移动。
- 单次移动承诺限制为`0.18s`，到期后若停止路径安全立即停下；回退移动加入
  方向连续性，减少每`0.03s`来回换向。
- 第二轮13次命中中6次是97近战本体、7次是炮塔投射物，全部原始伤害0且无HP
  损失；97不能作为远程弹体通过样本。
- 首次生成仍出现`isGoat=False`。根据原生`SetSkin()`和Coop生成顺序，晚初始化
  可能覆盖该字段；现在检测后强制设为true并重新刷新皮肤。
- Release插件和patcher均`0 warnings / 0 errors`，Harmony显式目标265项通过。
- 安装插件SHA-256：
  `A94F0DFD658055F5B71813D8109C110F0F8E5369E5ACE1BEA6056A2ACB988DEC`；
  patcher哈希不变，安装产物与`obj/Release`一致。
- 未启动游戏；等待策划只测单敌少量直线弹。

## 2026-11-14 23:18 - 修复3BAI2.3移动优先与命中诊断

- 策划完成首轮实机并反馈“仍优先翻滚、仍会被子弹命中”；原始日志保存为
  `.test-captures/3bai2.3-runtime.pre-fix1.log`。
- 日志明确出现`Move -> None -> Roll`循环：每轮先检查停止路径，停下安全就
  取消移动，下一轮弹体逼近后才翻滚。移动优先只存在于单次规划，没有保持。
- 首轮共记录41次决策变化：16次待机、9次安全移动、11次翻滚、7次最小伤害
  回退；5次命中全部`rawDamage=0`、`hpDamageEvents=0`，证明碰撞但未真实扣HP。
- 规划器加入移动承诺：当前移动继续安全时保持；有效威胁清空或路径失效才重选。
- 加入威胁宽相位过滤和距离/远离筛选；无安全解复用首轮扫描回退动作，移除
  第二次全候选扫描。首轮48测试最大AI Tick`35.2337ms`，需复测确认下降。
- 加入`CanMove`控制状态门槛，`HitThrown/HitRecover`不再输出实际不可执行的移动。
- 翻滚入口延迟改用`max(3帧, 原生DodgeDelay)`；规划周期`0.05s -> 0.03s`。
- 首次生成出现`isGoat=False`；改为等待新加入的`IsGoat=true` Coop玩家。
- 决策和命中日志增加时间戳、原始/有效威胁数、最近威胁、控制状态、翻滚延迟；
  实际起滚增加请求延迟，运行汇总增加最大起滚延迟。
- Release插件和patcher均`0 warnings / 0 errors`，Harmony显式目标265项通过。
- 安装插件SHA-256：
  `0307AB9890D28C5A8C427223299F6C57FF96811F323DB94AB94EBCFD1C21DDE8`；
  patcher哈希不变，安装产物与`obj/Release`一致。
- 未启动游戏；等待策划先做单敌少量直线弹复测。

## 2026-11-14 23:05 - 构建3BAI2.3远程弹体移动优先避弹

- 策划确认`3BAI2.2`移动专用基线验收通过，并授权按`3BAI2.1`算法实现避弹。
- 新增独立`TestRoomAiGoatEvasionPlanner`：控制器只提供威胁快照和运动上下文，
  规划器负责移动优先、翻滚兜底和无解回退。
- 统一采集活动敌方`Projectile`与`TennisBall`；普通弹预测变速、角度递增、
  追踪和噪声，网球预测转向与`volleyBurst`。
- 私有`Projectile.radius`、`TennisBall.speed/turnSpeed/lifetime`通过Harmony
  字段访问器读取，静态字段名与本机`Assembly-CSharp.dll`一致。
- 每`0.05s`规划一次，预测视野至少`0.75s`；16个移动方向和两档速度使用相对
  线段连续判距，并检查测试房边界。
- 安全移动数为0时才评估16方向翻滚；翻滚整段路径也必须无碰撞。实际起滚
  继续由原生状态与`DodgeDelay`决定。
- 重新开放翻滚按下/按住输入，其他40个按钮接口继续对AIGoat屏蔽；未恢复
  索敌、攻击、武器、近战/AOE或伤害入口拦截。
- 新增`[3BAI2.3] Evasion decision changed`、`AI dodge started`和
  `Runtime summary`统计。
- Release插件和patcher均`0 warnings / 0 errors`，Harmony显式目标265项通过。
- 安装插件SHA-256：
  `8EE526805862B8A32D90D5114865DC9FFD92F7784E39853CE6909640017E3560`；
  patcher哈希不变，安装产物与`obj/Release`一致。
- 未启动游戏；等待策划按单发直线、48双侧、97和网球分步验证。

## 2026-11-14 22:48 - 建立AIGoat移动专用干净基线

- 策划要求停用AIGoat全部代码，只保留移动能力，为避弹算法提供干净环境。
- 旧控制器、行为树和危险缓存整体置于`#if false`保留但不进入编译。
- 新活动控制器仅保留测试房生成/关闭、`9999`生命策略、移动输入、朝向、
  受击/HP损失日志和帧时间统计。
- 删除活动路径中的索敌、接近、攻击、重击、连段、自动翻滚、武器维护、
  弹道/区域/近战扫描和`Health.DealDamage`拦截。
- 主移动轴映射到`SetMovement`；水平/垂直副轴返回0；42个非移动按钮接口
  对AIGoat统一返回未按下。
- Release插件和patcher均`0 warnings / 0 errors`，Harmony显式目标263项通过，
  较上一版减少15项。
- 安装插件SHA-256：
  `DD450AACC3D32351A0AAA396B802F08A7B553B03DD033F1CA1F9DEF03C60661A`；
  patcher哈希不变，安装产物与`obj/Release`一致。
- 成品只剩新的`TestRoomAiGoatController`；旧行为树、危险缓存和伤害拦截
  补丁类型均不存在。
- 当前生成后AI默认静止，移动能力作为后续算法调用接口保留。
- 未启动游戏；实机冒烟由策划执行。

## 2026-11-14 22:30 - 建立3BAI2.1远程弹体避弹算法方案

- 策划要求先给算法、原理和评估，并明确移动优先、翻滚最后。
- 静态审计确认当前逻辑只有“命中前`0.22s`或距角色`1.45`内选16方向翻滚”，
  没有连续移动候选、输入/状态延迟、整段翻滚路径或完整静态扫掠。
- 当前候选评分只接纳已会命中静止AI的弹体，不能可靠覆盖48双侧弹、
  交叉弹以及移动后才进入碰撞线的弹体。
- 反编译确认原生弹体支持变速、`AngleIncrement`、追踪和角噪声；`TennisBall`
  走立即结算路径，不能把`Dodging`当成通用远程免伤。
- 推荐`VO几何 + 动态窗口 + 滚动时域 + 最后翻滚兜底`，先硬安全过滤，
  有安全移动解时禁止翻滚，无解时再比较翻滚路径。
- 新增`TASKS/3BAI2.1.md`，含当前缺口、威胁模型、连续碰撞公式、动作空间、
  评分、伪代码、场景推演、性能设计、风险、验证矩阵和参考资料。
- 本轮未修改运行代码，未构建，未启动游戏。

## 2026-11-14 22:03 - 撤回AI剑重击格挡并改为斧头

- 策划决定放弃AIGoat使用剑重击格挡，不再继续修复重击输入、看门狗或粒子。
- AIGoat生成时装备1级`EquipmentType.Axe`，并以`0.5s`周期维持；外部换武器
  后恢复为斧。
- 删除AIGoat剑专用链路：`SwordHeavyAttackMechanic`依赖、重击输入、重击保持、
  格挡伤害分支、格挡特效、`AI sword`日志、剑挥清弹补丁及对应统计。
- 行为树把`ColliderEvents`、`DamageCollider`和近战攻击状态放回接触前翻滚
  分支；直接敌方近战从伤害入口放行，预测失败时允许真实掉血。
- 重击按键补丁保留为输入隔离，仅阻止玩家物理输入触发AIGoat特殊攻击。
- 玩家自身剑重击强化未修改；此前为AI首格返回bool的改动也已撤回。
- Release构建0警告0错误，Harmony显式目标278项通过；插件SHA-256
  `BF8EEB526784E005D02ED063B78ED071BD7FA24E1DD83FB996544B18901411FC`，
  与`obj/Release`一致。
- 成品IL确认AIGoat中不存在`SwordHeavyAttackMechanic`、
  `RecordBlockedEnemyMelee`或`Swipe.DamageProjectiles`引用。
- 未启动游戏；等待斧攻击、近战翻滚、97、100和48复测。

补充：2026-11-14 22:12:26检测到游戏进程启动，当前测试进行中，尚无结果；
助手未操作游戏。下次对话应先读取本轮结束后的`BepInEx/LogOutput.log`。

## 2026-11-14 21:54 - 修复AI重击输入活锁与格挡粒子堆叠

- 21:51测试日志显示`heavyBlockRequests=1065`、`swordBlocks=2504`，多段重击
  请求停在`Attacking, charging=False`；AI无法进入`DoingHeavyAttack`。
- 日志没有C#异常堆栈。确认失败信号为输入帧被行为树逐帧覆盖：请求从
  `frame+1`不断后移，原生读取时永远看不到目标帧。
- 重击按下请求改为锁存至原生读取；只有目标帧过去后才允许重新提交。增加
  `0.35s`看门狗，仍未进入重击时清除请求并翻滚脱离。
- `RecordBlockedEnemyMelee`改为返回本次蓄力是否首次有效格挡。格挡粒子、
  音效和强化状态只触发一次；持续接触伤害仍全部取消。
- Runtime summary新增`heavyBlockInputRescues`。日志新增
  `AI heavy charge started`和`Heavy block input watchdog triggered`。
- Release构建0警告0错误，Harmony显式目标279项通过；安装插件SHA-256
  `8D521C8454BA0AEDE6911BB07B8D4C3C7EB77D6B60393ED1F252D7DD56E34EEF`，
  与`obj/Release`一致。
- 未启动游戏；等待近战假人验证重击输入、单次粒子、看门狗和攻击恢复。

## 2026-11-14 21:46 - 97投射物接触前闪避与主动重击格挡

- 21:25日志保存为`.test-captures/3bai97-runtime.log`：4只97产生4次冲刺本体
  近战格挡；总结`damageIntercepts=777`、`swordBlocks=83`、
  `imminentEvasions=694`、`hitEvents=0`、`hpDamageEvents=0`。
- 97反向弹消失有两个来源：Health层通用结算前拦截，以及AI挥剑触发的原生
  `Swipe.DamageProjectiles`弹体清除。
- 21:40移除投射物Health层拦截。`Projectile/Bullet/TennisBall`预测失败时现在
  会正常伤害AI。
- AI剑的`Swipe.DamageProjectiles`被跳过，不再用剑挥清除敌方弹体，确保97弹
  必须由接触前预测翻滚规避。
- 剑格挡改为主动重击内容：AI检测近战危险后发送重击按下并保持蓄力；仅
  `IsChargingSwordHeavy=true`时允许格挡，普通持剑不再自动免伤。
- 21:46补齐两处能力语义：重击格挡分支停止移动，避免追击输入继续改变朝向；
  成功格挡调用`RecordBlockedEnemyMelee`，使这次重击继承剑强化原有的
  “格挡后必暴击”状态。
- Release插件/patcher均`0 warnings / 0 errors`，Harmony显式目标279项通过。
- 安装插件SHA-256：
  `2F891BD2D8DEF048106A1BDD3592CA0B6645F4C21420B5A8BF794BB2A35981E4`。
- 成品IL确认行为树会调用重击请求和停走，受击入口会在重击状态下写入共享
  格挡状态；安装产物与`obj/Release`逐字节一致。
- 未启动游戏；等待97、近战重击格挡和投射物受伤回归。

## 2026-11-14 19:25 - 83尖刺动画生命周期修复

- 策划反馈83生成的尖刺动画会永久留存。
- 对照原生`EnemyWormTurret.SpawnTrails()`确认普通轨迹尖刺会设置
  `SimpleSpineDeactivateAfterPlay.RecycleOnComplete=true`；83调用的
  `GetSpawnSpike()`没有设置该标志，尖刺Prefab序列化值也是false。
- 在83专用`SpawnSixSpikeRowIE`取得尖刺后补齐
  `RecycleOnComplete=true`，让完成事件走原生`Recycle()`并触发布局清理。
- CR1对本科目的修改仅为`Debug.Log`迁移到`Plugin.DebugLog`，没有改动尖刺
  生命周期逻辑，因此不是CR1逻辑冲突。
- Release构建0警告0错误，Harmony显式目标278项通过；安装插件与
  `obj/Release`逐字节一致，SHA-256
  `DD96579756BD19B865215EC0572F78352216C0FD9664FBE9082B25572C030AE7`。
- 本章节任务编号按项目顺序记为`3B78.0`；未启动游戏，等待策划验证。

## 2026-11-14 17:29 - 3BAI2.0剑格挡与最大输出

- 按策划当前四项目标完善剑专用AI：不依赖玩家战斗移动、100%近战格挡、
  每次普通攻击后摇翻滚接刀、预测失败时伤害结算前兜底翻滚。
- 在`Health.DealDamage`和`HealthPlayer.DealDamage`双层前缀拦截AI受击；
  近战用剑格挡并播放原生命中火花/金属音，非近战取消后立即请求翻滚。
- 新增`AI sword guard configured`、`Incoming damage intercepted`、
  `AI sword block`诊断，以及`damageIntercepts`、`swordBlocks`汇总。
- 战斗方向不再回退玩家朝向；AI每`0.5s`校正一次剑装备，外部换武器会恢复。
- Release构建0警告0错误，Harmony显式目标278项通过；插件SHA-256
  `25604E184ED37ACF32E6DBD7D9077C334171AC8C6B9A56F16ED6F23141050AA5`。
- 未启动游戏，剑格挡、连续接刀、100和48均待策划实机验收。

## 2026-11-14 17:10 - 3BAI上下文压缩检查点

- 最新实机日志`3bai2.0-runtime.pre-fix5.log`记录于16:57，共150行；目标
  过滤已只选择`unit=True`单位，但100前摇触发过量躲避：175次危险请求、
  161次起滚、仅45次攻击，后摇接刀0次。
- 第一段汇总另有`hitEvents=19`、`hpDamageEvents=0`；48产生4次命中但未扣HP。
- 17:00已完成最终策略：取消任意攻击动画即闪避，投射物只在命中前0.22秒、
  迫击炮在距落点2.5单位内触发；100尖刺通过动态ColliderEvents；Health
  结算前可即时取消敌方伤害并反向翻滚。
- 最终Release插件/patcher均`0 warnings / 0 errors`，Harmony显式目标277项；
  插件SHA-256
  `3A84C831A02A9824479D7E930CC6BD0445D1D033D0C64620630DD8E30B2BB490`。
- 17:00后尚未实机；新对话首测应同时验证100主动攻击、48无命中、目标过滤和
  `Imminent damage evaded`日志。
- 新增`TASKS/3BAI-HANDOFF.md`作为AI专题交接入口；全局交接仍以
  `HANDOFF.md`为准。

## 2026-11-14 16:50 - 3BAI2.0子节点误选与48多弹道规避

- 第四轮日志保存为`.test-captures/3bai2.0-runtime.pre-fix4.log`。目标日志
  显示100的`Spine GameObject (Chaser)`子节点`unit=False`，却被AI当作敌人
  反复追近；48产生2次命中，原始伤害0但AI处于攻击状态。
- 恢复独立`UnitObject`战斗单位门槛：48的Inanimate炮塔仍可选中，100的
  Spine子节点被拒绝，不使用图鉴序号或敌人名称特判。
- 投射物规避由“最近一发取垂直方向”改为16方向预测：遍历全部当前Projectile，
  计算候选翻滚路径的相对最近距离和碰撞数，选碰撞最少且安全间距最大的方向。
- 将敌方Health子树的`ColliderEvents`加入危险扫描，覆盖100体节尖刺这类
  只在实际攻击窗口启用约0.1秒的动态触发器。
- 按策划要求改为即时闪避：移除“任意攻击动画即闪避”，弹体窗口收紧至
  `0.22s`、迫击炮距落点`2.5`内才触发，并增加`Health.DealDamage`结算前
  AI专用拦截与反向翻滚。
- Release插件/patcher均`0 warnings / 0 errors`，Harmony显式目标277项通过。
- 安装插件SHA-256：
  `3A84C831A02A9824479D7E930CC6BD0445D1D033D0C64620630DD8E30B2BB490`。
- 未启动游戏；等待策划复测100毒区目标过滤和48扇形规避。

## 2026-11-14 16:40 - 3BAI2.0毒区等待与48重复受击修复

- 第三轮日志保存为`.test-captures/3bai2.0-runtime.pre-fix3.log`，共71行。
  日志确认AI HP为9999、无GodMode/永久invincible，但毒区`dodgePending=True`
  时仍继续攻击，且48炮塔短时间内产生7次`HitThrown`命中事件。
- 根因1：行为树只在危险扫描帧优先闪避，等待原生起滚的后续帧仍会进入攻击。
  新增`IsDodgePending`条件分支，等待期间只显示“等待翻滚”，不选敌/攻击。
- 根因2：`MaintainAiHealthPolicy`每帧清空`untouchable`，同时删除原生受击
  短暂保护。现仅在AI生成时关闭无敌，保留受击硬直期间的原生保护。
- 可攻击目标排除invincible、untouchable、ImmuneToPlayer和Projectile；
  目标变化前20次写Info日志，记录名称、HP、Inanimate、UnitObject和半径。
- 目标半径优先取Health自身碰撞体，避免48雕像装饰碰撞体放大攻击距离。
- Release插件/patcher均`0 warnings / 0 errors`，Harmony显式目标276项通过。
- 安装插件SHA-256：
  `4055D4C85ABDA208F85C5AE0CBBD895802DAF669C0CCAAF10545CF171F03ACEA`。
- 未启动游戏；等待策划复测毒区等待、48连续受击和真实HP。

## 2026-11-14 16:35 - 3BAI2.0泛用选敌与真实HP诊断

- 第二轮日志保存为`.test-captures/3bai2.0-runtime.pre-fix2.log`。策划确认
  AI不攻击48、仍出现命中事件、不同敌人表现不一致。
- 48完整身份链和Prefab字段确认：Team2、`InanimateObject=1`、Health 10；
  旧AI的`!InanimateObject`过滤直接排除炮塔。现改为所有存活Team2 Health均
  可成为目标，不再要求`UnitObject`。
- 攻击距离改为目标非Trigger碰撞体表面距离，并加入1.5格目标粘性，兼顾固定
  炮塔、大型敌人和移动敌人的统一策略。
- 当前12次命中日志的原始伤害均为0，不能证明HP下降。新增`hitEvents`和
  `hpDamageEvents/hpDamageTaken`双指标，前12次记录来源、flags、状态和HP差值。
- 按策划要求AI血量为9999，强制`DamageModifier=1`、`GodMode=None`、
  `invincible=false`、`untouchable=false`，并移除AI专用立即伤害免伤补丁。
- 新建`TASKS/3BAI3.0.md`，将700次`100×7`穷举改为按7类威胁、7把武器能力
  和5个压力场景组成的19场景基础矩阵。
- Release插件/patcher均`0 warnings / 0 errors`，Harmony显式目标276项通过。
- 安装插件SHA-256：
  `54554F3DDF4B113157F0ABDCEAD84285DCD051A9907BF70897881D0A242E8302`。
- 未启动游戏；等待策划单独验证48、真实HP和泛用选敌。

## 2026-11-14 16:00 - 3BAI2.0罚站、毒区与完美闪避修复

- 首轮AI2.0实机日志保存为`.test-captures/3bai2.0-runtime.pre-fix1.log`：
  `normalAttacks=77`、`comboRolls=28`、`comboFollowups=5`，确认23次后摇
  取消没有成功接刀/起滚，和攻击后罚站对应。
- 根因：旧逻辑先`StopAttackRoutine()`再发送一帧翻滚；输入被原生
  `DodgeDelay`或`RecoverFromAttack`拒绝后，角色停在`Attacking/CanBreak`
  或攻击末尾，没有协程继续推进。
- 修复：取消提前停攻击；翻滚请求持续到状态真正进入`Dodging`；起滚后同步
  清理输入并开放0.04秒后的接刀；0.75秒未起滚则守护退出`CanBreak`等待。
- 危险感知新增`TrapPoison`、`TrapLava`生命周期注册。毒池在碰撞体出生动画
  尚未完成时也按世界边界规避；火区读取`AreaBurnTick`子碰撞体。
- 序号4`TennisBall`不进入普通`Projectile`列表且使用立即伤害，现纳入感知；
  普通弹体半径`7->10`、危险带`1.25->1.45`、窗口`0.8->1.0s`。
- 新增仅作用于测试房AI山羊的`Health.DealDamage`翻滚免伤补丁，使立即伤害
  遵守`Dodging`；不修改玩家或其他角色。
- 汇总新增真实起滚、后摇起滚、卡死救援、受伤次数和累计伤害；前12次受伤
  记录来源、类型、flags和状态。
- Release插件/patcher均`0 warnings / 0 errors`，Harmony显式目标277项通过。
- 安装插件SHA-256：
  `7B239958DDB7B30D5E3D13487C7DF1DFD5C3F71CF881601396BE58360F357332`。
- 未启动游戏；等待策划复测原组合并补测毒区、火区。

## 2026-11-14 15:35 - 3BAI2.0日志错版诊断与性能量化

- 策划报告的`BepInEx/LogOutput.log`最后写入15:20:44，共442行；
  `[3BAI1.1]`383行、`[3BAI2.0]`0行。AI2.0优化版DLL在15:30才生成，
  因此本轮掉帧属于AI1.1，不能作为AI2.0实机结果。
- 原始日志已保存为`.test-captures/3bai1.1-runtime.log`。同轮生成记录为
  `spawn 10 4`一次、`spawn 3 2`五次，并包含`攻击中131`、`攻击72`、
  `接近敌人61`、`躲近战55`、`待命14`、`躲预警圈13`、`躲子弹4`。
- AI2.0移除剩余热路径分配：动画名不再每帧转小写；死亡/未激活敌人不再进入
  UnitObject/DamageCollider/Spine缓存；目标变化Info只在Verbose开启时构造。
- AI安全关闭时清空迫击炮预警注册表，避免退出测试房后保留失效引用。
- 新增单行运行汇总：整帧平均/最大耗时、超过25ms/50ms帧数、AI Tick平均/
  最大耗时、正常攻击/后续接刀/危险闪避/后摇翻滚计数。
- AI闪避冷却从0.55秒收紧到0.30秒，与原生翻滚DodgeDuration一致。
- 项目补充`System`引用以支持`Stopwatch`。Release插件与patcher均
  `0 warnings / 0 errors`，Harmony显式目标272项通过。
- 安装插件SHA-256：
  `B67F9F7287F2A0657CA36C2E7941D509308219A6227BA2F055E9917716B89B20`，
  与`obj/Release`一致。未启动游戏；等待策划重启后复测AI2.0。

## 2026-11-14 15:30 - 建立并构建3BAI2.0超人类基线

- 最新实机确认AI1.1已出现`躲子弹4/躲近战55/躲预警圈13/待命14`，
  同时产生383行状态Info日志并出现掉帧。
- 性能根因边界：0.05s周期内多次`FindObjectsOfType`、近战判断重复查找
  SkeletonAnimation、每次动作变化无条件写Info。
- AI2.0热路径改用`Projectile.Projectiles`、迫击炮OnEnable/OnDisable注册表、
  每敌人UnitObject/DamageCollider/Spine缓存。
- 行为日志每种动作仅首次Info，目标变化降为Verbose。
- 普通攻击在CanBreak或RecoverFromAttack阶段自动侧滚，Dodging后0.04s允许
  请求下一刀，形成翻滚取消后摇的连续攻击。
- 首轮构建因行为树Condition误传属性bool而非委托失败；改为lambda后
  Release成功，插件与patcher均`0 warnings / 0 errors`。
- Harmony显式目标272项通过；安装插件SHA-256
  `2EB0AF79F8244C8E88E2A919B935DC830131091BAE13E6E5D2B1EB706DF24538`，
  与`obj/Release`一致。
- 未启动游戏；等待策划同时验证超人类闪避、后摇取消连击和性能。

## 2026-11-14 15:10 - 3BAI1.1近战/预警/全房间攻击

- 第二轮实机日志统计：`躲子弹`12次，`躲近战`和`躲预警圈`均为0，
  `跟随`44次。
- 近战与预警未触发不是翻滚失败，而是危险感知只扫描直线`Projectile`。
- 新增危险扫描优先级：`MortarBomb/KnockableMortarBomb.TargetWarning`
  世界预警边界 -> 已启用敌方`DamageCollider` -> 三格内敌方近战攻击状态 ->
  直线子弹。
- 近战状态覆盖`SignPostAttack/Attacking/Charging/SignPostCounterAttack`；
  伤害碰撞器过滤`IgnorePlayer`并按父级Health确认Team2。
- 额外识别`CustomAnimation`中attack/charge/impact/close-combat动画名，
  覆盖序号10 `grunt-attack-charge2`这类非标准近战前摇。
- 删除AI跟随叶子和玩家8格战斗拴绳；目标选择改为测试房可行走边界内全部
  有效敌人，无目标时停止移动并进入`待命`。
- Release构建成功，插件与patcher均`0 warnings / 0 errors`；Harmony显式目标
  268项通过。
- 安装插件SHA-256：
  `7B3B52808B8D11DC02CFDEA8662FF3536CE9FC8BE91B8ADE2EBCC1F8B8557BDB`，
  与`obj/Release`一致。
- 未启动游戏；等待策划验证近战、预警圈、全房间追敌和待命。

## 2026-11-14 14:58 - 3BAI1.1强化攻击中闪避

- 首轮实机后审计`BepInEx/LogOutput.log`：选敌、接近、剑攻击与跟随正常；
  全场只有1次`Behavior action: 躲子弹`和1次闪避请求。
- 日志大部分时间处于攻击循环，原`CanRequestDodge()`仅允许`Idle/Moving`，
  因此攻击中的弹体威胁被行为树自己的状态门槛拒绝。
- 强化版在威胁命中时先停止当前原生攻击协程，再触发原生翻滚；允许从攻击、
  攻击前摇、攻击恢复和蓄力状态进入闪避。
- 弹体扫描间隔`0.08 -> 0.05s`，半径`6 -> 7`，横向危险带`0.9 -> 1.25`，
  命中预测窗口`0.55 -> 0.80s`，闪避冷却`0.80 -> 0.55s`。
- Release构建成功，插件与patcher均`0 warnings / 0 errors`；Harmony显式目标
  268项通过。
- 安装插件SHA-256：
  `E02A9DF7561444DA174D5527DF7D708EBABE6A5B02B3414925842315190FED2F`，
  与`obj/Release`一致。
- 未启动游戏；等待策划复测攻击中闪避与翻滚后恢复。

## 2026-11-14 13:24 - 3BAI1.1行为树战斗原型构建

- 在已验收`3BAI1.0`跟随基线上新增小型传统行为树，只实现
  Selector、Sequence、Condition 和 Action。
- 根优先级为：敌方直线子弹威胁 -> 有效敌人战斗 -> 玩家跟随。
- 战斗目标从`Health.team2`中筛选激活、可受伤、非环境物且带`UnitObject`
  的最近敌人；目标必须保持玩家8单位战斗 leash 内。
- 进入AI后方1.65单位内普通攻击；装备1级剑并开启`ForceWeapons`，否则测试房
  的基地位置会让`PlayerWeapon.Update`直接返回。
- 敌方`Projectile`按直线弹道、0.9单位横向危险带和0.55秒命中窗口检测；
  触发后沿弹道垂直方向移动，并通过原生`DodgeRoll`翻滚。
- 攻击和闪避输出为`Time.frameCount+1`单帧请求；普通攻击保持/抬起、重击和
  闪避保持均对AI抑制，避免第二个物理输入设备影响行为。
- 菜单AI状态扩展为“开启 · 当前行为”，便于直接观察行为树叶子。
- 增加`[3BAI1.1]`动作切换、目标变化及首次攻击/闪避请求日志，供首轮实机
  区分行为树、目标和原生输入层。
- Release构建成功，插件与patcher均`0 warnings / 0 errors`；Harmony显式目标
  268项通过。
- 安装插件SHA-256：
  `AEBE0E3E6B4890FB9C8C97C29382A8199037325825F246A60D789712EBAF8D89`，
  与`obj/Release`一致。
- 未启动游戏；等待策划验证接近、普攻、炮塔躲弹和回队。

## 2026-11-14 13:11 - 3B77.0修复闪电炸弹无飞行

- 策划实机反馈闪电炸弹直接生成在落点，没有飞行动画。
- 根因是首版使用了原地`BombLightning`；该类没有`MortarBomb.MoveRock`
  飞行阶段，生成位置就是其爆炸位置。
- 改用Addressable资源
  `Assets/Prefabs/Enemies/Misc/Mortar Lightning Bomb.prefab`，Key
  `4f42214ca5e1b8747935a3a6a50e318e`，根MonoScript确认为
  `LightningRingMortar / Assembly-CSharp`。
- `LightningRingMortar : MortarBomb`保留原生抛物线飞行，落地后执行普通爆炸
  和`LightningRingExplosion`范围闪电。
- 选中槽位现在将原普通炸弹的`Play`起点、飞行时长、队伍、音效和父节点参数
  完整转交给`LightningRingMortar.Play`，再移除原普通炸弹。
- Prefab在插件初始化和血战启用时预加载；插件关闭时释放Addressables句柄。
- Release构建0警告0错误，Harmony显式目标261项通过。安装插件与
  `obj/Release`逐字节一致，SHA-256
  `F7B57FC9CD89678A00EE4AE0E139E9C3F2E093CB16B480A98747FC96BE1B`。
- 尚未启动游戏；等待策划复测飞行轨迹和落地闪电AOE。

## 2026-11-14 12:53 - 3B77.0随机闪电死亡炸弹构建

- 新增`EnemyWinterExplodingDogBombMechanic`，只在精确
  `Enemy Winter Exploding Dog`的`EnemyDog.OnDie`同步范围内建立上下文。
- 每次根据原生`DeathBombsToFire`随机一个槽位；该槽位在
  `MortarBomb.Play`执行前调用原生`BombLightning.CreateBomb`，并销毁普通
  炸弹对象。另外两颗保持原生播放。
- 通过父Transform、普通炸弹名称、精确敌人对象名和血战开关多重过滤，
  避免影响49、50、55等复用`EnemyDog`的敌人。
- 增加嵌套死亡隔离：51自爆若同步炸死其他`EnemyDog`，对方死亡调用期间暂停
  外层槽位上下文，防止跨实例计数或替换。
- 完成插件初始化、血战开关、关闭清理和`3b77.0-runtime.log`分层诊断。
- 首次构建失败仅因新源码未加入`.csproj`显式清单；加入后Release构建
  0警告0错误，Harmony显式目标261项通过。
- 安装插件与`obj/Release`逐字节一致，SHA-256
  `EC40CADB907524C6BDD86BA510980900F51FC27421042A47A944CC55492DD006`。
- 尚未启动游戏；等待策划实机验证。

## 2026-11-14 12:47 - 3B76.0验收；启动3B77.0身份调查

- 策划确认`3B76.0`实机验收通过，任务关闭。
- 新任务51 `Enemy Winter Exploding Dog`：自爆生成的3颗普通炸弹中随机1颗
  替换为原版`BombLightning`闪电范围炸弹。
- 完整身份链：序号51 -> Key`0b446540f56e52a4c985434b6394e0ef` ->
  `Enemy Winter Exploding Dog.prefab` -> MonoScript`EnemyDog` ->
  `Assembly-CSharp`。
- Prefab字段确认`DiveBomb=1`、`DeathBombsToFire=3`，普通炸弹为
  `Mortar Normal Bomb`；原生入口为`EnemyDog.OnDie`和
  `MortarBomb.Play`。
- 闪电资源为`Assets/Prefabs/Enemies/Weapons/BombLightning.prefab`，Key
  `fbceb512cc4ef9a46b2ecb80e037127b`，使用原生
  `BombLightning.CreateBomb`。
- 身份链已写入`TASKS/3B77.0.md`；尚未写行为代码或构建，未启动游戏。

## 2026-11-14 00:46 - 3B76.0改为观察延迟伤害实际结算

- 00:43正常地牢日志确认碎甲与多次撕咬碰撞均进入，但同步
  `OnDamageTriggerEnter`前后HP快照始终相等；玩家HP在两次接触之间从
  `7->5->3`，因此之前比较错了时序。
- 反编译确认原生撕咬先以`dealDamageImmediately=false`写入
  `Health.damageEventQueue`，再由`Health.Update`在宽限窗口结束后以
  `dealDamageImmediately=true`实际结算。
- 现在撕咬接触补丁只记录“伤害已排队”；新增`Health.DealDamage`实际结算
  观察，仅当攻击者为精确47、目标为玩家且HP确实下降时消费反甲周期。
- 无敌、闪避、伤害归零或其他来源不会消费周期；成功路径继续回满血、
  恢复`Wolf_Swordsman`并播放身体闪光和0.7秒原生粒子。
- Release构建0警告0错误，Harmony显式目标258项；安装插件与
  `obj/Release`逐字节一致，SHA-256
  `8E46FBF2E855786240150B626D577B63776F93C26F889FE242D3296276EFD035`。
- 失败日志保留为`.test-captures/3b76.0-runtime.pre-deferred-damage.log`；
  未启动游戏。

## 2026-11-14 00:38 - 3B76.0反甲增加实际扣血门槛

- 策划反馈碎甲后的撕咬有时未命中/未扣血仍会反甲。
- 旧Postfix只看伤害Trigger进入和玩家阵营，不能证明伤害实际生效。
- 现在`OnDamageTriggerEnter` Prefix记录玩家HP，Postfix仅在
  `afterHP < beforeHP`时调用反甲；无效接触写`bite contact without HP loss`
  并保留碎甲周期。
- 有效扣血写`bite damage confirmed`，随后回满、穿甲、身体闪光和0.7秒
  原生粒子爆发。
- Release构建0警告0错误，Harmony显式目标257项；安装插件SHA-256
  `6921A696D57DAC8BDC81EAD5C96349A44ADEC2D5185A1800E3E4594D5ABD28BA`。
- 旧日志保留为`.test-captures/3b76.0-runtime.pre-hp-gate.log`；未启动游戏。

## 2026-11-14 00:26 - 3B76.0增加47原生身体粒子爆发

- 00:24复测日志显示`bodyFlash=true`路径进入，但没有可见画面，原因是
  `FlashFillRed`受游戏“闪烁效果”设置控制，且材质闪光单独不够稳定。
- 反甲仍立即回满血并穿甲，不创建任何飞散头盔。
- 额外获取47的`rageParticle`，重启其全部子ParticleSystem并保持0.7秒，
  形成身体位置的原生粒子爆发；同时继续调用`FlashFillRed(1f)`。
- 0.7秒后关闭粒子；离战、禁用和插件关闭时终止协程并清理粒子。
- Release构建0警告0错误，Harmony显式目标257项；安装插件SHA-256
  `504BCFCA15E682C2069BA85948574A4D4920FC7FF8EDBC552997828419941DD6`。
- 旧日志保留为`.test-captures/3b76.0-runtime.pre-body-particle.log`；
  未启动游戏。

## 2026-11-14 00:19 - 3B76.0反甲仅保留47身体碎甲特效

- 策划确认独立头盔飞散方案不合要求；反甲阶段不能出现盔甲飞出动画。
- 删除反甲临时头盔的生成、移动、旋转、淡出和排序表现。
- 咬中时仍立即回满血并恢复`Wolf_Swordsman`，只调用47原生
  `SimpleSpineFlash.FlashFillRed(1f)`播放身体红白闪光。
- 原生首次碎甲头盔动画保留不动；限制只针对咬中反甲时的额外表现。
- 重击短暂`OnDisable/OnEnable`保留碎甲周期的修复继续有效。
- Release构建0警告0错误，Harmony显式目标257项；安装插件SHA-256
  `EB94F3E5122C6B587415AAE180C58E6241FDA983ECDF146197F195405FDB7BF8`。
- 前版飞散特效日志保留为`.test-captures/3b76.0-runtime.pre-body-effect.log`；
  未启动游戏。

## 2026-11-14 00:14 - 调整3B76.0为碎甲特效并立即穿甲

- 00:10复测日志确认重击短暂禁用期间周期保留修复有效，多次碎甲与咬中
  均能进入反甲流程。
- 策划要求放弃头盔反向返回动画，改为播放碎甲特效。
- 咬中现在同一帧回满血、恢复`Wolf_Swordsman`、正常速度/体型并关闭狂暴粒子。
- 独立头盔视觉改为从47当前位置向外飞散约3单位，1秒内正向旋转1080度，
  后半段淡出；继续强制使用角色layer和上方10级排序层。
- 移除等待1秒后才穿甲的旧反向流程；如临时对象被禁用，特效直接清理。
- Release构建0警告0错误，Harmony显式目标257项；安装插件SHA-256
  `8DA10FE678AE6F21D81F17BEF50945BF75A6BF36E3F81FA4D08EBB829AFB4D74`。
- 旧反甲方案日志保留为`.test-captures/3b76.0-runtime.pre-shatter-effect.log`。
- 00:21补充`bodyFlash=true`日志并重新构建；未启动游戏，等待策划复测。

## 2026-11-14 00:06 - 修复3B76.0重击生命周期和反甲可见性

- 首轮日志显示碎甲后47重击倒地触发短暂`OnDisable -> OnEnable`；旧清理逻辑
  错误清空碎甲周期并恢复`Wolf_Swordsman`，造成提前穿甲。
- 现在存活且仍`rageActive`的47短暂禁用时保留周期和皮肤，仅暂停反甲协程；
  真正死亡、离战或插件关闭才清理。
- 首轮日志中`bite hit accepted`到`armor restored`约0.98秒，说明反甲协程
  已运行；缺少的是可见头盔表现。
- 临时头盔现在继承47角色layer，排序层置于角色上方10级，并记录位置、
  SortingLayer、SortingOrder；反甲开始使用受闪屏设置控制的白光反馈。
- Release构建0警告0错误，Harmony显式目标257项；安装插件SHA-256
  `A139C094B7E33AB478B0E34BE247BB9CD5D20B8559E37C3B93C0973A412C97E3`。
- 旧日志保留为`.test-captures/3b76.0-runtime.pre-fix1.log`；未启动游戏。

## 2026-11-13 23:42 - 验收3B75.1并构建3B76.0

- 策划验收3B75.1，57翻滚任务关闭。
- 新任务3B76.0要求47碎甲后狂暴撕咬命中玩家时回满血并倒放碎甲重新戴甲。
- 完成47身份链：Key`96acd1e904126f647a80ab2af49b748b`，Prefab
  `Enemy Swordsman Wolf`，根`EnemySwordsmanWolf / Assembly-CSharp`。
- 确认原生碎甲入口`OnDieEarly`会飞出`Helmet`、切换`Wolf_Berserk`并狂暴；
  撕咬伤害入口为`OnDamageTriggerEnter`。
- 新增原生碎甲周期跟踪：咬中实际玩家Health后回满血，单周期只触发一次。
- 反甲预存头盔模板，1秒从飞出终点返回原位置，反向旋转1080度并淡入；
  完成后恢复`Wolf_Swordsman`、正常速度和体型，再允许下一次碎甲。
- Release构建0警告0错误；显式Harmony目标253→257项。安装插件SHA-256
  `C224880FADECD208847335E8A49D1DDA3CF33BCF83BE45C8D7CAADDE94EBFAB5`。
- 日志路径`.test-captures/3b76.0-runtime.log`；未启动游戏，等待策划实机。

## 2026-11-13 23:12 - 审计3B75.1最新运行日志停顿

- 23:10-23:11日志26次翻滚开始与26次完成一一配对。
- `native ActiveRoutine restarted=0`、`roll rejected=0`、
  `roll stopped=0`；原生AI心跳和状态恢复正常。
- 每次完成后State=Idle、target存在；IdleWait与MortarTimer持续变化。
- 翻滚耗时664-712ms，符合设计。4-4.6秒空档对应待机、5秒投弹调度或
  原生4秒投弹尾段，未发现异常停顿。
- 距离23/26次达到2.00；三次`0.11/1.60/1.79`由障碍或单位碰撞截停。

## 2026-11-13 23:06 - 修复3B75.1翻滚距离仅0.55

- 23:05日志中所有翻滚实际`distance=0.54-0.55`，不是偶发碰撞。
- 查Prefab `Rigidbody2D`：Dynamic、线性阻尼10、插值开启、仅冻结旋转。
- 旧实现以速度5.714启动；阻尼10下0.35秒积分约0.55，完全对应日志。
- 删除击退速度位移，改为固定起点/终点2单位，在0.35秒内
  `Rigidbody2D.MovePosition`插值；末尾等待一个物理步后进入`roll-stop`。
- 保留刚刚验证有效的`ActiveRoutine`watchdog、4单位逃离和全程无敌。
- 23:06 Release构建0警告0错误，Harmony显式目标253项通过；安装插件
  SHA-256
  `B968F444D76D3851F46BE7D331BA672BE4D90956B57423E21BEC7DA13F6930E0`。
- 旧日志保留为`.test-captures/3b75.1-runtime.pre-distance-fix.log`。
- 未启动游戏，等待策划复测。

## 2026-11-13 22:58 - 优化3B75.1并恢复逃离后原生行为

- 22:53复测确认`AfterMelee`、`AfterMortar`、`Escape`均触发和完成。
- 逃离完成后日志只剩CD跳过，不再出现近战/投弹触发，存在原生AI停滞。
- 翻滚结束现在刷新目标、重置`IdleWait`；新增`ActiveRoutine`逐帧心跳，
  超过1秒丢失时记录运行状态并重启原生行动协程。
- CD跳过和完成日志新增目标、State、Attacking、Stunned、路径、IdleWait、
  近战冷却、投弹计时和实际翻滚距离快照。
- 按策划新要求：逃离半径2→4；翻滚目标位移2单位；翻滚到`roll-stop`结束
  期间`health.invincible=true`，结束后恢复原无敌状态。
- 旧复测日志保留为`.test-captures/3b75.1-runtime.pre-optimization.log`。
- Release构建0警告0错误；显式Harmony目标253项通过，三个动态迭代器目标
  经Cecil确认；安装插件SHA-256
  `2490F2BA568CB251EC8CA13B43F06FDC8788BFF2E9B68B42DC29DE1D3560F6B6`。
- 未启动游戏，等待策划复测。

## 2026-11-13 22:51 - 修复3B75.1测试房编号前缀过滤

- 策划实机反馈3B75.1完全未生效。
- `.test-captures/3b75.1-runtime.log`证明插件、模块和57实例已加载，
  `<CloseCombatAttack>d__20.MoveNext()`补丁进入，触发在业务门槛被拒绝。
- 对象实际名称是`#57 Enemy Winter Scout`；归一化只处理`[57]`、
  `(clone/count)`和`(Clone)`，遗漏`#57 `前缀。
- 补充`#`编号归一化，并把合并拒绝原因拆成模块、血战、身份、AI、对象、
  Health、Spine、状态机和房间状态。
- 2026-11-13 22:51 Release构建0警告0错误，Harmony显式目标253项通过；
  安装插件SHA-256
  `35A7BD4F865D52E6DE3F316AE36D99A56C16FFCE5EC829D6BD75D5F9C64CF5EF`。
- 未启动游戏；等待策划复测。

## 2026-11-13 22:46 - 关闭3B75.0并构建3B75.1

- 策划确认3B75.0调查完成，任务关闭。
- 新任务要求57近战完成后、炸弹生成后各立刻翻滚；两种翻滚独立且不刷新
  近身逃离的CD。玩家进入2单位范围时，57空闲则尝试翻滚逃离，独立6秒CD。
- 新增精确实例机制：近战从`<CloseCombatAttack>d__20.MoveNext()`完成触发；
  投弹先登记，再从`MortarBomb.Play`的57 Owner触发；范围逃离由实例驱动检测。
- 翻滚使用`roll`、0.35秒远离位移和0.30秒`roll-stop`；期间屏蔽新的近战和
  投弹，完成后恢复Idle与路径状态。未添加无敌或残影。
- `NextEscapeRollTime`只在Escape触发时写入；近战/投弹触发不刷新CD。
- Release构建0警告0错误；显式Harmony目标253项通过，两个动态迭代器目标
  经Cecil确认。安装插件与产物一致，SHA-256
  `39C448638367AD8424E27FE4A57EC582B17F7F8F7F266E3D74BF0AD6C52AD090`。
- 未启动游戏；日志路径`.test-captures/3b75.1-runtime.log`，等待策划实机。

## 2026-11-13 22:25 - 完成3B75.0序号57动画资源审计

- 策划要求检查57除现用动画外是否有翻滚、闪躲等未使用资源，为强化选材。
- 证明57为`Enemy Winter Scout`，根脚本
  `EnemyWinterLightningScout / Assembly-CSharp`，主视觉共享
  `Human Enemy / Human.skel`，默认皮肤`Wolf_Scout`。
- 从实际Prefab引用的TextAsset读取Spine 3.8.99数据：38个皮肤、109个动画。
- 57当前使用`idle`、`run`、近战两段`grunt-attack-*2`、`throw-bomb`
  和四向`Directions/direction-*`；受击直接回`idle`，不播放受击动画。
- 确认资源含`roll`0.3333s、`roll-back`0.3333s、`roll-stop`0.5s、
  `dodge`0.5s、`dodge-attack-anticipate`1.3333s。
- `roll`/`roll-stop`有原生位移和收势逻辑；`dodge`/
  `dodge-attack-anticipate`有原生闪避反击逻辑；`roll-back`无直接调用点。
- 五项重点动作在`Wolf_Scout`皮肤下均有可见槽位和非零边界；带盾皮肤
  额外显示`Weapons/SmallShield`。
- 死亡为独立静态Sprite Prefab；预警为独立warning-icon Spine资源，不混入
  人类骨架的109个动画结论。
- 未改玩法、未构建、未启动游戏。证据写入
  `.test-captures/3b75.0-spine/`，任务待策划验收并选择强化方向。

## 2026-11-13 22:03 - 3B74.3任务结束并建立交接

- 策划确认任务结束；Boss地板方案撤回关闭，最终保留上一版方格地板。
- 当前无活动开发任务，无运行中的游戏测试进程。
- 交接状态已压缩到`HANDOFF.md`，3B74.0保留为近期唯一待实机强化项。

## 2026-11-13 22:00 - 撤回3B74.3 Boss地板

- 策划确认Boss地板方案无法接受，要求恢复到上一版，并明确相机不用改。
- 删除`Room Back Sprite`背景、动态材质和按Boss地板中心重定位的出生点/相机代码。
- 恢复64×64程序化方格纹理、`Floor Tile n`、`Ground/sortingOrder=1/z=0`，
  以及退出时的根对象、Sprite和Texture销毁。
- Release构建0警告0错误，Harmony目标维持247项；安装插件与产物一致。
- 助手实机确认方格地板恢复，日志生成288片、无异常；截图
  `.test-captures/3b74.3-reverted-floor.png`。

## 2026-11-13 21:47 - 修复3B74.3测试房黑屏

- 策划反馈测试房地板一片黑，并明确授权助手自行测试。
- Prefab证据确认`Spriteshapes Ground`只有5条边界，预制体直接实例化不会执行
  `GenerateRoom.CreateBackgroundSpriteShape()`，中央地面因此缺失。
- 运行时相机仍保留旧场景目标，导致玩家和地板位置与镜头不一致。
- 补建原生`Resources/Room Back Sprite`背景，以`Sprites/Default`稳定渲染；
  将Boss `biomeColor`的HSV明度下限设为0.55，使用`Ground/-10`和2倍边界覆盖。
- 出生点、相机和地板统一使用地板渲染边界中心；进入前清除旧相机目标。
- 助手完成首次进入、退出主菜单和再次进入实机验证；最终截图
  `.test-captures/3b74.3-final-verified.png`显示连续暗紫Boss地面。
- Release构建0警告0错误，Harmony目标维持247项；安装插件与产物一致。

## 2026-11-13 21:08 - 实现3B74.3测试房Boss地板

- 策划验收`3B74.2`。
- 确认测试房已加载`Boss Room Dungeon 1_1`，其中包含
  `Spriteshapes Ground/Sprite Shape`原生Boss地板。
- 删除64×64方格贴图、临时Sprite和逐格生成；直接启用房间原生地板。
- 清理只释放引用，Boss地板随`roomRoot`统一卸载。
- Release构建0警告0错误，Harmony目标维持247项；安装DLL与产物一致。

## 2026-11-13 19:17 - 修复3B74.2狼嚎移动与BUFF清理

- 狼嚎期间停止55的`CirclingState`、清除`isCircling`并进入`CustomAnimation`；
  同帧多次死亡使用队列逐次播放原生狼嚎，结束后恢复围攻。
- 订阅换房事件，切换房间时清除累计层数和速度，保留+50%基础半径。
- 换房如果正在狼嚎，会停止当前狼嚎并恢复围攻，避免定身状态带入下一房间。
- 每层移动速度由+10%调整为+15%，攻击间隔仍每层减少20%。
- Release构建0警告0错误，Harmony目标维持247项；安装DLL与产物一致。

## 2026-11-13 19:08 - 实现3B74.2的55狼群强化

- 策划验收`3B74.1`测试房Object开关。
- 55身份确认为`EnemyDogPack / Assembly-CSharp`；原生半径3、绕圈速度2、
  狼嚎1.5秒、攻击调度5秒。
- 半径提高50%至4.5；多只55中每死1只，其余55播放原生狼嚎，结束后累计
  速度×1.1、攻击间隔×0.8。
- 替换精确`PickNewAttackingDog`的动态间隔调度，0层时保留原生逻辑。
- Release构建0警告0错误，Harmony目标从243增加到247；安装DLL与产物一致。

## 2026-11-13 18:53 - 实现3B74.1测试房Object开关

- 测试房菜单新增`MMButton`“开关Object”，数字6/小键盘6与点击共用同一状态。
- 开关统一控制近战假人、远程假人和7个武器拾取物根对象。
- 隐藏期间武器3秒延迟重建仍保持隐藏；恢复使用原对象，不重新生成。
- Release构建0警告0错误，Harmony目标维持243项；安装DLL与产物一致。

## 2026-11-13 18:38 - 实现3B74.0的48镜像弹道

- 身份确认48为`EnemyWolfTurret / Assembly-CSharp`，Key
  `6be4bf000527c7341beffa3495bd85ac`。
- 当前Pattern每轮30发、间隔0.05秒并开启`AlternateShots`，原生仅生成当前侧
  曲线；实现在同一`SpawnArrowPair`中再调用原生一次并将侧别取反。
- 新增弹道与当前弹道关于炮塔到玩家连线轴对称，Projectile、速度、伤害、
  Owner、ParentSpine、Team、AttackFlags和曲线参数均相同。
- Release构建0警告0错误，Harmony显式目标243项通过；安装DLL与产物一致。

## 2026-11-13 00:09 - 验收3B73系列

- 策划确认`3B73.0`与`3B73.1`整体验收。
- 41火焰持续到死亡、两类迫击炮落火、原生近战恢复和其他来源隔离通过。

## 2026-11-13 00:02 - 还原3B73.1的41原生近战

- 按策划优化要求删除41 `MeleeAttackRoutine`覆盖及三连击随机方向逻辑。
- 41路径、近战和迫击炮火区持续到死亡、迫击炮落火、Owner池重置等增强保留。
- Release构建0警告0错误，Harmony目标由243回落至242；安装DLL与产物一致。

## 2026-11-12 23:54 - 实现3B73.1的41强化

- 策划验收`3B73.0`；死亡淡出、合体清理和其他来源隔离通过。
- 41身份确认为`EnemyLavaSnailBig / Assembly-CSharp`，Key
  `81958f02a5d0de3478562f1459337e41`。
- 泛化40/41火焰生命周期：41路径、近战、迫击炮火区均持续到41死亡。
- 替换41目标射击协程补齐`GrenadeBullet` Owner；两类迫击炮落地使用41路径
  火焰Prefab生成同尺寸火区。
- 炮弹池在`OnEnable`先清空旧Owner，防止非41来源继承上轮归属。
- 近战改为三段：首段原生目标，后两段随机方向；段间不等待原生冷却，第三段
  结束后恢复原生收尾。
- Release构建0警告0错误，Harmony显式目标243项通过；安装DLL与产物一致。

## 2026-11-12 23:41 - 修复3B73.0合体残留与死亡无动画

- 首轮实机日志记录696次火焰登记；死亡时请求清理625片，无error/exception。
- 死亡瞬间消失原因是`AreaBurnTick.DisableDamage`调用`ColliderEvents.SetActive`
  停用了火焰根对象，原生`DespawnLava`缩放动画因此无法显示。
- 修复版只禁用`ColliderEvents`组件，火焰对象保持激活并执行原生1秒消失动画。
- 新增`EnemyLavaSnail.StartMerge`清理；合体双方40的旧火焰都会清除，不再到
  房间结束才消失。
- Release构建0警告0错误，Harmony显式目标238项通过；安装DLL与产物一致。

## 2026-11-12 23:23 - 实现3B73.0的40路径火焰持续到死亡

- 策划确认28高强爆占比、同步集中爆炸和随机落点贴近为设计内，`3B72.0`验收。
- 完成40 `EnemyLavaSnail`、`LavaTrail`、`Trap Lava Big`和`AreaBurnTick`
  身份链；原生火焰寿命为7.5秒。
- 通过`AreaBurnTick.SetOwner`只标记拥有者为精确`EnemyLavaSnail`的火焰，
  实例寿命设为`-1`；40 `OnDie`后停止伤害并淡出清理。
- 23:25补充死亡同帧门控：40死亡时关闭其`LavaTrail`生成器，避免清理后
  再接上一片新火焰；最终构建0警告0错误，Harmony目标237项通过。
- 41和其他来源不受影响；池复用恢复原生寿命，离战/关闭执行生命周期清理。
- Release构建0警告0错误，Harmony显式目标237项通过；安装DLL与产物一致。

## 2026-11-12 23:00 - 验收3B71.0并审计近期日志

- 策划确认`3B71.0`区域盘点、原生血液伤害区缺失结论和换皮可行性可验收。
- 新版`3b72.0-runtime.log`中285次spawn、land、explode完整配对，无重复；
  120颗空中炸弹被砸地跳过，未再出现空中提前强爆。
- 记录的非阻塞风险：88.1%炸弹被砸地强爆；多只28可在约40ms内连续引爆
  23颗；原生投掷校准后部分随机落点最近约0.25单位。

## 2026-11-12 22:54 - 修复28落点规律与空中炸弹强制引爆

- 首轮实机日志确认砸地曾在炸弹生成后约0.217-0.378秒强制引爆，而原生飞行
  时间为0.75秒，因此命中路径包含仍在空中的炸弹。
- 五个落点由固定扇形改为每颗在28自身5单位圆内独立随机采样，保留0.8单位
  最小间距。
- 炸弹标记增加落地状态；砸地只对已经落地的28炸弹强制引爆，空中炸弹继续
  原生飞行和自身随机计时。
- 日志新增`spawn`落点距离、`land`事件和`slamForce.skippedAirborne`计数。
- Release构建0警告0错误，Harmony显式目标235项通过；安装DLL与产物一致。

## 2026-11-12 22:46 - 修复3B72.0爆炸日志匹配

- 复查发现`Explosion.CreateExplosion`的`Origin`参数是28的`Health`，不是炸弹
  实例，原实现按`Origin`查找炸弹标记会导致`explode`日志不落盘。
- 改为在爆炸入口按位置匹配当前存活的28炸弹标记，并增加`forced`字段区分
  自然计时爆炸与砸地强制引爆。
- Release构建0警告0错误，Harmony显式目标235项通过；安装DLL与产物一致。

## 2026-11-12 22:43 - 为3B72.0增加炸弹时间日志

- 每颗28炸弹添加内部标记，记录生成位置、实例ID、随机配置的落地后延迟和轨迹时长。
- 在原生`Explosion.CreateExplosion`入口识别28炸弹，记录实际爆炸位置、计划延迟、
  生成后总耗时和估算落地后耗时。
- 日志写入`ModDev/.test-captures/3b72.0-runtime.log`，不改变炸弹伤害与计时。
- Release构建0警告0错误，Harmony显式目标235项通过；安装DLL与产物一致。

## 2026-11-12 22:39 - 修复3B72.0动画时序并分散落点

- 原先为同帧五发将投掷前后延迟设为0，导致炸弹先生成、攻击动画后渲染。
- 改为替换28原生`ShootProjectileRoutine`：先播放一次攻击动画与原音效，
  等待原生前摇完成后，同帧生成5颗炸弹。
- 5颗炸弹按目标方向的`-32°/-16°/0°/16°/32°`扇形与不同半径系数生成，
  每个落点距28自身不超过5单位且中心点互不重合。
- 测试房内跳过主岛落点收敛，避免测试房世界坐标导致炸弹偏移；正常地牢保留
  原生落点收敛。
- 周期砸地仅在房间激活、28处于Idle且非攻击动画时触发，避免打断受击/移动。
- Release构建0警告0错误，Harmony显式目标234项通过；安装DLL与产物一致。

## 2026-11-12 22:27 - 优化3B72.0

- 五连发由原生逐发循环改为同一帧5颗：实例`ShotsToFire=5`，投掷前后延迟设0。
- 炸弹落地后爆炸区间由0-5秒扩大到0-10秒。
- 28实例`slamBombSpawnCount=0`，砸地不再额外生成炸弹。
- 砸地引爆改在原生砸地实际落地时点触发，不再依赖砸地炸弹生成回调。
- 新增5秒周期砸地组件；原生近身砸地保留，任意砸地都会重置周期。
- Release构建0警告0错误，Harmony显式目标232项通过；安装DLL与产物一致。
- 待策划验证同帧五发、0-10秒随机、无砸地新弹、砸地引爆和5秒周期。

## 2026-11-12 22:08 - 构建3B72.0

- 完成28、`Mortar BulbLamb Organ`、MonoScript与精确炸弹类身份链。
- 28实例级`ShotsToFire 1->5`，离战/禁用/关闭恢复原值。
- 每次`SpawnBomb`独立设置`0-5s`落地后爆炸延迟，调用后恢复原
  `bombExplodeDelay`。
- 给28炸弹添加内部标记；砸地生成砸地炸弹后筛选所有标记炸弹并调用原生
  `DelayedExplodeCharge`立即引爆。
- 强制引爆期间抑制当前砸地协程提前结束，并对单颗失败做异常隔离。
- Release构建0警告0错误，Harmony显式目标232项通过；安装DLL与产物一致。
- 待策划实检验证五连发、随机计时、砸地引爆、非28隔离和性能。

## 2026-11-12 21:51 - 查明3B71.1测试房不可见原因

- 只读核对`ObjectPool.Spawn`：该函数最终执行
  `transform.localPosition = position`，不是世界坐标赋值。
- 原生`TrapPoison.CreatePoison`在Spawn后额外执行
  `transform.position = vector`；本实现遗漏这一步。
- 测试房毒池父节点约为`(1000,1000)`，传入的世界坐标因此被当作本地坐标，
  实际血池落到约`(1994,1997)`并离开镜头；正常地牢父节点接近原点，故正常。
- 策划已验收并明确不再修改；仅记录原因并关闭任务。

## 2026-11-12 21:50 - 验收并关闭3B71.1

- 策划确认27血液轨迹在正常地牢中正常；测试房仍看不到血迹。
- 测试房日志确认所有代码路径正常，第一片血池在`21:45:34.972`成功生成于
  `(994.74, 997.01)`，因此不是身份、补丁、资源或生成门槛问题。
- 正常地牢显示正常，测试房差异判定为自定义测试房显示环境残留，不阻塞正式
  玩法验收。
- 策划明确验收并要求停止修改；3B71.1关闭。
- `3B71.1-DIAG`诊断代码和运行日志暂留，发布前按统一清理计划处理。

## 2026-11-12 21:42 - 修复3B71.1测试房生成门槛

- 复测日志确认27 OnEnable、ThrowBoomerang、currentBoomerang、资源加载和
  轨迹Update全部正常。
- 唯一拒绝日志为`spawn blocked: position outside island or room is null`；
  测试房世界坐标约`(993.5, 996.5)`，不是主岛坐标。
- 修复为测试房内使用`TestRoomController.TryGetWalkableBounds`，正常地牢
  继续使用`BiomeGenerator.PointWithinIsland`。
- 原始诊断日志保留为`3b71.1-first-runtime.log`；下一次复测生成新的
  `3b71.1-runtime.log`。
- 修复版Release构建0警告0错误，Harmony显式目标227项通过；安装DLL与产物一致。

## 2026-11-12 21:38 - 3B71.1首次未生效并增加分层诊断

- 策划实机确认27功能未生效；BepInEx日志确认插件加载、测试房和`spawn 27`
  命令均成功。
- 旧构建详细日志受`EnableVerboseRuntimeLogs=false`控制，无法区分27未投掷、
  补丁未进入、资源未加载或生成门槛拒绝。
- 新增`3b71.1-runtime.log`，记录插件初始化、目标OnEnable、
  ThrowBoomerang前/后、currentBoomerang、资源加载、轨迹Update、
  岛内判断和首次血池生成。
- 诊断Release构建0警告0错误，Harmony显式目标227项通过；安装DLL与产物一致。
- 待策划生成27复测并提供是否看到回旋镖/血液；按日志继续定位。

## 2026-11-12 21:33 - 构建3B71.1

- 完成27 `Enemy Boomerang Hopper`、`Arrow Boomerang Hopper`和对应
  `EnemyBoomerangHopper/Projectile`身份链。
- 在精确`ThrowBoomerang`后读取`currentBoomerang`，挂接轨迹取样组件。
- 每`0.20s`且移动至少`0.40`格生成一片原生`TrapPoison`；寿命改`4s`、
  缩放改`1.10`，保留原生碰撞、敌方阵营、毒状态和伤害。
- 每片毒池复制`Goop Blood/Graphics`作为实例视觉，并恢复原生毒池的视觉、
  寿命和缩放后再回池，避免污染其他毒源。
- 回旋镖销毁停止取样；离战、禁用和插件关闭清理本机制仍存活区域。
- Release构建0警告0错误，Harmony显式目标226项通过；安装DLL与构建产物一致。
- 待策划实机验证去程/返程轨迹、毒伤、消退、视觉隔离和多27性能。

## 2026-11-12 21:03 - 完成3B71.0静态调查

- 盘点毒、熔岩、周期火柱、燃烧木堆、血肉棘刺、尖刺、闪电、蛛网、河流、
  旋转/移动机关和治疗池等原生区域。
- 证明`Goop Blood`是纯视觉血液地面资源：无Collider、无伤害/触发方法，
  当前代码无生成调用点。
- 识别`EnemyBloodWaller`生成的`Blood Wall`为可伤害、可破坏的敌人墙体，
  不属于持续伤害血池。
- 证明毒区和熔岩区的Collider/生命周期与`graphic`视觉子树可分离；推荐以
  `TrapPoison`实例为逻辑载体并复用`Goop Blood`视觉，仍需实例级材质、粒子、
  音效和生成者筛选。
- 未修改插件或游戏资源，未构建，未启动游戏，未读写存档；等待策划决定血液区
  使用毒语义、燃烧语义还是独立范围伤害。

## 2026-11-12 20:20 - 验收3B69/70系列并压缩上下文

- 策划确认3B69.0、3B70.0、3B70.1、3B70.2图鉴与推荐强化方案交付物通过。
- 四份任务文档统一标记为已验收关闭；推荐强化本身仍未实现，实施需另立任务。
- 验收范围与“文档验收不等于代码实现”写入`DECISIONS.md`。
- 压缩前完整`HANDOFF`、`VERIFICATION`、`DECISIONS`、任务索引和`WORKLOG`
  保存至`docs/archive/2026-11-12-context-compression/`。
- 重写当前`HANDOFF.md`为短交接页；重写`VERIFICATION.md`为当前构建、近期
  验收和风险索引，完整旧证据保留在压缩快照。

## 2026-11-12 19:32 - 完成3B70.2全圣物图鉴与推荐强化方案

- 以`EquipmentManager.RelicData`实际加载的72个ScriptableObject为图鉴范围；
  确认`RelicType`85个值中，`None`为占位，84个非空枚举里12个无资产。
- 分类为普通38、祝福6、诅咒5、腐化8、合作5、DLC火焰/冰霜10。
- 逐项读取充能阈值、一次性/充能类型、伤害类型、升级解锁包、池成员和图标。
- 从`91aca73acb86d6607f0efa1f803348be.bundle`的`_Atlas_Relics`导出72张
  真实图标；对两项直纹理Sprite采用同资源纹理裁剪。
- 写入72项详细效果和代码证据，识别6项P0口径差异；推荐方案共21条
  （6项P0、14项P1、2项P2规则）。
- Artifact Tool回读：4页、4个筛选表、72项唯一圣物、72张图片、85行唯一枚举、
  公式错误0项；原生XLSX表范围和72个媒体文件确认。
- 完成主表顶部/P0详情/中段/DLC底部、推荐方案、资源审计顶部/底部和
  数据说明渲染检查。
- 交付工作簿SHA-256：
  `88C869C30A60E1BE78A2EC240BC51C864CF6AC5B649860B2D1DEFEAB40A7FC94`。
- 待策划确认分类、效果口径和推荐强化；未修改插件、未启动游戏、未读写存档。

## 2026-11-12 19:12 - 为3B70.1主表追加塔罗牌图片列

- 策划要求在“序号”和“枚举”中间增加图片列，无可用图片时保持空白。
- 从当前`resources.assets`定位`WeaponCard.skel`（1412）、
  `WeaponCard.atlas`（1413）和Texture2D（626），确认97个Skin。
- 以`TarotCards.Skin`映射为主，从WeaponCard图集裁出90张实际卡面；
  14项无直接映射，未制作占位图。
- 主表由`A:Q`扩展为`A:R`，表格与筛选变为`A6:R110`，右侧列、公式和
  顶部统计同步右移；B列嵌入46×73像素卡面。
- 原生回读：104行、104个唯一枚举、85项正式图鉴、90张图片、
  14项空白图片条目、公式错误0项。
- 推荐方案和资源审计的值/公式保持原样；数据说明仅更新卡面来源、
  90/14数量和列名说明4个单元格。
- 完成顶部、无图条目、腐化段、DLC底部和数据说明更新区域渲染检查。
- 交付工作簿SHA-256：
  `6F0F2F290BAFE9165434772CF2F1A0007080A877DE2646E82895E8F8AE18B3E7`。
- 待策划确认卡面展示；未修改插件、未启动游戏、未读写正式存档。

## 2026-11-12 18:41 - 完成3B70.1全塔罗牌图鉴与强化方案

- 从`TarotCards.Card`确认104项定义，`DataManager.AllTrinkets`为85项；
  其余19项分入武器卡、咒术卡、冬季定义和遗留枚举。
- 核对普通、腐化、合作、DLC、腐化变异卡的名称、升级上限、权重、
  基础/+1/+2描述、触发范围和Skin映射。
- 发现6项P0口径差异：下界之礼概率、神圣咒术实际消耗、
  诱惑的命运概率、虚假之眼分档概率、反叛者获胜倍率、无尽长夜倍率。
- 生成4页工作簿、104行主表和104行资源审计，推荐方案含6项P0、
  12项P1和2项P2池边界规则。
- 原生回读验证104项唯一枚举、关键列无空值和公式错误0项；
  主表分段、推荐页、审计页和数据说明均完成渲染检查。
- 交付工作簿SHA-256：
  `D2BE0D7775214C2359691FB1C5F1F4944CDE4694C6A26C9B1E691969DFC01B1D`。
- 待策划确认名单、P0口径和强化提案；未实现代码、未实机验收。

## 2026-11-12 18:27 - 完成3B70.0全毛纺图鉴与强化方案

- 确认“毛纺”为游戏Fleece；当前`Player Upgrades Menu`共31项：
  15玩法/能力、15纯外观、1项山羊形态。10/13/677/680列为休眠/遗留。
- 核对金毛纺、舍近求远、病缠黑心、命运、脆弱坚毅、咒术圣战、狂战士、
  热诚之恩、跛行之踵、两种拉陶披风、牛仔、殷亚和死亡之神的实际入口。
- 发现舍近求远“咒术伤害2x”文案与当前1.0静态倍率不一致；死亡之神当前
  唯一可证明入口为献祭教徒复活时`BlackHeart+=4`。两项均按代码/文案差异记录。
- 31个菜单图标全部从真实Sprite导出；山羊1003依赖CAB在
  `18ea63788e02ba13c11efede084882b9.bundle`中找到，无需占位图。
- 读取`Ghost Familiar`：Wander+Decoy、速度2、永久生命、Health 99999。
- 生成4页工作簿、31张主表图片、15项玩法毛纺P0/P1/P2推荐强化提案。
- 原生回读和渲染检查通过，汇总31项，公式错误0项。
- 交付工作簿SHA-256：
  `594BED256F414F4777F2D642A13A9FD9AB8AE5CDCDF35B63C497CC72538392FB`。
- 待策划确认名单、增益口径和P0/P1提案；未实现代码、未实机验收。

## 2026-11-12 14:12 - 完成3B69.0图鉴与强化方案

- 建立Boss白名单：64个文件名候选经正向白名单过滤后收录56项，
  再补入`Executioner Mini Boss Room Assets`中的`EnemyBruteBoss`和
  最终战场景中的`EnemyDeathCatBoss`，共58项。
- 明确7个大Boss与51个小Boss；排除4个轨迹、冬狼登场笼、腐化洞口、
  冬雷球体与旋转器，共8项。
- 回读精确行为类、攻击协程和Prefab参数，补全章节小Boss、见证者、
  Juiced/NG+/Easy、DLC特殊小Boss和最终战阶段说明。
- 生成33套Spine 3.8.99静态资源、58张缩略图、4个工作表和4个筛选表；
  推荐方案按P0通用规则、P1重点Boss重构和P2/P3保守微调组织。
- 原生回读与渲染检查通过，关键列无空值，58个Key唯一，公式错误0项。
- 交付工作簿SHA-256：
  `B5834DE6DC5EE9254B6016D15186CBE757C32C1C3A2EFA9AE9CD8AD3F4438CC4`。
- 待策划确认名单、攻击描述和强化提案；未实施代码、未实机验收。

## 2026-11-12 00:07 - 验收3B68.0

- 逐颗`MortarBomb.Play`诊断覆盖15个volley：14个完整组全部严格5颗；
  第6个volley在敌人禁用前只投1颗，未出现`playIndex=6`。
- 确认“每组6颗”是手持/残留投掷动画视觉造成的计数误差，主循环无额外炸弹。
- 移除临时`[DEBUG-3B68-SPAWN]`追踪；最终Release构建0警告0错误，
  Harmony显式目标225项，插件SHA-256恢复为
  `56FE2F9997231317255F42C64C1F67A30E8EB22C3429A5824D2E9B912ECF6FFE`。
- 策划复测确认无问题并验收3B68.0。

## 2026-11-12 00:00 - 诊断3B68.0六颗炸弹

- 策划反馈视觉每组约6颗；现有日志每次volley均`shots=5`，组间约6秒。
- 静态确认原生循环仅执行`MortarShotsToFire`次；当前字段为5。
- 新增`[DEBUG-3B68-SPAWN]`记录volley序号、每次实际`MortarBomb.Play`
  序号和炸弹实例ID。
- 诊断Release构建0警告0错误，Harmony显式目标226项；
  插件SHA-256`47D3685C408ED9F44E61F776E0FD75CE6AD8A615C18E29C3C85EF4FF5A6DDEF1`。
- 尚未复测，不先修改数量逻辑。

## 2026-11-11 23:54 - 优化3B68.0投掷动画时长

- 原生`DoThrowMortar`生成协程`<DoThrowMortar>d__29`的投掷动画等待
  `<Duration>`为`1.0s`；策划要求缩短60%。
- 生成协程`MoveNext`后缀从`<>4__this`过滤精确10，将字段改为`0.4s`；
  非目标或离战时恢复`1.0s`。
- 前摇0.5s、炸弹组冷却2.5s、五连投和0.3s组内间隔保持不变。
- Release构建0警告0错误，Harmony预检225项；
  插件SHA-256`56FE2F9997231317255F42C64C1F67A30E8EB22C3429A5824D2E9B912ECF6FFE`。
- 尚未实机验证。

## 2026-11-11 23:50 - 调整3B68.0参数

- 策划把参数改为原版50%：近战前摇`1.0->0.5s`、炸弹组冷却`5.0->2.5s`。
- 五连投保留，组内间隔改为`0.3s`。
- 成品反编译确认目标值为`0.5 / 2.5 / 5 / 0.3`。
- Release构建0警告0错误，Harmony预检225项；
  插件SHA-256`A07EF2A73514DD11255259EB42163080EE01CA1DFBD5FE62B76E926011C46570`。
- 尚未实机验证。

## 2026-11-11 23:44 - 构建3B68.0

- 序号10身份链：`Enemy Forest Scout`根MonoScript为
  `EnemyScuttleScout / Assembly-CSharp`；先前缀行为类名与精确类一致。
- 原生值：近战前摇1.0、炸弹组冷却5.0、弹数1、组内间隔1.0。
- 实现目标值：0.3、1.0、5、0.8，仅作用于精确Prefab名称实例。
- 五颗炸弹复用原生`DoThrowMortar`和`MortarBomb`，不复制伤害或生成逻辑。
- 通过父类`EnemyScuttleSwiper.OnEnable/OnDisable`注册精确子类实例并恢复。
- Release构建0警告0错误，Harmony预检225项；
  插件SHA-256`E7DE34741AF25A7A80B33FD6F7E5C60EE62A0C63995B730590BCF5B9B4E2E85A`。
- 尚未实机验证。

## 2026-11-11 23:30 - 验收3B67.0

- 策划确认69落地减速、反比例恢复和结束恢复通过。
- 3B67.0关闭，保留`0.01x`起始、`k=5`、`0.3s`窗口作为基线。

## 2026-11-11 23:22 - 构建3B67.0减速幅度调整版

- 起始速度倍率`0.01f`和反比例`k=5`已编入成品；`0.3s`结束精确恢复`1.0x`。
- 曲线采样：`0s=0.01x`、`0.03s≈0.41x`、`0.06s≈0.60x`、
  `0.15s≈0.86x`、`0.30s=1.00x`。
- Release构建0警告0错误，Harmony预检221项；
  插件SHA-256`4D6F6A9A87F60F347B351385930B8EF691992E192C87F5857C9CF43AA3C1EB3C`。
- 尚未实机验证。

## 2026-11-11 23:19 - 调整3B67.0减速幅度

- 首轮手感反馈减速不明显，策划要求起点由`-50%`提高到`-99%`后复测。
- 反比例曲线和`0.3s`窗口不变，起始速度倍率改为`0.01x`，结束仍为`1.0x`。
- 重叠落地从最新一次重新从`0.01x`衰减，不乘算。
- 待构建和实机复测。

## 2026-11-11 23:15 - 优化3B67.0减速曲线

- 策划要求减速从落地瞬间的`-50%`快速衰退至`0`，过程使用反比例函数。
- 曲线实现为`p=elapsed/0.3`、`k=5`、`raw=1/(1+kp)`，端点归一化后
  `multiplier=1-0.5*(raw-1/6)/(5/6)`。
- 采样：`0s=0.50x`、`0.03s=0.70x`、`0.06s=0.80x`、`0.15s≈0.93x`、
  `0.30s=1.00x`，结束时连续恢复。
- 重叠落地从最新一次重新从`0.5x`衰减，不乘算叠加。
- Release构建0警告0错误，Harmony预检221项；
  插件SHA-256`ACC5C4D27A65E1ED1BA3673EFF5162A71CF32930E6E7CD0CC440C177793081AB`。
- 尚未实机验证。

## 2026-11-11 23:12 - 构建3B67.0

- 完成69完整身份链：`Enemy Forest Patrol Worm`根MonoScript为
  `EnemyPatroller / Assembly-CSharp`。
- 确认原生落地动画`land`后执行`0.3s`震屏；原生目标速度有多帧平滑，
  因此实际移动在`PlayerController.Update`输出`vx/vy`后应用倍率。
- 为区分共用`EnemyPatroller`的69和94，补丁跳跃生成协程
  `EnemyPatroller+<DiveMoveRoutine>d__53.MoveNext`，从`<>4__this`过滤精确69。
- 落地窗口内玩家正常移动速度固定`0.5x`；重叠窗口不叠加，结束或离战恢复。
- Release构建0警告0错误，Harmony预检221项；
  插件SHA-256`0665CB3A1F33EC2A82D21EC43F10512834FA1A5F0AC834F6046E94D4D53137CE`。
- 尚未实机；等待策划验证单次减速、恢复和双69重叠。

## 2026-11-11 22:53 - 验收3B66.2

- 策划实机确认64强化通过：弹数16、下落+20%、钻地时间-50%、扇形30°。
- 3B66.2关闭，参数作为后续基线。

## 2026-11-11 22:45 - 优化并构建3B66.2

- 64保持`DistanceRange(4,8)`，`MoveSpeed 3->6`，钻地时间缩短50%。
- 64 `Arc 20°->30°`，保留`RandomArcOffset(-5,5)`。
- Release构建0警告0错误，Harmony预检220项。

## 2026-11-11 22:40 - 建立3B66.2

- 确认64 Key、Prefab和根MonoScript`EnemyWormTurret`；原值弹数8、
  GravSpeed-8。
- 实现弹数×2和GravSpeed×1.2，离战恢复。

## 2026-11-11 22:32 - 验收3B66.1

- 63：速度5、钻地距离4-8→8-16、等待1s、尖刺碰撞0.8-2.8s。
- 65：永久追踪，目标校正为玩家当前位置，等待1.5s。

## 2026-11-11 22:15 - 63伤害与65加速说明

- 63视觉和碰撞窗口延长，但玩家受击后约1s无敌，持续接触不连续扣血。
- 65加速来自实时更新TargetPosition、固定Distance/MoveSpeed时长和
  SmoothStep插值，不是提高MoveSpeed。

## 2026-11-11 21:20 - 验收3B65.0

- 正式地牢调试菜单、100%暴击和spawn控制台通过。
- 根因是调试单例被销毁；现由`TestRoomController.Tick`调用并在Tick入口重建。
- 临时调试前缀已清理，保留`[3B65.0]`生命周期日志。

## 2026-11-11 20:33 - 验收3BAI1.0

- 测试房按`I`生成/关闭AI山羊，只通过虚拟移动轴跟随约两格。
- 关闭和离房恢复合作临时标志。
