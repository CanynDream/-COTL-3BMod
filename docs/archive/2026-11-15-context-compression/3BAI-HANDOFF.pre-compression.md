# 3BAI 专题交接

最后更新：2026-11-15 00:34（Asia/Shanghai）

## 新对话读取顺序

1. `HANDOFF.md`：全项目权威当前状态。
2. `DECISIONS.md`：长期设计约束。
3. `VERIFICATION.md`：构建与实机证据索引。
4. 本文件：AI专题摘要。
5. `TASKS/3BAI2.3.md`：当前远程弹体避弹实现和实机验证步骤。
6. `TASKS/3BAI2.1.md`：远程弹体移动优先避弹算法审阅稿。
7. `TASKS/3BAI3.0.md`：能力型泛化与19场景测试矩阵。

全局状态冲突时以`HANDOFF.md`为准；AI行为细节以本文件和`3BAI2.3`为准。

## 现行状态

- `3BAI2.3`：七轮实机失败，第七算法修正版已构建待复测。
- `3BAI2.2`：移动专用干净基线已验收关闭。
- 当前统一预测敌方`Projectile`与`TennisBall`，优先连续移动，无安全移动才翻滚。
- 当前安全移动会保持；有效威胁清空后才停止，避免`Move -> None -> Roll`循环。
- 移动承诺已有`0.18s`上限，避免一次躲避后持续移动约2秒。
- 仅存在至少一个完全安全翻滚时才请求；边界风险不再混入子弹碰撞。
- 移动候选现只预测实际`0.18s + 2物理步`，短移动能躲时不再因0.75s后路径
  相交而错误选择翻滚。
- 延迟翻滚移动至少执行3物理步，避免移动/待机30ms抖动。
- 普通`Projectile`在`Dodging`有效期内按原生门槛忽略空间碰撞；翻滚只检查
  起滚前和结束后的暴露窗口。
- `DelayRollMovement`已删除；无安全移动时，安全翻滚立即请求。
- 标准`0.3s`翻滚无安全方向时，评估按住到原生最大`0.5s`的延长翻滚。
- 移动候选增加墙体探针和离墙评分，避免从静止加速时把朝墙输入误判为安全。
- 安全候选先比较离墙裕量，再比较弹道间距与连续性。
- 无索敌、攻击、武器维护、近战/AOE扫描或伤害入口拦截。
- 翻滚按下/按住输入已开放；其他40个按钮接口对AIGoat返回未按下。
- 最新Release：2026-11-15 00:34；Harmony显式目标265项通过。
- 安装插件SHA-256：
  `1512C87A9243DE98ABC599AFAF1FD7C96DC4F28500341B253F4DA9FEA4D99A3D`。
- 七轮实机均未通过；第七修正版尚未复测，不得标记通过。

## 现行避弹规划

1. `0.03s`规划一次，停止风险看`0.75s`。
2. 移动候选只看实际`0.18s + 2物理步`。
3. 短移动全失败且存在安全翻滚时立即翻滚；标准无解时尝试0.5s按住翻滚。
4. 移动/Roll候选先做墙体探针，安全时优先远离墙角。
4. 命中日志输出最后决策与候选计数。

## 现行诊断

- `[3BAI2.3] AI Goat active`：应显示`projectileEvasion=true, combat=false`。
- `Evasion decision changed`：动作、原因、威胁数、安全移动/翻滚数、首次接触
  时间和最小间距。
- `AI dodge started`：确认原生真正进入`Dodging`。
- `entryLatencyMs`：请求到实际起滚的延迟；运行汇总同时输出最大值。
- `AI hit event`与`AI HP loss`：分别表示命中回调和真实HP下降。
- 命中日志同时记录最近威胁、控制状态、剩余翻滚延迟和命中时间。
- `[3BAI2.3] Runtime summary`：报告规划、威胁快照、移动/翻滚/无解、实际起滚
  和真实HP损失。
- 不应出现旧`Target changed`、攻击、武器或近战/AOE危险日志。

## 00:34后复测

1. 单敌少量直线弹确认优先短移动且不Roll。
2. 将AI逼入墙角，确认安全候选优先使`wallClearance`持续上升并脱离。
3. 通过后再测两只70交叉弹和网球。

## 历史状态（已撤销）

以下记录保留2026-11-14 22:03前的剑与重击格挡开发历史；其中所有剑专职AI、
重击格挡、格挡粒子及AI剑挥清弹内容均已从当前代码移除，不代表现行行为。

- `3BAI2.0`：重击输入活锁与格挡粒子堆叠修复版已构建，尚未实机验收。
- `3BAI3.0`：能力型AI规格草案，尚未确认，也尚未实现武器能力表。
- 当前只支持测试房AI山羊，通过`I`开关；不是正式合作/血战入口。
- AI自动装备并维持1级剑；其他6把武器尚未接入AI武器能力配置。
- AI最大生命`9999`，生成时关闭`GodMode/invincible/untouchable`；
  运行期间保持`GodMode=None`、`invincible=false`，保留原生受击短暂保护。
- 永久无敌和AI专用持续翻滚免伤均未启用；剑格挡仅在重击蓄力状态生效，
  格挡反馈每次蓄力最多一次。

## 最新构建

- 时间：2026-11-14 21:54。
- 插件和patcher：`0 warnings / 0 errors`。
- Harmony显式目标：279项；另含3个动态迭代器目标。
- 插件SHA-256：
  `8D521C8454BA0AEDE6911BB07B8D4C3C7EB77D6B60393ED1F252D7DD56E34EEF`
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`
- 安装产物与各自`obj/Release`逐字节一致。
- 成品IL确认重击请求帧锁存、0.35秒看门狗翻滚、首次格挡bool返回和单次
  格挡反馈调用均存在。
- 21:54构建后尚未启动游戏测试。

## 最新实机基线

- 21:51最近测试发现AI重击时粒子很多并卡死，日志为`BepInEx/LogOutput.log`。
- 第一段汇总：`heavyBlockRequests=1065`、`swordBlocks=2504`、
  `hitEvents=0`；重击请求持续显示`Attacking, charging=False`。
- 后续测试同样停在`Attacking, charging=False`，没有进入重击。日志没有C#
  异常堆栈，判定为输入逐帧覆盖导致的攻击状态活锁。
- 21:25最新97日志：`.test-captures/3bai97-runtime.log`。
- 4只97测试总结为`damageIntercepts=777`、`swordBlocks=83`、
  `imminentEvasions=694`、`hitEvents=0`、`hpDamageEvents=0`。
- 97反向弹同时被Health拦截和AI剑的`Swipe.DamageProjectiles`清除；
  当前版已移除这两条旁路。

日志：`.test-captures/3bai2.0-runtime.pre-fix5.log`，16:57写入，共150行。

第一段完整汇总：

- `normalAttacks=45`
- `comboFollowups=0`
- `hazardDodges=175`
- `dodgeStarts=161`
- `comboRolls=0`
- `hitEvents=19`
- `hpDamageEvents=0`
- `hpDamageTaken=0`
- `avgFrameMs=4.87`，`maxFrameMs=152.05`
- `framesOver25Ms=50`，`framesOver50Ms=43`
- `avgAiTickMs=0.0071`，`maxAiTickMs=5.9271`

该日志对应的不是最终17:00版本。它证明：

- UnitObject目标过滤已生效，日志只选择100根对象和48，不再选Spine子节点。
- 100攻击前摇被过早、长时间判定为危险，175次闪避请求远高于45次攻击。
- 48仍产生4次命中事件，但真实HP损失为0。
- 测试房“命中事件”和“真实HP损失”必须分开看。

## 当前行为树

响应优先级：

1. 预警AOE/地面毒区/火区/网球/普通投射物。
2. 等待原生翻滚真正开始。
3. 近战危险时主动剑重击格挡。
4. 普通攻击后摇取消。
5. 攻击、接近、待命。

关键规则：

- 选敌要求存活、启用、可受伤的Team2 Health，并具有独立`UnitObject`。
- 允许48这类`InanimateObject`固定炮塔；拒绝100的Spine子节点。
- 目标粘性1.5格，攻击距离按目标碰撞体表面计算。
- 100尖刺使用`EnemyMillipede.colliderEvents`；攻击窗口约0.1秒。
- 普通弹体仅在预测命中前`0.22s`触发。
- 迫击炮预警只在飞行体距落点`2.5`单位内触发。
- 地面毒区/火区安全边距为`0.20`。
- 多弹道使用16个候选翻滚方向，同时预测全部当前Projectile。
- `dodgePending=true`时行为树只等待翻滚，不选敌、不接近、不攻击。
- 普通攻击进入`CanBreak`后侧滚取消后摇，翻滚0.04秒后请求接刀。
- 后摇翻滚0.75秒仍未起滚时执行保底解锁，记录`comboRescues`。
- 近战危险包括攻击窗口内启用的`ColliderEvents`、激活的`DamageCollider`和
  近距离敌方攻击状态；AI进入格挡分支后停止移动。
- 只有剑重击`DoingHeavyAttack=true`时，敌方近战才在结算入口被取消；普通
  持剑、普通攻击和尚未进入重击的请求不会获得免伤。
- 投射物不在Health入口取消；AI必须在接触前进入原生`Dodging`，预测失败时
  正常掉血。

## 伤害结算分层

最终版在`Health.DealDamage`/`HealthPlayer.DealDamage`结算前读取AI状态：

- 敌方近战仅在剑重击蓄力时由`AI sword-heavy block`取消；每次蓄力的首次
  有效格挡写入共享的格挡后必暴击状态并播放阻挡反馈，后续接触只免伤。
- 尚未进入重击的同一帧不能取消伤害；行为树必须提前检测并开始蓄力。
- 投射物/子弹/网球直接进入原生结算，不在该入口取消。
- 其他非投射物、非近战敌方伤害保留结算前即时翻滚兜底，并单独记录。
- 不处理玩家来源或`ForceKill`。

## 诊断日志

- `AI health configured`：确认生命和无敌状态。
- `AI sword guard configured`：确认剑、重击格挡和投射物策略。
- `Incoming damage intercepted`：确认伤害补丁实际进入AI受击结算。
- `AI heavy block request`：确认AI已检测近战并请求/保持重击。
- `AI heavy charge started`：确认原生`DoingHeavyAttack`已真正开始。
- `AI sword-heavy block`：确认重击状态成立，该次近战被取消。
- `Heavy block input watchdog triggered`：重击输入0.35秒未成立并已请求翻滚。
- `AI sword block`：旧版普通持剑格挡日志，当前版不应再生成。
- `Target changed`：前20次目标变化。
- `Imminent damage evaded`：前12次结算前即时闪避。
- `AI hit event`：前12次伤害回调，不等于实际扣血。
- `AI HP loss`：前12次实际HP下降。
- `Runtime summary`：关闭AI时输出一次完整运行汇总。

完美基线当前定义为：

- `hitEvents=0`
- `hpDamageEvents=0`
- `comboRescues=0`
- `heavyBlockInputRescues=0`
- 若预测已躲开全部近战，`swordBlocks=0`本身不构成失败；验证格挡兜底时需
  制造一次预测未覆盖的近战命中。
- `imminentEvasions`随非近战兜底出现
- 48可被攻击并实际掉血
- 100前摇期间仍主动攻击
- `Target changed`不出现`unit=False`子节点

## 当前已知风险

- 21:54版尚未实机；不能声称重击格挡、粒子、97、100、48、毒区问题已通过。
- 投射物不再走结算前拦截；预测失败时必须正常受伤。
- 近战只有成功进入`DoingHeavyAttack`才会格挡；普通持剑不再免伤。
- 重击依赖测试房的`PUpgrade_HeavyAttacks`和足够Fervour；若只有请求而没有
  `AI sword-heavy block`，先检查升级、资源、输入帧和武器状态。
- 近战危险持续时当前会持续延长0.70秒保持窗口，可能造成重击输入过密和
  攻击节奏偏保守，需要实机判断；输入本身已改为锁存和看门狗重试。
- 弹体主要按当前直线速度预测；`AngleIncrement`、复杂转向和特殊Boss弹道
  可能仍漏检。
- 地面危险只注册`TrapPoison`/`TrapLava`；其他陷阱尚未形成统一列表。
- 迫击炮只覆盖`MortarBomb`/`KnockableMortarBomb`。
- AI只有直线接近，不绕复杂障碍；长条100和墙角可能产生不可达问题。
- `dodgePending`若长期无法进入原生`Dodging`，可能减少输出；受击状态与
  DodgeDelay是首要检查点。
- `EnableRuntimeTraces=true`会放大日志量；性能结论需结合Runtime summary。

## 21:54后首轮验证

1. 完全重启，确认`AI health configured: hp=9999/9999`和
   `AI sword guard configured: sword=True`。
2. 开启近战假人攻击，确认`AI heavy block request`之后出现
   `AI heavy charge started`，不得无限重复`charging=False`。
3. 观察格挡火花、音效和粒子每次重击蓄力最多出现一次；持续接触不应堆叠。
4. 若输入失败，应在`0.35s`内出现
   `Heavy block input watchdog triggered`并翻滚脱离，`heavyBlockInputRescues`
   记录次数。
5. `spawn 97 4`：
   - 子弹应先由AI接触前翻滚规避，不再在Health入口失效。
   - 检查`projectilePassThroughs`与
     `swordProjectileClearSuppressions`增长。
   - 预测失败时AI必须实际掉HP。
6. `spawn 100`：
   - 前摇期间AI应继续攻击，而不是整段等待。
   - 尖刺即将生效时应显示“等待翻滚/躲碰撞攻击”。
   - `Target changed`不得出现`unit=False`的Spine子节点。
   - `hitEvents`和`hpDamageEvents`应尽量为0。
7. `spawn 48`：
   - AI必须接近并实际降低炮塔HP。
   - 不得出现上一版短时间内多次`HitThrown`。
   - 关闭AI后检查`Imminent damage evaded`来源和方向。
8. 补测毒区、火区、普通近战/远程组合，再按`I`关闭AI并发回完整
   `Runtime summary`；若失败，附相关
   `Target changed`、`Imminent damage evaded`、`AI hit event`、`AI HP loss`。

## 下一步

1. 单敌少量直线弹验证不再出现`Move -> None -> Roll`。
2. 通过后补测48、97和网球，区分预测失败与原生翻滚门槛。
3. 按`maxAiTickMs`、有效威胁数和命中最近威胁调参，不恢复旧行为树。

## 禁止重复

- 不用攻击前摇长度直接停掉AI攻击。
- 不把毒区子节点当作敌人。
- 不以“测试房不掉血”作为完美闪避通过依据。
- 不恢复到每帧清空`untouchable`。
- 不把“停下也安全”当作取消当前有效避弹移动的理由。
- 不把静态构建冒充实机验收。
