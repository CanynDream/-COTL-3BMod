# 3BMod 验证记录

最后更新：2026-11-02 19:57（Asia/Shanghai）

状态只使用以下三种：

- **已通过**：有当前安装版构建或实机证据。
- **部分通过**：只覆盖部分武器、输入或场景。
- **未验证**：不能从现有证据确认。

## 当前构建

**已通过**

- 命令：`.\build.ps1 -Configuration Release`
- 版本：插件、patcher 和程序集元数据均为 `v0.1.0`
- 时间：2026-11-02 19:56
- 结果：插件和 Startup patcher 均 0 warnings、0 errors
- 插件构建产物与安装 DLL 哈希一致：
  `D632826F164FD2EAB9A94D3731B55FC1310BBBB0DDEE5E7C56D28BC8F52C98EE`
- patcher 构建产物与安装 DLL 哈希一致：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`
- 成品程序集确认插件和 patcher 均为 `AssemblyVersion 0.1.0.0`，
  `BepInPlugin` 版本均为 `0.1.0`；检查时未启动游戏。

## 枪械重击单目标、击杀回弹与距离蓄伤

**已通过（策划实机验收，修复版 3B28.1 补充完成）**

- 2026-11-02 18:11 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；插件构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `DA14EC3CA1F141CCBF17FC8FA9E4876B031A4F590BEB7302527CFC514C061985`。
- 静态核对原生 `DoBlunderHeavyAttack`：`xHeavyAimingScale` 从 `1.0` 每帧
  增加 `0.15s × 2`，最高 `2.5`；蓄力循环把游戏 `TimeScale` 设为 `0.4`。
- 新增的迭代器转译只替换该循环内 `SetTimeScale(0.4f)` 前的常量，改为 `1f`；
  不修改全局时间缩放入口或其他慢动作。
- 新重击开始时把准星倍率重置为 `1.0`。命中回调中的原生重击基础伤害经
  `1.0→2.5` 映射为 `50%→200%`，随后仍走原生玩家增伤、暴击和目标距离衰减。
- 枪械重击 `Swipe` 的 `OnTriggerEnter2D` 前缀首次锁定离玩家最近的
  `Team2 + UnitObject` 敌人；后续敌人的触发器不执行原生承伤与回调。
  首目标查询遵守原生 2D 层碰撞矩阵；场景可破坏物不参与“第一敌人”选择。
- 重击射击按 `PlayerWeapon` 建立独立状态；重击命中敌人后立即消费该状态。
  若目标死于该次承伤则调用原生 `BlunderAmmo.AddAmmo()` 返还 1 发，击杀、
  未击杀、空弹和后续普通攻击不能重复兑现。
- 成品程序集确认五类 Harmony 补丁均存在：伤害转译、击杀回调、射击状态、
  单目标 `Swipe` 前缀和无慢动作迭代器转译。
- 2026-11-02 策划实机确认以下三项通过：
  - 枪械重击只伤害路径上离玩家最近的第一名有效敌人。
  - 首次验收曲线为瞬发 `50%`、最大蓄力 `200%`；后续由 `3B28.2` 改为
    分段曲线。
  - 重击蓄力期间不再出现 `0.4` 倍游戏慢动作。
- 首次三项验收时，击杀回弹尚未验证；随后由下述 `3B28.1` 修复并完成验收。
- 2026-11-02 策划复测报告击杀回弹未生效，并发现重击消耗子弹会清除正在恢复
  的子弹进度；修复与复测转入 `3B28.1`。
- 2026-11-02 `3B28.1` 修复版经策划验收，枪械重击全部验收标准完成。
- 检查时游戏未运行。

## 枪械重击回弹与恢复进度修复

**已通过（策划实机验收）**

- 根因一：`BlunderBussEnemyCallBack` 在原生 `DealDamage` 后调用；击杀时目标
  `CurrentHP == 0`，但旧退款函数复用了要求 `CurrentHP > 0` 的敌人筛选，因此
  退款在进入 `AddAmmo()` 前即返回。
- 根因二：原生 `BlunderAmmo.UseAmmo()` 成功开火时无条件执行
  `blunderRecharge = 0f`；重击开火因此清除正在恢复的子弹累计。
- 修复把“敌人身份”和“存活敌人”拆成两个条件：首目标选择仍要求存活；击杀
  回调允许已死亡目标进入退款判定。
- 所有枪械开火前保存 `blunderRecharge`；成功消耗子弹后在
  `DoBlunderbussAttack` 后置补丁恢复累计与环形进度，因此普通攻击和重击都
  不会清除正在恢复的子弹。空弹失败不恢复。
- 退款不再依赖回调当帧 `DoingHeavyAttack` 仍为真，改由本次重击独立射击状态
  精确限定；退款回调核对首目标进入伤害前预锁定的 `AttackTarget`，每次重击
  最多退款一次。
- 2026-11-02 18:40 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；插件构建产物与安装 DLL 哈希一致：
  `BD62D36A5A67C4F84B6FF1470DD610375834A59B9D3B758CC155F396DB8686B0`。
- 成品程序集确认退款回调核对进入伤害前预锁定的 `AttackTarget`、首目标仍
  使用存活条件、所有成功枪击后恢复累计和环形 UI 均已编译；检查时游戏未
  运行。
- 2026-11-02 策划确认击杀回弹、未击杀/后续攻击不误返，以及普通枪击和重击
  消耗子弹后恢复进度继续推进，`3B28.1` 验收完成。

## 枪械重击分段蓄伤曲线

**已通过（策划实机测试与日志定量验收）**

- 2026-11-02 19:01 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；插件构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `FEE665C23880047561C534848C445BA48D6A8D9BEFE8925BFD9C6C9132062CC8`。
- 新曲线以原生 `xHeavyAimingScale` 为同步依据：
  - 准星 `1.0→2.0`（蓄力 `0→0.5s`）映射伤害 `50%→100%`。
  - 准星 `2.0→2.5`（蓄力 `0.5→0.75s`）映射伤害 `100%→200%`。
- 理论采样：`0s=50%`、`0.25s=75%`、`0.5s=100%`、`0.625s=150%`、
  `0.75s=200%`。
- 成品程序集确认 `scale <= 2f` 使用 `0.5→1.0` 插值，超过 `2f` 使用
  `1.0→2.0` 插值；原有玩家增伤、暴击和目标距离衰减继续生效。
- 2026-11-02 18:57 最新 `Player.log` 复核：
  - 日志在 18:55 构建安装后生成，记录 22 次枪械重击命中和 2 次普通弹药
    命中；所有重击记录均为 `Heavy + Penetration`。
  - 未发现 `MissingMethodException`、`MissingFieldException`、Harmony
    异常或 IL 编译错误。
  - 重复空引用均位于既有 `SkeletonAnimationLODGlobalManager.Update()`。
- 日志没有蓄力时间、准星倍率或最终曲线倍率字段；最终伤害同时受原生距离
  衰减影响，无法从现有命中值反推出五个精确曲线采样点。
- 测试假人保持 `1,000,000 HP`，本次日志没有击杀，不能作为回弹证据。
- 已加入启动检查点：由实际编译函数输出 `0/0.25/0.5/0.625/0.75s` 五个理论
  倍率。
- 已加入命中采样：每次枪械重击命中时输出实际准星倍率、换算蓄力时间、伤害
  倍率、原生基础伤害和缩放后基础伤害。
- 用户无需精确控制释放时间；任意蓄力时长的多次命中可组成足够验证点集。
- 2026-11-02 诊断构建启动检查点精确输出：
  `0s=50%`、`0.25s=75%`、`0.5s=100%`、`0.625s=150%`、`0.75s=200%`。
- 本次 `Player.log` 取得 21 个真实重击命中采样：第一段 11 个，第二段
  10 个，其中 6 个为满蓄力端点。
- 以 `0–0.5s: 50+100t`、`0.5–0.75s: 100+400(t-0.5)` 计算，全部采样的
  最大绝对误差为 `0.02` 个百分点，属于日志两位小数舍入。
- 21 条采样均无 `Crit` flags。实际假人承伤归一化回缩放基础伤害和原生距离
  衰减后，玩家伤害系数稳定在 `1.198–1.204`，与原生 `1.2` 增伤一致。
- 62 条空引用全部来自既有 `SkeletonAnimationLODGlobalManager.Update()`；
  无枪械、Harmony、IL 编译、MissingMethod 或 MissingField 异常。
- `3B28.2` 曲线端点、两段斜率、交界连续性及实际承伤链路均通过。

## 枪械满蓄力锁定提示

**已通过（策划最终选定第一版机械锁定方案）**

- 2026-11-02 19:31 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；插件构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `1E07FAA9040BB9FE9593FB6F86E18B69B94C0BAE8FD0BCECCA323A88A2AE84D2`。
- 满蓄判定准星 `x >= 2.49`，条件同时要求玩家正在枪械重击蓄力。
- 每次新 `CurseChargeBar.ShowProjectileCharge()` 重臂提示；满蓄保持期间只
  触发一次，不重复播放音效或触觉。
- 准星在 `0.16s` 内按正弦包络脉冲到 `1.1` 倍，峰值短暂向金白色靠拢，
  结束后恢复原生目标颜色和尺寸。
- 音效保留原生 `event:/weapon/blunderbuss_heavy_load_full`，叠加一次
  `event:/weapon/metal_small` 作为机械锁定层。
- 手柄使用原生 `MMVibrate.Haptic(LightImpact)` 一次；无手柄不影响视觉和
  音效。
- 成品程序集确认状态重置补丁和准星视觉后置补丁均存在；检查时游戏未运行。
- 三版对比前尚未逐项确认视觉遮挡、音量、单次触发和其他武器隔离；最终选择
  本版后，实体手柄适配阶段仍需复验轻触觉。
- 2026-11-02 策划对比三版后最终选定本版；已恢复相同实现并重新构建，插件
  哈希回到 `1E07FAA9040BB9FE9593FB6F86E18B69B94C0BAE8FD0BCECCA323A88A2AE84D2`。

## 枪械满蓄力恶魔蓄能提示

**未验证（候选未采用，不进入当前机制）**

- 2026-11-02 19:41 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；插件构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `77C5F84CFF47A264395E2B0565C254587DE5AA1F1C8BCEE63D0E2E3A414099F1`。
- 满蓄触发一次性临时粒子实例，位置在玩家前方约 `0.75`，圆形半径 `0.8`，
  粒子以 `-3` 的径向速度向中心汇聚，寿命 `0.22s`、整体对象 `0.45s` 后
  销毁。
- 粒子起始颜色在暗红与金色间随机，生命周期颜色渐变到金色并淡出。
- 准星余烬色脉冲缩短为 `0.14s`、峰值为 `1.08`，结束后恢复原生颜色。
- 音效使用 `event:/weapon/metal_heavy`，触觉使用
  `MMVibrate.HapticTypes.MediumImpact`；保留原生满蓄音效。
- 成品程序集确认粒子模板复用、颜色、径向速度、音效、触觉和销毁均存在；
  检查时游戏未运行。
- 尚未实机确认粒子素材方向、颜色辨识度、音效重量、视觉遮挡和单次复位。

## 枪械满蓄力极简强化提示

**未验证（候选未采用，不进入当前机制）**

- 2026-11-02 19:44 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；插件构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `6CE096E1DAD66D8C6D62003942DD24A808C636AA47BDE322C9E3BB2E68FC6556`。
- 第三版删除第二版粒子生成、`metal_heavy` 叠加音和中等触觉。
- `ProjectileChargeTarget` 在满蓄时以暖白色闪烁一次，持续 `0.12s`；
  不改变准星尺寸。
- 使用 `PlayOneShotWithInstanceCleanup` 以 `0.55` 音量叠加同款
  `event:/weapon/blunderbuss_heavy_load_full`，保留原生满蓄音效。
- 为控制 FMOD 实例音量，插件项目新增游戏自带 `FMODUnity` 引用。
- 成品程序集确认闪光、音量、粒子移除、额外音效移除和触觉移除均正确；
  构建时游戏未运行；最终检查时游戏已经启动，第三版需重启后加载。
- 尚未实机确认暖白闪光在亮场景的辨识度、音效叠加强度、单次触发和复位。

## 锁链重击无敌结束后可翻滚

**已通过（策划实机验收）**

- 2026-11-01 23:38 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `186B81F6220BACF8E8A13806AB44E56AEE0BEA68DF4928B2F8C81AAEB2DE71D9`。
- 静态核对原生 `PlayerFarming.DodgeRoll()`：当玩家处于 `Attacking`
  且 `CurrentAttackState == Begin` 时，只设置 `DodgeQueued` 并提前返回，
  因而锁链重击落地后的剩余收尾会继续阻止立即翻滚。
- 成品程序集包含 `PlayerFarming.DodgeRoll` 的 Harmony 前后置补丁；仅当
  当前武器为锁链、`DoingHeavyAttack == true`、状态为 `Attacking` 且
  `PlayerController.UntouchableTimer <= 0` 时才进入解锁窗口。
- 无敌结束前已有的 `DodgeQueued` 或当帧原生翻滚输入会把
  `CurrentAttackState` 临时设为 `CanBreak`，随后交还原生翻滚完成状态切换、
  攻击终止、音效、触觉和饰品效果；失败时恢复为 `Begin`。
- 未修改锁链重击的 `MakeUntouchable` 时长、伤害、范围、动画或命中结算。
- 2026-11-01 策划确认锁链重击无敌结束后的翻滚时机、输入与动作行为符合
  需求，`3B27.0` 验收通过并关闭。

## 锁链重击后的首次普通攻击为连击终结攻击

**已通过（策划实机验收）**

- 2026-11-01 23:50 首次 Release 构建后，策划报告所有武器无法普通攻击。
  `Player.log` 显示 `ChainHeavyFinisherAttackPatch.Prefix` 触发
  `MissingFieldException: Field 'PlayerWeapon.playerFarming' not found`，
  根因是错误地对公开属性执行字段反射并通过静态初始化异常阻断
  `PlayerWeapon.DoAttackRoutine`。
- 已改用原版公开属性 `weapon.playerFarming`，并确认成品程序集不再包含
  该错误字段反射。
- 2026-11-01 23:55 修复版 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `40BACF5220348CCAD9EE18BF2D69F5F2E7A850F0FD55F2D34CAB63A967F3BCB7`。
- 静态核对原版 `PlayerWeapon.DoAttackRoutine`：普通攻击开始后读取
  `WeaponData.Combos[CurrentCombo]` 的动画、突进、伤害与范围，结束后把
  `CurrentCombo` 循环推进到下一位。因此把索引设置为
  `Combos.Count - 1` 会完整使用原生连击终结攻击。
- 成品程序集包含 `PlayerController.MakeUntouchable` 前缀；仅当当前武器
  为锁链、`DoingHeavyAttack == true` 且状态为 `Attacking` 时记录一次待生效
  终结攻击，因此充能中断不会误触发。
- 成品程序集包含 `PlayerWeapon.DoAttackRoutine` 前缀；仅当
  `ForceHeavyAttack == false` 时消费待生效状态，把
  `CurrentCombo` 写为 `Combos.Count - 1`。
- 待生效状态按 `PlayerFarming` 隔离且不可叠加；下一次普通攻击若已不是
  锁链则清除。未修改连击数据、动画资源、伤害、范围、碰撞或攻击速度。
- 尚未实机验证终结动画与伤害同步、后续连段复位、翻滚取消后的首击、
  连续重击及充能中断；修复版也尚未确认所有武器普通攻击恢复。
- 2026-11-02 策划确认所有武器普通攻击恢复正常，锁链重击后的首次普通攻击
  为连击终结攻击，`3B27.1` 验收通过并关闭。

## 锁链重击无敌结束后可接终结普通攻击

**已通过（策划实机验收）**

- 2026-11-02 00:03 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `36F6FD5759C61B220652F217C0815ACE0F353D68980660C25C763A920BA8868C`。
- 原生 `PlayerWeapon.Update` 只在 `Moving`、`Dodging`、`Stealth` 等状态
  接收普通攻击；锁链重击收尾保持 `Attacking`，因此不能单靠调整连击索引
  提前出招。
- 成品程序集包含 `PlayerWeapon.Update` 前置补丁；当前锁链重击、
  `DoingHeavyAttack`、`UntouchableTimer <= 0` 且存在待生效终结状态时，
  在当帧攻击输入下停止剩余重击协程、清除重击标记并交还原生普通攻击。
- 3B27.1 的 `DoAttackRoutine` 前缀随后把 `CurrentCombo` 设为
  `Combos.Count - 1`，确保提前启动的首击仍为原生连击终结攻击。
- 翻滚补丁只在无敌结束后接受当帧新输入；无敌期间
  `IsChainHeavyInvulnerable` 为真时，后置补丁清除 `DodgeQueued`，避免旧输入
  在无敌结束时自动释放。
- 尚未实机验证提前出招、终结动画与伤害同步、协程终止后的钩索/特效清理、
  旧翻滚输入丢弃和其他武器回归。
- 2026-11-02 策划确认无敌结束瞬间普通攻击、终结首击、旧翻滚输入丢弃和
  结束后新翻滚均符合设计，`3B27.2` 验收通过并关闭。

## 锁链重击终结攻击伤害判定后立即翻滚

**已撤回（策划决定回退全部实现）**

- 2026-11-02 00:36 回退版 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `DD8D0E57340A0E42E866D0C4AE7F01C938E5875C07CC128D18598BA18B172622`。
- 已从源码及成品程序集移除 `Attack Deal Damage` 后置补丁、强制终结活动
  状态、伤害前 `DodgeRoll` 锁和 `MoveFromCanBreakState` 锁。
- 当前锁链行为恢复为 3B27.2 验收版本：无敌结束后可立即接终结普通攻击，
  无敌结束前翻滚不排队；终结普通攻击本身沿用原版翻滚/移动节奏。
- 3B27.3 不作为已实现机制保留，重新实现前需策划另行决定。

## 锁链翻滚后终结普通攻击被吞

**已通过（策划实机验收）**

- 2026-11-02 00:49 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `17AB3D1EA5097B6F6C76A4727061D21DB193864B08D6B4D50782B8AD193C2265`。
- 静态确认锁链重击由 `DoAttackRoutine` 启动独立的
  `DoChainHeavyAttack` 子协程；只调用 `StopAttackRoutine()` 不能保证终止
  该子协程。残留协程可在翻滚后写回 `CURRENT_STATE = Idle`，覆盖终结攻击。
- 成品程序集确认 `ChainHeavyRollUnlockPatch` 在原版翻滚开始前调用
  `PlayerWeapon.StopAllCoroutines()`；强制终结普通攻击开始前再次清理残留
  武器协程，然后写入最后一段连击索引。
- 尚未实机验证翻滚末尾与翻滚后两种攻击时序、动画播放、移动恢复和其他
  武器协程是否受影响。
- 2026-11-02 策划确认翻滚末尾与翻滚后的终结普通攻击恢复正常，
  `3B27.2.1` 验收通过并关闭。

## 锁链重击命中敌人后才可瞬间翻滚

**已通过（策划实机验收）**

- 2026-11-02 00:55 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `80C4B0482113F8F1A01AA5F6169D05AD8517F6D0ED7518B678E7BEAD7FC9B1DF`。
- 每次强制重击启动时清除按玩家保存的命中记录；`Health.DealDamage` 前缀
  在攻击者为玩家、当前武器为锁链且 `DoingHeavyAttack` 时检查目标。
- 有效敌人条件为 `Team2`、非玩家/友军、启用且存活、具备 `UnitObject`；
  额外排除 `BreakableObject`、`BreakableDecorationObject` 和
  `BreakableTile`。
- `ChainHeavyRollUnlockPatch.ShouldUnlockRoll` 已增加
  `ChainHeavyEnemyHitTracker.HasHitEnemy(player)`；未命中时不会绕过原生
  `Attacking` 限制。
- 尚未实机验证敌人、Boss、炮塔、空挥、场景可破坏物、多目标和连续重击。
- 2026-11-02 策划确认命中敌人可瞬间翻滚，空挥和仅命中场景可破坏物不会
  开放瞬间翻滚，`3B27.4` 验收通过并关闭。

## 拳套重击命中不产生玩家反弹位移

**已通过（策划实机验收）**

- 2026-11-01 22:23 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `E6AB7D519164A69456E7DB454A1642D324B8E5E3FB4042E69CE7ADB613F72D2F`。
- 静态核对原版 `PlayerWeapon.HitEnemyCallBack`：目标
  `Health.DontCombo` 为真时会调用
  `PlayerController.CancelLunge(combo.HitKnockback)`；
  `CancelLunge` 在参数非零时调用 `UnitObject.DoKnockBack`，以当前朝向
  的反方向推动玩家。
- 成品程序集包含 `PlayerController.CancelLunge` 的 Harmony 前缀补丁；
  触发条件为 `DoingHeavyAttack`、`CurrentWeaponInfo.WeaponData.
  PrimaryEquipmentType == Gauntlet(400)` 且命中反弹参数非零。
- 补丁只把该次命中反弹参数归零；不写玩家世界坐标，不修改全局伤害、碰撞、
  输入或敌人的正常击退。
- 2026-11-01 策划确认拳套重击命中不再使玩家因原生命中反弹移动位置；
  既有伤害、动作和输入行为正常，`3B26` 验收通过。

## 拳套重击多段伤害递增

**部分通过（策划部分验收，机制由 3B26.2 取代）**

- 2026-11-01 22:46 真实承伤段修复版 Release 构建通过，插件和 patcher 均
  0 warnings、0 errors；构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `0A10C90444EBAEBF735F8F62E97C6F3AB17150E26C189FD6B333D2E0B5B76ABB`。
- 原版处理函数包含 `S1 - Deal Damage` 与
  `S2 - Deal Damage 1…5` 六个伤害事件分支；`S1` 直接以 `Heavy` 承伤，
  `S2` 通过 `PlayerWeapon.CreateSwipe` 生成异步 Swipe。当前普通重击实测
  只触发 `S2` 分支。
- 2026-11-01 22:36 首次实机测试未生效。日志确认 Harmony 正常挂载、
  段事件识别正常，但本局 `S1` 出现 0 次，实际伤害事件只有
  `S2 - Deal Damage 1–4`，全部命中固定为 `damage=1.50, attack=Melee`，
  且没有 `damage ramp applied` 日志。
- 根因一：拳套重击后续 Swipe 传给 `CreateSwipe` 的伤害类型是
  `Melee(0)`，并非 `Heavy(1)`；首次实现错误限制了
  `AttackType == Heavy`。
- 根因二：事件名 `S2` 不代表实际第 2 段。当前普通重击可能完全没有 `S1`
  事件，因此不能统一把 `S2-1` 固定映射为第 2 段。
- 2026-11-01 22:43 第二次实机日志确认倍率代码已执行：
  `damage=1.50 / 1.65 / 1.80 / 1.95`；但正对距离约 `2.49` 的第一次真实
  命中直接为 `1.65`，且同一轮重击后部序列再次从 `S2-1` 开始，倍率回退。
  根因是按“生成的动画事件/Swipe”缩放，而不是按“实际造成伤害的顺序”计数。
- 最新修复将倍率移到 `Health.DealDamage` 前缀，按玩家当前拳套重击的真实
  承伤帧递增。同一 `Time.frameCount` 内的同段多目标和暴击双承伤共享倍率；
  下一承伤帧才增加 `0.10`。每次 `DoAttackRoutine` 新重击重置。
- 成品程序集包含 `PlayerWeapon.DoAttackRoutine` 重置补丁和
  `Health.DealDamage` 伤害前缀；计数状态为 `SuccessfulSegment` 和
  `LastDamageFrame`。
- 未修改距离、动画、范围或碰撞；真实承伤段版本尚未复测。

## 拳套重击按命中人数强化后续段

**已通过（策划实机测试与日志）**

- 2026-11-01 22:56 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；构建产物与安装 DLL 哈希一致。
- 插件哈希：
  `5861D4684CBA2982CEBE173FEC6DF3A798542FC4B7E129C763EE682C0E0B468D`。
- 静态核对成品程序集使用 `Health.DealDamage` 按真实伤害帧结算：
  `TargetsHitThisFrame` 以 `Health` 去重，新增目标使
  `PendingHitCount` 加一；进入下一承伤帧时把
  `PendingHitCount × 0.10` 加入 `LaterSegmentBonus`。
- 同段所有目标使用该段开始时的固定倍率；空挥和未命的 Swipe 不进入承伤
  路径，因此不增加后续段伤害。
- `PlayerWeapon.DoAttackRoutine` 新重击前缀清零段数、待结算命中、增伤和
  本帧目标集合。
- 2026-11-01 22:59 策划实机日志确认：
  - 单目标从 `1.50` 起，后续为 `1.65 / 1.80 / 1.95 / 2.10`，
    对应 `1.00 / 1.10 / 1.20 / 1.30 / 1.40`。
  - 双目标同段日志分别记录 `segmentHits=1` 与 `2`，两者倍率一致；连续
    双目标段为 `1.50 / 1.80 / 2.10 / 2.40 / 2.70 / 3.00`，符合
    `1.00 / 1.20 / 1.40 / 1.60 / 1.80 / 2.00`。
  - 部分段只命中一个目标时，后续倍率只增加 `0.10`；每次新重击前均出现
    `damage ramp reset for new heavy`。
- 2026-11-01 23:02 策划补充 100% 暴击回归：
  - 日志共 96 条拳套承伤，`newHit=True` 48 条、`newHit=False` 48 条；
    所有重复均为同一目标同帧暴击双承伤，保持同段同倍率。
  - 单目标暴击基础 `4.50` 依次为
    `4.50 / 4.95 / 5.40 / 5.85 / 6.30 / 6.75`，倍率
    `1.00–1.50`。
  - 双目标、双暴击的全段记录为
    `4.50 / 5.40 / 6.30 / 7.20 / 8.10 / 9.00`，倍率
    `1.00 / 1.20 / 1.40 / 1.60 / 1.80 / 2.00`。
  - 7 次新重击均独立重置；未发现同目标重复累计。
- 本次未直接操作其他武器；隔离由 `DoingHeavyAttack + Gauntlet(400)` 和
  `Team2` 目标条件保证。

## 匕首重击减伤与十层流血

**已通过（策划实机验收）**

- 2026-11-01 16:43 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；安装 DLL 与构建产物哈希一致。
- 插件哈希：
  `A6DF91582883693004EE94CFC81ABE229BA203912EEACDDAD8977DBA8565FE77`。
- 静态核对成品程序集包含 `Health.DealDamage` 的
  `DaggerBleedDamagePatch` Harmony 目标及前后置补丁。
- 直接伤害仅在攻击者为玩家 `ThrownDagger` 且目标不属于玩家队时减半。
- 每把飞刀对每个敌人的成功命中只增加一层，最高十层；状态按敌人独立保存。
- 每层跳伤为 `0.10 × 减半前单段伤害`，基础 `H=1.5` 时为 `0.15`。
- 流血每 `0.25s` 聚合结算，共享 `2.5s` 到期时间；任意有效命中刷新全组。
- 基础四层完整持续的理论值：
  `4 × 0.75 + 4 × 10 × 0.15 = 9.00`。
- 敌人 Spine 网格按层数向 `RGB(198, 50, 53)` 插值；旧假人常驻染色与
  `BloodDrip` 加载路径已从插件源码移除。
- 2026-11-01 18:22 策划运行日志确认：当前动态单段原始伤害 `H=2.25`，
  直接伤害减半后为 `1.125`，每层跳伤 `x=0.225`。
- 四层聚合跳伤记录为 `damage=0.900`，十层记录为 `damage=2.250`。
- 十层后额外命中记录 `stacks=10/10, added=False` 且刷新 `expiresAt`；
  满层完整窗口记录 10 次跳伤，随后以 `duration elapsed` 清除。
- 近战与远程假人获得独立层数、跳伤和到期记录；旧假人常驻染色与
  `BloodDrip` 加载记录均不再出现。
- 同一跳伤均恰有一条测试假人 `NoReaction` 承伤记录；视觉上的连续跳字来自
  `0.25s` 的真实聚合跳伤与直接伤害共同显示，不是单次事件重复执行。
- 本次新增异常检查未发现 `3B23` 相关异常；启动时仍有既有
  `SkeletonAnimationLODGlobalManager.Update()` 空引用。
- 2026-11-01 策划验收通过 `3B23.0`；连续跳字确认属于真实流血结算，暂不
  优化显示。

## 原生 BloodDrip 随流血层数调速

**已通过（策划实机测试与日志）**

- 2026-11-01 19:07 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；安装 DLL 与构建产物哈希一致。
- 插件哈希：
  `541DD0483D2908BCEE69ED97DD6E0B7C7B839736B83230D0C46C3966294E956B`。
- 流血期间动态加载 `Enemy Fire Flesh Swarmer` 的原生 `BloodDrip`，并复制
  为纯视觉对象挂到当前流血敌人的视觉根节点。
- 所有血滴粒子系统的 `simulationSpeed` 按 `0.25 × (层数 + 1)` 设置：
  1 层 `0.50`、2 层 `0.75`、3 层 `1.00`、10 层 `2.75`。
- 流血到期时销毁特效、停止加载协程并释放 Addressables 资源。
- 不修改敌人本体动画、移动、生命、伤害或受击响应；不恢复假人常驻血滴。
- 2026-11-01 19:18 策划测试完成并通过。日志确认近战与远程假人均成功附加
  原生 `BloodDrip`，每个目标包含 2 个粒子系统。
- 实测速度依次为 `0.50/0.75/1.00/1.25/1.50/1.75/2.00/2.25/2.50/2.75`，
  与 `0.25 × (层数 + 1)` 完全一致。
- 十层额外命中记录 `added=False`，速度保持 `2.75` 并刷新持续时间。
- 近战与远程假人的速度记录互相独立；各自流血到期后均输出清理记录。
- 未发现 `BloodDrip` 加载失败、`3B23.1` 新异常或资源句柄错误。

## 主界面测试环境提示窗口

**已通过（策划实机验收）**

- 已从 `StartupPatcher` 的 `MainMenuController.StartInput()` 注入序列中删除
  自定义确认窗口创建、标题、正文和显示调用。
- 项目源码中已无原提示窗口标题、正文及 `PatchWelcomePopup` 路径。
- 测试房间按钮的两层注入仍保留，删除弹窗后的主菜单通过策划实机确认。
- 2026-11-01 02:20 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；安装 DLL 与构建产物哈希一致。
- 2026-11-01 策划确认主界面测试环境提示窗口已删除，主菜单与测试房使用正常。

## 近战假人原生流血外观

**已通过（策划实机验收）**

- 程序集字段与资源目录确认 `EnemyFleshSwarmer` 有原版
  `ParticleSystem BloodDrip` 引用。
- 对应 Addressables 资源为
  `Assets/Prefabs/Enemies/DLC/Enemy Fire Flesh Swarmer.prefab`，使用键
  `30c995e27740a8c42a95cf117c1e3989` 加载。
- 实现复制该 prefab 中由 `BloodDrip` 字段直接引用的粒子子对象，并持续播放
  到近战假人身上；没有启用 `Health.BloodOnHit` 的一次性命中喷血。
- 2026-11-01 02:49 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；安装 DLL 与构建产物哈希一致。
- 2026-11-01 策划确认原生流血效果符合预期。

## 近战假人全身血红色流血提示

**已通过（策划实机验收）**

- 新增 `TestBleedingTint`，持续给假人全部 Spine `SkeletonAnimation` 网格
  的 `_Color` 属性写入 `Color32(198, 50, 53, 255)`。
- `LateUpdate()` 会重新应用该颜色，使临时受击闪光结束后自动恢复。
- 未修改全局材质，也未依赖辅助设置中的“闪烁效果”开关。
- 静态检查确认染色组件只操作 `Renderer`，不接触碰撞体。
- 为防止 `BloodDrip` 克隆子树携带原敌人物理组件，激活视觉对象前禁用并销毁
  其全部 `Collider2D` 与 `Rigidbody2D`，日志会记录移除数量。
- 实际日志确认克隆携带的非视觉组件为 `AssignCollisionPlaneOnSpawn` 和
  `TriggerSoundOnParticleCollision`，不包含碰撞体或 `Health`。
- 修复版改为先将来源 `BloodDrip` 设为 inactive，在 inactive 状态复制并删除
  全部非视觉组件，最后才激活视觉对象，避免来源脚本提前执行。
- 最新版把 `BloodDrip` 和染色控制器整体移到测试房独立视觉节点，假人子树
  不再包含任何新增视觉对象。
- 全身染色与 `BloodDrip` 合并为同一个不可分离的常驻功能，进入测试房时
  共同启用，退出时共同清理。
- 测试菜单中的 `8` 开关、状态行和切换逻辑已移除，菜单恢复为 `1 / 0 / 9`。
- 实机日志确认染色正常但缺少 BloodDrip 附加记录；根因是附加协程检查
  `inTestRoom` 时该标志尚未初始化，导致加载后提前退出。现已移除该检查，
  改为验证假人和视觉根节点是否存在。
- 假人承伤日志增加 `playerDistance`，用于核对实际命中距离。
- 生成日志增加视觉挂载前后的假人碰撞体类型、启用状态、中心和尺寸。
- 2026-11-01 16:08 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；安装 DLL 与构建产物哈希一致。
- 2026-11-01 策划确认全身血红色、BloodDrip、退出重进、受击表现和受击范围
  正常，`3B22` 全部任务通过验收。

## 启动、主菜单与测试房

**已通过（键鼠）**

- Startup patcher 被 BepInEx 识别。
- 标题页、主菜单“测试房间”按钮、欢迎弹窗和键盘进入路径均已实测。
- 上述“欢迎弹窗”证据属于删除前构建；当前构建要求不再显示该窗口。
- 测试房可生成 Boss 房、地砖、七件武器和原生无限血量假人。
- ESC 原生确认框的“是”“否”两条路径已实测。
- 退出测试房可返回主菜单。

## 存档隔离

**已通过**

- 测试房前后正式存档 JSON 的长度、修改时间和 SHA-256 完全一致。
- 当前实现使用临时 `DataManager`、禁用保存，并在退出时恢复原状态。

## 原生假人和伤害数字

**已通过**

- 原生守卫假人成功生成并保持存活。
- 锤普通/重击、剑、枪普通/重击等均取得真实 `Health.OnDamaged` 记录。
- 伤害飘字与真实日志的数值、攻击类型、穿透和暴击标记一致。
- 连续多段承伤不会让假人死亡或消失。

## 远程攻击假人

**已通过（键鼠）**

- 使用原生 `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Turret.prefab`。
- 远程假人独立于 `Enemy Simple Guardian` 生成，沿用无限生命配置。
- 保留原生 `EnemyTurrret.ShootArrowRoutine`，设置 `ShotsToFire=1`、
  `TimeBetweenShooting=1.50`、`ShootDelayTime=0.50` 并扩大索敌范围。
- 0.25 秒原节奏会让玩家在拾取武器和靠近前死亡，无法完成交互验收；改成
  1.5 秒后仍由原生 AI、协程和箭矢工作。
- 17:53 构建重启后，炮台成功生成于 `(1005.85, 980.68)`，位于测试房右侧。
- 间隔约 3 秒的两帧截图中，炮台位置未变化并持续出现原生箭矢/弹道；
  日志确认 `health=1000000/1000000, shots=1, interval=0.25`。
- 退出确认选择“是”后返回主菜单；再次进入只生成一个新炮台并恢复射击，
  未观察到旧炮台或上一轮弹丸残留。
- 18:17 构建实机日志确认近战假人 `(999.85, 997.18)`、炮台
  `(1001.65, 997.18)`，玩家碰撞体宽度 `0.60`，中心距 `1.80`，即精确
  3 身位；玩家可正常靠近并拾取武器。
- 设计师手动用锤重击炮台后，日志出现 6 条真实承伤记录：

```text
3BMod training-dummy hit: weapon=Hammer, damage=4.80, attack=Heavy, flags=0.
```

- 炮台受击后没有死亡、位移或停止攻击；18:37 的后续截图中仍有两枚原生弹丸。
- 18:38 最终 Release 重建与安装成功，插件和 patcher 均 0 warnings、0 errors，
  构建产物与安装 DLL 的 SHA-256 一致。
- 18:41 至 18:42 使用同哈希运行版本退出测试房，返回主菜单后重新进入；
  最新日志只出现一个新炮台，位置、生命和 `interval=1.50` 均恢复。
- 2026-10-31 17:52 首次实机：Room、近战假人和武器正常生成；远程假人生成失败。
  Unity 日志明确报
  `InvalidKeyException: No Location found for Key=Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Turret.prefab`。
- 已切换至 Catalog GUID 键 `eb26325c4f4eb45a0b90cfbff4561d82`；
  17:53 构建重启后已通过生成与持续射击验证。
- 证据：`.test-captures/3b13-fixed-testroom-0.png` 与
  `.test-captures/3b13-fixed-testroom-1.png`。
- 生命周期证据：`.test-captures/3b13-exit-prompt-2.png`、
  `.test-captures/3b13-confirmed-exit.png`、`.test-captures/3b13-reentered.png`。
- 受击和射击证据：`.test-captures/3b13-final-hit-0.png`、
  `.test-captures/3b13-final-hit-1.png`、
  `.test-captures/3b13-final-sustained-fire.png`。
- 最新生命周期证据：`.test-captures/3b13-final-exit-prompt.png`、
  `.test-captures/3b13-final-main-menu.png`、
  `.test-captures/3b13-final-reentered-ready.png`。
- 完整日志快照：`.test-captures/3b13-final-player.log`。

## 武器兼容

**部分通过**

- 最左侧剑和最右侧枪均已通过键盘 `E` 实际装备。
- 斧重击两轮、匕首重击两轮均成功生成原生投射物，之后玩家可立即移动。
- 枪械普通攻击和重击有真实承伤记录。
- 剩余风险：七种武器尚未逐一完成普通、重击和特殊攻击整轮验收；
  枪械多弹丸拆分和瞄准稳定性未完整验收。

## 飞斧全程摧毁敌方弹丸

**已通过（策划实机验收）**

- 实现使用原生 `ThrownAxe` 生命周期和双向轨迹检测，覆盖飞斧与敌方弹丸在两帧
  之间交叉的情况。
- 2026-11-01 策划完成炮塔对射验收，暂未发现 BUG，`3B14` 已关闭。

## 武器试验菜单与 100% 暴击

**已通过（键盘锤重击）**

- 菜单使用原生 `UI Text PopUp` 字体和材质显示。
- 键盘 `1` 可开启/关闭，状态文字和“暴击：开/关”提示同步。
- Harmony 已挂载 `PlayerWeapon.GetCritChance`，当前共 7 个 Harmony 目标。
- 开启后锤重击日志：

```text
3BMod 100% critical toggle: enabled=True.
3BMod training-dummy hit: weapon=Hammer, damage=14.40, attack=Heavy, flags=Crit.
```

- 同一次挥锤触发两次真实承伤，因此日志出现两条相同暴击记录；该次数已由
  `3B12` 对照原版程序集确认。
- 关闭后锤重击恢复橙色 `-4.8`，不带 `!`。
- 证据：
  `.test-captures/cheat-menu-installed-final-0.png` 至
  `.test-captures/cheat-menu-installed-final-6.png`、
  `.test-captures/cheat-menu-crit-off-attack-3.png`。
- 键盘 `0` 炮塔攻击开关已由设计师实机验收；`3B15` 已关闭。

## 近战假人攻击开关

**已通过（策划实机验收）**

- 2026-10-31 23:33 Release 构建通过，插件与 patcher 均 0 warnings、0 errors；
  安装 DLL 与构建产物哈希一致，插件哈希
  `F429C143C41178B85A5435790F85351D229E58D8A61159AD6F177457D9333F04`。
- 菜单已加入 `[ 9 ] 近战假人攻击 开启/关闭`，支持主键盘和小键盘 `9`。
- 开关通过原生 `EnemySimpleGuardian.enabled`、协程停止和伤害碰撞停用/恢复
  实现；固定位置由 `maxSpeed=0`、`Rigidbody2D.FreezeAll` 和每帧位置锁定共同
  保证，无限生命沿用原配置。
- 2026-11-01 策划验收通过，暂未发现 BUG，`3B16` 已关闭。

## 剑重击挡下近战后必定暴击

**已通过（策划实机验收）**

- 2026-11-01 00:58 星星维护版 Release 构建通过，插件与 patcher 均 0 warnings、
  0 errors；安装 DLL 与构建产物哈希一致，插件哈希
  `AAAEB9EBFE2ECC0AE6192EF1E9E03EC979DC07941F94539E1A74DB63A5AFE28F`。
- 程序集核对确认剑重击蓄力使用原生 `DoingHeavyAttack`、
  `HoldingForHeavyAttack` 和 `EquipmentType.Sword` 状态；普攻与其他武器不会
  满足该组合。
- 敌方近战伤害在 `HealthPlayer.DealDamage` 前按 `Melee/Heavy` 与
  `UnitObject` 攻击者拦截，投射物和环境攻击不满足拦截条件。
- 每次新剑重击开始时清空本次“已挡近战”记录；免伤成功时标记，只有剑重击
  `Swipe.Init` 能消费该标记并把本次 `CritChance` 设为 `1f`。
- 成功格挡时显示玩家武器已有的 `CriticalTimer` `"charged"` 星星动画；只清理
  本机制临时激活的显示，原生已激活的暴击计时器状态不被强制关闭。
- 用户实机日志确认旧版三次格挡均触发免伤、星效调用与条件暴击；没有格挡
  记录的样本未发生敌人近战命中。星星实际不可见的原因是释放时同帧清理。
- 新版将星星最短可见时间设为 0.5 秒，并把免疫窗口扩到整个
  `DoingHeavyAttack` 剑重击动作；敌方非投射物接触伤害均视为近战。
- 音效重复确认由视觉维护每帧调用 `UpdateCharging` 引起；现在每次蓄力最多
  播放一次 `crit_ready`，视觉仍独立刷新。
- 00:52 启动实例日志显示所有格挡均执行星星分支，但
  `temporaryVisual=False`：`CriticalTimer` 根节点原本激活，旧逻辑因此跳过
  内部图标维护。新版使用独立视觉状态持续管理星星。
- 旧版用户实机日志已确认免伤入口与剑重击暴击入口可触发，但同时确认旧实现
  会无条件覆盖每次剑重击；后续修复版已纳入本轮策划验收。
- 2026-11-01 策划验收通过条件免伤、条件暴击、星星和音效，暂未发现 BUG，
  `3B17` 已关闭。

## 枪械弹药恢复速度

**已通过（策划实机验收）**

- 2026-11-01 01:32 Release 构建通过，插件与 patcher 均 0 warnings、0 errors；
  安装 DLL 与构建产物哈希一致，插件哈希
  `78FA40FC81E30EDACCE4223D909FC5502211BAB51ECC23D671574F00D54B1CC1`。
- 原生 `BlunderAmmo.FixedUpdate` 使用 `blunderRechargeTimerReload` 累计恢复；
  本任务仅把每个实例的原生间隔从默认 `0.6s` 调整为 `1.2s`。
- 弹匣容量、单发消耗、`AddAmmo()` 声音、伤害、暴击和攻击状态机未修改。
- 2026-11-01 策划验收通过恢复计时、环形进度、循环装填和切枪，暂未发现 BUG，
  `3B18` 已关闭。

## 空弹开火不重置枪械恢复进度

**已通过（策划实机验收）**

- 2026-11-01 02:04 重击同步版 Release 构建通过，插件与 patcher 均
  0 warnings、0 errors；
  安装 DLL 与构建产物哈希一致，插件哈希
  `43DE65631772155D9ED2596BFA67A2CB4C5A5584A4355F4AFF2C7729A7F659D9`。
- `PlayerWeapon.DoBlunderbussAttack()` 在 `UseAmmo()` 失败后调用
  `JamBlunderbuss()`；原版在那里把 `blunderRecharge` 清零并启动归零动画。
- 新补丁在 `JamBlunderbuss()` 前后保存并恢复 `blunderRecharge`，撤销时间环
  归零 tween；原版空弹音效保留，卡壳计时和视觉动画改为 `0.3s`。
- `FixedUpdate()` 卡壳期间不再提前返回，原生恢复计时与环形进度持续累计。
- `DoBlunderHeavyAttack()` 的独立 `0.55s` 收尾已通过 IL 条件替换：仅空弹失败
  时返回 `0.3s`，成功重击仍为 `0.55s`。
- 2026-11-01 策划验收通过普通/重击空弹 `0.3s`、期间恢复、原版音效和成功
  重击原时长，暂未发现 BUG，`3B19` 已关闭。

## 测试房炮塔默认停止射击

**已通过（策划实机验收）**

- 2026-11-01 01:43 Release 构建通过，插件与 patcher 均 0 warnings、0 errors；
  安装 DLL 与构建产物哈希一致，插件哈希
  `35A85974204BC1C7D42C6F2794DBAA7441D6D0B9752D792D29189153F099E396`。
- 远程炮塔在测试房 GameObject 激活前执行 `StopAllCoroutines()` 并设置
  `enabled=false`，避免原生 `OnEnable` 自动开始射击。
- 菜单在炮塔关闭后初始化，因此默认显示“炮塔攻击：关闭”；原有 `0` 开关仍
  可恢复原生索敌和 1.5 秒射击循环。
- 2026-11-01 策划验收通过默认关闭、无初始弹丸、按 `0` 开启和退出重进，
  暂未发现 BUG，`3B20` 已关闭。

## 原版暴击伤害次数对照

**已通过（程序集静态证据 + 既有实机记录）**

- 对照程序集：
  `Cult Of The Lamb_Data\Managed\Assembly-CSharp.dll`
- SHA-256：
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`
- `PlayerWeapon.AttackDealDamage` 将 `GetCritChance()` 传给原生 `Swipe.Init`；
  测试房的 Harmony postfix 只把该概率限制为 `1f`。
- 原生 `Swipe.OnTriggerEnter2D`（MetadataToken `0x060062B2`）中：
  非暴击只执行分支后的 `DealDamage`；进入暴击分支时先执行一次，随后仍会
  执行同一个后续 `DealDamage`，合计两次真实承伤。
- `TestTrainingDummy` 对每次 `OnDamaged` 只创建一个自定义飘字，现有实机截图
  `cheat-menu-installed-final-2.png` 显示两条 `-14.4!`，与两条承伤日志对应。
- 结论：原版挥击暴击为两次伤害，测试房未重复伪造伤害提示或受击特效，
  因此 `3B12` 不需要修改游戏代码。

## 输入设备

**部分通过**

- 键盘和鼠标攻击均取得独立真实承伤记录。
- 当前机器没有 XInput 手柄，实体手柄路径未验证。
- 菜单键盘 `1` 尚未接入手柄或统一输入抽象。
- 活动输入设备切换后的焦点、提示和 glyph 刷新未完整验证。

## 已知测试房风险

**未解决**

- 玩家未开启游戏内置免伤时，被炮台击杀后点击“继续”会进入不适配临时场景的
  原版死亡房流程，并可能黑屏。3B13 使用游戏内置免伤完成交互验收；该死亡隔离
  问题不改变炮台本身的验收结果，但应另立任务处理。

## 重新实机测试的前提

- 除策划明确指定，所有测试由策划执行并反馈，大肥鱼不自行启动或操作游戏。
- 构建安装后由策划正常重启游戏，确保加载最新 DLL；不得依据旧进程内存判断。
- 没有策划反馈或明确指定的其他证据，不得把功能写成已通过。

## 原版小怪硬直与控制机制调查

**已完成（静态检索；未经实机验证）**

- 2026-11-01 按策划要求只查原版文字、程序集和美术资源，未编译或启动游戏。
- 对照程序集：
  `Cult Of The Lamb_Data\Managed\Assembly-CSharp.dll`
  SHA-256
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`。
- 简体中文资源表 SHA-256：
  `FA2715FF35C08DBBDE985FE76B65477D7320042F298D1D915CF9736EA9091705`。
- 中文可见文本没有把“眩晕”“硬直”“倒地”作为独立状态名；存在“冻结”、
  “击退”和“支配”效果描述。“击倒”出现于击败敌人或主教的语境，不等同于
  可恢复的倒地硬直。
- 普通小怪常见 `CanBeInterrupted` 受击流程：关闭伤害碰撞、停止当前行为、
  清寻路、播放待机/受击动作并硬直约 `0.5s`，随后恢复 AI；部分实现带
  反击分支。`NoReaction` 可绕过受击反应。
- `EnemyHopper`、`EnemyBoomerangHopper`、`EnemyFleshSwarmer` 进入
  Vulnerable 并播放 `hit -> idle`；原版预置体常见 `stunnedDur=0.2s`。
  部分变体设置 `canBeStunned=false`，必须按实例判断。
- `EnemyBat`、`EnemyBulbLamb` 可打断当前攻击，硬直约 `0.5s`；
  预置体击退倍率均为 `0.8`。
- `EnemyDog`（雪原洞穴/冲锋狗）在 `HP < 50%` 后首次有效受击触发一次性
  倒地：`2.25s`，`knockback -> knockback-reset`，方向冲量 `1500 x 25`
  持续 `0.25s`，音效为
  `event:/dlc/dungeon05/enemy/dog_pack/mv_knockdown_start/getup`。
- `EnemyDogPack` 在 `HP < 50%` 且进入环阵后触发倒地；持续
  `2.25s - Random(0~1s)`，动画与音效同上。
- `EnemyDog` 钻地攻击结束后另播 `stunned -> stunned-reset`，持续 `3s`。
- `EnemyDogMageFlee`、`EnemyNecromancer`、`EnemySummoner`、
  `EnemyPetSummoner`、`EnemySummonerLightning` 被投射物命中时停掉当前协程，
  硬直约 `2s`；前两者之外的施法者通常播 `stunned`，死灵法师播待机动画。
  硬直中的后续投射物显示 `HitFX_Blocked`，不刷新硬直。
- `EnemyScuttleCharger` 撞墙后停止冲锋并硬直 `1s`。
- `EnemySegmentedWorm` 头部受击后头、尾停控 `0.5s`，伴随 `0.5s` 击退；
  被切分出的新头部通过 `CurrentSplitStunnedDuration` 眩晕 `1s`。
- `Cower` 组件在投射物命中或格挡反击时执行 `stagger -> stagger-loop ->
  stagger-up`，硬直 `3s` 加 `0.633s` 起身；重击或配置近战可走
  `knockback -> knockback-loop -> knockback-up`。已确认森林剑士、森林网球弓手、
  骷髅羊剑士等预置体使用该组件。
- `Health.AddIce` 将小怪移动倍率降至 `0.1`、Spine 时间缩放降至 `0.25`，
  青色染色、冰粒循环和状态计时；默认 `3s`。冻结所有敌人的持续时间为
  普通 `20s`、困难 `15s`、极难 `10s`，战斗房操纵为 `5s`。
- `Health.AddFreezeTime` 才将移动倍率和 Spine 时间缩放压到 `0.0001`；
  这是短暂全局停时，不是 `AddIce` 的减速冻结。
- `Health.AddCharm` 将目标 `Team2` 改为 `PlayerTeam`，默认 `5s`；黄色染色、
  支配粒子/音效和状态计时。支配诅咒文案分别为概率支配投射物、概率支配
  近战命中目标、直接命中必定支配。
- 引擎级 HitStop 默认 `0.1s`，通过把 `Time.timeScale` 设为 `0` 暂停全局，
  不属于单个敌人的硬直。
- 美术文字命中：Human Enemies 参考资源含
  `knockback.asset`、`knockback-loop.asset`、`knockback-up.asset`、
  `stagger.asset`、`stagger-loop.asset`、`stagger-up.asset`。
- 小怪 Spine 源资源含 Dog、Hopper、FleshSwarmer、Bat、Bulb Lamb 和
  Necromancer 的 atlas/png/skel/SkeletonData；代码引用的实际动画名包括
  `hit`、`idle`、`stunned`、`stunned-reset`、`knockback`、
  `knockback-reset`、`stagger`、`stagger-loop`、`stagger-up`。
- 通用命中表现使用
  `Assets/Art/Spine/VFX/HitImpacts/HitFX.*` 与 `HitImpact.*`；施法者硬直中
  的免疫命中使用 `HitFX_Blocked`。
- 冰/支配群体 VFX 位于
  `Assets/Art/RelicVFX/EffectAll_VFX/`：
  `RelicVFX_Particle_FreezeAll.prefab`、`RelicVFX_Particle_FreezeTime.prefab`、
  `BiomeVFX_Particle_FreezeTime.prefab`、`RelicVFX_Particle_CharmAll.prefab`
  及对应材质；支配诅咒另有 `ArrowPlayerCharm_*`、`GoopBomb_Charm` 和
  `FX_MegaSlash_CharmWall` 材质。
- 状态计时按类型加载：冻结使用
  `Assets/Prefabs/Enemies/Misc/Enemy Ice Ticker.prefab`，支配使用
  `Assets/Prefabs/Enemies/Misc/Enemy Charm Ticker.prefab`；原版没有找到
  单独的通用眩晕图标。

## 测试房假人移动与快捷键调整

**已通过（策划实机验收）**

- 2026-11-01 20:56 执行 `.\build.ps1 -Configuration Release`，插件和
  Startup patcher 均 0 warnings、0 errors。
- 插件构建产物与安装 DLL 哈希一致：
  `853DB9DA475058FD6FFEA885A50E83DA24CEB05E1E6F94C1A992450AD895334F`。
- patcher 构建产物与安装 DLL 哈希一致：
  `52C95F64AB61AED3C9969499D2666D2BF54324D3B12283122C79BD7FA807625B`。
- 成品程序集确认 `TestStationaryAttackDummy` 包含独立
  `MovementEnabled`、`AttackEnabled`、`SetMovementEnabled()` 和
  `SetAttackEnabled()`。
- 移动开启时，原生 `EnemySimpleGuardian` 恢复 `UsePathing`、原始
  `maxSpeed`、`SpeedMultiplier`，并把子刚体从 `FreezeAll` 切换为
  `FreezeRotation`；移动关闭时恢复原位置并重新冻结刚体。
- 攻击关闭时通过 `GlobalAttackDelay=float.MaxValue`、关闭
  `CanDoRingShot/CanDoBoomerangShot/CanDoPatternShot` 和伤害碰撞抑制攻击，
  因此移动开启不依赖整个守卫组件处于禁用状态。
- 成品 IL 确认主键盘 `KeyCode` 值 `50/51/52` 与小键盘值
  `258/259/260` 分别绑定移动、近战攻击、炮塔攻击；旧 `0/9` 分支已不存在。
- 成品菜单字符串确认显示 `[ 2 ] 近战假人移动`、`[ 3 ] 近战假人攻击`、
  `[ 4 ] 炮塔攻击` 和“按 1 / 2 / 3 / 4 切换”。
- 2026-11-01 21:15 策划确认本任务验收通过；默认状态、`2/3/4` 开关、
  移动/攻击组合、旧键失效和退出重进由策划实机确认符合本任务要求。
- 本任务未新增正式存档写入。

## 锤重击释放阶段半速移动

**已通过（策划实机验收）**

- 本任务将原 `3B25.0` 修订为 `3B25.1`；旧版蓄力阶段半速方案未验收，
  已由本实现取代。
- 2026-11-01 21:33 执行 `.\build.ps1 -Configuration Release`，插件和
  Startup patcher 均 0 warnings、0 errors。
- 插件构建产物与安装 DLL 哈希一致：
  `71646D3CB11E2895BF9C733A714EE1838B5822819FBD0F2BC811BD905E6A59D5`。
- patcher 构建产物与安装 DLL 哈希一致：
  `52C95F64AB61AED3C9969499D2666D2BF54324D3B12283122C79BD7FA807625B`。
- 成品程序集确认旧 `DoHammerHeavyAttack.MoveNext` 后置补丁已移除；蓄力
  阶段不再接管移动。
- 新条件为 `Attacking(2) + DoingHeavyAttack + Hammer(200)`。有方向输入时，
  以 `GetPlayerMaxSpeed() × 0.5` 覆盖 `speed`、按输入设置 `forceDir`，
  并同步玩家 `UnitObject.vx/vy`；无输入时把速度和实体速度归零。
- 条件会随攻击结束或中断清除 `DoingHeavyAttack` 而结束，不修改
  `RunSpeed`、输入映射、全局时间缩放或其他武器状态。
- 2026-11-01 21:43 策划确认蓄力阶段、释放阶段半速移动及恢复行为验收通过。

## 锤重击概率秒杀普通小怪

**已通过（策划暂时验收）**

- 2026-11-01 21:51 执行 `.\build.ps1 -Configuration Release`，插件和
  Startup patcher 均 0 warnings、0 errors。
- 插件构建产物与安装 DLL 哈希一致：
  `26157397AB1BF3E7DEA20B9741F31A3BB76A6693C9BDE3F67BE079AEB2ED2DA7`。
- patcher 构建产物与安装 DLL 哈希一致：
  `52C95F64AB61AED3C9969499D2666D2BF54324D3B12283122C79BD7FA807625B`。
- 原版 `Swipe` 以玩家 `Health.gameObject` 作为 `Health.DealDamage` 攻击者，
  锤重击传递 `AttackTypes.Heavy`；因此可在正常承伤入口识别玩家、当前武器和
  `DoingHeavyAttack`。
- 新判定只接受存活的 `Health.Team.Team2` 目标。每个玩家以
  `PlayerWeapon.TimeOfAttack + Health` 去重，使同一次锤重击的多段命中或
  暴击双承伤对同一目标最多掷骰一次。
- 每次判定使用 `Random.Range(0, 100) < 33`；成功时将本次 `Damage` 提升到
  目标 `CurrentHP`，让死亡、掉落和回调继续走原版 `Health.DealDamage`。
- Boss 排除使用 `UnitObject.IsBoss`；小 Boss 额外检查
  `EnemySimpleGuardian.isMiniBoss`。Jelly Boss 配置资源静态确认 Boss 与小
  Boss 的 `isBoss=true`，同场景普通敌人为 `false`。
- 成品程序集确认概率常量 `33`、随机范围 `0–99`、`Heavy`、`Team2`、
  `IsBoss`、Guardian `isMiniBoss` 和目标去重逻辑均已编译。
- 2026-11-01 21:58 策划测试日志记录 21 次有效判定，其中 9 次
  `instant-kill`、12 次 `normal-damage`；当前样本成功率 42.86%，样本过小，
  不能据此判断 33% 概率有偏差。
- 同一 `attackTime` 下多次出现两个不同目标各自独立掷骰；未发现同一目标在
  同一次攻击内重复记录。测试房 100 万生命假人的成功分支把承伤提升到
  `1000000`，失败分支保持普通 `6.00` 承伤。
- 正式房间两只森林虫已进入判定，但其原始锤重击伤害 `27.63` 已高于目标
  当前生命值 `9.5/11`，因此这两次无法单独证明秒杀分支造成实际击杀。
- Boss Rush 段有 40 次锤重击释放，只有 4 次判定且目标均为普通森林虫，
  Boss 目标判定为 0 次；同期记录 2 次 `Taken Boss Damage = True`。
  成品程序集确认该字符串位于 `MiniBossController.MiniBossController_OnDie`
  与 `DoubleMinibossController.MiniBossController_OnDie`，属于 Boss/小 Boss
  死亡回调；另有 Jellyfish Boss 的 `gethit/death` 音效路径事件及
  `KILL_BOSS_1` 成就解锁。该证据支持 Boss 排除；尚未遍历全部 Boss/小 Boss，
  保留为后续回归风险。
- Boss Rush 加载段出现 199 条 `The referenced script on this Behaviour`
  警告、6 条 `jellyfish_large/gethit` FMOD 事件缺失，Boss 死亡后又出现
  2 条 static body `MovePosition` 警告；没有发现可归因于 3B25.2 的异常，
  但这些既有资源、音频或尸体处理问题仍需独立排查。
- 日志未出现 3B25.2 相关异常。启动阶段仍为既有
  `SkeletonAnimationLODGlobalManager.Update()` 空引用；结束阶段 DOTween
  safe mode 汇总 13 个错误，来源尚未定位。
- 2026-11-01 22:05 策划确认 3B25 系列暂时通过并结束；`3B25.1` 与
  `3B25.2` 均已关闭。
