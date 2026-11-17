# 3BMod 验证记录

最后更新：2026-11-09（Asia/Shanghai）

状态只使用以下三种：

- **已通过**：有当前安装版构建或实机证据。
- **部分通过**：只覆盖部分武器、输入或场景。
- **未验证**：不能从现有证据确认。

## 3B57.1 序号94受击立即跳跃

**已通过（策划实机验收）**

- 沿用3B57.0完整身份链：94的Prefab为
  `Enemy Forest Patrol Worm Variant`，精确类为
  `EnemyPatroller / Assembly-CSharp`。
- 原生`EnemyPatroller.OnHit`在`JumpOnHit=false`时停止协程并执行
  `ApplyForceRoutine`，形成受击硬直与击退。
- 当前`EnemyPatroller.OnHit`前缀只处理血战精确94和可解析为玩家的伤害。
- 玩家普通攻击类型`Melee/Projectile/Bullet/NoKnockBack`每次累计1；
  第2次时触发立即跳跃。
- `Heavy`、玩家`playerWeapon.DoingHeavyAttack`或玩家投掷斧/匕首视为重击；
  第一次即触发立即跳跃。
- 敌方、毒、燃烧、冰冻、碰撞和其他非玩家来源不累计、不触发。
- 触发时停止所有旧协程，复位`ApplyingForce=false`、
  `DisableForces=false`，保留红闪和镜头反馈，并直接启动原生私有
  `DiveMoveRoutine`；不经过0.3秒`DelayDiveRoutine`。
- 由于前缀在原生`EnemyPatroller.OnHit`执行前返回，不使用
  `ApplyForceRoutine`、击退或受击动画，实现不受硬直影响。
- 每次触发清空普通伤害累计；禁用、离战、对象池复用和插件关闭时清空。
- 立即跳跃仍调用3B57.0的`GetNewPlayerPosition`前缀，因此继续使用6格落点
  和`MoveSpeed=12`，保持约0.5秒浮空时间。
- 2026-11-09 23:25执行`.\build.ps1 -Configuration Release`；插件与
  patcher均`0 warnings / 0 errors`。
- 安装插件SHA-256：
  `30E9B81EF464AF9476CBCE8001EDF61DC2F1A767528DEEB473BFC492DB000FCE`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装DLL与`obj/Release`构建产物逐字节一致。
- 成品反编译确认2次普通累加、`DiveMoveRoutine`反射调用、
  `StopAllCoroutines`、`ApplyingForce`复位、玩家投射物/投掷/法术Owner识别
  和`EnemyPatroller.OnHit`补丁。
- 新增`.test-captures/3b57.1-runtime.log`，首次测试应核对普通累计、
  重击立即触发和实际攻击来源。
- 2026-11-09策划完成实机测试并明确反馈“验收3B57.1”；玩家两次普通命中或
  一次重击在触发帧立即跳跃、不受受击硬直影响纳入验收结论。
- 跳跃继续使用3B57.0验收的6格落点和约0.5秒浮空时间；离战与对象池清理
  未发现残留。
- 存档：本机制不读取或写入正式存档。

## 3B57.0 序号94索敌、跳距与浮空时间强化

**已通过（策划实机验收）**

- 身份链已完整证明：
  - 94 -> `19948de4d578fee45a381d99751a0267` ->
    `Assets/Prefabs/Enemies/Dungeon 3/Enemy Forest Patrol Worm Variant.prefab`。
- Prefab 位于`376366ab4b51501ff0febb3a2c1d5b03.bundle`；根脚本组件
  PathID`6179383477769765529`的`m_Script`为
  `-4290209327937486783`。
- MonoScript精确解析为`EnemyPatroller`、`Assembly-CSharp`、空命名空间。
- Prefab原生值：`AttackTriggerRange=3.0`、`VisionRange=15`、
  `MoveSpeed=6.0`、`ArcHeight=4.0`、`DiveDelay=2.0`、
  `NumberOfDives=2`。
- `EnemyPatroller.GetNewPlayerPosition`原生固定选择距玩家方向4格的位置；
  `DiveMoveRoutine`使用`Duration=distance/MoveSpeed`推进空中二次曲线。
- 当前仅对血战、精确94实例覆盖`AttackTriggerRange=4.5`和`MoveSpeed=12`。
- `GetNewPlayerPosition`前缀以同一原生方向、两次尝试、房间边界和
  `Physics2D.CircleCast`检查选择6格落点，保留贴墙时的原生可达性回退。
- 开放区域理论值：跳跃水平距离`4 -> 6`，浮空时间
  `4/6=0.6667s -> 6/12=0.5s`；距离提高50%，时间缩短25%。
- `ArcHeight=4`、`NumberOfDives=2`、`DiveDelay=2`、落地伤害窗口、
  动画、音效、巡逻/追击、受击和死亡流程不变。
- 离战、禁用和插件关闭时恢复实例原生`AttackTriggerRange=3`与
  `MoveSpeed=6`；对象池复用后重新应用，不修改Prefab资产。
- 原编号为`3B56.1`；2026-11-09任务正式转为`3B57.0`，运行日志同步改为
  `.test-captures/3b57.0-runtime.log`。
- 2026-11-09 23:16执行`.\build.ps1 -Configuration Release`；插件与
  patcher均`0 warnings / 0 errors`。
- 安装插件SHA-256：
  `768548AD165B79D1590849AE5D61BA5F49A6671D526BD39027765CDD8DA91C19`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装DLL与`obj/Release`构建产物逐字节一致。
- 成品反编译确认1.5索敌倍率、6格落点、2倍速度、`EnemyPatroller`补丁、
  私有落点字段和房间边界引用均已编译。
- 2026-11-09策划在任务编号转为`3B57.0`后明确反馈验收；索敌范围、
  6格跳距、缩短浮空时间和离战恢复纳入验收结论。
- 存档：本机制不读取或写入正式存档。

## 3B56.0 序号81/82双向十发强化

**已通过（策划实机验收）**

- 身份链已完整证明：
  - 81 -> `97259fc37f581f94dba8be149bfba116` ->
    `Assets/Prefabs/Enemies/Dungeon 2/Enemy Forest Turret - Changing Direction.prefab`；
  - 82 -> `5155d7a3ab3d1c3499319cb9f9901d98` ->
    `Assets/Prefabs/Enemies/Dungeon 2/Enemy Forest Turret -Forced Direction.prefab`。
- 81/82 Prefab 的根射击组件分别指向 PathID
  `-7218736059779988875`、`5409717929856650189`，其 `m_Script`
  均为 `5142842518307688387`。
- MonoScript 精确解析为
  `EnemyTurrret_HorizontalVertical`、`Assembly-CSharp`、空命名空间。
- 两个 Prefab 均位于 bundle
  `9ea1eaf9061d282d33c7cc82b5a0b838.bundle`；共同依赖
  `836226e36f5a542aeea08163c6ebb164.bundle`。
- 81原生配置为 `ShotsToFire=5`、`ForceShootingDirection=0`、
  `coolDownChangingDirection=0.33`。
- 82原生配置为 `ShotsToFire=5`、`ForceShootingDirection=1`、
  `shootingDirection=Right`、`coolDownForcedDirection=0.5`。
- 当前实现只匹配精确81/82名称，并在血战、81/82目标有效且原生射击延迟
  到期时截获5发启动点。
- 每次循环执行10个射击节拍；每拍同时生成 `LookAngle` 正向1枚和
  `Utils.Repeat(LookAngle + 180°, 360°)` 反向1枚，共正向10发、反向10发。
- 81两条弹道共享原生本次选定的上/下/左/右方向；82保持原生强制向右，
  形成向右10发、向左10发的双向弹道。
- 投射物继续使用81/82自身序列化的 `Arrow` Prefab，速度`6`、敌人阵营、
  Owner和原生 `Projectile` 命中流程；每发间隔`0.2s`。
- 保留原生瞄准提示、镜头抖动、`shoot/idle`动画、方向判断和
  `coolDownChangingDirection/coolDownForcedDirection`。
- 策划首轮实机测试后确认正向和反向弹道已可用，但反向弹道缺少对应预警。
- 当前按需复制原生81/82的 `Aiming` GameObject，保留原生 `SpriteRenderer`
  和 `HideIfUIDisabled`；副本位于同一父级，复制位置与缩放，并按本次反向
  弹道设置180°方向。
- 反向预警每次刷新同步正向Sprite和颜色，闪烁跟随原生0.12秒节奏；
  不强制覆盖Renderer.enabled，继续由复制的 `HideIfUIDisabled` 管理UI隐藏。
- 离战时反向预警隐藏；炮塔禁用和插件关闭时销毁副本，防止对象池复用后
  残留第二个预警。
- 离战、禁用和插件关闭时停止当前双向协程，恢复 `Shooting=false` 和原生
  射击入口，不修改所有炮塔或全局投射物逻辑。
- 2026-11-09 23:01 执行反向预警版 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `4DFEA4941CC61CCB9E5CECEFBD4B035C09D71C7B5E06FEB2FF0158F609DA48AE`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装 DLL 与 `obj/Release` 构建产物逐字节一致。
- 成品反编译确认 `ShotsPerDirection=10`、正向与反向各调用一次
  `SpawnProjectile`、反向角度包含`+180f`；
  `ShowReverseAiming`包含原生Aiming复制、位置/缩放复制和180°定位，
  `HideReverseAiming/DestroyReverseAiming`分别包含隐藏与销毁路径。
- 补丁目标为
  `EnemyTurrret_HorizontalVertical.OnEnable/Update/OnDisable`。
- 首轮确认双向弹道；反向预警补齐后由策划复测，并在2026-11-09明确反馈
  “3B56.0验收”。81/82双向十发、两侧预警、闪烁同步和清理纳入本次验收结论。
- 存档：本机制不读取或写入正式存档。

## 3B55.0 序号87强化方案

**已通过（策划实机验收）**

- 身份链已完整证明：
  - 84 -> `b6be01f32253c5d4284c5156a9f47535` ->
    `Enemy Forest Charger.prefab`；
  - 85 -> `d86f2679e7cf24493a62d5a336cd92fc` ->
    `Enemy Forest Exploding Charger.prefab`；
  - 87 -> `98ece1dc68cf554439c86d0266d77c63` ->
    `Enemy Forest Jelly Spawner Explosive.prefab`；
  - 89 -> `baa8e68fc6e374399a374bd5e4499cec` ->
    `Enemy Forest Jellyfish Exploder Baby.prefab`。
- 84/85 Prefab 的 `m_Script` 均为
  `MonoScript(pathID=8268845512484226988, EnemyJellyCharger,
  Assembly-CSharp)`。
- 87 Prefab 的 `m_Script` 为
  `MonoScript(pathID=9027665951891223251, EnemyBlueJellySpawner,
  Assembly-CSharp)`。
- 89 Prefab 的 `m_Script` 为
  `MonoScript(pathID=1684764440670839964, EnemyExploder,
  Assembly-CSharp)`。
- 四个 Prefab 均位于 bundle
  `376366ab4b51501ff0febb3a2c1d5b03.bundle`；脚本均在
  `3fcca9a4bda8ced84b8818f970eef896.bundle`。
- 当前实现仅在血战、精确 Prefab 名或唯一85 GUID资源签名命中时启用。
- `EnemyBlueJellySpawner.Update` 后置补丁观察原生 `spawning` 的
  `false -> true` 边沿，不改写原生85召唤；附加84等待相同
  `spawnDuration` 后从87当前位置生成。
- 附加84复用87原生 `givePath`吐射方向、`growSpeed/growEase`、吐射击退、
  阵营伤害倍率、房间/宝箱登记、对象池和 `spawnedAmount`死亡计数；84自身
  Prefab、冲刺、制导和爆炸参数不变。
- 补丁通过原生 `teleporting` 状态在传送开始时记录起点；等原生
  `teleporting=false` 后再读取稳定落点，最终位移超过 `0.1` 才排队终点89。
- 89传送标记使用精确89 Prefab及原生 `EnemyExploder` 生命周期，并登记到
  战斗房间和宝箱计数；3B53.1死亡弹幕继续按89名称生效。
- 离战、敌人禁用和插件关闭时停止未执行的附加84/排队89并重置传送事件；
  插件关闭时释放本模块 Addressables 句柄。
- 2026-11-09 22:38 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `EE43D00E1525B085791AB03F6F2B9EF304871F679D928D8F5AE5C7DFD26549F4`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装 DLL 与 `obj/Release` 构建产物逐字节一致。
- 成品反编译确认补丁目标为 `EnemyBlueJellySpawner.OnEnable/Update`、
  `EnemyExploder.OnDisable`；没有私有 `SpawnEnemy` 补丁依赖，字段引用
  指向 `EnemyBlueJellySpawner` 的真实私有字段。
- 首版实机使用 `.test-captures/3b55.0-runtime.log` 核对87识别、额外84、
  起点89、终点89和取消原因。
- 存档：本机制不读取或写入正式存档。
- 2026-11-09 22:41 首轮实机运行证据：
  `.test-captures/3b55.0-runtime.log`，SHA-256
  `6420213DFD4FCD9F4D77F30D358D0553CDDF60FC5A01F43102C9997A831103A3`。
- 策划反馈部分传送在起点生成2只89，真正落点没有生成。日志中5个传送事件
  有4个 `teleport-start/teleport-end` 坐标距离只有 `0.01-0.04`：
  `(994.49,995.91)->(994.50,995.91)`、
  `(997.28,1004.12)->(997.29,1004.12)`、
  `(1004.11,995.94)->(1004.10,995.94)`、
  `(1006.74,1001.37)->(1006.73,1001.36)`。
- 日志层已经确定终点在原生传送真正跳跃前被提前登记，而不是89生成两次或
  两个传送事件并发。
- 已删除传送期间的 `0.01` 位置变化判定，改为原生 `teleporting=false` 后
  读取一次稳定落点；最终位移大于 `0.1` 才生成终点89，无位移时只生成起点89
  并输出跳过原因。
- 2026-11-09 22:43 执行修复版 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。安装插件 SHA-256：
  `247D9894F71031E6C1EF153EBBF71DBDD2ECF4ECFC19A91B2574B1711FBC2BBD`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装DLL与`obj/Release`产物逐字节一致；成品反编译确认传送期间只登记起点，
  `distanceFromStart > 0.1f` 的分支位于 `teleporting=false` 之后。
- 2026-11-09 策划复测修复版后明确反馈“验收”；修复后的传送起点/稳定落点
  各1只89，以及87额外84、原生85召唤和整体血战门控纳入本次验收结论。

## 3B53.1 序号88/89/90玩家伤害与死亡爆炸弹幕

**已通过（策划实机验收）**

- 身份链已完整证明：
  - 88 -> `5585ed755c6d642c2b028c56c86a0dc8` ->
    `Enemy Forest Jellyfish Exploder.prefab`；
  - 89 -> `baa8e68fc6e374399a374bd5e4499cec` ->
    `Enemy Forest Jellyfish Exploder Baby.prefab`；
  - 90 -> `a6107eeab438246c587b2757bb611651` ->
    `Enemy Forest Jellyfish Exploder Big.prefab`。
- 三个Prefab的`m_Script`均为`pathID=1684764440670839964`，脚本Bundle
  `3fcca9a4bda8ced84b8818f970eef896.bundle`精确解析为
  `MonoScript(EnemyExploder, Assembly-CSharp)`。
- 当前实现仅在血战、精确目标名称命中且原生`Explode`实际完成时生效。
- Prefix保存并设置`isHit=false`，使玩家触发的爆炸通过原生KillAll阵营伤害玩家；
  非目标或未实际爆炸时恢复原值。
- Prefix同时捕获敌人当时的`DeathPosition`；Postfix使用该固定快照生成全部弹幕。
- Postfix按`exploded`私有字段确认死亡爆炸，并保证每只实例只发射一次。
- 弹幕复用原生`Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab`与
  `Projectile`，伤害`0.5`，无追踪、无穿透、无二次爆炸。
- 所有子弹生成位置都等于`DeathPosition`，不使用玩家坐标或预偏移半径。
- 89：4发菱形，`0/90/180/270°`，速度均为`4.0`。
- 88：8发四角星，4个星尖速度`4.0`，4个内凹点速度`2.4`。
- 90：16发八角星，8个星尖速度`4.0`，8个内凹点偏移`22.5°`、速度`2.4`。
- 离战和插件关闭时回收本机制活动投射物。
- 2026-11-09 22:10执行最终`.\build.ps1 -Configuration Release`；插件与patcher
  均`0 warnings / 0 errors`。
- 安装插件SHA-256：
  `031CD9F82BA39D0637354EBD7E8C722790CB54BADFC50F37F0973701F49FD126`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装DLL与构建产物哈希一致，成品反编译确认死亡点快照、目标过滤、全伤阵营、
  三种速度梯度形状、原生投射物和清理入口均已编译。
- 2026-11-09 22:18策划明确反馈“测试完毕，验收”；死亡点生成、89菱形、
  88四角星、90八角星速度梯度、玩家触发爆炸伤害、90弹幕密度和近身安全区
  均包含在本次验收结论内。
- 存档：本机制不读取或写入正式存档。

## 3B54.0 序号86固定轮次刷怪与爆炸减伤

**已通过（策划实机验收）**

- 2026-11-09 18:26 首轮实机日志：
  `C:\Users\lenovo\AppData\LocalLow\Massive Monster\Cult Of The Lamb\Player.log`。
- 日志确认 `[3B54.0] Sequence 86 strengthening armed`，且
  `3BMod Harmony methods` 包含 `EnemyJellySpawner.SpawnEnemy`。
- 测试房实际生成对象名为 `#86 Enemy Forest Jelly Spawner`；随后日志多次出现
  原生序号89 `Enemy Forest Jellyfish Exploder Baby(Clone)`。
- 日志没有出现任何 `[3B54.0] Sequence 86 round spawning` 或轮次完成记录，
  因此固定轮次没有启动，不能按原实现继续计为可用。
- 日志在 `Player.log:560-796` 出现大量 `Explosion.OnEnable()` 空引用，调用栈
  来自本机制在插件启动期加载序号88/90后执行 `CreatePool(20, true)`；当时
  `CameraManager` 尚未初始化。已移除启动期建池，改为首次生成时按需创建。
- 已加入 `[DEBUG-3B54-ENABLE]` 和最多8条 `[DEBUG-3B54-SPAWN]` 临时诊断日志，
  用于记录实际对象名、归一化名称、血战状态、刷怪状态、目标玩家和三个资源
  句柄的就绪结果。诊断日志在根因修复后必须移除。
- 2026-11-09 18:33 诊断版 `.\build.ps1 -Configuration Release` 通过；插件与
  patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `14382F78DF46F9EE066250CC5D8A425C35EA960F0718CED2BE10B8B0A161820F`。
- 第二轮实机尚未进行。当前根因仍需根据新增判定日志确认，不能把首轮
  “表现与原版一样”解释为验收结果。
- 19:03 第二轮日志确认诊断版资源加载和对象名均正常，但仍无
  `[DEBUG-3B54-SPAWN]`，同时继续生成原生序号89。由此排除资源、血战状态和
  对象名门槛，确认私有 `SpawnEnemy` 方法级补丁没有实际截获运行时调用。
- 当前判断为 Mono 内联私有 `SpawnEnemy`。已新增
  `EnemyJellySpawner.Update` Prefix，在原生更新帧之前完成刷怪决策并设置
  `spawning=true`，从而阻止同一帧的原生随机刷怪。
- 19:14 `.\build.ps1 -Configuration Release` 通过；插件与 patcher 均
  `0 warnings / 0 errors`。插件 SHA-256：
  `24FBC9F6E07F0DFE2E7E9A8D08C920D370C08082FAEECA282488C386A4449329`。
- 助手已获策划授权尝试自行启动游戏，但工具进程启动时会因权限上下文无法连接
  Steam，日志报 `InvalidOperationException: Steamworks is not initialized`；
  本次自测未形成有效游戏证据。仍需正常 Steam 启动后的第三轮日志验证。
- 19:28 第三次实测仍未生效；Player.log 已更新到 19:28，但文件 ACL 拒绝
  当前诊断账号读取内容，Windows 用户也未具备接管权限或备份读取权限，因此
  没有把该轮不可读内容计入方法日志证据。
- 19:03 可读日志已明确没有 `EnemyJellySpawner.SpawnEnemy` 补丁诊断，结合
  连续实测未生效，已移除该类上的刷怪 Harmony 依赖，改为由插件自身 `Update`
  扫描 `Health.team2`。
- 驱动器按精确对象名识别序号86，保存并清空实例 `spawnableEnemies` 以阻止
  原生随机刷怪；随后按 `89×5 -> 88×3 -> 90×1` 自行计时生成。
- 离战、敌人移出活跃集合、对象禁用和插件关闭时停止协程并恢复原生
  `spawnableEnemies`。
- 已新增可读运行证据文件 `.test-captures/3b54.0-runtime.log`。其记录包含
  driver discovered/prepared/starting round/round complete/restored 和
  explosion reduced；该文件属于临时诊断，根因验收后移除。
- 19:31 `.\build.ps1 -Configuration Release` 通过；插件与 patcher 均
  `0 warnings / 0 errors`。插件 SHA-256：
  `14A625A6F4689BCEF8ED29D23FD9628FA48BD9F5BFDFB16FE72A6A124C5ACE50`。
- 独立驱动器尚未进行有效实机验证。
- 2026-11-09 19:41 根据策划要求撤回独立驱动器，恢复 19:14 上一版源码并
  重新执行 `.\build.ps1 -Configuration Release`；插件与 patcher 均
  `0 warnings / 0 errors`。
- 回退版插件 SHA-256：
  `24FBC9F6E07F0DFE2E7E9A8D08C920D370C08082FAEECA282488C386A4449329`，
  与上一版哈希完全一致；patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 当前没有把独立驱动器版本标记为有效；等待策划重启后的回退版复测。
- 回退版再次实测仍为原生行为。独立驱动器遗留的
  `.test-captures/3b54.0-runtime.log` 只有
  `[DEBUG-3B54-DRIVER] initialized`，没有 `discovered`，说明驱动器没有将
  测试房中的序号86识别为目标。
- 已核对序号86与87共享 `EnemyJellySpawner`，但86的
  `spawnableEnemies[0]` 为 `baa8e68fc6e374399a374bd5e4499cec`，
  87为 `d86f2679e7cf24493a62d5a336cd92fc`。资源引用特征可以精确区分二者。
- 当前恢复上一版拦截逻辑，并增加资源签名识别作为名称匹配的后备；只有
  `spawnableEnemies` 恰有一项且 GUID 指向序号89时才命中。
- `EnemyJellySpawner.Update` 增加前8次最外层诊断，输出实际名称、规范化名称、
  名称匹配、资源项数量和首项 GUID。
- 相同诊断同时写入 `.test-captures/3b54.0-runtime.log`，避免受
  `Player.log` ACL 影响。
- 19:50 复测后运行日志仍只有 19:38 的独立驱动器初始化记录，没有新增
  Enable/Update 诊断，说明当前代码未执行到组件方法。
- 新增不依赖 Harmony 的生命周期心跳：`Plugin.Awake`、模块初始化、
  `EnemyJellySpawner.OnEnable` 最外层均写入项目内运行日志。
- 19:52 `.\build.ps1 -Configuration Release` 通过；插件与 patcher 均
  `0 warnings / 0 errors`。插件 SHA-256：
  `CDE3DA710D2BBD1A9A3A2EDB9A561BD55426339B81E4CEFDA8674A0EEBA22E29`。
- 19:53 实测日志仅出现 `module initialized`，没有 Enable/Update 记录。
- 解析序号86 Prefab 的 MonoScript 后确认其实际类为
  `EnemyBlueJellySpawner`。此前所有 Harmony 目标 `EnemyJellySpawner` 都不是
  序号86的运行时脚本类型，这是补丁始终不执行的根因。
- 已将全部实例字段引用和 Harmony 目标切换到 `EnemyBlueJellySpawner`。
- 成品反编译确认 `OnEnable`、`Update`、`SpawnEnemy` 补丁及参数类型均为
  `EnemyBlueJellySpawner`。
- 19:56 `.\build.ps1 -Configuration Release` 通过；插件与 patcher 均
  `0 warnings / 0 errors`。插件 SHA-256：
  `61EA4C3B116F67A0827BC1F2F68A29D06B3842685C3451AA191CE4CF5F5B9EC2`。
- 20:05 策划明确反馈“至少功能生效了”，确认正确类型版已经产生可观察效果；
  同时明确表示对本次排查和交付过程不满意。
- 该反馈只证明功能已生效，不等同于三轮数量、爆炸减伤、离战恢复和诊断清理
  全部通过，仍保持“部分通过”。
- 21:01 构建原生表现与环形方向版本：所有波次从序号86自身位置生成，移除
  随机局部出生点和通用 `EnemySpawner.CreateWithAndInitInstantiatedEnemy`。
- 每轮方向基准为86指向玩家，`step=360°/count`，顺序为
  `0, +step, -step, +2step, -2step...`；因此5只为
  `0/+72/-72/+144/-144°`，3只为`0/+120/-120°`，1只为`0°`。
- 直接生成后调用原生 `givePath`吐射、成长缓动、`spitOutForce`击退、伤害倍率
  继承、战斗房间/宝箱登记和刷怪音效。
- 成品反编译确认通用召唤包装已移除，环形方向计算及原生表现字段调用均已编译。
- 插件 SHA-256：
  `EAD7F5BB485959D81353BF52AF3E54E2708D015D224D7BDCB86DA6ECB938FC2A`；
  patcher SHA-256 保持不变。
- 原生召唤表现和环形方向尚未实机验收。
- 首轮实机反馈生成方向异常。核对原生 `UnitObject.DoKnockBack(float angle, ...)`
  后确认该参数使用弧度；当前代码错误地对 `Atan2` 结果乘了 `Rad2Deg`，导致
  路径目标正确但生成帧击退方向严重偏差。
- 已改为直接传入 `Mathf.Atan2(direction.y, direction.x)` 的弧度值，并加入
  `[DEBUG-3B54-DIRECTION]` 方向记录。
- 21:15 `.\build.ps1 -Configuration Release` 通过；插件与 patcher 均
  `0 warnings / 0 errors`。插件 SHA-256：
  `4BF86F7A3BD4DADB08C3152F4C00F57C90E463AA076F499BF0442DD3C252A463`。
- 成品反编译确认 `DoKnockBack` 前不再包含 `Rad2Deg`。击退方向修复仍待
  策划实机确认。
- 实机确认角度问题已解决，但发现86每次传送后会重复上一轮怪物。
- 根因：轮次索引在刷怪协程完成冷却后才推进；原生 `TeleportIE` 会在
  `spawning=true` 时停止该协程，导致冷却中传送时轮次不推进并重复上轮。
- 已在本批全部怪物生成完成后立即提交下一轮索引，并在冷却开始前设置
  `spawnTime = 当前时间 + 剩余冷却 + 原生随机间隔`。
- 21:20 `.\build.ps1 -Configuration Release` 通过；插件与 patcher 均
  `0 warnings / 0 errors`。插件 SHA-256：
  `1720EC9135FA40BB87557A3FBEDE5C1E6112E4E8F14C8A1A205A45877AC6221D`。
- 传送打断后的轮次推进尚未实机验收。
- 21:40 策划明确反馈“3B54.0验收”。本次验收覆盖：
  - `89×5 -> 88×3 -> 90×1` 固定三轮与回绕；
  - 序号86原生召唤表现，不使用序号11式通用召唤包装；
  - 所有怪物从86当前位置生成；
  - 以玩家方向为0°，按 `0/+θ/-θ/+2θ/-2θ` 等分环形吐射；
  - 86在冷却期间传送后正确进入下一轮；
  - 序号86受到爆炸伤害减90%；
  - 离战恢复原生行为。
- 当前验收构建包含临时诊断输出，发布清理留作独立维护事项。
- 已通过 Prefab MonoScript 确认序号86为 `Enemy Forest Jelly Spawner`，其
  实际脚本类为 `EnemyBlueJellySpawner`；
  原生 `SpawnDelay()` 从 `spawnableEnemies` 随机选怪，Prefab 当前只挂序号89，
  原生数量为 `1-2`、刷怪时长 `0.5s`、刷怪冷却 `3.0s`。
- 当前实现只绑定精确的 `EnemyBlueJellySpawner`，并在血战、匹配序号86时
  启动固定轮次。
- 轮次定义为序号89 `5`只、序号88 `3`只、序号90 `1`只，第三轮完成后索引
  对3取模回到第一轮。
- 序号88、89、90使用 Addressables GUID 加载；对象池在首次生成时按需建立。
- 每轮从序号86自身位置直接生成，复用原生吐射、成长、击退、战斗房间、宝箱、
  存活计数、掉落、刷怪动画和冷却流程，不调用通用 `EnemySpawner` 包装。
- `OnEnable` 重置为第一轮；离战、敌人禁用和插件关闭时停止自定义轮次。
  插件关闭时释放本机制持有的三个 Addressables 资源句柄。
- 轮次索引在本批生成后立即提交，下一轮时间按剩余冷却加原生随机间隔安排，
  避免 `TeleportIE` 打断冷却后重复上一轮。
- 序号86爆炸减伤只匹配 `Health.DealDamage` 的最终即时结算、
  `Health.AttackTypes.Heavy` 和带原生 `Explosion` 组件的 Attacker，随后将
  实际伤害乘以 `0.1`。延迟队列首次登记不修改伤害，避免同一次承伤被减两次。
- 序号88、89、90的 Prefab 和共享爆炸参数未修改；序号87名称不匹配，不进入
  刷怪或减伤机制。
- 若序号88/89/90任一资源加载失败，序号86回退原生随机刷怪并输出错误日志。
- 2026-11-09 18:24 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `E94A5D7E99389820719549551CBB00F1D0E9B7B9C6B501C94D918C2CCEFB0F71`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致。
- 成品反编译确认三轮定义、三个资源 GUID、正式轮次入口、第三轮回绕、
  爆炸最终结算减伤 `0.1` 和资源失败回退分支均已编译。
- 策划实机验收通过固定轮次、原生表现、环形方向、传送衔接、爆炸减伤和
  离战恢复。
- 存档：本机制不读取或写入正式存档。

## 3B52.2 序号84制导强化与85爆炸扩大

**已通过（策划实机验收）**

- 本次补偿 3B52.1 反击中断造成的威胁下降。
- 84继续使用3B52.0已验证的首帧制导和 `Update` 维护，但最大转向速度由
  `30°/s` 提升到 `60°/s`。
- 84冲刺速度、玩家伤害、反击中断和 `0.35/0.22s` 短击退保持不变。
- 85 Prefab 原生爆炸半径为 `1.75`；当前只对精确
  `Enemy Forest Exploding Charger` 实例覆盖为 `3.0`。
- 85 Prefab 原生 `chargeSpeed=0.5`；当前只对该实例降低20%至 `0.4`。
- 85爆炸伤害、阵营、触发条件、特效、音效和冷却保持原生；扩大后的半径同时
  作用于玩家反击引爆、碰撞引爆和同实例其他原生爆炸入口。
- 每个85实例保存自身原生半径；离战、禁用和插件关闭时恢复。
- 实机首轮发现85抽搐和提前爆炸。根因是
  `PlayerFarming.GetPlayerFarmingComponent()` 对任何非玩家对象都会回退返回
  `PlayerFarming.Instance`，使敌方/陷阱等攻击被误判为玩家反击并提前调用
  `AttackEnd/Explode`。
- 修复版已移除该回退；只接受直接玩家组件、飞斧/飞刀明确 owner和
  `Bullet` 的明确玩家 spell owner。
- 85实例同步保存并恢复原生 `chargeSpeed`，当前为 `0.5 -> 0.4`。
- 第二轮实机发现spawn出的85在首次冲刺前抽搐并自爆。原因是85预热阶段仍允许
  原生近距爆炸倒计时调用 `WithinDistanceOfTarget()`。
- 当前对85实例跟踪“是否已开始首次冲刺”：`OnEnable` 重置为未冲刺，
  `ChargeAtTarget` 后置为已冲刺；首次冲刺前拦截
  `WithinDistanceOfTarget()`，之后恢复原生行为。
- 第二轮实机同时发现玩家反击引爆的85不能伤害玩家。原因是原生
  `EnemyExploder.OnHit` 将 `isHit=true`，爆炸阵营因此选择
  `Health.Team.PlayerTeam`。
- 当前85反击引爆前将 `isHit` 恢复为 `false`，使原生 `Explode()` 使用
  `Health.Team.KillAll`；异常时恢复原值，84不进入此分支。
- 2026-11-09 00:10 执行第二轮修复版 `.\build.ps1 -Configuration Release`；
  插件与
  patcher 均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `2B8F21FFA5687E017E3C1D6222B6AEC122A8964450F96B13135150F3B3A90F2F`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装 DLL 与 `obj/Release` 构建产物哈希一致。
- 成品反编译确认84 `60°/s`、85 `explosionRadius=3.0`、
  `chargeSpeed×0.8`、精确目标过滤、原生值恢复和血战开关入口均已编译；
  受击过滤不再包含 `PlayerFarming.GetPlayerFarmingComponent`。
- 成品另确认85首次冲刺前爆炸拦截、冲刺后放行，以及反击引爆
  `isHit=false / explosionTeam=KillAll` 分支已编译。
- 2026-11-09 策划明确反馈“验收3B52.2”。84 `60°/s` 制导、85爆炸
  `3.0`、85冲刺 `0.4`、首次冲刺前不自爆和反击引爆能伤害玩家均包含在
  验收结论内。
- 存档：本机制不读取或写入正式存档。

## 3B52.1 序号84/85冲刺受击响应

**已通过（策划实机验收）**

- 84 `Enemy Forest Charger` 与85 `Enemy Forest Exploding Charger` 共用
  `EnemyJellyCharger.OnHit` 和私有 `chargeAttacking` 状态。
- 原生 `AttackEnd()` 会关闭冲刺、伤害碰撞体、寻路和锁定目标，并设置
  冲刺冷却；85 的 `canExplode=1` 分支随后调用原生 `Explode()`。
- 当前实现只对血战、精确84/85、
  `chargeAttacking=true` 且来源可解析为玩家武器的伤害生效。
- 接受 `Melee`、`Heavy`、`Projectile`、`Bullet` 和 `NoKnockBack`；
  玩家来源覆盖直接玩家、飞斧 owner、飞刀 owner，以及枪械
  `Bullet` 的玩家 spell owner。敌方、元素、毒、燃烧和其他非武器伤害不进入。
- 84在原生 `AttackEnd()` 后调用 `DoKnockBack`，以 `0.35` 强度、
  `0.22s` 持续时间向攻击玩家反方向短击退。
- 85在原生 `AttackEnd()` 内通过 `canExplode=1` 路径立即执行原生
  `Explode()`，不等待0.4秒碰撞爆炸倒计时。
- 同一轮冲刺第一次响应后 `chargeAttacking` 已关闭，后续追加承伤不会重复
  中断或重复爆炸。
- 2026-11-08 23:41 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `505483B92882E7EB58C52B76E6A8701813AD8C9E72719DBBB0E04133FF0D1D37`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装 DLL 与 `obj/Release` 构建产物哈希一致。
- 成品反编译确认 OnHit Postfix、原生 `AttackEnd` 调用、84短击退、85即时
  爆炸分支和玩家武器来源过滤均已编译。
- 2026-11-08 策划明确反馈“验收”。84冲刺中断与反向短击退、85反击立即爆炸
  和玩家武器来源过滤均包含在验收结论内。
- 存档：本机制不读取或写入正式存档。

## 3B52.0 序号84/85冲刺弱制导

**已通过（策划实机验收）**

- 已确认序号84 `Enemy Forest Charger` 与序号85
  `Enemy Forest Exploding Charger` 均使用 `EnemyJellyCharger`。
- Prefab 配置：84 `chargeSpeed=0.3`，85 `chargeSpeed=0.5`；两者
  `chargeTime=1.5`，预热阶段由原生 `followPercentage` 决定何时锁定方向。
- 原生流程在 `chargeAttacking` 开始后停止瞄准，只按锁定的
  `state.facingAngle`、`chargeSpeed` 和原生移动流程冲刺。
- 首轮实机反馈冲刺前段没有明显制导。静态核对确认 `Update` Prefix 早于原生
  `ChargeAtTarget` 将 `chargeAttacking` 置真，首个冲刺帧因此未进入制导；
  `18°/s` 在短距离冲刺中的可见修正也过小。
- 修复版增加 `ChargeAtTarget` Postfix，使冲刺启动同帧执行首次制导；后续由
  `EnemyJellyCharger.Update` Prefix 继续维护。
- 当前实现仅目标名称精确匹配84/85、
  血战开启、`chargeAttacking=true` 且目标为存活玩家时，以
  `Mathf.MoveTowardsAngle` 每帧最多修正 `30°/s × Spine.timeScale`。
- 只更新 `state.facingAngle` 和 `state.LookAngle`；没有写入原生
  `speed`、`maxSpeed`、`moveVX`、`moveVY`、`chargeSpeed` 或冲刺加速度。
- 预热阶段、碰撞终止、爆炸、伤害、冷却、特效和对象池均保持原生。
- 目标为空、死亡、非玩家、离战、敌人禁用和插件关闭时停止制导并清理状态。
- 2026-11-08 23:29 执行修复版 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `664318DC2D471930D7F76B2B59FE17712398FEEF639904995B4278A6152A5CEC`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装 DLL 与 `obj/Release` 构建产物哈希一致。
- 成品反编译确认 `Update` Prefix、`ChargeAtTarget` Postfix、`30°/s`、
  玩家目标过滤、角度字段写入和 `[3B52.0]` 日志均已编译。
- 2026-11-08 策划明确反馈“验收”。修复版首帧制导、`30°/s` 转向、
  84/85冲刺表现及躲闪均包含在验收结论内。
- 存档：本机制不读取或写入正式存档。

## 3B51.1 序号83双波偏转尖刺

**已通过（策划实机验收）**

- 在 `3B51.0` 已验收的六向每向6枚和 `1.5s` 入土等待基础上，为原生
  `SpawnSpikesInDirectionsIE` 增加 Postfix 协程包装。
- 第一波运行完整原生单波流程；其协程完成后不增加额外等待，立即通过原生
  私有方法创建并运行第二波。
- 第二波调用使用实例级防递归标记，不会再次套用双波包装。
- 每根尖刺位置为
  `破土点 + Rotate(原方向, waveSign × index × 10°) × (index × 1.1)`；
  `index=0` 的第一根保持破土位置。
- 第一波 `waveSign=-1`，第2至第6根顺时针偏移
  `10°/20°/30°/40°/50°`；第二波 `waveSign=+1`，改为相同幅度逆时针偏移。
- 第二波保留原生新的随机六向起始角；每波内部偏转方向固定。
- 第二波原生协程结束后将实例 `MoveDelay` 覆盖为 `0s`，不保留原生成功
  尖刺攻击后的等待；离战、禁用和关闭时恢复实例原生值。
- 2026-11-08 22:57 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `B567579A74971F914526D4D662D6A09D17B1AA0091529A7BFD938D3C5E5756B3`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装 DLL 与 `obj/Release` 构建产物哈希一致。
- 成品反编译确认两波包装、`0s` 额外间隔、`0s` 入土等待、防递归标记、
  私有原生波次入口、`±10°` 步进、`index × 1.1` 径向定位和
  `[3B51.1]` 波次日志均已编译。
- 2026-11-08 策划明确反馈“任务3B51.1验收完成”。双波瞬发衔接、首波
  顺时针 `10°…50°`、第二波逆时针 `10°…50°` 以及第二波结束后立即入土
  均包含在验收结论内。
- 存档：本机制不读取或写入正式存档。

## 3B51.0 序号83六向尖刺强化

**已通过（策划实机验收）**

- 已确认序号83为 `Enemy Forest Burrowing Spiker Worm Variant`，Addressable
  Key `2b11a445229cd2843a1a364908f82788`，Prefab 位于 Dungeon 3。
- Prefab 原生字段为 `circleSpikeAmount=6`、
  `circleDelayBetweenSpikes=0.1`、`circleDistanceBetweenSpikes=1.1`、
  `circleSpikeDistance=3`、`MoveDelay=3.0`。
- 原生 `SpawnSpikesInDirectionsIE` 以随机起始角布置六个方向；
  `ShootSpikesInDirectionIE` 从敌人破土位置沿方向逐枚调用
  `GetSpawnSpike()`。
- 当前实现只对血战中的序号83替换
  `ShootSpikesInDirectionIE`：继续调用原生 `GetSpawnSpike()`，但每向循环
  固定为6枚，并保留原生方向、`1.1` 间距、`0.1` 间隔、伤害回调和对象池。
- 当前实现按实例保存原生 `MoveDelay`，血战时设置为原值的 `0.5`；
  当前 Prefab 对应 `3.0s -> 1.5s`。离战、敌人禁用和插件关闭时恢复。
- 2026-11-08 22:36 执行 3B51.0 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `5895A71AF9465BC68C13D820DAAE8C0E191E3426DAE5A0F45F01B40C19BA47E2`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致。
- 成品反编译确认 `OnEnable`、`Update`、`OnDisable`、
  `SpawnSpikesInDirectionsIE` 与 `ShootSpikesInDirectionIE` 补丁目标、6枚
  循环、`0.5` 倍率、原生方法回退、日志和恢复入口均已编译。
- 2026-11-08 策划明确反馈“3B51.0验收完毕”。六向每向6枚、入土等待
  `3.0s -> 1.5s` 以及对象池表现包含在验收结论内。
- 存档：本机制不读取或写入正式存档。

## 3B50.0 锤重击 360° 伤害与近死概率

**已通过（策划实机验收）**

- 目标仅限血战、Hammer、`DoingHeavyAttack` 且原生伤害为
  `Heavy + Penetration` 的 `Swipe.Init`。
- 原锤重击通过 `Swipe.Init` 接收 `RangeRadius × RangeMultiplier`；当前
  360° 实现继续使用同一半径值，不额外放大或缩小。
- `Swipe.Init` Postfix 将原伤害体上的扇形 Collider 禁用，并添加圆形
  `CircleCollider2D`；圆心偏移按 Swipe 本地坐标对齐到玩家位置，因此判定
  覆盖八方向并随玩家移动。
- `Swipe.Duration` 延长到速度曲线归零点；现有释放曲线
  `y=-10x²+2` 在约 `0.4472136s` 达到 `0`，Movement Update 在该点关闭
  Collider、停用并销毁伤害体。
- 33% 特殊分支只在目标 `CurrentHP > Damage` 时进入。成功后本次
  `DealDamage` 添加原生 `NonLethal`，Postfix 设置 `HP=0.01`，避免减伤或
  护盾乘区造成最终生命不是 `0.01`。
- 同次攻击的原生暴击第二段承伤会识别成功目标并加入 `NonLethal`，继续
  保持 `0.01`，不会补杀。
- 同一次重击对同一目标最多进行一次概率判定；Boss、小 Boss、非血战和
  其他武器继续排除。
- 20:56 构建启动后主菜单测试房入口消失。完整日志：
  `.test-captures/3b50.0-main-menu-missing-player.log`，SHA-256
  `1EBC8C6935F1DB760662AC9230FB9B83F2A7F7D164F7112050BB67DF0F33D244`。
- 日志明确报 `Parameter "preserveAtPointZeroOne" not found`；自定义
  Prefix/Postfix 状态参数名不符合 Harmony 保留名 `__state`，安装补丁失败后
  `EnsureRuntimeInitialized` 回滚，测试房按钮注入被中断。
- 已将两处状态参数改为 `__state`，不改变 0.01 承伤逻辑。
- 2026-11-08 21:31 执行 `.\build.ps1 -Configuration Release`；版本 `0.2.0`；
  插件与
  patcher 均 `0 warnings / 0 errors`。
- 当前安装插件 SHA-256：
  `2DE385542D7236E9CC6558EA840AB3262C4144C5E1DD033DA6CA5427EFF39896`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致。
- 插件、patcher 的 `BepInPlugin` 与程序集版本均为 `0.2.0`。
- 成品程序集确认 `Swipe.Init` Prefix/Postfix、圆形 Collider、
  `0.4472136s` 速度归零清理、33% 概率、非致命标记、`__state` 和
  `HP=0.01` 均已编译。
- 2026-11-08 21:21 策划明确验收 `3B50.0`。主菜单测试房间入口和本次锤重击
  机制均包含在验收结论内；任务关闭。
- 存档：本机制不读取或写入正式存档。

## 3B49.0 序号11森林召唤师双剑士与三向箭

**部分通过（召唤机制已通过；箭尾未解决，按策划要求暂停）**

- 已确认序号11为 `Enemy Forest Summoner`，序号12为
  `Enemy Forest Swordsman`，对应 Addressables GUID
  `d8077aaa407824ce98a70d92f5753bc8`。
- 原 Prefab 的 `EnemyList` 为弓箭手与巡林者两项，原生 `NumToSpawn=2`；
  原生行动循环把 `SummonedCount` 上限写为 2。
- 原 `HandleAnimationStateEvent` 在 Spine `Fireball` 事件中只生成一支原生
  `Arrow`。
- 上一版保留原列表，再追加两个剑士条目；用与原版一致的 `EnemySummoner`
  行动循环，只把同时存活上限从 2 调整为 4。
- 现实现拦截序号11的 `Fireball` 事件并生成三支原生箭：中心箭瞄准事件触发
  时的玩家位置，另外两支分别偏移 `-30°` 与 `+30°`；速度和伤害继续读取原生
  `Arrow` Prefab。
- 2026-11-08 策划实机确认上一版达到 4 只召唤物，但组成为 3 只原版弓箭手和
  1 只巡林者。日志中已有三向箭角度记录，但没有 `Forest Summoner queue armed`。
- 失败实机完整日志：
  `.test-captures/3b49.0-prev-queue-failure-2026-11-08.log`，SHA-256
  `3CF47F12B4F92E8572CB133E2C8B21FC8CFA20B552A280429503DED1DADDE923`。
- 根因一：`OnEnable` 时 `Health.CurrentHP` 仍为 0，列表覆盖被前置条件跳过。
- 根因二：即使目录生效，原生 `DoSummon` 仍从目录中有放回随机抽取，无法保证
  两只剑士实际出现。
- 修正版改为序号11专用无放回顺序队列，前四只固定为弓箭手、巡林者、剑士、
  剑士；同时移除首次启用时的当前血量前置条件。
- 策划进一步明确逻辑：四槽固定为 1 只弓箭手、1 只巡林者、2 只剑士；任一
  召唤物被击杀后，必须补回该槽位对应类型，不能只按固定顺序循环。
- 当前实现已改为四个独立槽位，每个槽位保存 `Pending` 和 `Occupant`；召唤物
  死亡回调清空自身槽位，后续 `DoSummon` 优先补空槽。
- 箭尾排查：本项目未直接修改 `AraTrail`、材质或尾迹参数。三向箭前后唯一
  相关差异是同一帧多次从对象池启用 `Arrow_Hitback`，而原生
  `Projectile.OnEnable` 在调用方设置生成位置前就先启动尾迹。
- 当前实现只对 `Arrow_Hitback` 在位置设置完成后的下一帧清空并重建高质量
  `AraTrail`，并关闭低质量 `LQ_Trail`；普通弓手和序号11共享该修复。
- 离战与插件关闭时回收本机制箭矢，并恢复该召唤师的原召唤列表。
- 2026-11-08 18:53 执行槽位与箭尾修正版 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 2026-11-08 19:06-19:38 曾做助手侧视觉截图对照，并短暂试验自定义
  `LQ_Trail` 外观和普通弓手生成点前移；这些内容不属于任务规格，也不是
  策划实机验收。19:55 已全部收回。
- 2026-11-08 19:55 执行收回试验后的
  `.\build.ps1 -Configuration Release`；插件与 patcher 均
  `0 warnings / 0 errors`。
- 2026-11-08 策划实机反馈：四槽召唤、死亡补位、三向箭及命中流程均无问题；
  唯一失败项是箭尾特效仍与原版不同。
- 原生 `Projectile.OnEnable` 已执行 `Trail.Clear()`、`Trail.enabled = true`
  和 `Trail.emit = true`。18:53 与 19:55 版在生成后下一帧再次清理和重建
  尾迹属于重复干预，会改变原生首帧生成时序。
- 2026-11-08 20:11 删除序号11尾迹清理、`LQ_Trail` 写入和普通弓手
  `ShootSingleArrow` 补丁；三支箭只走原生
  `ObjectPool.Spawn -> 设置位置/Angle/team/Owner`。
- 2026-11-08 20:11 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 策划复测 20:11 版：序号3第一支箭正常，后续箭矢异常；同场序号11首批
  三向箭即异常。该顺序直接证明异常来自对象池复用状态。
- 本次完整日志：
  `.test-captures/3b49.0-pool-reuse-player.log`，SHA-256
  `114F09A80F4498F0360058D13F856D91FAA5BB683C6E91EA0428BD6B5A4404C1`。
  排除已知 `SkeletonAnimationLODGlobalManager.Update()` 噪声后，没有新的
  尾迹或投射物异常栈。
- UnityPy 核对 `Arrow_Hitback` 层级发现两个独立 `TrailRenderer`：
  `Arrow Image/Bullet_Tail` 与根节点 `Bullet_Tail`。原生
  `Projectile.OnEnable` 只清空 `AraTrail`，不会清空这两个组件的历史顶点。
- 策划复测 20:21 版仍异常。对应完整日志：
  `.test-captures/3b49.0-post-clear-player.log`，SHA-256
  `4603723E4BD0A213828997BC9BC67332A6812B327AD73F16D6F59946C8024064`；
  日志确认 `Projectile.OnEnable` 补丁已加载。
- 进一步读取 Prefab 字段发现两个 `TrailRenderer` 均为 `m_Enabled=False`；
  实际尾迹由两个独立 `Ara.AraTrail` 渲染。原生只清理
  `Projectile.Trail` 指向的单个 `AraTrail`。
- 2026-11-08 20:27 将 `Projectile.OnEnable` 后置补丁改为遍历
  `Arrow_Hitback` 下全部 `Ara.AraTrail` 并 `Clear()`。不改配置或发射时序。
- 2026-11-08 20:21 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 2026-11-08 20:27 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 当前安装插件 SHA-256：
  `0DCF753225F322021DD82D16D18141450AB4D8A38BFD815479ED1ACDE84C9D79`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致。
- 静态核对确认四固定槽、空槽补位、占用实例死亡清槽、`DoSummon` 替换、
  中心 `±30f`、完整 `TrackEntry/Spine.Event` 补丁签名、
  `Projectile.OnEnable` 后置补丁、全子节点 `Ara.AraTrail.Clear()`、
  `Projectile.OnDisable` 追踪和离战清理入口均已保留。
- 2026-11-08 策划实机反馈 20:27 安装版箭尾特效仍然存在问题，并要求停止
  修改。20:27 版箭尾不通过，当前没有活动测试步骤。
- 存档：本机制不读取或写入正式存档。

## 3B48.1 灵魂锁链成员白色描边

**未验证（3B48 系列暂停；助手做过局部实机检查）**

- 2026-11-08 18:12 策划暂时终止 `3B48` 系列，保留以下证据供恢复时参考。
- 撤下已停止的 GoldRing/RedRing 旋转光环，改用游戏原生
  `Spine/Outline/Skeleton` Shader。
- 每个链路成员复制自身当前 Spine 网格并渲染 `20px` 白色描边；复制层每帧
  同步网格、排序层与排序值，原 Renderer、材质、动画和受击闪白不改动。
- 描边按原渲染器的全部子材质页分别创建，避免多图集 Spine 角色只描出
  第一页的问题。
- 成员死亡、链路结束、离战、场景卸载和插件关闭时，销毁描边对象和动态
  材质；离战与关闭时释放 Shader 的 Addressables 句柄。
- 策划反馈初版 `2px` 描边在实际游戏缩放下过细，随后要求扩大为 `20px`。
- 2026-11-08 18:00 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。安装插件 SHA-256：
  `19F1349B62652FA40324F19C8D6353722B4D472AA54EF250D1EF78246E3B9620`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`；
  安装 DLL 与 `obj/Release` 构建产物哈希一致。
- 测试房生成序号7与两只森林剑士后，日志确认
  `Spine outline shader ready: name=Spine/Outline/Skeleton`，且三人链
  `white outlines attached: count=3, width=20.00`。
- 20px 有效画面 `.test-captures/3b48.1-outline-20px-active.png` 显示连接单位
  外围有明显连续白色轮廓；SHA-256
  `66B69684313C37344B16FF0A088A33A6DF1F5A5B5CCEE5B41CDB573C3B892468`。
- 无遮挡画面 `.test-captures/3b48.1-outline-20px-clear.png`，SHA-256
  `E80CE7FE839DDCE2EDB5F8477AC13ED166CE3115E84F077D632EA6B4ECBAED8F`。
- 最终实机日志
  `.test-captures/3b48.1-outline-20px-player.log`，SHA-256
  `F696E5E2EB483064CAB65F28028D82D41B5D3299FE1F8FD92587146EDB656D78`。
- 助手实机未发现描边遮挡原动画或继续驻留；正式地牢不同体型、多图集和
  高速移动敌人仍需回归。
- 存档：本机制不读取或写入正式存档。

## 3B48.0 序号 7 医疗召唤师灵魂锁链

**未验证（3B48 系列暂停；功能与部分数值有实机日志）**

- 2026-11-08 18:12 策划暂时终止 `3B48` 系列，功能、数值和美术方向均需在
  恢复时重新确认。
- 已确认序号7为 `Enemy Forest Medic Summoner` / `EnemySummoner`；Prefab
  当前只开启 `HealOthers`，`Summon`、`FireBalls`、`Mortar` 均关闭。
- 原版治疗每约 `3-4s` 选择生命值最低的非自身友军，完整治疗流程保持不变。
- 第一版新增最多三目标灵魂链：自身与最多 2 名普通小怪。
- 原版 `ChasePlayer` 仅对精确序号7替换，用于在原治疗决策前加入灵魂链
  选择；原治疗通过原版 `DoHealOthers` 协程继续执行。
- 链接存活成员受到玩家近战、重击、投射物或子弹伤害时，在
  `Health.DealDamage` 的 `Priority.Last` 前缀中将直击目标改为原伤害
  `40%`，另外两个连接目标各承受原伤害 `20%`；完整三人链合计 `80%`。
- 两人链时第三人份额不转移，合计承受 `60%`。毒、燃烧、电击、控制伤害、
  环境伤害和强制击杀不分摊。
- 分摊后的次生伤害使用 `NoReaction` 和 `DoesntChargeRelics`，并临时清除
  受击事件、命中特效、血粒子、屏幕抖动及受击回调；死亡事件保留。
- 已加入匕首流血隔离，避免 `NoReaction` 分摊伤害再次施加匕首流血。
- 第一轮实机发现测试假人会被链接，且连线表现与 DVD 屏障眼重复；策划
  同时要求移除距离上限并增加数值日志。
- 修正版通过 `TestTrainingDummy` 组件排除测试房近战与远程假人。
- 修正版取消释放与维持链接的距离上限，只保留视线、医疗召唤师死亡或
  成员不足 2 名时断链。
- 修正版完全移除 LineRenderer 连线；每个成员头顶显示原生
  `Data/Enemy Modifiers/ModifierIcons` 中的 `Bomb` 炸弹特殊怪图标。
- 第一版曾误用 `FriendlyHealing_Coop` 遗物图标；根据截图反馈已替换为
  `Bomb` Modifier 图标，并移除遗物描边层。
- 首次 `Bomb` 替换版实机无图标，根因是 `Resources.LoadAll<Sprite>` 未枚举
  出 SpriteAtlas 子资源；现已改为直接加载 `SpriteAtlas` 并
  `GetSprite("Bomb")`，再保留 LoadAll 回退。
- 2026-11-08 策划实机确认 `Bomb` 图标已经正常显示，并接受其为临时图标方案。
- 2026-11-08 策划确认当前功能无问题，要求灵魂链冷却缩短 `75%` 并优化
  常态释放节奏。
- 数值优化版：冷却 `10s -> 2.5s`；施法前摇 `0.8s -> 0.65s`；候选扫描
  `0.5s -> 0.25s`；首次释放延迟 `3-5s -> 1.5-2.5s`；链接持续时间保持
  `6s`。
- 2026-11-08 策划测试后要求固定分伤比例：直击 `40%`、另外两目标各
  `20%`；该规则已编译。
- 最新实机日志 SHA-256：
  `5455B0D6F2780B133506188DAA4846A2A98A01659D35DF45A0C2253EEB9ABCB6`。
- 日志中总伤害 `2.400` 对应直击 `0.960`、两个转移各 `0.480`，团队
  合计 `1.920`；分伤前后生命值逐成员一致。原版治疗观测到 `1.92` 与
  `6.72` 的实际恢复。
- 常态链路在 `79.679s` 结束并于同帧开始下一轮施法，`80.330s` 重新形成；
  下一轮 `86.333s` 结束后于 `86.569s` 重施，符合高覆盖释放目标。
- 已增加日志：施法开始目标、链路形成成员与生命、每次分伤的目标/总伤害/
  单份伤害/分伤前后生命、治疗计划与观测恢复量、打断及断链原因。
- 2026-11-08 16:52 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。安装插件 SHA-256：
  `38D45BD91536ECAD162D091477214F6C497DEEB69322FF24C1310C2FA93F097F`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 `obj/Release` 构建产物哈希一致。
- 成品程序集已确认假人排除、无距离限制、静态 BUFF 图标、治疗日志观察器、
  `Health.DealDamage`、`ChasePlayer`、`EnemySummoner` 生命周期补丁及插件/
  离战入口均已编译。
- 黑色火焰初版使用 TrailRenderer，日志确认 3 个对象已挂载但实机无可见火焰，
  该路线已否决。
- 第二次日志显示可加载的三眼组 Prefab 内没有该场景 `Particles` 对象，
  模板查找路线已否决。
- 后续使用原生 `Black Particle Material` 重建 ParticleSystem；方向修正后
  仍表现为大块圆形黑点，与眼部卷曲黑焰差异过大，该路线否决。
- 当前改用序号1 Prefab 原版黑色 TrailRenderer，并让发射点绕单位头部运动
  以持续生成卷曲尾迹；该表现后续被策划停止，不进入最终版本。
- TrailRenderer 生命周期 `0.52s`、最小顶点距离 `0.018`、宽度倍率 `0.46`；
  使用原生 `Black Particle Material` 黑烟贴图，发射点水平摆动 `0.075`、
  垂直摆动 `0.045`。
- 该轮黑焰、粒子和旋转光环均未通过最终视觉验收，现已由 `3B48.1` 的
  白色描边替换。
- 固定比例分伤和常态释放已由日志验证。
- 存档：本机制不读取或写入正式存档。

## 3B47.0 序号 107 毒迫击炮五发落点与提速

**已通过（策划实机验收）**

- 已确认目标为 `Enemy Spider Poison Mortar` / `EnemySpiderMortar`；其原生
  `ShootIE` 每次只实例化一枚 `Spider Bomb`。
- 已从 Addressables Prefab 核对 `Spider Bomb` 的毒片对象为
  `Trap Poison`：散布半径 `0.25`、数量 `5`。
- `Trap Poison` 圆形碰撞体半径 `0.6`、碰撞体偏移
  `(-0.020224, 0)`；按最外范围计算，每枚炸弹的毒片组半径约
  `0.870224`。
- 当前实现以攻击发射瞬间的玩家位置为中心，沿玩家 `facingAngle` 向前、
  向后各放置一枚，并沿垂直方向向左、向右各放置一枚，共五枚；所有方向
  与中心的距离均为 `2 × 0.870224 = 1.740448`。
- 炸弹飞行速度提升 `25%`，原生 `shootDuration=1.0s` 除以 `1.25` 后当前为
  `0.8s`；攻击前摇、动画、落地冷却、毒片和出怪时间保持不变。
- 五枚炸弹复用原生 `Spider Bomb` 前摇、动画、音效、落地毒片和原生出怪
  流程；毒片仍保持原版五片随机散布。
- 2026-11-08 策划实机测试首版三发，确认功能无问题。
- 2026-11-08 14:26 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。安装插件 SHA-256：
  `A1CE32305B5693BEC2561D5F9FE8E657504152B6083CA8D5215036D1078EDBF3`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 `obj/Release` 构建产物哈希一致。
- 成品程序集已确认 107 专用类型、五重落点、`1.25×` 飞行速度、
  `ShootFiveBombVolleyIE`、动态毒圈半径读取、`EnemySpiderMortar.ShootIE`
  Harmony 补丁、炸弹回收标记和离战/插件关闭清理入口均已编译。
- 2026-11-08 策划明确确认 `3B47.0` 验收完成，任务全部验收标准关闭。
- 最终基线为五发前后左右及中心落点、`25%` 飞行提速、左右毒圈与中间毒圈
  相切，并保留原版攻击、落地毒片、出怪和生命周期清理流程。
- 存档：本机制不读取或写入正式存档。

## 3B46.2 蜘蛛蛋孵化倒计时表现

**已通过（策划实机验收）**

- 已盘点原生 `Radial Progress`、`WarningProgressBar` 和 `HPBar - Team 2`。
- 首版复用原生世界空间 `HPBar - Team 2`；日志显示预制体加载成功且 HPBar
  引用完整，但世界画面不可见，因此撤回。
- 首版环形进度被蛋贴图遮挡；后续水平进度条仍被遮挡，已撤回。
- 当前回退为环形表现，并前移到局部 `z=-0.5`，半径扩大到 `0.74`。
- 使用深色完整底环、`0.20` 宽半透明外发光、`0.10-0.14` 宽亮环和移动
  菱形端点。
- 颜色随剩余值从金色过渡到橙红色，并带轻微脉动；无需新增贴图或输入。
- 进度直接使用蛋的 `elapsed/hatchDuration`，与 3B46.1 的 `3-7s` 动态
  孵化时间及循环颤抖同步。
- 孵化、破蛋、离战、场景卸载和组件销毁均清理光环及动态材质。
- 2026-11-08 13:12 Release 构建成功；插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `36F679C256805216A3D0D913345C218FDE72F63538DCC4076B8A77CF12C208EC`。
- 成品反编译确认前移深度、扩大半径、底环/发光/亮环/端点、动态进度和生命
  周期清理均已编译。
- 2026-11-08 策划确认最终环形进度表现可验收，进度与动态孵化时间同步，
  孵化或破蛋时正确清理。
- `3B46.2` 已关闭，`3B46.0-3B46.2` 整个 3B46 系列全部验收关闭。

## 小怪图鉴已实现强化标记

**已通过（本地工作簿结构与视觉检查）**

- 更新正式图鉴 `ModDev/3B30_全小怪图鉴.xlsx`，保留 2 个工作表、111 个
  小怪行和原有结构。
- 41 个已强化敌人的 `单体强化效果` / `通用强化效果` 共 58 个已实现内容
  单元格已标为绿色 `#92D050`；建议、测试原型和未实装内容保持白色。
- 97-106 的冲刺、跳跃、安全区射击、死亡孵化链、动态孵化时间和倒计时光环
  已按最终验收行为更新，不再使用“待验收”或原方案中的侧跳描述。
- 公式错误扫描为 0；顶部、底部及 97-106 区域重新渲染检查，无文字裁切。
- 正式文件 SHA-256：
  `72A81F4451E7043E18D788FE8D77E18A0588FC8F74906A75D9A1B8AFF269CB60`。

## 3B46.1 蜘蛛蛋孵化时间与下一阶段血量正相关

**已通过（策划实机验收）**

- 公式：`Lerp(3, 7, sqrt(Clamp01((HP - 8) / 24)))`。
- `HP` 取蛋准备完成时下一阶段敌人已经初始化的 `Health.totalHP`，包含难度、
  敌人词条和位置加成。
- 孵化时间在蛋准备完成时只计算一次；蛋剩余血量变化不会重算。
- 循环颤抖、计时结束、原生 spawn 粒子、敌人 `spawn -> idle`、蛋体移除和
  敌人激活均读取同一个 `hatchDuration`。
- 2026-11-08 12:32 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `6C2A746E1C4F9E5DD0D9B12CFA4295CDACE8063BF62A2A4E9336885CC9276F2C`。
- 成品反编译确认公式常量、平方根曲线、`hatchDuration`、
  `elapsed >= hatchDuration`、`hatchIn` 和 `planned` 均已编译。
- 动态孵化日志 SHA-256：
  `6DE270BEB19FE2358A713B7B4784A66CAECAD91183B2DFE51BF32A8ACD6DFFB0`。
- 本次日志共 `2` 条 ready 和 `2` 条 hatched：
  - 97->98：`nextHP=10.00`，`hatchIn=4.155s`，实际 `4.158s`；
  - 98->99：`nextHP=10.00`，`hatchIn=4.155s`，实际 `4.156s`。
- 实测误差为 `+0.001-0.003s`，符合帧粒度；动画名均为 `break`，到点后正常
  触发原有 spawn 粒子和出怪流程。
- 尚未覆盖 `HP<=8 -> 3s` 与高血量向 `7s` 延伸的档位。
- 完整动态孵化日志 SHA-256：
  `5836CA0BD58FEDCA9436A8013885AACC360FACAD28A38E9F4CE6B94E5F51EFB9`。
- 完整日志覆盖五条链和三档血量：
  - 104->105：`HP=24.00`，计划 `6.266s`，实测 `6.269s`；
  - 104->105：`HP=8.00`，计划 `3.000s`，实测 `3.001s`；
  - 97->98：`HP=10.00`，计划 `4.155s`，实测 `4.157s`；
  - 98->99：`HP=10.00`，计划 `4.155s`，实测 `4.155s`；
  - 101->102：`HP=10.00`，计划 `4.155s`，实测 `4.158s`；
  - 102->103：`HP=10.00`，计划 `4.155s`，实测 `4.156s`。
- 所有记录实际孵化与 `planned` 偏差为 `0-3ms`，动画名均为 `break`，到点
  后正常进入原生 spawn 粒子和敌人出生流程。
- 2026-11-08 策划明确验收 3B46.1，动态公式和动画同步关闭。
- 现有工程没有可脱离 Unity 驱动敌人初始化、Prefab 和游戏时间的公共测试
  seam；本任务采用公式静态检查、Release 构建和策划实机日志验证。
- 存档：本机制不读取或写入正式存档。

## 3B46.0 蜘蛛死亡后留下可破坏孵化蛋

**已通过（策划实机验收）**

- 目标链：97->98->99、101->102->103、104->105；99/103/105 和 106
  不进入孵化表。
- 已从 Addressables catalog 核对原生 `BreakableSpiderEgg` Spine
  `SkeletonData` 和五个下一阶段 Prefab 键均存在。
- 已从反编译确认 `Health.OnDieAny` 在真正死亡路径、对象销毁前触发。
- 新实现订阅 `Health.OnDieAny`，按精确 Prefab 生成蛋，并用
  `ConditionalWeakTable` 为每个受害 `Health` 只声明一次死亡。
- 蛋生成后立即隐藏实例化下一阶段 Prefab；读取其初始化后的
  `Health.totalHP`，设置蛋血量为 `50%`，正常孵化时激活同一实例。
- 初次实现的蛋外观直接使用 `BreakableSpiderEgg_SkeletonData.asset`；承伤
  使用原生 `Health` 与 `CircleCollider2D`，并挂接原生 `ShowHPBar`。
- 孵化计时使用 `Time.deltaTime` 累加，达到 `3.0s` 后孵化；破蛋、离战、
  插件关闭和场景销毁均有取消/清理路径。
- 初次实现于 2026-11-08 02:28 执行 `.\build.ps1 -Configuration Release`；
  插件与 patcher 均 `0 warnings / 0 errors`。该版安装插件 SHA-256：
  `0ED3CBC3745F0776C002D7A319BD354DFB49994B38216101B1EF4998A7E241C5`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- `Assembly-CSharp.dll`：
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`。
- 安装插件与 `obj/Release` 构建产物哈希一致；patcher 亦一致。
- 成品反编译确认五条映射、蛋资源地址、`3.0s` 常量、半血计算、孵化、
  破蛋、清理入口和插件启停均已编译。
- 首次实机日志 SHA-256：
  `CC77C50D8C67CB004CA15584FA63276E2A2DED361D34FEC574ECE479C7968461`。
- 首次实机确认蛋可以孵化；五条链均产生 spawned/ready/hatched 日志，
  97->98、98->99、101->102、102->103 的 `eggHP/nextHP` 为 `5/10`，
  104->105 为 `12/24`，均符合 50%。
- 首次实机失败症状：蛋对象和血条存在，但原生蜘蛛蛋贴图、动画完全空白。
- 失败分析：先前只加载 `SkeletonDataAsset` 并手工创建
  `SkeletonAnimation`，没有复用原生房间 Prefab 中已经绑定材质、动画和
  变换的完整蛋对象。
- 修复改为加载 Addressables 键
  `7754119c0e64245479fc392c678c3a94` 的原生房间 Prefab，在隐藏层级中
  找到并提取 `Spine GameObject (BreakableSpiderEgg)`，再设置可观测排序层，
  避免重新组装 Spine 资源。
- 新增 `[3B46.0-HP]` 日志记录 `eggHP`、`nextMaxHP`、比例和
  `DataManager.EnemyHealthMultiplier`；新增临时 `[DEBUG-3b460]` 记录
  材质、Shader、网格顶点、相机层掩码、排序层和动画名。
- 2026-11-08 02:53 Release 构建成功；插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `91C2E445479C4C65AAFFECDDCB5701E38C80D7B179CCE69EE633E674AD737031`；
  安装 DLL 与构建产物一致。
- 最新实机日志 SHA-256：
  `10EE34358B56ACF9CA39A1B4AE9EB4BD7CF114DA9F7DC03AE506E676139B942C`。
- 最新实机确认蛋本体、3 秒孵化、血量日志和切换难度清理正常。切难度时销毁
  未孵化蛋符合既有规则，不作为缺陷处理。
- 锤击击杀后的日志显示蛋已 spawned，但在 `0.020-0.027s` 被同一次攻击的
  残余碰撞再次触发死亡，形成“没有留下蛋”的观感。
- 已加入蛋出生后 `0.15s` 承伤免伤窗口；同一次攻击的残余命中的
  `Health.DealDamage` 将被原生 `invincible` 检查拦截。
- 已新增 `EnemySpider.OnEnable` Postfix，清除对象池复用实例残留的死亡声明，
  防止同一 Health 实例下一轮生命被误判为已生成过蛋。
- 原生蛋 Prefab 配置了 `_animationName=break`，因此破坏动画使用既有
  `break`；死亡后先关闭碰撞和血条，再按动画时长延迟销毁。
- 孵化时优先查找名称包含 `hatch/emerge/spawn/birth` 的原版动画；没有时使用
  原版 `break` 作为破壳表现。下一阶段敌人仍在 `3.0s` 时激活，动画不延迟
  实际出怪时间。
- 2026-11-08 03:05 Release 构建成功；插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `13C74E2952614E4F126A249366F2B7E62912F241B1A768B4FAC6621C40A155FD`；
  安装 DLL 与构建产物一致。
- 最新实机确认锤击后蛋不再立即消失，`0.15s` 出生免伤修复有效。
- 动画失败日志 SHA-256：
  `5A860C44FB6848082AC74CDF46F6315EB4A618F0A0FFCC131886A74AA2D1D25A`。
- 日志明确找到 `break` 动画并计算出 `1.111s`，但画面仍以待机动画等待后
  消失，说明原实现只改变了 AnimationState 数据，没有强制可见轨重新应用。
- 修复在每个动画开始时清空动画轨、重置 setup pose、重新设置非循环
  `break`，并立即执行 `SkeletonAnimation.Update(0f, true)`。
- 孵化动画改为在 `3.0s - animationDuration` 时提前启动，因此约从
  `1.889s` 开始破壳，下一阶段敌人仍在 3 秒时刻激活。
- 2026-11-08 11:57 Release 构建成功；插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `B801526DBB3AB0EDB97002E685F79FA5354A5DD6454DB044DFB5AB93F4D34BD8`；
  安装 DLL 与构建产物一致。
- 复测仍无可见动画。反编译确认原版表现不属于蛋子节点 `break` 动画：
  `BreakableSpiderNest` 的私有字段为 `spawnAnimation='spawn'` 和
  `spawnParticle`，孵化时会生成粒子并把敌人 Spine 设为 `spawn -> idle`。
- 原版破坏碎片由父级 `SpawnParticlesOnDeath.OnDie` 生成，独立于
  `BreakableSpiderNest` 的死亡销毁。
- 当前实现提取完整 `BreakableSpiderNest` 外观组，禁用父级自动刷怪、原生
  Health、collider 和 HP bar；保留脚本序列化引用，但不运行其 Update。
- 孵化时实例化原版 `spawnParticle`，并对孵化敌人播放原版
  `spawnAnimation` 后接 `idle`；破坏时反射调用原版
  `SpawnParticlesOnDeath.OnDie`。
- 2026-11-08 12:07 Release 构建成功；插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `9E99C3422296104B4A542421F745E25EA50562B9C605A3C1A2E0F172EDF9882F`；
  安装 DLL 与构建产物一致。
- 策划实机验收原生破壳出生动画，五条链均可见。
- 破坏流程日志 SHA-256：
  `EFD171D745BAD619BE01AE17B0F768DB6C21D5642FC5D394110288369363DE74`。
- 日志确认 `Native spider egg break particles invoked` 成功，但随后仍播放
  `break` 并等待其 `1.111s` 时长，导致蛋体残留。
- 破坏流程改为原生碎片粒子成功后立即隐藏所有 Renderer 并销毁蛋根对象；
  粒子作为独立对象继续播放。只有粒子调用失败时才使用最长 `0.20s` 的动画
  后备。
- 2026-11-08 12:12 Release 构建成功；插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `5F07DDA8BBD9764A0E96171DC15A222BCBC354A3EFD0A2BA298FD5B07176E0BF`；
  安装 DLL 与构建产物一致。
- 策划实机验收破坏蛋效果，蛋体立即消失且原生碎片粒子正常。
- 原版核对：蛋 Prefab 为 `_animationName='break'`、`loop=1`；
  `BreakableSpiderNest` 在孵化前不改写蛋动画。因此原版在整个孵化等待期持续
  循环颤抖。
- 当前实现曾将 `break` 提前改为非循环，导致只颤抖一次。修复后从蛋准备完成
  到 3 秒孵化持续循环 `break`，并固定蛋 Spine `timeScale=1`。
- 2026-11-08 12:17 Release 构建成功；插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `198E8B31DD373AE0DE707F3DF4C578BE7B8E324B535AF5682BD3DE7EEF532187`；
  安装 DLL 与构建产物一致。
- 2026-11-08 策划实机确认孵化期持续循环颤抖正常，并明确验收 3B46.0。
- 最终清理移除全部 `[DEBUG-3b460]` 和 `[3B46.0-HP]` 临时日志，保留
  正式生命周期事件日志。
- 2026-11-08 12:22 Release 构建成功；插件与 patcher 均
  `0 warnings / 0 errors`。最终安装插件 SHA-256：
  `3AF4358E8CC3C467BBC734C69EAAB7C09637D3CC614EA3B9AA6F0C7CB3C8EB67`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
  安装 DLL 与构建产物一致。
- 成品反编译确认临时诊断标记数量为 `0`。
- 成品反编译确认出生免伤、OnEnable 死亡声明复位、孵化/破坏动画和延迟销毁
  均已编译。
- 现有工程没有可脱离 Unity 驱动 Prefab、Spine、Health 和游戏时间的公共测试
  seam；未编写实现耦合的伪单元测试，锤后蛋保留和动画待策划真实游戏复测。
- 公开 `Health.OnDieAny` 会同时收到蛋死亡事件；蛋名称不在孵化表，因此不会
  递归生成。隐藏敌人只在蛋孵化时激活，反编译确认准备阶段立即
  `SetActive(false)`。
- 存档：本机制不读取或写入正式存档。

## 3B45.0 104/105/106 共同保持安全射击距离

**已通过（策划实机验收）**

- 只匹配 104/105/106 三个精确 `EnemySpiderShooter`。
- Prefab 当前均为 `VisionRange=6`、`minDistanceToShoot=1`；104 原生 flee、
  105/106 原生 wander。
- 新实现使用共同安全区 `2.75-5.25` 格：
  - 距离过近或过远时通过原生 `givePath` 移向距玩家约 `4.0` 格的位置；
  - 路径最多每 `0.2s` 刷新；
  - 进入安全区时清除额外路径和额外速度；
  - 仅 `Idle/Moving`、玩家目标、非攻击状态、战斗房和血战启用。
- 首次实机日志 SHA-256：
  `0F8561AAFD831CD3E5D1F592439B9E79B16B9D39D9B3105E347A6F9C8DF34B97`。
- 首次实机暴露严重抖动：距离在 `2.74-2.76` 或 `5.24-5.26` 间每帧反复
  切换 `Reposition/Hold`，且原生 wander/flee 持续把状态改回 `Moving`，
  导致无法进入射击。该版本已否决。
- 修正版增加 `3.25-4.75` 滞回区间；Hold 时每帧清路径/速度、强制 Idle，
  并 Prefix 抑制原生 `GetNewTargetPosition` 与 `Flee`。
- 第二次实机反馈该修正版会被逼到墙角后持续逃跑、精准停在阈值且无安全区
  游荡；该行为版本已否决。
- 当前实现改为自然安全区状态机：
  - 随机游荡目标位于玩家周围 `3.0-4.8` 格；
  - 到点停留 `0.6-1.2s` 供原生射击；
  - 墙角按 12 个角度候选搜索，失败进入 `Pinned` 并每 `0.8s` 重试；
  - 路径只在换点、玩家移动 `0.75` 格或停滞 `0.4s` 时刷新；
  - Hold/Pinned 抑制原生 wander/flee。
- 2026-11-08 01:59 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `7239913705C5AA335D6BE3110A3A64A13545D66B6E6766D185FBB22C4D6BD75D`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品反编译确认 `EnemySpider.LateUpdate`、`GetNewTargetPosition`、
  `Flee` 和生命周期清理补丁均已编译。
- 2026-11-08 策划确认最终自然游荡、墙角脱困和安全区射击符合方案，任务验收。
- 最终构建移除 `[DEBUG-3b450]`；复用说明见
  `docs/specs/enemy-safe-distance-controller.md`。
- 正式地牢、合作模式和极端窄房间仍需发布前回归。

## 3B44.0 修复 104/105/106 首次射击后协程空引用

**已通过（策划实机验收）**

- 失败日志 SHA-256：
  `F6117CD99DC9CCD7D3B3AEC0B1E5C2069D4F9DF40EC4847BF17F6901C0FED3EB`。
- 104/105/106 生成后都出现一次：
  `NullReferenceException at EnemySpiderShooter+<ShootIE>d__14.MoveNext [0x00177]`。
- 反编译确认 `0x00177` 正是
  `BiomeGenerator.Instance.CurrentRoom.generateRoom.transform` 的静态实例
  读取；测试房该链为空导致首次射击协程终止。
- 已用 Transpiler 只把该父节点构造替换为
  `ResolveProjectileParent(EnemySpiderShooter)`：
  - 正式地牢对象链有效时返回原房间 Transform；
  - 缺失时回退射击者父节点或自身 Transform。
- 2026-11-08 01:11 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `8EC6F255B4EE65EC8D4C4B18F5D68D8232C3387930F3381CF5C679B83FE1FE4C`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致。
- 成品反编译确认 Transpiler 入口、安全父节点辅助方法和精确三个目标名均已
  编译；原生该实例查找点只有 `1` 处。
- 当前没有可脱离 Unity 驱动敌人协程和测试房生命周期状态的公共测试 seam；
  修复前失败日志作为红信号，修复后使用同一路径复验。
- 修复后实机日志 SHA-256：
  `6602563C3D7548260A486BD434DDC17A2B9874D95AE02DB0048DD2FAC1F97CC2`。
- 104/105/106 分别完成 `49/35/14` 次安全父节点解析，证明射击循环持续运行。
- `EnemySpiderShooter+<ShootIE>` 栈帧数量为 `0`；164 个异常全部属于既有
  `SkeletonAnimationLODGlobalManager.Update()` 噪声，其他异常块数量为 `0`。
- 2026-11-08 策划明确验收 3B44.0；临时 DEBUG 日志已在 3B45.0 构建中移除。

## 3B43.3 跳跃蜘蛛冷却动画同步加速

**已通过（策划实机验收）**

- 反编译确认原生冷却计时使用 `Time.deltaTime * Spine.timeScale`，因此只提高
  动画倍率会额外缩短冷却实际时长。
- 修复在落地 0.1 秒伤害窗口关闭后开始加速，并在加速期间把
  `slamCooldown` 临时恢复为原生 `2.7s`：
  - 101：Spine `1.111111x`，实际冷却仍为 `2.43s`；
  - 102：Spine `1.25x`，实际冷却仍为 `2.16s`；
  - 103：Spine `1.428571x`，实际冷却仍为 `1.89s`。
- 加速时以进入冷却时的 `Spine.timeScale` 为基准乘算，保留外部减速乘区。
- 攻击完成、受击中断、禁用、死亡、对象池复用、离战和插件关闭时恢复原始
  `Spine.timeScale` 和 `slamCooldown`。
- 2026-11-08 00:58 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `BAD9B5CDCCE4B506E3CCFC72C6D1D9E99055DD8E0A7B2E1BDB096588D776C74A`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致；成品包含
  `ApplyCooldownAnimationSpeed` 和对应诊断日志。
- 2026-11-08 策划明确验收 3B43.3。

## 3B43.2 102 落地瞬间向玩家当前位置射击

**已通过（策划实机验收）**

- 只匹配精确目标 `Enemy Jump Spider Medium` / `EnemySpiderJump`，对应
  序号 102。
- 落地伤害窗口以 `damageColliderEvents.gameObject.activeSelf` 从 false 变为
  true 识别；每次攻击只发射一次。
- 发射瞬间读取 `TargetEnemy.transform.position` 计算方向，不预测、不追踪。
- 子弹使用原生 `Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab`，
  固定速度 `4`，继承 102 的 Team/Owner，关闭转向、追踪和爆炸。
- 子弹从 102 中心沿瞄准方向偏移 `0.4` 格生成；离战和插件关闭时清理。
- 2026-11-08 00:51 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `E84A53ADA72C97AB9A9AB724AFC0E95FF4FF876BD50591688ABD240293E2DBB7`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致。
- 成品反编译确认 102 专用机制、`ArrowTurrets` 地址和
  `Projectile.OnDisable` 清理补丁均已编译。
- 2026-11-08 策划明确验收 3B43.2。

## 3B43.1 101 起跳炸弹与落地环形弹幕

**已通过（策划实机验收）**

- 只匹配精确目标 `Enemy Jump Spider Big` / `EnemySpiderJump`，对应序号 101。
- 起跳点以 `health.invincible` 从 false 变为 true 识别；落地伤害帧以
  `damageColliderEvents.gameObject.activeSelf` 从 false 变为 true 识别。
- 每次攻击最多生成一颗炸弹和一轮弹幕，不与 3B43.0 的时长倍率互相重复。
- 炸弹使用原生 `Assets/Prefabs/Enemies/Weapons/Bomb.prefab`，留在起跳位置，
  清零初始随机移动速度，并继承 101 的健康/阵营与原生爆炸伤害流程。
- 环形弹幕使用原生 `Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab`：
  `12` 发、每 `30°` 一发、固定速度 `4`、不追踪、不爆炸。
- 两个资源在插件初始化时 Addressables 预载；离战和插件关闭会清理本机制仍在
  场的炸弹、弹幕和逐攻击状态。
- 2026-11-08 00:45 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `2634F49710D366E4E11995F307FAA473711F65893C60DE39C21FBB76BB0199CA`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致。
- 成品反编译确认新机制、两个资源地址、`Bomb.OnDisable` 和
  `Projectile.OnDisable` 清理补丁均已编译。
- 2026-11-08 策划明确验收 3B43.1。
- 最终组合插件 SHA-256：
  `E84A53ADA72C97AB9A9AB724AFC0E95FF4FF876BD50591688ABD240293E2DBB7`。

## 3B43.0 序号 101/102/103 跳跃蜘蛛落地节奏强化

**已通过（策划实机验收）**

- `EnemySpawnCatalog` 确认目标为：
  - `101 Enemy Jump Spider Big`
  - `102 Enemy Jump Spider Medium`
  - `103 Enemy Jump Spider Small`
- 运行时 TRACE 确认三者实际组件类型为 `EnemySpiderJump`；该子类重写
  `AttackRoutine`，首个实现错误地只处理了基类 `EnemySpider.AttackRoutine`。
- Prefab 字段检查确认三者原生均为 `slamInAirDuration=2.0`、
  `slamLandDuration=0.5`、`slamCooldown=2.7`。
- 子类攻击协程反编译确认：
  - `slamCooldown` 是冲击后的落地冷却总时长；
  - 指示器可见后的等待段由 `(slamInAirDuration-1)/2` 决定；
  - 指示器持续经过该等待段和 `slamLandDuration=0.5` 后，才结算冲击伤害。
- 修正实现按 101/102/103 应用：
  - `slamCooldown`：`2.70s -> 2.43/2.16/1.89s`；
  - 可见预警：`1.00s -> 0.90/0.75/0.60s`；
  - `slamLandDuration=0.50s` 保持不变。
- 2026-11-08 00:26 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `B1D8E1E6D373B0BD466BD776639C0FFCF3EF8DBFD91342605365776CD190D16F`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 游戏 `Assembly-CSharp.dll` SHA-256：
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致。
- 成品反编译确认 `HarmonyPatch(EnemySpiderJump,AttackRoutine)`、三个精确
  目标、`slamCooldown`/`slamInAirDuration` 私有字段读取、会话隔离和
  `[3B43.0-TEST]` 日志均已编译。
- 现有工程没有可脱离 Unity 攻击协程、Prefab 生命周期和难度状态的公共测试
  seam，因此未编写耦合私有 MonoBehaviour 实现的伪单元测试。
- 首次实机日志
  `C:\Users\lenovo\AppData\LocalLow\Massive Monster\Cult Of The Lamb\Player.log`
  SHA-256：
  `F5803304271F41262A579406069E33DA28314A3791C4864138D16BA6C89DD69E`。
- 日志确认 101/102/103 均已生成，插件初始化输出正常；101/102 在攻击前被锤
  重击击杀，103 未执行 `EnemySpider.AttackRoutine`。没有产生任何
  `[3B43.0-TEST]` 实测行，因此该次测试无效。
- 第二次实机日志 SHA-256：
  `2A4EB4053ECB5623A6B2E84AC21643357D3A7913DC7FF57A9D6C587FCD031BFB`。
- 第二次测试只生成并等待三只跳跃蜘蛛，三者仍在 `EnemySpider.AttackRoutine`
  前持续游走，没有产生 `[3B43.0-TEST]` 实测行。
- 第三次实机日志 SHA-256：
  `B93CFF79B30AB5FFB7F5DD3E1465A8E30BBCE19C73C25CC0630869D62EDC35F9`。
- TRACE 确认 101 在房间激活、玩家目标、距离和攻击延迟正常时连续攻击三轮；
  状态为 `Attacking`，但旧实现没有输出 `[3B43.0-TEST]`。根因由此确定为
  实际调用的是 `EnemySpiderJump.AttackRoutine`，而不是已补丁的基类方法。
- 修正版实机日志 SHA-256：
  `6EC36775C32E69D08F1C7D705187F07C136CDC30025DF0796F3049EEA375768E`。
- 三档均完成至少一次完整攻击：
  - 101：可见预警 `0.896s` / 预期 `0.900s`；总时长 `4.915s` / 预期
    `4.930s`。
  - 102：可见预警 `0.746s` / 预期 `0.750s`；总时长 `4.494s` / 预期
    `4.510s`。
  - 103：可见预警 `0.589s` / 预期 `0.600s`；总时长 `4.076s` / 预期
    `4.090s`。
- 第二轮连续攻击再次得到 102 `0.745s`、103 `0.597s`、101 `0.896s`，
  没有累计缩短；每次结束后 `slamInAirDuration` 和 `slamCooldown` 均恢复。
- 测试退出时正在攻击的 102 以 `reason=disabled` 触发恢复日志，生命周期清理
  入口生效。
- 日志共有 `116` 个异常，全部属于既有
  `SkeletonAnimationLODGlobalManager.Update()` 噪声；3B43.0 业务异常为 `0`。
- 实机预警观感、落地恢复节奏、连续攻击和离战恢复均已由策划确认。
- 2026-11-08 策划明确验收 3B43.0。
- 临时 TEST/TRACE 日志已随 3B43.1 构建移除；当前组合插件
  `2634F49710D366E4E11995F307FAA473711F65893C60DE39C21FBB76BB0199CA`
  中相关字符串数量为 `0`。

## 3B42.5 97/98/99 预警落点与实际冲锋距离对齐

**已通过（策划实机验收）**

- 2026-11-07 23:14 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `7C56CC50AF20049EA1DDCD4CC7AF11F0FA079B747E6062C4F70D115EDC743F9E`。
- 安装 DLL 与 Release 构建产物哈希一致。
- 旧预警使用玩家距离 `+0.8`；现有日志中 98 第一段实际位移约 `2.97`，与该
  长度无关。
- 三种冲刺蜘蛛 Prefab 刚体参数均为 `mass=1`、`linearDrag=10`、
  `gravityScale=0`。新实现按 `2500 × force / mass × fixedDelta` 初速和
  `1 - drag × fixedDelta` 衰减逐物理步预测中心位移，并乘 `0.93`。
- 98 第一段攻击力改为真正写入 `0.60`；第二段继续 `0.50`，预警以第一段实测
  位移乘 `0.50/0.60=0.833333`。
- 97/98/99 最大预警长度扩大到 `5/4/5`。
- 冲刺完成日志新增 `distance=` 实际中心位移，供实机对照。
- 2026-11-07 策划确认预警线与实际落点已对齐，任务关闭。

## 3B42.4 删除全部冲刺蜘蛛侧跳

**已通过（策划实机验收）**

- 2026-11-07 23:07 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `321368DA5C5F3DA31C16E07957EAC6A6849AC6C9B3A30900C951574C5B761335`。
- 安装 DLL 与 Release 构建产物哈希一致。
- 成品反编译确认程序集不再包含 `ApplySideHop`、`GetClearance`、侧跳常量或
  侧跳调用；97/98/99 均无冲刺结束侧跳。
- 2026-11-07 策划确认冲刺结束侧跳已移除，任务关闭。

## 3B42.3 序号 98 每段冲刺单发反向弹

**已通过（策划实机验收）**

- 2026-11-07 23:01 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `BC562008D0B376585E22AFDF84C6388786F33A9DC86B4D1CB60D0FD265FFE4B4`。
- 安装 DLL 与 Release 构建产物哈希一致。
- 成品反编译确认 98 每次 `BeginDash` 调用一次 `TryFireSingle`；第一段和第二段
  各最多一颗，完整两段攻击最多两颗。
- 单发弹复用 97 的 `ArrowTurrets`、`Speed=4`、反向角、敌方 Team/Owner、
  高质量 AraTrail、单位父节点旋转和关闭体积光配置。
- 97 仍走逐帧相切 `TryFire`，99 不进入子弹调用路径。
- 2026-11-07 策划确认 98 每段冲刺各发射一颗同配置反向弹，任务关闭。

## 3B42.2 序号 98 中型冲刺蜘蛛机动性与双空恢复

**已通过（策划实机验收）**

- 2026-11-07 22:48 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `23B38F96FA4CE5B9E905415EDF2B4A346038A17010BFBB31DB2ED851C328F7D1`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 Release 构建产物哈希一致。
- 成品反编译确认仅 98 在攻击圈外追击时乘 `0.82`；第一段冲刺力 `0.60`，
  第二段 `0.50`，双空恢复 `1.2s`。
- 追击速度使用 `maxSpeed` 临时缩放，`SpeedMultiplier` 未修改；进入攻击、
  完成、受击中断、禁用、死亡、对象池复用、离战和插件关闭时恢复。
- 第二段预警原先仍使用玩家距离长度。当前版记录每段实际冲刺位移，第二段长度
  使用第一段实际位移乘 `0.50/0.60=0.833333`，最低可缩至 `0.75`。
- 成品反编译确认 `LastDashDistance`、`0.833333` 长度估算和
  `[3B42.2] Medium second telegraph matched` 日志均已编译。
- 2026-11-07 策划确认 98 机动性、双空恢复和第二段预警长度通过，任务关闭。

## 3B42.1 序号 97 冲刺反向连续弹

**已通过（策划实机验收）**

- 2026-11-07 22:31 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `A103176371C63CCE5973BE36177CD645EE1E54F76A17407E82608BA8558D30FA`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 Release 构建产物哈希一致。
- 成品反编译确认只从 97 的 `DashActive` 分支逐帧评估
  `EnemySpiderBigDashBulletMechanic.TryFire`；98/99 不满足
  `state.Kind == Big`，不会发射。
- `ArrowTurrets` 主碰撞体为半径 `0.3` 的圆形；相邻子弹中心距取运行时碰撞体
  直径，当前资源为 `0.6`，回退值同为 `0.6`。
- 只有上一发与 97 尾部之间打开一个直径距离时才补弹；单帧最多补 `8` 发。
- 出弹角度为本次锁定冲刺方向 `+180°`，首弹从尾部偏移 `0.4` 格生成，后续
  从上一发沿尾部方向补到相切位置。
- Prefab 基准值为 `Speed=0.5`、`SpeedMultiplier=0.5`，原始有效速度 `0.25`。
  每发子弹生成后恢复 `Speed=0.5`，并把 `SpeedMultiplier` 设为 `1.0`，有效
  速度稳定为 `0.5`，即原始有效速度的 `2×`。
- 不读取 97 冲刺速度，也不额外乘全局弹速倍率。追踪与爆炸均关闭。
- 弹体沿用 97 的敌方 Team、Owner 和原生 `Projectile` 伤害流程。
- Addressables 资源初始化预载，插件关闭时释放。
- 几何模拟使用速度 `18`、直径 `0.6` 连续生成 `40` 发，相邻中心距最小值和
  最大值均为 `0.600000`。
- 2026-11-07 21:32 实机截图显示红色弹体被宽拖尾拉成长条和不规则块。
- 资源检查确认 `ArrowTurrets` 自带 `AraTrail` 和多个 `TrailRenderer`；
  `Bullet_Tail` 的拖尾时间为 `0.5s`、最小顶点距离 `0.5`，高速时会产生超长
  拖尾段。
- 2026-11-07 21:35 修复版逐发生成后清空并关闭 `Projectile.Trail`、
  `Projectile.LQ_Trail` 与所有子节点 `TrailRenderer`，保留弹核和伤害。
- 2026-11-07 21:35 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。形变修复尚未实机复测。
- 2026-11-07 21:37 根据策划补充规则，移除冲刺速度采样，改为子弹自身默认
  速度乘 `2`。成品反编译确认 `projectile.Speed *= 2f` 与拖尾关闭路径并存。
- 2026-11-07 21:39 实机日志显示对象池复用后生成前 `Speed` 会残留为
  `0.5/1/2`，中间版乘 2 后得到 `1/2/4`，速度不稳定。日志 SHA-256：
  `B01E1635124FD2848FA0BDBAA65C7E8AF5490719DD3F86DD55CF779F086C6A67`。
- 当前版从 Prefab 读取基准 `0.5/0.5`，逐发恢复后只将 multiplier 设为 `1.0`；
  首发日志改记 `speed`、`speedMultiplier` 和 `effectiveSpeed`。
- 同时关闭 `Image/StencilLighting_Volumetric`，移除相切弹体体积光叠成的黄色
  亮团，仅保留 `Bullet_Core`。
- 2026-11-07 21:42 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。尚未实机。
- 2026-11-07 21:51 最新实机日志已稳定输出
  `speed=0.50, speedMultiplier=1.00, effectiveSpeed=0.50`；日志 SHA-256：
  `FBE1FD4A1FDACABDBF8A5F293C5155610FEE25BE95C12A4909562E1F123C515E`。
- 策划反馈弹体疑似旋转。Prefab 的 `AngleIncrement/angleNoise/followDirection`
  默认均为零，但对象池实例可能残留其他用途配置。当前版逐发生成时将上述字段和
  `turningSpeedMultiplier` 强制归零，只写入一次固定反向角。
- 首发日志增加 `dashAngle` 与 `bulletAngle`，可直接核对两者相差 `180°`。
- 2026-11-07 21:51 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。旋转修复尚未实机。
- 最新日志确认 `dashAngle` 与 `bulletAngle` 均严格相差 `180°`，飞行方向正确；
  日志 SHA-256：
  `877DCDD3C215F9C1C3A8FD50484A3B8983B542A927A3DB6715FECD9FBC6FE2AE`。
- `ArrowTurrets/Image` 子节点本地旋转为约 `-60°` X 轴镜头倾向。旧版同时给
  父节点写入 Z 轴出弹角，造成倾斜精灵平面斜投影，贴图因此被压扁/拉斜。
- 当前版将弹体父节点旋转固定为 `Quaternion.identity`，只用
  `Projectile.Angle` 控制移动方向。2026-11-07 21:57 Release 构建成功，
  安装 DLL 与构建产物一致；贴图修复尚未实机。
- 策划确认旋转/斜投影问题解决，但发现红色拖尾在前序修复中被关闭。
- 当前版重新启用 `Projectile.Trail`、`Projectile.LQ_Trail` 与
  `Bullet_Tail` 子节点 `TrailRenderer`；`StencilLighting_Volumetric` 继续关闭。
- 弹速要求更新为原生有效速度 `0.25` 的 `300%`：逐发恢复 `Speed=0.5` 后将
  `SpeedMultiplier` 设为 `1.5`，有效速度稳定为 `0.75`。
- 2026-11-07 22:01 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。红色拖尾与 300% 弹速
  尚未实机。
- 复测发现红色拖尾出现短折线/断裂。日志角度与速度正常；资源检查确认
  `AraTrail` 与低质量 `TrailRenderer` 被同时启用，后者最小顶点距离为 `0.5`。
- 当前版只启用高质量 `AraTrail`：`minDistance<=0.025`、
  `timeInterval<=0.02s`；`LQ_Trail` 仅在 `AraTrail` 缺失时启用。
- 2026-11-07 22:17 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。单拖尾修复尚未实机。
- 策划反馈 `0.75` 有效速度仍过慢并造成滞留。当前版改为已验证的原生普通
  敌弹速度 `Speed=4`、`SpeedMultiplier=1`，较上一版提升约 `5.33×`。
- 2026-11-07 22:21 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。新弹速尚未实机。
- 策划进一步要求子弹速度取 97 当前速度的 `50%`。当前版逐发读取
  `Rigidbody2D.velocity.magnitude`，设置 `Speed=dashSpeed*0.5`、
  `SpeedMultiplier=1`；首发日志记录 `dashSpeed`、实际 `speed` 和
  `effectiveSpeed`。
- 2026-11-07 22:27 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。尚未实机。
- 策划实机否决动态弹速。当前版已回退到固定 `Speed=4`、
  `SpeedMultiplier=1`，移除 `Rigidbody2D.velocity` 读取。
- 2026-11-07 22:31 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。回退版本尚未实机。
- 最终组合版回到固定 `Speed=4`、`SpeedMultiplier=1`；红色拖尾只启用高质量
  AraTrail，弹体父节点保持单位旋转，体积光关闭。策划确认最终表现可接受，
  `3B42.1` 随 3B42 系列关闭。

## 3B42.0 序号 97/98/99 冲刺蜘蛛强化第一版

**已通过（策划实机验收）**

- 强化方案表映射确认：
  - `97 Enemy Dash Spider Big`
  - `98 Enemy Dash Spider Medium`
  - `99 Enemy Dash Spider Small`
- 2026-11-07 20:08 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `8FC2B69CA3F00375616B91DF1B8242AA59C305D3D8E5951ECA59419A940BF1B5`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 Release 构建产物哈希一致。
- 游戏 `Assembly-CSharp.dll` 哈希仍为
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`。
- 原生反编译确认 `EnemySpider.AttackRoutine` 通过
  `SignPostAttack -> RecoverFromAttack` 驱动冲刺，伤害由
  `damageColliderEvents` 承担；三个 Prefab 均使用该行为类型。
- Prefab 字段确认 97/98/99 的原生力系数为 `0.9/0.7/0.5`，预警为
  `0.8/1.0/1.2s`，动作为 `0.4/0.3/0.25s`，原攻击段数均为 `1`。
- 成品反编译确认三个精确名称、`AttackRoutine` 枚举器替换、伤害触发记录、
  两段冲刺、第二段 `20°` 修正、侧跳、并发上限 `2`、97 空挥恢复 `0.6s`、
  98 双空恢复 `0.8s` 以及生命周期恢复入口均已编译。
- 实机表现、正式地牢、合作、对象池高压复用和物理手柄均未验证；助手没有启动
  或操作游戏。
- 2026-11-07 20:41 策划首次实机反馈 97/98/99 均只移动、不冲刺。日志 SHA-256：
  `8DB42EEABA3937B036B6505D467B7742FEF7EA336479D893772B3F002948E7B0`。
- 首次日志确认 Harmony 已安装 `EnemySpider.AttackRoutine`、`OnEnable`、
  `OnDisable`、`OnDie`、`OnHit` 和 `OnDamageTriggerEnter`，但生成后没有任何
  `[3B42.0] Dash attack prepared`；没有相关异常栈。
- Prefab 复核确认 97/98/99 使用 `wander=1`，原生攻击圈为 `6/3/4`，随机移动
  目标相对当前位置为 `4-6/3-5/4`，会长期停留在攻击圈外。
- 修复版增加按各自身 `VisionRange` 的追击覆盖及门控日志。2026-11-07 20:44
  Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装 DLL 与
  构建产物一致。修复版尚未实机，不能视为问题已解决。
- 2026-11-07 20:48 第二次实机复测仍只有移动。日志 SHA-256：
  `1650B9874B46C906D05FA4DD6F162D313D152B263503084AEEFD27DBC09272D6`。
- 第二次日志确认 `EnemySpider.Update` 与 `ShouldAttack` 补丁已安装，追击和
  门控诊断正常输出。97 在距离 `6.03`、原生攻击圈 `6` 时判定失败；98 在
  `3.00-3.06`、攻击圈 `3` 时判定失败。目标均为 `PlayerPrefab(Clone)`，
  `AttackDelay < 0`，初始延迟已经结束。
- 当前版把 97/98/99 的原生攻击距离放宽 `0.6` 格，并停止在容差范围外每
  `0.2s` 重设路径。2026-11-07 20:50 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。尚未实机。
- 2026-11-07 20:53 第三次实机仍不冲刺。日志 SHA-256：
  `549D50B57ABB12EA3513250C7FF4182B0745BDD9CC42F66111ED1A16D903ECD9`。
- 第三次日志中 97/98 的 `Attack distance tolerance used` 每帧连续出现，
  说明容差条件已成立，但没有任何 `[3B42.0] Dash attack prepared` 或
  `[DEBUG-3b420] AttackRoutine prefix invoked`。因此失败已缩小到
  `ShouldAttack` 后置返回值接管和 `AttackRoutine` 替换链路。
- 当前版改为 `ShouldAttack` Prefix 短路：满足容差时直接写 `__result=true`
  并返回 false，不再先执行原判定再依赖 Postfix 修改结果；`AttackRoutine`
  Prefix 同时记录是否真正被原生 `StartCoroutine` 调用。
- 2026-11-07 20:54 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。尚未实机。
- 2026-11-07 20:57 第四次实机仍不冲刺。日志 SHA-256：
  `67ECE30E618FC2C2EEFBBB684601507FDF82531C4CC6F6B5A150FB77D0417CF8`。
- 第四次日志确认 `AttackRoutine prefix invoked` 大量出现且 `eligible=True`，
  但 `Dash attack prepared` 为 `0`。根因是 Prefix 中尚未产生原生
  `IEnumerator __result`；传入包装器的 original 为 null，包装器立即结束。
- 当前版改为 `AttackRoutine` Postfix，先取得原生返回的真实枚举器再包装。
  2026-11-07 20:58 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。尚未实机。
- 2026-11-07 策划实机确认修复后 97/98/99 均可正常冲刺。此前攻击判定、
  追击和攻击协程接管问题均不再复现。
- 策划同时反馈原双层棕线预警不够明显。2026-11-07 21:06 的安装版改为：
  宽 `0.62→0.16` 暗红外沿、`0.14→0.045` 亮橙核心、两条橙色导向轨、
  三道顺序脉冲箭头、起点尘圈和落点脉冲圈。
- 预警尺寸按体型缩放；97 外沿和最宽轨距更大，98 次之，99 最紧凑。
- 2026-11-07 21:06 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。
- 新预警实现后先列为待实机；随后由策划确认多只同屏遮挡、颜色强度、方向读法
  和落点位置可接受。
- 2026-11-07 策划确认 97/98/99 核心冲刺与增强后的预警美术均通过，关闭
  `3B42.0`。97 的后续反向连射另立 `3B42.1`，不重新打开本任务。

## 3B41.5 序号 80 迫击炮与近身补盲

**已通过（策划实机验收）**

- 2026-11-07 16:19 执行最终组合 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `766A152AC180D14FF59084DB9FC156A6664043EBB90DDFCFC0DFD3C53EBED6BC`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 Release 构建产物哈希一致。
- 成品只替换精确目标 `Enemy Forest Mortar Hopper` 的
  `ShootProjectileRoutine`；迫击炮 `moveDuration=1.00s`。
- 距离 `<2.5` 时调用原生 `UnitObject.DoKnockBack` 后跳，爆炸目标点使用玩家
  当前位置，不再进行原生最小 2.5 格前推。
- 中距离先打当前位置，0.15 秒后目标移动超过 0.25 格时再打有限预测点；
  预测最多 0.25 秒、1 格前导。
- 原生 `minTimeBetweenBurps=2s` 未修改；普通跳跃落地近战流程未修改。
- 2026-11-07 15:08 的日志 SHA-256：
  `2BDF3B271A762316B72B83410B3EA67974C15C92A285390338D69B92710C052A`。
- 该日志证明旧版 80 的 `1.00s` 落地已生效：共记录 `58` 次发射。三只 80
  同屏时另有 `78` 次因两枚待爆弹上限被拒绝。
- 本版已删除待爆弹数量上限；距离玩家超过 `9` 格时停火。所有待爆落点至少
  错开 `1.25` 格，冲突时按黄金角螺旋选择最近可用位置。
- 64 发同目标落点分配模拟中，所有落点均唯一，最近中心距保持 `1.25`。
- 2026-11-07 16:18 的新日志记录 `59` 次发射、`0` 次 pending cap 拒绝；
  对同时处于待爆窗口的 `137` 组落点配对检查，最小中心距 `1.2596`，
  没有低于 `1.25` 的落点。
- 该轮未出现 `Mortar volley suppressed`；9 格远距停火已在最终实机验收中
  确认。

## 3B41.4 序号 78 五目标点追踪弹

**已通过（策划实机验收）**

- 2026-11-07 16:19 的最终组合 Release 包含 `3B41.4`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `766A152AC180D14FF59084DB9FC156A6664043EBB90DDFCFC0DFD3C53EBED6BC`。
- 成品只替换精确目标 `Enemy Forest Hopper Burp` 的
  `ShootProjectileRoutine`；保持 `ProjectileCount=5`。
- `TargetOffsetsInBodies=2.00`：1 发目标为玩家当前位置，另外 4 发为目标
  玩家上、下、左、右各两个玩家身位的位置。
- 每枚弹丸绑定目标玩家与方向偏移；`Projectile.TurnTowardsTarget` 前缀按目标
  玩家的实时位置更新方向，因此目标点会跟随玩家移动。
- 弹丸仍走原生 `SetTarget`，速度、转向和寿命随机扰动保持原版；没有修改
  子弹 Prefab、基础速度、转向或寿命资源。
- 每次喷射输出 `[3B41.4] Burp target formation`，记录玩家位置、身位宽度和
  五个目标点，便于从日志验证难以肉眼判断的追踪目标。
- 2026-11-07 15:08 的日志中实际触发 `18` 次目标编组，全部记录
  `bodyWidth=0.60`、`spacing=1.20`，五个目标坐标均严格符合中心/上下左右。
- 2026-11-07 16:18 日志继续确认实时追踪补丁加载，并记录一次新版目标编组。
- 日志还确认 Harmony 安装了 `Projectile.TurnTowardsTarget` 与
  `Projectile.OnDisable`，说明实时目标转向补丁实际加载。
- 2026-11-07 19:33 策划完成实时追踪、玩家移动弹道和多只同屏表现验收。

## 3B41.3 序号 77 有限前导反风筝跳跃

**已通过（策划实机验收）**

- 2026-11-07 14:37 的 `3B41.3` 单独构建成功；最终组合 Release 继续包含该
  机制，插件与 patcher 均 `0 warnings / 0 errors`。
- `3B41.3` 单独构建插件 SHA-256：
  `B4D3FFA066BEEDC6706B6203A819090C5251F832DB0A4FDED7476FA491F07638`。
- 2026-11-07 16:19 最终组合构建继续包含 `3B41.3`，组合插件 SHA-256：
  `766A152AC180D14FF59084DB9FC156A6664043EBB90DDFCFC0DFD3C53EBED6BC`。
- 成品只匹配 `Enemy Forest Hopper Big Target`；读取目标玩家
  `UnitObject.vx/vy`，做 `0.18s` 前导，总前导限制为 `1` 格。
- 前导方向在 `OnStateChange` Prefix 写入，随后由 `3B41.0` 叠加随机圆周偏移。
- 落地后的待机恢复时间为 `0.75s`。
- 2026-11-07 16:18 的日志记录 `38` 次
  `Big Target Hopper lead applied`；前导距离范围 `0-0.9617`，没有超过 `1` 格。
  证明有限前导已实际执行；最终手感已由策划验收。

## 3B41.2 序号 76 追击起跳普通弹

**已通过（策划实机验收）**

- 2026-11-07 19:22 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `F8A5D45612BE885E4092FDA75198C0166D66AC94484D9D0F89A931BA787C69B4`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 Release 构建产物哈希一致。
- 成品只匹配 `Enemy Forest Hopper Big`，在 `OnStateChange` 的
  `Idle -> Moving` 后置阶段检查起跳条件。
- 目标必须由原生 `targetObject` 解析为 `PlayerFarming`；`isFleeing` 为真时
  跳过，非 `alwaysTargetPlayer` 时还必须通过原生 `TargetIsVisible()`。
  因此逃跑、随机游荡、视线外和玩家之外的目标都不会触发。
- 每次符合条件的新起跳发射一发 Addressables 原生普通弹
  `Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab`。
- 出弹角度为敌人位置指向出弹瞬间玩家位置；`homeInOnTarget=false`、
  `temporaryHomeInOnTarget=false`、`Explosive=false`，子弹不会持续追踪。
- 使用原生通用敌方弹速度 `4`，再按
  `ProjectileMoveSpeedMultiplier` 调整；Team、Owner 和伤害流程沿用原生。
- 资产检查确认 76 Prefab 的 `alwaysTargetPlayer=0`、`canLayEggs=0`；
  `ArrowTurrets` 默认伤害 `1`、寿命 `10s`、无追踪且无爆炸。
- 成品反编译确认精确目标名、普通弹地址、视线判定、移动状态门控、非追踪参数、
  初始化预载和关闭释放路径均存在。
- 当前没有可脱离 Unity 驱动敌人状态机、Addressables 和对象池的公共测试
  seam；本轮未编写实现耦合伪测试，也未启动或操作游戏。
- 策划已完成 76 的追击起跳、当前位置锁定和普通弹表现验收。
- 2026-11-07 19:33 策划确认 `3B41.0-3B41.5` 全部验收完毕，`3B41` 系列
  统一关闭。

### 已回退历史：旧重型落地

- 2026-11-07 19:12 回退构建成功；插件与 patcher 均
  `0 warnings / 0 errors`。
- 回退后插件 SHA-256：
  `55A4F88F73ECCBA3828641B24B5BE5846D9359846D6557A9A9DD68FB5C97FA8B`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 Release 构建产物哈希一致。
- 安装程序集不再包含 `EnemyHopperBigLandingMechanic`、`LandingMarkFade`、
  `3B41.2`、`GroundSmash_Heavy` 或 `DamageIndicatorLarge` 机制引用。
- 76 只保留 `3B41.0` 通用随机跳跃；不扩大 Damage Collider，不创建预警圈、
  震地、落地 VFX 或落地标记。
- 以下为回退前重试历史，不再代表当前安装版行为。
- 2026-11-07 14:49 日志 SHA-256：
  `97373EA9A5AD076C0D6DBA952D9F79CB3B973F093CCE8DE1957A26CDD42E0DC3`。
- 对该日志中 174 次配对记录的静态解析显示：初版计划落点与实际震地中心的
  偏差范围为 `0-2.7541`，平均 `0.4431`；`79` 次超过 `0.25`，`51` 次超过
  `0.50`。确认仅使用初始计划落点不能稳定匹配真实伤害范围。
- 中间版本曾把预警圈改为实时跟随跳跃中的真实地面位置，再叠加 Damage
  Collider 世界
  中心偏移；线中心缩进半个 `0.08` 线宽，外缘按伤害半径加玩家半径计算。
- 2026-11-07 15:08 的日志 SHA-256：
  `2BDF3B271A762316B72B83410B3EA67974C15C92A285390338D69B92710C052A`。
- 该日志记录 `8` 次震地真实命中；玩家中心到伤害中心距离为
  `0.381-1.376`。旧预警外缘仍为 `1.1`，证明实际命中边界还需计入玩家碰撞
  半径 `0.3`。
- 2026-11-07 16:18 的后续日志累计记录 `16` 次命中，中心距为
  `0.773-1.312`，全部位于新的约 `1.4` 预警外缘内。
- 最新代码将预警外缘改为 `1.1 + 玩家碰撞半径`，当前约 `1.4`；日志同时输出
  `damageRadius`、`outerRadius`，命中时输出 `targetRadius` 和中心距。
- 2026-11-07 16:19 起预警圈不再跟随敌人，而是在本次跳跃开始时锁定计划落点；
  每次新跳跃重新输出一次固定预警坐标。
- 策划截图
  `C:\Users\lenovo\AppData\Local\Temp\codex-clipboard-c84f6cd0-8f6b-4d9f-b81f-6c9595691d0f.png`
  （SHA-256
  `2A6FA1E96B986E582E234F1E8703AC4CE70314DB47A13EB4564554D0BDF2095A`）
  确认旧效果存在落地亮斑模糊、特效遮挡视野和预警完全静态三个问题。
- 策划第二张截图
  `C:\Users\lenovo\AppData\Local\Temp\codex-clipboard-38e8c074-fd7e-47a0-9a6e-6c9f567dd372.png`
  （SHA-256
  `7D473452F99B3AA5BA39CDCE81DAF69E357B563E7202BBF2E654E9CCEC70F5DB`）
  确认落地后仍有旋转环视觉异常。策划要求直接删除整个预警圈，因此
  `ChainAttackIndicator`、双环动画和 `UpdateStateMoving` 预警入口全部移除。
- 落地额外使用游戏原版
  `Assets/Art/Sprite/Gameplay Overlays/DamageIndicatorLarge.png`
  （key `a957c911da33eb04998bcef328acd7ee`）作为高分辨率冲击标记，约
  `0.24s` 扩张淡出。
- 落地仍使用游戏原版
  `Assets/Resources_moved/FX/GroundSmash/GroundSmash_Heavy.prefab`
  （key `8ccbabe29fe4e48c29cf742eceec1afb`），但显示缩放为 `0.78`，
  存留缩短为 `1.4s`。`Flare2D`、`glow`、`GroundSmashVFX`、`circle`、
  `Sphere` 和 `Spin` 六个高亮/长拖尾/旋转层被关闭；仅保留
  `cone_flareSpikes` 和 `Sparks` 等主体，其余粒子透明度为 `68%`。
- Addressables Catalog 确认落地标记 key 提供 `Sprite`，重型落地 key
  提供 `GameObject`。
- Mono.Cecil 静态检查确认成品不存在预警方法、`MovingWarningPatch` 或任何
  预警精灵引用；同时确认高分辨率落地标记、`circle`/`Spin` 过滤、
  Addressables 加载/释放和生命周期清理均存在。
- 两个落地视觉资源在插件初始化时预载，插件关闭时释放 Addressables handle；
  标记和落地实例在重落地、死亡、禁用及离战时销毁。
- 落地时只临时放大 `damageColliderEvents` 所在 GameObject 的
  `CircleCollider2D.radius`，沿用原生伤害与受击流程；恢复协程在
  `attackingDur + 0.03s` 后恢复原半径。
- 落地后的待机恢复时间为 `0.75s`。
- `OnStateChange`、`DoAttack`、`OnEnable`、`OnDisable` 和 `OnDie` 均已编译；
  离战会遍历恢复活动实例。
- 初始化日志明确输出 `warning=none`；落地日志输出实际伤害中心、粒子和落地
  标记加载状态。
- 震地实际命中时还会输出 `[3B41.2] Big Hopper shockwave contact`，记录
  `damageCenter`、`targetCenter`、`centerDistance`、伤害半径和目标碰撞半径。
- 上述旧重型落地方案随后被策划明确要求整体回退，不属于当前验收行为。

## 3B41.1 修复测试房生成物跳到右侧边缘

**已通过（策划实机验收）**

- 2026-11-07 13:54 的 `Player.log` SHA-256：
  `671D5D7E9E0BC3A31C7635280E5BA7D8CA232892A954D1DF88678B116E8E5281`。
- 日志记录测试房边界约 `x=987.73-1011.98`；`#77 Enemy Forest Hopper Big
  Target` 首次跳跃位于 `x≈1064-1074`，已超出可行走边界。
- 首版 `TestRoomSpawnPlacementGuard` 已同步根刚体并在暂停期间和恢复后的
  `0.15s` 内守住位置，但实机复测未通过。
- 2026-11-07 14:03 的 `Player.log` SHA-256：
  `9F8E5DBB3BBA402EB0E567D027219DD17812E0ED0D6B1A24E224FBEC6BB3E526`。
- 新日志显示守卫先把 `#77` 从约 `(78,78)` 拉回玩家附近，但同一批四只
  `#77` 随后仍持续向右移动；守卫结束后继续累积，首次跳跃前已到
  `x≈1062`。
- 根因确认：数量大于 1 时所有副本使用完全相同的生成坐标。
  `UnitObject.Seperate()` 在距离为零时由 `Utils.GetAngle` 得到 `0°`，使整组
  重叠单位持续沿正 X 推开；`#77` 的 Trigger 根碰撞体无法通过物理碰撞先打破
  重合。
- 新修复对数量大于 1 的生成使用玩家周围半径 `0.3` 的均匀圆周站位；数量为
  1 时仍精确位于玩家位置。位置守卫容差调整为 `0.25`，避免正常分离刷日志。
- 2026-11-07 14:05 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `B8A91A1D09BEE09F573C0BBB83F0F5B9E578689C96DE2D30A6AE26DDC0DA3E3D`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 Release 构建产物哈希一致；成品反编译确认环形站位、单只玩家
  位置、位置守卫和宽化容差均已编译。
- 按原生零距离分离公式模拟四只怪的 `180` 个物理帧：环形站位最终中心漂移约
  `1.46e-17`，各单位向外分散到半径约 `0.377`，未再形成统一正 X 位移。
- 尚未启动或操作游戏；仍需用原先的生成数量确认不再向右滑、环形初始站位
  可接受，以及解除保护后 AI 移动正常。
- 2026-11-07 14:16 策划指定本问题归档为 `3B41.1`，确认修复可以验收；
  任务关闭。

## 3B41.0 五种森林跳蛙随机跳跃落点与距离

**已通过（策划实机验收）**

- 2026-11-07 13:50 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `4A456E8699C1577C66C7B6D03B2B2453B59ECBA09A94D8A28F3D31D3FADCDF7D`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 Release 构建产物哈希一致。
- 原生 `EnemyHopper.UpdateStateMoving` 的水平跳跃距离由
  `hopSpeedCurve × hopMoveSpeed × 60 × hoppingDur` 形成，并由
  `UnitObject.maxSpeed` 夹限；Prefab 中没有单独的距离字段。
- 成品程序集确认只包含五个精确目标名，不包含 73 飞行 Hopper、75 AOE、
  79 毒跳蛙或小 Boss。
- 成品确认 `MinimumDistanceMultiplier=0.75`、
  `MaximumDistanceMultiplier=1.50`、玩家体宽回退 `0.60`，并在每次进入
  `Moving` 时抽取距离倍率和圆周偏移角。
- 名称归一化同时支持正式地牢 `(Clone)`、测试房 `#序号 PrefabName`、
  批量后缀和旧式 `[序号]` 前缀。
- 最终方向同步写入 `state.LookAngle`、`state.facingAngle` 和
  `EnemyHopper.TargetAngle`；本次速度通过临时修改 `hopMoveSpeed` 与
  `maxSpeed` 实现。
- 对代表性原生距离 `2.05 / 2.16 / 2.28 / 2.35` 各做 `200,000` 次参数扫描，
  最终距离倍率范围均保持在 `0.750-1.500`，无超出范围样本；最终落点由
  “距离基准点 + 半径 `0.6` 的偏移向量”构造。
- 成品包含 `OnStateChange`、`OnEnable`、`OnDisable`、`OnDie` 和
  `UpdateStateMoving` 五个生命周期入口；难度关闭会遍历恢复活动实例。
- 2026-11-07 13:54 策划实机反馈 `74/76` 暂未发现问题，覆盖单只和 4 只群组；
  `77/78/80` 尚未完成本任务验收。
- 2026-11-07 14:34 策划确认 `3B41.0` 五个目标全部验收完毕；任务关闭。
- 发布前仍保留正式地牢、合作、对象池和手柄物理设备回归。

## 3B40.0 锤重击释放瞬间爆发移速

**已通过（策划实机验收）**

- 2026-11-06 21:38 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `CEE404A11ADEE4C2763F22412D05D9EC1F04368ADF7A560D7E8FA5F16B21B51A`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 插件、patcher 的构建产物分别与安装 DLL 哈希一致。
- 安装插件反编译确认 `ReleaseCurveDurationSeconds = 1.00f`，每名玩家拥有
  独立的释放计时状态；`x=clamp01(elapsed/1s)` 后执行 `y=-10x²+2`。
- 直接调用安装插件中的 `EvaluateSpeedMultiplier` 读取采样值：
  `0s→2.000000×`、`0.25s→1.375000×`、`0.4s→0.400000×`、
  `0.4472136s→0×`、`0.5s→0×`、`1.2666667s→0×`。
- 总移速倍率从 `2.0×` 递减到 `0×`；约 `0.4472s` 起保持 `0×` 到动作
  结束。无方向输入时清零 `speed` 与玩家
  `UnitObject.vx/vy`，有输入时按当前输入更新 `forceDir` 和实体速度。
- 成品仍只在 `Attacking + DoingHeavyAttack + Hammer` 且血战启用时接管；
  条件结束或切换难度时清理状态，不修改锤普攻或其他武器。
- 验收前未由助手启动或操作游戏；当时的构建与静态核对不等同于实机通过。
- 本次不新增正式存档写入路径。
- 2026-11-06 策划实机确认 `y=-10x²+2` 的爆发、快速衰减和停止手感满意，
  明确验收通过并关闭 `3B40.0`。

## 3B40.1 删除枪械空弹重击的后坐力位移

**已通过（策划实机验收）**

- 原生 `PlayerWeapon/<DoBlunderHeavyAttack>d__164.MoveNext` 在调用
  `DoBlunderbussAttack(..., heavy=true)` 前，无条件调用
  `UnitObject.DoKnockBack(angle, 0.3, 0.3, true)`；空弹检查发生在其后的
  `BlunderAmmo.UseAmmo()`，因此旧版空弹重击会先推动玩家再进入卡壳。
- 新增 `BlunderbussEmptyFireRecoilMechanic` 包装这唯一调用：非血战直接委托
  原生后坐力；血战启用时仅当当前 `blunderAmmo > 0` 才调用原生
  `DoKnockBack`，否则输出一次空弹抑制日志。
- `BlunderAmmo.UseAmmo()` 的 IL 确认成功条件同样是
  `blunderAmmo > 0`；失败时调用 `AmmoChanged()`、把弹量归零并返回
  `false`，与包装判断一致。
- `UnitObject.DoKnockBack(float,...)` 的 IL 只管理 `knockRoutine` 并启动
  `ApplyForceRoutine`，不包含动画或音效；跳过该调用只删除物理位移。
- `3B40.1` 不修改空弹音效、卡壳时长、动画、弹药恢复、成功重击后坐力、
  枪械伤害或击杀返还。
- 2026-11-06 21:49 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `59F1BE2F23522B61E40696300C7FF4143BFDA6A9646598566EC1E4EF42947A59`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致；成品程序集确认条件包装、
  `blunderAmmo > 0` 判断、空弹日志和两份 `DoKnockBack` 保留分支均已编译。
- 2026-11-06 策划反馈“验收完毕”，确认空弹重击不再推动玩家；任务关闭。

## 3B40.2 五种飞行冲撞怪的冲撞距离与冷却站位

**已通过（策划实机验收）**

- 图鉴序号 `68/73/91/92/93` 分别对应 `Enemy Forest Flying Worm`、
  `Enemy Forest Flying Hopper`、`Enemy Forest Jellyfish Spiker`、
  `Enemy Forest Jellyfish Spiker Big`、`Enemy Forest Jellyfish Spiker Variant`；
  五个 Prefab 的根 AI 均为 `EnemyBat`。
- Addressables Prefab 参数确认 `attackPlayerDistance` 依次为 `3/3/2/3/2`。
- 原生 `EnemyBat.ShouldAttack()` 读取 `DistanceCheck`，但源码中没有任何写入
  该字段的入口；默认 `0` 使冷却结束后可无视玩家距离开始冲撞。
- `ShouldAttack` 前缀仅对五个名称白名单生效；血战且房间激活时，玩家距离
  必须 `<= attackPlayerDistance` 才允许原生冲撞。
- `EnemyBat.ActiveRoutine.MoveNext` 后置补丁在冷却期把目标点限制到玩家外圈
  `attackPlayerDistance + 1`；冷却结束后把 `TargetPosition` 更新为玩家当前
  实时位置，沿用原生飞行转向、预警、伤害和冲撞施力。
- 名称识别兼容测试房 `#68 PrefabName`、批量 `(实例/数量)` 和正式地牢
  `(Clone)` 后缀。
- 直接调用成品 `NormalizeTargetName` 验证 `(Clone)`、`#73 …` 和
  `#93 … (2/3)` 均能还原为白名单 Prefab 名。
- 2026-11-06 22:46 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `BC65D421B412779440E32A1800A66ED3CCDDE0BDF16967B5561E3F4B703EFB50`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致；成品程序集确认五名称、
  `attackPlayerDistance`/`AttackCoolDown`/`TargetPosition` 引用、
  `ShouldAttack` 前缀、`ActiveRoutine.MoveNext` 后置补丁和离战清理均已编译。
- 尚未启动或操作游戏；安全距离、就绪追击、范围门控和其他 `EnemyBat`
  隔离仍需策划实机确认，不能标记通过。
- 2026-11-07 00:39 已将 3B40.3 全部强化并入正式实现并完成两项正式调整；
  插件与 patcher 均为 `0 warnings / 0 errors`。
- 正式插件 SHA-256：
  `9ED2B1EBDDB99A236C60B86E4EC3A2E944E088FB4B460B28BCE69E2CA7A08071`，
  与安装 DLL 一致。
- 正式成品程序集只包含 `EnemyBatChargeDistanceMechanic`，不存在
  `EnemyBatChargeExperimentalMechanic`、`ExperimentalEnabled` 或
  `[3B40.3]` 运行日志。
- 正式范围包括：两只并发/`0.1s` 错峰、均匀角度槽分散与 `22°/s` 绕行、
  `+0.6` 安全圈、`1.45×` 就绪追击、`0.65-0.8×` 冷却、68 无移动前导、73 随机
  单/二段冲、91 动态近战预警尖刺、92 `1.3×` 重冲撞和 93 三连冲。
- 2026-11-07 策划反馈“验收完成”，确认正式 3B40.2 当前表现通过；任务关闭。

## 3B40.3 五种飞行冲撞怪实验强化层

**已关闭（并入 3B40.2；不单独验收）**

- 实验行为全部位于独立 `EnemyBatChargeExperimentalMechanic.cs`，没有修改
  `3B40.2` 的 `EnemyBatChargeDistanceMechanic.cs`。
- 总开关 `ExperimentalEnabled=true`；改为 `false` 并重建后，实验前缀和后置
  逻辑全部不接管，保留当前 `3B40.2` 范围门控、安全距离与就绪追击。
- 房间级预约只统计五个目标，最多三只同时处于冲撞活跃或起始预约状态；新的
  冲撞起始至少错开 `0.1s`。
- 冷却安全圈缓冲缩短到 `0.6`，冷却结束后追击速度提高到原生 `1.45×`。
- 同一目标周围 `9` 格内的目标按实例 ID 排序，均匀分配到 `360°` 角度槽，
  以 `22°/s` 整体绕行，不再使用单一径向前置角。
- 目标攻击冷却缩短到原生 `0.65-0.8×`。
- `68` 在原生冲撞预警阶段以玩家刚体速度前导 `0.2s`。
- `73` 每次攻击以 `Random.value < 0.5` 选择单段或二段；单段保留原生满力，
  二段第一段使用原生 `20%` 施力并在第二段前恢复原值。
- `91` 触发圈按玩家当前连击 `RangeRadius × RangeMultiplier + 0.6` 计算并
  限制在 `2.2-3.2`；预警 `0.4s` 后才播放 `attack` 并启用伤害碰撞体
  `0.2s`，预警期离开触发圈外 `0.7` 格取消。
- `92` 本次攻击临时把 `AttackForce` 提高 `30%`，结束后恢复 Prefab 原值。
- `93` 本次攻击确保 `NumAttacks>=3`，结束后恢复 Prefab 原值。
- 受击、禁用、对象池复用和离战路径均恢复临时字段并清理预约。
- 2026-11-07 00:17 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `3D359A39F2E965BB3B3C625EBF32B917372155751D38B1CBA4448809C1095A77`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致；成品程序集确认实验总开关、
  `MaximumConcurrentCharges=3`、`ChargeStartStagger=0.1`、
  `SafeDistanceBuffer=0.6`、`SpacingGroupRadius=9`、
  `OrbitAngularSpeed=22`、
  `ReadyPursuitSpeedMultiplier=1.45`、`FlyingWormLeadSeconds=0.2`、
  `HopperFirstDashForceMultiplier=0.2`、`BigSpikerForceMultiplier=1.3`、
  91 触发圈 `2.2-3.2`、预警 `0.4s`、伤害 `0.2s`、
  分散半径 `9` 和绕行速度 `22°/s`。
- 尚未启动或操作游戏；绕行、并发协调、二连冲、重冲撞和回退开关均需策划
  实机确认。
- 2026-11-06 23:14 策划实机反馈强化效果不明显。日志 SHA-256
  `B76E53B606B1A3A7F5073A67873D5CD5F679D085D0F48D06845F9AFE380FFE8C`；
  冲撞起始预约 `68=8`、`73=18`、`91=4`、`92=3`、`93=5`。
- 并发峰值仅为 `73=2/2` 三次、`93=2/2` 两次；`68/91/92` 未达到两只并发。
  四只 `68` 主要表现为单只轮流冲撞。
- 日志证明 3B40.2/3B40.3 补丁均实际加载；低体感不是补丁未命中，而是安全
  冷却、低追击速度、原生预警与并发上限共同压低威胁密度。
- 2026-11-07 策划决定把当前实验效果全部并入正式 `3B40.2`。实验文件、总开关
  和独立初始化入口已删除；后续只在正式任务中验收与调参。

## 3B34.1 EnemySwordsman 追击速度 1.5 倍

**已通过（策划实机验收）**

- 2026-11-05 00:05 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `2F956E31148D728D1B6B621DECD52D66AC78390F6DDB58EBE8E1E285F1DF3D47`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件、patcher 分别与各自 Release 构建产物哈希一致。
- 原版 `UnitObject.Update` 的目标速度为 `maxSpeed * SpeedMultiplier`，但
  `move()` 把实际速度限制为 `maxSpeed`；成品确认本任务只临时放大
  `maxSpeed`，未写入 `SpeedMultiplier`。
- 成品程序集确认 `PursuitSpeedMultiplier=1.5f`、`OriginalMaxSpeed` 保存、
  `[3B34.1] Pursuit speed applied/restored` 日志和完整恢复入口。
- 加速只由普通 `FightPlayer` 追击包装取得；独立 `Opportunity` 反击明确
  排除，`WaitAndTaunt` 待命和外圈阵位移动不触发加速。
- 首次进入 `SignPostAttack`、追击协程结束或任何中断路径时恢复原 `maxSpeed`。
- 2026-11-05 00:29 策划明确验收：只在追击移动阶段加速，正常待命和外圈
  保持原速，蓄力与独立范围反击不继承加速。

## 3B34.0 EnemySwordsman 近战轮转决斗

**已通过（策划实机验收；正式地牢/合作保留为发布前回归）**

- 2026-11-04 23:39 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `E319CB10A9F39A6963E2F0D656609872091E2D302574E178BE6FF545D354AD70`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件、patcher 分别与各自 Release 构建产物哈希一致。
- 成品程序集确认未提交蓄力的追击许可上限为 `1`，外圈距离为 `4.5-6.5`，
  进入 `SignPostAttack` 时把当前租约标记为 `Committed` 并立即开放下一次
  轮换；个人再次出手冷却为 `1.2s`，无等待者时后备交接为 `0.35s`。
- 成品程序集确认未蓄力追击超时为 `1.75s`；待命剑士范围反击上限为 `2`，
  反击错峰为 `0.3s`，个人冷却为 `2.5s`，离开攻击距离额外 `0.5` 格后重新
  武装。
- 范围反击使用独立 `Opportunity` 租约，不占用追击许可；准备时清零原生
  `AttackDelay`、`MaxAttackDelay` 和 `RepathTimer`，但仍执行完整原版
  `FightPlayer` 蓄力与伤害流程。
- 每个剑士在首次观察时保存 Prefab 攻击距离并限制在 `2.5-4.5` 格，避免原版
  运行时把 `AttackWithinRange` 改成 `float.MaxValue` 后全图触发。
- 成品程序集确认新增 `OpportunityCommitTimeout=1.1s`。机会攻击在首次进入
  `SignPostAttack` 前超过该时间会输出 `Opportunity commit timed out` 并
  清理；记录 `EnteredWindup` 后不再应用短超时。
- 成品中的 `Committed` 租约继续保留在活动列表，参与超时、无进度和受控清理
  监视，但不再占用追击许可；二段攻击不会重复开放轮换。
- 成品程序集确认 Harmony 入口覆盖 `EnemySwordsman.FightPlayer`、
  `FindPath`、`Update`、`DodgeIE`、`OnHit`、`OnHitEarly`、`OnEnable`、
  `OnDie` 和 `OnDisable`。
- `FightPlayer` Postfix 包装原版 iterator；未获令牌时不启动原版追击。
  `FindPath` Prefix 只改写非当前攻击者的外圈目标。
- 源码没有读取或写入 `DoubleAttack`，本任务没有改变原版多段斩开关。
- 旧构建 2026-11-04 实机测试 1：4 名森林剑士，30 次外圈阵位应用、0 次拒绝、
  24 次攻击请求、16 次授予；日志中的所有活跃值均不超过 `1/1`，多名剑士
  实际按顺序轮换。策划反馈表现暂未发现问题。
- 旧构建 2026-11-04 实机测试 2：2 名森林剑士二连斩，4 次外圈阵位应用、0 次拒绝、
  7 次请求、5 次授予；活跃值均不超过 `1/1`。策划确认二连斩段数和轮转表现
  暂未发现问题。
- 旧构建 2026-11-04 实机测试 3：单只森林剑士没有进入令牌队列，按设计回退原版；
  策划实机反馈暂未发现问题。
- 两份日志均未出现 `EnemySwordsmanRoomCoordinator`、`FightPlayerPatch` 或
  `FormationPathPatch` 异常栈，也没有 `Recovering` 卡死恢复记录。
- 等待攻击权超过 `3s` 的超时在 4 人日志出现 7 次、2 人日志出现 1 次；随后
  均能重新排队并获得攻击权，策划当前未观察到异常站桩。
- 原始日志：`.test-captures/3b34.0-2026-11-04-22-46-player.log`，SHA-256
  `AC007F04FDC967B0D9896173F1BB05B86ABDDEA25B003794E9CB1BA0A8754A91`。
- 原始日志：`.test-captures/3b34.0-2026-11-04-22-48-player.log`，SHA-256
  `CD188831DECF8EAE3E07CD80A5952B9955D1FF9EEE9C8D47AA1D2DFE421D1F91`。
- 2026-11-04 最新实机验证：`Chase timed out` 26 次，阶段为 `1.75-1.99s`；
  独立反击触发 45 次，并发峰值 `2/2`；蓄力轮换 35 次，阵位拒绝 0 次。
- 最新日志未出现 3B34.0 协调器、`FightPlayer` 或阵位补丁异常栈，也未出现
  `Recovering stalled attack start` 或 `Recovering stalled melee action`。
- 异常：45 次独立反击中有 4 次拖到通用 `12s` 攻击租约上限才取消。根因是
  `Opportunity` 租约不参与 `1.75s` 追击超时，启动原版 `FightPlayer` 后仍可能
  长时间追逐玩家。
- 另记录已提交攻击峰值 3 名，以及 26 次 Spine 动画队列警告；后者上一版为
  5 次且当前没有伴随异常，暂列为观察项。
- 日志末出现 `Uploading Crash Report`，上一版同样出现且没有本任务托管异常
  栈，暂不能归因于 3B34.0。
- 3B35 实机中关闭血战后协调日志停止、重新开启后恢复，快速切离门控已补足。
- 受击打断、冻结、死亡、对象池复用、正式地牢窄房间和合作模式保留为发布前
  回归项，不影响策划当前综合验收。
- 2026-11-04 23:43 修复版实机确认：`Opportunity commit timed out` 12 次，
  触发年龄为 `1.15-1.26s`；`Recovering attack lease timeout` 为 0，上版
  持续到 `12s` 的机会攻击已消失。
- 同轮 `Chase timed out` 16 次、`Rotation opened at windup` 20 次、独立反击
  34 次且并发峰值 `2/2`；阵位拒绝、启动停滞和动作停滞恢复均为 0。
- 未发现 3B34.0 协调器、`FightPlayer` 或阵位补丁异常栈。
- 34 次机会攻击中有 12 次以 `Opportunity commit timed out` 结束，占约
  `35%`；策划已在综合验收中接受当前表现。
- 3B35 实机中关闭血战后协调日志停止、重新开启后恢复，补足快速切离门控的
  运行证据。
- 2026-11-05 00:29 策划明确验收 `3B34.0` 及其全部轮转、范围反击和超时修复。
- 修复版原始日志：
  `.test-captures/3b34.0-2026-11-04-23-43-player.log`，SHA-256
  `B0DB524DBEF9DE6283F6F9CA61C5770BE5ECF8FE1085D1D184E94C65034C76F2`。

## 3B35.0 测试菜单切换血战难度

**已通过（策划实机验收）**

- 2026-11-04 23:46 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `4EADBE86BB01A44C6E7EA0709C2C20282BBF155A903EBC50400B93E310AAD3E0`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件、patcher 分别与各自 Release 构建产物哈希一致。
- 成品程序集确认菜单在血战门控前处理 `KeyCode.B`；关闭血战后仍可再次开启。
- 切换目标为血战或原生 `ExtraHard`，并同步临时
  `DataManager.MetaData.Difficulty` 索引和 `DifficultyManager` 当前难度。
- 菜单关闭状态显示“关闭 · 超级困难”，其他测试开关显示“不可用”。
- 2026-11-04 23:51 实机完成 3 轮双向切换：
  - 3 次关闭均记录 `difficulty=ExtraHard, savedIndex=3`。
  - 3 次开启均记录 `difficulty=102, savedIndex=4`。
  - 关闭后菜单继续响应下一次 `B`，未出现无法重新开启。
  - 关闭期间 3B34 协调日志停止，重新开启后恢复。
- 退出测试房后记录 `Force Difficulty - Medium`，恢复进入前难度。
- 未发现 `TestRoomCheatMenu`、`ToggleBloodyBattleDifficulty` 或 `3B35.0`
  相关异常栈。
- 原始日志：
  `.test-captures/3b35.0-2026-11-04-23-51-player.log`，SHA-256
  `F818762C05EDD3312DAB609D0D8D6C477041C13AFC5339F96CE0106C1DD2717D`。
- 已知限制：切换难度不会重算已经生成敌人的血量；手柄等价路径留待发布前
  集中适配。

## 3B33.4 修复测试房敌人寻路

**已通过（策划实机验收）**

- 2026-11-04 20:58 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `55C5E9520056B4FE1EAC4D6930D71DE0BAC91937568BF96FC4D2BD2AB915EF6E`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件与构建产物哈希一致；安装 patcher 与构建产物哈希一致。
- 测试房位于世界坐标约 `(1000,1000)`，不是正式生成的战斗房；静态证据表明其
  自定义地板没有建立与正式 A* 图一致的导航节点，敌人会使用错误最近节点或无
  路径，表现为朝左下角移动和停止追击。
- 新增 `TestRoomDirectPathingPatch`，仅在 `TestRoomController.IsInTestRoom`
  为真时把 `UnitObject.givePath` 的 `forceIgnoreAStar` 改为 `true`，使用原版
  无 A* 直线路径移动。正式地牢仍使用原生 A*。
- 每个敌人首次使用直接寻路时记录一次
  `[3B33.4] Direct test-room pathing enabled for <enemy>`；进入和退出测试房
  会清理记录集合。
- 成品程序集确认 Harmony 目标为 `UnitObject.givePath`，参数签名匹配四参数
  重载，且 `forceIgnoreAStar = true` 位于测试房分支内。
- 尚未启动游戏；敌人是否恢复持续追击、左下角移动是否消失、翻滚后是否能恢复
  移动或射击均未实机验证，不能宣告本任务验收通过。
- 20:07 日志中 `Direct test-room pathing enabled` 共 7 条，覆盖两名 Forest
  Brute、一名无限血量假人和四名弓手，证明测试房回退已真实执行。
- 同轮日志仍有 13 次弓手翻滚，且没有 `Fire token requested`；部分弓手在翻滚
  后停在 `CustomAnimation`。已增加翻滚恢复守卫：翻滚时长加 `0.75s` 后，若
  仍为 `CustomAnimation`、未无敌且私有 `MyState=Idle`，停止残留协程并重新
  寻敌。
- 原始日志：
  `.test-captures/3b33.4-2026-11-04-20-07-player.log`，SHA-256：
  `2F6B51281CDA8D2B36B1E0F4558D62E966954139D1A0724F6B71E1398326738D`。
- 最新恢复守卫尚未实机；测试房通用移动可视为基本恢复，但弓手恢复和射击流程
  仍待确认。
- 20:20 日志仍有 5 次翻滚、0 次恢复日志、0 次射击请求；说明恢复协程本身会
  随弓手 `StopAllCoroutines` 被停止。
- 最新实现改为独立 `EnemyArcherMovementWatchdog` MonoBehaviour。翻滚开始时
  单独标记实例；若之后停在 `CustomAnimation`、私有 `MyState=Idle`，非无敌
  超出 `0.75s` 或无敌超出 `3s` 时，停止残留协程、恢复 Idle 并重新寻敌。
- 20:20 原始日志：
  `.test-captures/3b33.3-2026-11-04-20-20-player.log`，SHA-256：
  `93C576D58A1BE82E1CCC5D224F45485F9E8A33C3F7A963A7DBCB734D84462AEC`。
- 独立监视器版尚未实机；弓手翻滚恢复和射击入口仍不能宣告通过。
- 20:23 日志中四名弓手均应用直接寻路，仍有 4 次翻滚且没有监视器恢复日志。
  新增布防日志并扩展监视器：自动闪避和近战 `Teleport()` 撤退都会单独布防。
- 监视器在非无敌 `CustomAnimation` 卡住 `0.75s`，或撤退后 `1.5s` 仍为
  `Teleporting`、路径关闭、无敌或无动作时恢复 Idle、寻路与寻敌。
- 20:23 原始日志：
  `.test-captures/3b33.3-2026-11-04-20-23-player.log`，SHA-256：
  `45E5CA7BD438B851F68D7CBA1261D0E54EB8D43BCC260F017D1B3F7719CEF603`。
- 扩展监视器尚未实机；测试房寻路已基本确认，弓手翻滚恢复仍未通过。
- 20:30 日志有 6 次 `Retreat recovery watchdog armed`，仍无恢复或射击请求。
  原版 `TeleportRoutine` 在有视线时正常结束不会调用 `DoWaitForTarget()`；
  近战前缀结束后外层 `ChasePlayer` 已不存在，因此弓手停在 Idle。
- 最新版在撤退监视器判定动作正常完成时显式调用 `DoWaitForTarget()`，并输出
  `Restarting targeting after retreat`；卡住路径仍走原恢复逻辑。
- 20:30 原始日志：
  `.test-captures/3b33.4-2026-11-04-20-30-player.log`，SHA-256：
  `35E3786F8CA462636C7E27C22C139039BD486DAC7D07BA281C1753445A99D1A9`。
- 最新显式重启寻敌修正尚未实机，任务仍不能验收。
- 20:34 日志记录 8 次 `Restarting targeting after retreat` 和 2 次
  `Recovering stalled post-dodge Archer`，覆盖四名弓手；`routine is null`
  为 0。撤退和翻滚后的移动恢复已取得实机证据。
- 同轮 `Fire token requested/granted` 仍为 0，预测瞄准和掩护日志也为 0；
  因此只能确认移动恢复，不能确认房间级射击协同。
- 20:34 原始日志：
  `.test-captures/3b33.4-2026-11-04-20-34-player.log`，SHA-256：
  `814EF1C54A5AB6C3A2AE3E39210A8B40527CAFFBB1C7FADE3F9DD68C11C11D56`。
- 20:50 日志仍无射击令牌请求；原生 `EnemyArcher.LastArcherShot` 与
  `GlobalShotDelay` 的全局节流仍在房间令牌之前生效，因此观察结果仍是一只
  弓手射击。
- 最新修正只在血战启用时把弓手实例的 `GlobalShotDelay` 设为 `0`，由房间
  令牌控制最多两名并发；难度关闭时恢复每只弓手的原始值。
- 原始日志：
  `.test-captures/3b33.3-2026-11-04-20-50-player.log`，SHA-256：
  `AA8C7DC045C011B5E80B856BE306F203A6D2EDD76C74F4075D351F6896A98834`。
- 全局延迟替换版尚未实机；仍需确认令牌请求/发放、`active=2/2` 和不同
  `roomLane`。
- 20:55 玩家观察到所有弓手射击，但日志中的令牌请求仍为 0，说明实际箭矢路径
  没有经过令牌包装。
- 最新版在 `EnemyArcher.ShootSingleArrow` 增加强制令牌守卫：没有当前已发放
  令牌时直接阻止箭矢生成，并限频输出 `Blocked Archer arrow without token`。
- `ShootArrowRoutine` 入口新增 `ShootArrowRoutine intercepted` 日志，用于确认
  原始射击协程是否进入 Harmony 包装。
- 20:55 原始日志：
  `.test-captures/3b33.3-2026-11-04-20-55-player.log`，SHA-256：
  `41588EF5EB92D2FCE5D8153034B7EEA5CC2C73294794E705043F4BDB75E9E286`。
- 强制箭矢守卫尚未实机，不能宣告射击并发或火力密度通过。
- 2026-11-04 策划实机确认：33.4 测试中弓手可以正常移动，测试房寻路与弓手
  移动恢复通过验收。

## 3B33.3 弓手房间级协同射击

**已通过（策划实机验收）**

- 2026-11-04 22:00 策划确认 21:54 构建最终表现可接受，`3B33.3` 关闭，
  3B33 系列任务完成。
- 21:56 启动的最终测试中，通用行动恢复实际触发 1 次
  `Recovering stalled Archer AI`，普通受击/射击悬挂恢复分支已执行。
- 同轮记录 22 次闪避、12 次闪避期伤害拦截、22 次冷却期未闪避、67 次攻击
  结果；蓄力白色闪烁已确认是原版预警，不是无敌残留。
- 2026-11-04 21:52 外部玩家强度测试发现部分弓手长时间待机。
  阵位应用 27 次且拒绝 0 次；射击请求 45 次、发放 40 次；闪避布防 10 次、
  主动恢复 0 次。
- 4 号弓手在 `HitLeft` 状态提交普通射击请求后，直到日志结束都没有获得令牌、
  射击、移动或恢复记录，形成明确的静态停滞样本。
- 根因是既有监视器只覆盖闪避与掩护撤退，没有覆盖普通受击后追击协程结束、
  射击请求悬挂在受击状态的情况。
- 21:54 版为所有弓手增加通用行动存活检查：每 `0.25s` 观察真实位置、
  `ShootDelay`、`CloseCombatCooldown`、Archer 私有状态和射击租约。
- 射击租约等待超过 `2.5s` 仍未发放时强制清理并恢复；无租约、动作计时不前进
  且位置不变化超过 `2s` 时也清理残留协程并重新寻敌。
- 冻结、`Cower`、击飞、抓取等硬控状态不触发通用恢复。
- 2026-11-04 21:54 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`，安装 DLL 与构建产物哈希一致。
- 插件 SHA-256：
  `F113EF6D3CC767C7582EEA0BA7FC4E4424CDDD6F3225538E6C6FAF1E5367B413`。
- 原始外测日志：
  `.test-captures/3b33.3-external-2026-11-04-21-52-player.log`，SHA-256：
  `7773F1E34997D5D09FF52A2968671AC8E1D2CB49F147AF0BC834E3837F8E6DB9`。
- 21:54 通用恢复修正尚未实机，不能宣告通过。
- 2026-11-04 21:31 最终实机中，策划确认分散站位、最多两只并发、交叉线、
  掩护和闪避恢复的体感无问题。
- 最终日志记录 `Formation target applied=101`、
  `Formation target rejected=0`、`Dodge recovery watchdog armed=27`、
  `Recovering stalled post-dodge Archer=1`、
  `Restarting targeting after retreat=15`。
- 射击入口 295 次、令牌请求 290 次、发放 287 次；所有发放记录的最大并发为
  `2/2`，没有超过房间上限。
- 掩护射击开始与结束各 5 次；掩护结束均写入 `cooldown=5s`。
- `routine is null=0`。2 次中断后残留的射箭调用被令牌硬守卫拦截，没有形成
  第三支并发箭矢，也没有造成策划可感知的卡死。
- 原始日志：
  `.test-captures/3b33.3-formation-2026-11-04-21-31-player.log`，SHA-256：
  `F0C900B106B6387132BBFE9508232CA234EADF5D903F036C8C5B8BB7B1B4AF3D`。
- 日志中的空引用来自既有 `SkeletonAnimationLODGlobalManager.Update`、
  `Explosion.SpawnExplosion` 与 `Projectile.OnRayEnter2D`，当前栈帧不在
  3BMod 托管代码内。
- 正式地牢、合作模式和手柄输入未纳入本任务最终验收。
- 2026-11-04 21:21 分散站位实机测试：`Formation target applied=26`、
  `Formation target rejected=0`，证明阵位改写实际发生；策划同时观察到部分
  弓手长时间待机，且闪避后仍待机。
- 同轮日志有 `Dodge recovery watchdog armed=13`、恢复日志为 0。旧监视器将
  闪避开始时仍为 `Idle` 的公开状态误判为恢复，导致第一帧便停止跟踪。
- 同轮有 43 次令牌请求和 31 次发放；未发放样本多次处于
  `HitLeft/HitRight`，无蓄力闪避反击请求可能在追击协程已结束后永久等待。
- 最新版按原生 `dodgeDuration` 建立闪避动作窗口；窗口结束后若没有射击、
  近战或撤退动作，`1.5s` 后即停止残留协程并重新寻敌。动作一旦开始，
  最多跟踪 `6s`，持续停滞则强制恢复。
- 无蓄力射击租约现在允许从 `CustomAnimation`、`HitLeft` 或 `HitRight`
  启动；普通蓄力射击仍只允许 Idle/Moving 系列状态。
- 2026-11-04 21:25 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`，安装 DLL 与构建产物哈希一致。
- 插件 SHA-256：
  `04A79BAA5BE9ED6690C49924C3FAED29096642C587C6930112139BBCD7FC2D1D`。
- 原始日志：
  `.test-captures/3b33.3-formation-2026-11-04-21-21-player.log`，SHA-256：
  `647A349323836DA009D917B390E299AB4832A07CFED2EC4FCD6867F3D13EC005`。
- 闪避恢复与 Hit 状态令牌修正尚未实机，不能宣告通过。
- 2026-11-04 21:14 策划确认最多两只同时开火、交叉线和掩护箭的视觉手感
  可接受。
- 2026-11-04 21:17 重新启用多弓手分散站位，并重新构建。插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `3289C676C32FF2D0DDA578CAEA7694BA10C403D83F5EA47FF72388DB2229AB76`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 测试房内跳过不覆盖测试房坐标的 `IsPathPossible` 检查，直接使用 3B33.4 的
  直线寻路；正式地牢继续执行原生 A* 可达性检查。
- 成品程序集确认初始化无条件输出 `Formation spread enabled`，并包含限频
  `Formation target applied` 日志。
- 分散站位已启用但尚未实机；是否形成合理弧位、保持距离、避免抢位/穿墙和
  卡死均待策划测试。
- 2026-11-04 21:14 策划实机确认箭矢恢复正常。日志记录
  `ShootArrowRoutine intercepted=35`、`Fire token requested=31`、
  `Fire token granted=31`、`Blocked Archer arrow without token=0`、
  `Predictive aim locked=34`、`Cover fire started/ended=4/4`。
- 普通射击链路已经实际执行；31 次申请全部发放，未再出现无令牌拦截。
- 同轮令牌并发只出现 `active=1/2` 与 `active=2/2`，没有超过 2。双弓手同时
  持牌时日志同时出现 `lane=-1` 与 `lane=1`。
- 4 次掩护射击均完成开始与结束生命周期，结束日志明确记录 `cooldown=5s`。
  另有 2 次撤退没有找到合格掩护者，按规则记录
  `Archer retreated without cover`。
- 原始日志：
  `.test-captures/3b33.3-2026-11-04-21-14-player.log`，SHA-256：
  `F4FFB170DF019099A5A262AEBF0087ED0D61F381A8C051EB26E2318CFDFF41B4`。
- 令牌上限、申请/发放和掩护生命周期获得实机日志证据；交叉线视觉手感仍需
  策划确认。分散站位当前仍硬编码停用，未满足任务验收项。
- 2026-11-04 21:10 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `F621CD24DFF964C2102F72C396FDDD317118E3E07BA303CDB7C484198135B406`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件与构建产物哈希一致；安装 patcher 与构建产物哈希一致。
- 21:07 日志对应的 Steam 游戏进程于 21:05:41 启动，确认测试发生在 21:04
  构建之后；日志仍有 `ShootArrowRoutine intercepted=13`、
  `Fire token requested=0`、`Fire token granted=0`、
  `Blocked Archer arrow without token=13`。
- 根因：`Harmony.GetOriginalMethod` 要求传入 Harmony 生成的替换方法，旧代码
  传入被补丁原方法后得到 null，射击入口随即静默回退到原版协程，实际箭矢又被
  令牌守卫全部拦截。
- 最新版移除该反射路径，改用 `ShootArrowRoutine` Postfix 包装原生协程返回的
  iterator。Postfix 执行时 iterator 主体尚未运行，因此令牌申请早于
  `CustomAnimation` 状态切换。
- 掩护射击也改为使用预安装 cover 租约；Postfix 优先消费该租约，避免重复申请
  普通令牌。
- 成品程序集确认 Postfix 调用顺序为
  `TakePreparedCoverLease` / `RequestNormalShoot` → `RunShootRoutine`，且成品中
  不再包含 `Harmony.GetOriginalMethod` 调用。
- 原始日志：
  `.test-captures/3b33.3-2026-11-04-21-07-player.log`，SHA-256：
  `24EC9E64257258D48AEB94580D1B02AC9FEE21A3D549066B3BA3F252BB98752B`。
- 21:10 Postfix 修正尚未实机；实际箭矢生成、最多两名并发、交叉车道、掩护、
  掩护冷却和令牌清理均不能宣告通过。
- 2026-11-04 21:04 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `BE13A32C979F110FD5D94B5BBC7ECDE0034E534D1EE5E08A827ABFACC02B92DB`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件与构建产物哈希一致；安装 patcher 与构建产物哈希一致。
- 21:01 日志记录 `ShootArrowRoutine intercepted=18`、
  `Fire token requested=0`、`Fire token granted=0`、
  `Blocked Archer arrow without token=18`。四名弓手均播放正常射击动画，但
  没有箭矢生成。
- 原生反编译确认 `ShootArrowRoutine` 的 iterator 第一帧会设置
  `CURRENT_STATE=CustomAnimation`。旧版把令牌申请放在 iterator 内部，导致申请
  发生时状态已经无法通过普通蓄力射击的令牌条件，请求甚至没有执行。
- 最新版在 Harmony 前缀中同步调用 `RequestNormalShoot`，早于 iterator 改变
  状态；成品程序集确认先调用 `RequestNormalShoot`，再调用
  `RunShootRoutine` 并写入 `__result`。
- 原始日志：
  `.test-captures/3b33.3-2026-11-04-21-01-player.log`，SHA-256：
  `9903DED8C8EBF3B46C31F42B49F1105A04F9CBA7DF9CC3E0ECF3C93A4BA0994B`。
- 21:04 同步申请修正尚未实机；实际箭矢生成、最多两名并发、交叉车道、掩护、
  掩护冷却和令牌清理均不能宣告通过。
- 2026-11-04 19:50 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `5A290F4025B12E7E02BC5FECE8A482B76C847A51554AA8BB25661F75B14CA6C1`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件与构建产物哈希一致；安装 patcher 与构建产物哈希一致。
- `EnemyArcherRoomCoordinator` 以 `2` 为最大并发射击令牌数，普通射击在启动
  原版 `ShootArrowRoutine` 前等待令牌。
- 同时占用两张令牌时，第一张使用中心预测车道，后续令牌自动分配相反方向
  横向车道；预测点调整后仍进行 LOS 检查，遮挡时回退中心预测。
- `CloseCombatAttack` 在房间内有多名弓手且冷却就绪时被替换为原版
  `Teleport()` 撤退。协调器最多每 `4s` 寻找一次目标相同、空闲、距玩家
  `3-8` 格且具备 LOS 的另一名弓手执行掩护射击。
- 掩护射击使用原版射击协程和箭种参数；结束后的 finally/协程停止路径把该
  弓手自身射击冷却设为 `5s`，并更新原生 `LastArcherShot`。
- `FindPath` 在射击外追击路径中把多弓手重定向到玩家周围分散弧位；站位距离
  为 `4.5-6.5` 格。单弓手保持原版站位。
- `InternalStopAllCoroutines` 与 `OnDisable` 均清理当前令牌，避免受击、闪避、
  死亡和对象池复用时残留。
- 成品程序集确认新增四个 Harmony 入口：`CloseCombatAttack`、`FindPath`、
  `OnDisable`、`InternalStopAllCoroutines`。
- 首次实机日志：`[3B33.3]` 共 6 条，其中只有初始化和 5 次
  `Archer retreated without cover`；没有 `Fire token granted` 或
  `Predictive aim locked`。
- 同轮日志有 11 次 `NullReferenceException: routine is null`，异常栈均落在
  `EnemyArcher.ChasePlayer.MoveNext` 的 `StartCoroutine(CloseCombatAttack())`
  调用点。根因是 Harmony 前缀跳过返回 `IEnumerator` 的原版方法时没有写入
  `__result`，导致调用方收到 null。
- 无射击令牌的根因是弓手追击时私有 `MyState` 仍为 `Idle`，但公开状态通常为
  `Moving`；原判定额外要求公开状态为 `Idle`，使令牌请求长期无法发放，也
  排除了大多数掩护候选。
- 修正版允许 Idle、Moving、冬季移动和搬运移动状态申请射击或执行强制掩护，
  继续排除受击、控制、CustomAnimation 等状态。
- 修正版 `CloseCombatAttack` 前缀在返回 `false` 时写入
  `EmptyCoroutine()`；成品 IL 已确认非空结果写回。
- 修正版增加 `[3B33.3] Fire token requested` 诊断日志。
- 2026-11-04 19:22 复测日志确认 `routine is null` 已从 11 次降为 0，被拦截的
  `CloseCombatAttack` 不再产生空协程异常。
- 本轮 `[3B33.3]` 只有初始化和 4 次无掩护撤退，仍无 `Fire token requested`、
  `Fire token granted` 或 `Predictive aim locked`，说明测试没有进入远程射击
  流程。令牌并发、掩护射击、交叉车道和分散站位均未覆盖。
- 原始复测日志：
  `.test-captures/3b33.3-2026-11-04-19-22-player.log`，SHA-256：
  `B38C973A4612DDEB6F84B9364881532699E102733A377C74CB50ECD5816EFB59`。
- 下一轮测试必须先让弓手保持在 8 格内但退出近身范围，等待其实际进入
  `ShootArrowRoutine`，再验证令牌、车道和掩护。
- 19:31 第二次复测仍无射击请求；日志出现 1 次
  `EnemyArcherRoomCoordinator+FormationPathPatch.Prefix` 空引用，堆栈位于
  `TryGetFormationPoint` 遍历房间弓手缓存的 `member.transform`。成员在 0.25s
  刷新间隔内死亡后仍留在缓存，异常终止了对应 `ChasePlayer` 协程，与弓手站住
  不动、受击后才恢复移动的现象一致。
- 修正版在阵位方向求和前跳过死亡或失效成员；Release 重新构建通过，安装 DLL
  与构建产物哈希一致。
- 原始日志：`.test-captures/3b33.3-2026-11-04-19-31-player.log`，SHA-256：
  `AFD5315DA89D9AAF6100F1F8DB14E87C45C74CD391003EE380AD81AFE38D6334`。
- 最新的阵位空引用修正尚未重新实机；令牌并发、掩护射击、交叉车道、分散站位、
  非血战回退和房间清理仍不能宣告通过。
- 重新进入游戏后四名弓手仍全部停止，且实时日志没有新的异常堆栈。该现象与
  阵位候选落在 NavGraph 外、`FindPath` 建立了不可行进目标一致。
- 最新修正对每个分散阵位调用原版 `IsPathPossible`；不可达时回退原生追击
  目标，并限频输出 `[3B33.3] Formation target rejected`。Release 重新构建
  通过，安装 DLL 与构建产物哈希一致。
- 实时无异常日志：
  `.test-captures/3b33.3-2026-11-04-19-36-player.log`，SHA-256：
  `86589C5F1B527D1AA5B2A6283F1030FEBBB9A521051811C89ABA52127D060569`。
- 19:42 日志出现 11 次 `Formation target rejected`，四人阵位全部被判不可达，
  但弓手仍未移动。日志无 `FormationPathPatch` 异常，也无射击请求。
- 为优先恢复移动，当前构建设置 `EnableFormationSpread=false`，`FindPath`
  前缀直接返回，弓手使用完整原生追击路径。初始化时会记录
  `Formation spread temporarily disabled`。
- 该应急版尚未实机；且“多弓手分散站位”验收项明确未满足，不能宣告任务通过。
- 19:42 原始日志：
  `.test-captures/3b33.3-2026-11-04-19-42-player.log`，SHA-256：
  `57356C9663A113F5A948120FD991D670097C1F38260077E8859E5449678C6D35`。
- 19:46 日志确认阵位改写已停用，但弓手翻滚后仍可能留在 `CustomAnimation`。
  原生翻滚结束会启动 `ShootArrowRoutine(3f, 4f, false)`；旧令牌队列要求
  Idle/Moving 状态，因而无法放行该射击，弓手停在原状态。
- 修正版给射击租约增加来源标记：仅无蓄力射击可以从 `CustomAnimation`
  启动，普通蓄力射击仍要求 Idle/Moving。
- 最新日志：
  `.test-captures/3b33.3-2026-11-04-19-46-player.log`，SHA-256：
  `1F427E5FEA76EE9A6FA503D59C17B869B3B2D62437D541C62C6AF3CAC4AB10B0`。
- 测试房仍有基础寻路污染风险：测试中怪物会朝左下角移动，说明寻路图与测试房
  世界坐标/自定义地板未可靠对齐。该问题独立于 3B33.3，但会让追击、距离与
  掩护实机结果失真，需另立测试房基础设施任务。
- 最新翻滚状态修正尚未实机，任务仍不能验收。

## 3B33.2 控制台方向键切换指令历史

**已关闭（策划决定暂缓；未完成实机验收）**

- 2026-11-04 22:00 策划决定暂不继续本任务，认为影响较小。
- 现有实现和构建证据保留，但文本全选修正没有经过最终实机验收；不得记为通过。

- 2026-11-04 00:35 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `B874FFD873D56ACD929298C8CB656F9567051D5317BE300692248AB24FEC7924`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件与构建产物哈希一致；安装 patcher 与构建产物哈希一致。
- `TestRoomSpawnConsole` 新增独立 `commandHistory`，保存本次测试房会话内所有
  非空输入；控制台关闭重开时只重置游标，不清理历史。
- 上方向键从最新一条开始向更早指令浏览，到最早一条后保持不动。
- 下方向键从未开始浏览或位于最新一条时切换到第一条，其他位置切换到下一条。
- 方向键 KeyDown 事件在当前输入框处理前调用 `Event.Use()`，随后把选中历史
  写入 `input`，因此会覆盖框内当前任意文本。
- 没有历史时方向键不改变输入；只有一条历史时上下键保持在该条。
- 首次实机已确认方向键切换与循环可用，但切换后输入框会全选文本。
- 修正版在 `GUILayout.TextField` 绘制后取得当前 IMGUI `TextEditor` 状态，
  写入当前输入文本，再调用 `MoveTextEnd()` 和 `SelectNone()`。
- 修正版成品程序集已确认包含上述两个 `TextEditor` 调用；修正版尚未实机
  复测，不能宣告本任务最终验收通过。

## 3B33.1 spawn 指令可选生成数量

**已通过（策划实机验收）**

- 2026-11-04 00:24 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `198FF5DE20B2F4287B6FBD80B3AB71DC800FD560B70066DE934F01B1F6285A3B`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件与构建产物哈希一致；安装 patcher 与构建产物哈希一致。
- 控制台用法更新为 `spawn <excel-index> [count]`。
- 解析器接受 `spawn x` 与 `spawn x y`：省略 `y` 时数量默认为 `1`；显式数量
  必须为正整数，`0`、负数和非整数进入错误反馈。
- 参数少于 2 个或多于 3 个时显示正确用法；命令名仍必须为 `spawn`。
- `TestRoomController` 对同一序号只加载一次 Prefab，再按数量循环实例化。
  成功实例使用命令发出位置，名称在批量模式下追加 `当前/总数`，最终反馈使用
  实际 `spawnedCount`。
- 批量循环在成员之间让出一帧，避免所有实例集中在一帧创建。
- 2026-11-04 策划反馈测试完毕并验收，确认默认数量、显式数量及正整数校验
  符合要求。

## 3B33.0 移除 spawn 指令前导斜线

**已通过（策划实机验收）**

- 2026-11-04 00:21 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `63EA9EA270850292C273DC5A5EA1BF09048647555D8EB1022CEC19B8DADEAA0E`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件与构建产物哈希一致；安装 patcher 与构建产物哈希一致。
- `TestRoomSpawnConsole` 只以 `spawn` 作为命令名；初始提示、清空输入提示、
  标题帮助和未知命令反馈均已移除前导斜线。
- 旧 `/spawn` 不再满足命令名比较，会进入未知命令分支；没有保留隐藏兼容路径。
- 2026-11-04 策划反馈测试完毕并验收，确认移除前导斜线后的指令行为符合
  要求。

## 3B32 系列阶段收尾

**已关闭（2026-11-04，策划决定）**

- `3B32.0`：静态可行性评估已通过，只交付分析；实现暂缓。
- `3B32.1`：逐只 AI 静态评估已通过，只交付分析；实现暂缓。
- `3B32.2`：阶段关闭。递归崩溃修复有实机证据；最终预判手感、持续直线、
  停步/换向和特殊箭种稳定性未完成验收，不能记为实机通过。
- `3B32.3`：撤回关闭。`CombatRoom` 方案已完整撤回，测试房继续使用 Boss 房。
- `3B32.4`：策划实机验收通过并关闭。
- `3B32.5`：策划实机验收通过并关闭；原版 `Cower` 击飞/眩晕表现已确认。
- 3B32 系列现阶段不再继续；重新启动时必须另立任务。

## 3B32.5 EnemyArcher 独立闪避冷却

### 2026-11-04 22:00 蓄力白色闪烁与无敌诊断

**非 BUG（原版预警表现；当前日志未发现延长无敌）**

- 原生 `EnemyArcher.ShootArrowRoutine` 在 `hasCharge=true` 的约 `1s` 蓄力期间，
  每帧调用 `SimpleSpineFlash.FlashWhite(Progress / 1f)`；近战
  `CloseCombatAttack` 也在 `SignPostCloseCombatDelay` 蓄力期间调用
  `SimpleSpineFlash.FlashWhite(Progress / SignPostCloseCombatDelay)`。
- 闪避本身复用原版 `DodgeOnHitIE`，其无敌、白色闪烁和后撤持续原生
  `dodgeDuration`；闪避结束后启动反击射击，并立即由
  `CleanupDodgeCoroutine` 将 `health.invincible` 设为 false。
- 因此，闪避后的射击蓄力与近战蓄力会出现白色渐亮，但这是攻击预警视觉，
  不是持续无敌。
- 21:56 启动的 21:54 构建实测日志记录 22 次闪避、12 次闪避期伤害拦截和
  22 次冷却期未闪避样本。
- 12 次 `Blocked damage during Archer dodge` 均发生在闪避开始后的约 `1s`
  窗口内（对应冷却剩余约 `4.02–5.00s`）；之后在蓄力/射击状态受到伤害时
  HP 正常减少。例如冷却剩余约 `3.44s` 时，3 号弓手仍正常受到 3 点伤害。
- `health.invincible` 的通用恢复日志记录为 `invincible=False`；没有发现无敌
  标志残留到后续射击或近战阶段。
- 原始日志：
  `.test-captures/3b33.3-invincible-2026-11-04-22-00-player.log`，SHA-256：
  `DF18B4AF12E454FC3D4F518685B80E4C485B51FCFBCA0F3A5828A61902A24D33`。

**已通过（策划实机验收）**

- 2026-11-04 00:08 Release 构建通过；插件和 patcher 均
  `0 warnings & 0 errors`。
- 安装插件与构建产物 SHA-256 一致：
  `6D40F9F74BFF561C674F8F76A7431F6AFD15A2DCC6DE0A2131E4077B12B9809C`。
- 成品程序集确认新增 `EnemyArcherCooldownDodge`：
  - 每实例保存独立 `NextDodgeTime`，`OnEnable` 时恢复为就绪。
  - `OnHitEarly` 仅在血战、存活、冷却就绪且为玩家普通攻击时强制闪避。
  - 成功启动原版闪避后设置 `NextDodgeTime = Time.time + 5f`。
  - 冷却期间普通攻击返回原版流程，不触发强制闪避。
  - 触发前调用原版 `InternalStopAllCoroutines`。
  - 随后通过反射启动原版 `DodgeOnHitIE` 并记录协程。
  - 原 `dodgeGhost` 为空时在 Spine 节点补挂 `SkeletonGhost`。
  - `DoingHeavyAttack`、`ThrownAxe` 和 `ThrownDagger` 被明确排除，避免以
    `Melee`/`Projectile` 类型结算的重击触发或刷新冷却。
  - 反射启动路径已捕获异常并回退原版受击，失败时不开始冷却。
- 2026-11-03 实机反馈首次闪避出现紫色残影。静态核对确认动态
  `SkeletonGhost` 依赖的示例 Shader 路径不可靠；游戏现有残影材质实际使用
  `Skeleton_ASE_v1_SoftAlphaTest_Ghost.shader`，运行时 Shader 名为
  `Skeleton_ASE_v1_SoftAlphaTest`，并包含残影所需的 `_Color` 属性。
- 修复改为启动时显式 Addressables 预加载游戏 Ghost Shader，弓手启用时再次
  确保请求；Shader 未成功加载或不受支持时关闭残影组件，不再生成紫色材质。
  修正版尚未实机复测。
- 第二次实机反馈残影变为黑色且持续时间过长。根因仍是动态组件使用默认
  颜色/叠加/淡出参数，而不是玩家已经验证过的残影观感。
- 现在优先复制玩家 `SkeletonGhost` 的 Shader、颜色、叠加、纹理淡出和排序
  参数；残影发射窗口缩短至 `0.22s`，`fadeSpeed` 提高到 `20`。原版后撤、
  无敌和反击持续时间不变。策划已确认最终闪避特效观感可接受。
- 原版 `Health.DealDamage` 在 `OnHitEarly` 后会再次检查 `invincible`；
  `DodgeOnHitIE` 启动时同步设置无敌，因此本次承伤会直接返回 false。
- 独立 `5s` 冷却的计时、两只弓手互不影响、冷却期间可正常命中以及冷却后
  再次闪避均尚无实机证据，不能宣告本任务验收通过。
- 2026-11-03 23:47 实机日志记录 14 次 3、5、29 号弓手的闪避成功；闪避
  调用期间没有对应的 `DodgeOnHitIE` 托管异常，但旧日志没有记录弓手
  `DealDamage` 结果或生命值，无法定位漏伤害的具体调用。
- 已增加仅作用于 `EnemyArcher` 的 `Health.DealDamage` 前缀守卫：从闪避
  成功开始，按实际 `dodgeDuration / Spine.timeScale` 阻止目标承伤，同时
  显式保持 `invincible=true`，避免原版其他协程提前清理无敌时漏伤。
- 新日志 `[3B32.5] Blocked damage during Archer dodge` 会记录攻击者、伤害
  类型、伤害值和当前生命值，供下一轮复测确认。
- 同一日志出现 9 次 `Explosion.SpawnExplosion` 空引用，调用来自
  `Projectile.OnRayEnter2D -> Projectile.FixedUpdate`；目前没有证据表明它
  造成弓手掉血，但需要与闪避问题分开观察。
- 2026-11-03 23:54 修复版日志记录 18 次闪避、3 次
  `Blocked damage during Archer dodge`；拦截覆盖 3 号和 29 号，说明新增
  闪避期守卫已实际生效。日志中 `Explosion.SpawnExplosion` 降为 2 次。
- 29 号 `Enemy Crossbow Wolf` 预置体确认带 `Cower`：`CanCower=1`、
  `HitsNeededToEndStagger=1`。倒地时 `AIScriptToDisable.enabled=false`，
  会禁用 `EnemyArcher`，因此不会触发无敌闪避；被连续命中会累计
  `CurrentStaggerHits` 并提前结束倒地。
- 静态资源核对确认 3 号 `Enemy Forest Archer`、5 号
  `Enemy Forest Archer Triple Shot`、24 号 `Enemy Archer Mutated` 也均带
  `Cower` 且 `HitsNeededToEndStagger=1`。15、21、23 号尚未完成同类组件
  对照，但统一规则应通过 `EnemyArcher` 层判断受控状态。
- 设计建议：全部 7 只弓手在倒地、眩晕、击退等无法行动状态下均不触发
  自动闪避，也不消耗或刷新 `5s` 冷却；恢复行动后按原冷却状态继续。
- 策划已确认采用上述统一规则。实现增加了 `EnemyArcher` 层受控判断：
  `enabled=false`、`Health.IsIced`、`Cower.Staggered`、
  `CoweringActivated`、`HitThrown`、`KnockBack`、`Grabbed` 或
  `KnockedOut` 时跳过自动闪避，并在状态切换时输出
  `[3B32.5] Archer auto-dodge suppressed` 日志。
- 普通 `HitLeft`、`HitRight`、`HitRecover` 不加入抑制列表；受控期间不写
  `NextDodgeTime`，因此不会消耗或刷新冷却。
- 2026-11-04 00:06 实机反馈出现“异常击飞并眩晕，而不是闪避”。该轮日志有
  16 次闪避、1 次闪避期伤害拦截、0 次
  `Archer auto-dodge suppressed`，说明样本没有进入新增的显式受控抑制分支，
  现有证据不足以把异常归因于硬控判断。
- 为下一轮定位新增两条窄范围日志：
  - `Archer dodge skipped by cooldown`：记录冷却剩余、AI enabled 和状态机。
  - `Archer hit result`：记录伤害是否落地、HP 前后、攻击类型、AI 状态、
    状态机和冷却剩余。
- 00:10 诊断日志记录 4 次闪避、4 次冷却跳过、8 次攻击结果、0 次硬控抑制，
  完整复现序列为：
  - 第一击触发闪避并进入 `5s` 冷却，箭矢无敌期间后续命中结果 false。
  - 冷却期间进入原版 `Cower` 后，弓手以 `enabled=False`、
    `state=CustomAnimation` 承受伤害；此时 `OnHitEarly` 未订阅，所以不会闪避。
  - 一次命中结束 `Cower` 时，日志后置状态显示 `enabled=True`、`HitLeft`，
    但该次命中开始时仍处于禁用状态，因此这次收尾命中也不能闪避。
  - 下一次普通攻击在冷却就绪后重新触发闪避。
- 因此本次样本的击飞/眩晕是 `Cower` 原有倒地表现，不是闪避逻辑漏判或伤害
  守卫失效。`5s` 冷却、伤害拦截和起身后恢复闪避均按设计工作。
- 若策划认为击飞距离或眩晕表现过强，应单独调整 `Cower` 表现；不应取消
  硬控期间禁止闪避的规则。
- 2026-11-04 00:13 策划确认原版 `Cower` 击飞与眩晕表现可接受，`3B32.5`
  验收通过并关闭。

## 3B32.2–3B32.4 首次实机崩溃诊断

**部分通过（日志与崩溃转储分析；问题未修复）**

- 2026-11-03 21:41 游戏发生原生崩溃；Windows WER 记录异常码
  `0xc0000005`，故障模块 `ntdll.dll+0x4a612`，崩溃转储文件约 59.5 MB。
- 转储异常线程为访问冲突，调用栈落在 Windows/Mono/Unity 原生层；日志没有
  `BloodyBattleBalance` 托管栈帧，不能仅凭日志精确归因到某一 C# 方法。
- 本次测试房加载 `CombatRoom.prefab` 后，日志记录：
  `bounds size=(0.00, 0.00, 0.00)`、`colliders=1`、
  `generated 0 test-room floor tiles`。装备行和假人也落在失效的零尺寸边界
  附近，说明普通房模板没有被正确初始化成可玩关卡。
- 日志末尾最后一行是原生 `EnemyArcher.CloseCombatAttack()`，其后没有托管
  异常栈；这是崩溃前最后一条可读业务日志，不能单独作为根因。
- 日志中 `[3B32.2] Predictive aim locked` 与 `[3B32.4] Spawned #...` 均为
  0 条，因此本轮不能声称预判射击或生成命令已经成功运行。
- 116 条 `SkeletonAnimationLODGlobalManager.Update()` 空引用发生在启动阶段，
  是既有问题；本次日志没有 3BMod 命名空间栈帧，但不能排除其与原生崩溃的
  间接关系。
- 结论：`3B32.3` 的普通房替换已实机失败；必须先修复房间边界和流程，再复测
  `3B32.4` 与 `3B32.2`。
- 2026-11-03 21:53 已撤回 `3B32.3` 房型切换，测试房恢复
  `Assets/_Rooms/Boss Room Dungeon 1_1.prefab`；撤回版已重新构建安装。
- 2026-11-03 22:06 回退 Boss 房后再次崩溃，WER 仍为
  `ntdll.dll+0x4a612`、`0xc0000005`；新转储约 60.2 MB。
- 第二次日志确认 Boss 房边界有效：
  `center=(999.85, 983.68)`、`size=(24.26, 47.74)`、`colliders=5`，
  并生成 288 块地板。零边界不是本次复发的唯一原因。
- 第二次崩溃末行仍为 `EnemyArcher.CloseCombatAttack()`；
  `[3B32.2] Predictive aim locked` 和 `[3B32.4] Spawned #...` 仍均为 0。
- 两次崩溃的故障模块、异常码和偏移完全相同，属于可复现路径；但日志仍无
  3BMod 托管栈帧。下一步优先禁用弓手预判三个补丁做 A/B，若仍复现再隔离
  生成控制台。
- 策划补充复现：`/spawn 3` 成功生成森林弓手；弓手近战攻击结束后游戏卡死
  并进入原生崩溃。由此确认序号映射、Addressables 加载和 Prefab 实例化
  已实际执行，问题位于生成后的 AI 生命周期，优先怀疑近战结束后的
  `WaitForTarget`/`ChasePlayer`/`ShootArrowRoutine` 转换。
- 对照：`/spawn 6` 生成森林蛮兵后 AI 正常，仅 Spine 皮肤
  `Brute_Forest` 缺失；`/spawn 3` 与 `/spawn 5` 两个 EnemyArcher 均在近战
  后复现同一崩溃，进一步将范围锁定到 EnemyArcher 射击路径。
- 已定位根因：`ShootArrowRoutinePatch.Prefix` 调用已补丁方法的
  `MethodInfo.Invoke`，会重新进入 Prefix，形成无限递归并最终导致原生
  卡死/崩溃。现在改为 `Harmony.GetOriginalMethod(...)` 调用未补丁原方法。
- 修复版 Release 构建通过；安装插件与构建产物 SHA-256 一致：
  `EA6B825DC290782F20F97A9CC6B6AC400426DD5D6BE7DA3C86F7F3792A63389C`。
- 修复版尚未实机复测；不能用静态修复代替 `/spawn 3`、`/spawn 5` 的实机验收。
- 2026-11-03 22:34 策划反馈修复版 `/spawn 3`、`/spawn 5` 已不再崩溃，但预判
  有时命中、有时擦肩。复核当前公式发现：锁定点按锁定时刻求解，没有加入
  出箭前 `0.18s` 内玩家继续移动的距离；匀速直线也可能稳定落后。
- 当前计算从弓手根节点出发，而实际 `ShootSingleArrow` 从朝向前方 `0.5` 格
  生成投射物；目标位置也未优先采用碰撞体中心。两项会引入次要偏移。
- 2026-11-03 22:36 已修正：
  - 锁定结果包含出箭前剩余锁定时间的玩家位移。
  - 目标点优先使用 `Health.CircleCollider2D.bounds.center`。
  - 求解迭代使用投射物前方 `0.5` 格的实际生成点。
  - 同时向 Unity `Player.log` 输出锁定样本，便于实机核对。
- 修正版 Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装
  插件与构建产物 SHA-256 一致：
  `8E5F86851225B688830F0A9FCF2782AB2FAFE6CC310183B456F7FDEDC3FB191C`。
- 修正版尚未实机复测，不能宣告命中稳定性通过。

## 3B32.4 测试房怪物生成控制台

**已通过（策划实机验收）**

- `EnemySpawnCatalog` 与 `3B30_全小怪图鉴.xlsx` 逐行比较通过：
  111 个连续序号、111 个唯一 Addressable Key、0 个名称或 Key 不一致。
- `/spawn <序号>` 以 Addressable Key 加载对应 Prefab，并直接实例化到
  命令发出时的玩家世界位置；没有注入无限血量、固定 AI 或测试假人数据。
- `TestRoomSpawnConsole` 支持回车打开、Esc 关闭、暂停/恢复和最近命令反馈。
- 加载成功、非法命令、越界序号和资源失败均有控制台反馈；成功后记录
  `[3B32.4] Spawned #...` 日志。
- 同一序号的 Addressable 句柄按会话缓存；退出测试房时销毁生成根节点并
  释放全部句柄。
- 2026-11-04 00:08 Release 构建通过；插件和 patcher 均
  `0 warnings / 0 errors`。
- 安装插件与构建产物 SHA-256 一致：
  `6D40F9F74BFF561C674F8F76A7431F6AFD15A2DCC6DE0A2131E4077B12B9809C`。
- 2026-11-03 22:53 策划确认任务验收完成并关闭。
- 已覆盖 `/spawn 3`、`/spawn 5`、`/spawn 6` 的实际生成；111 个序号的
  全量资源兼容仍作为后续回归项。

## 3B32.3 测试房普通战斗房类型

**已撤回关闭（方案不继续）**

- 测试房 Addressables 地址已由
  `Assets/_Rooms/Boss Room Dungeon 1_1.prefab` 改为
  `Assets/_Rooms/CombatRoom.prefab`。
- `CombatRoom` 是带 `GenerateRoom` 的普通战斗房 Prefab；测试房继续复用它
  原生房间几何，并自行构建地板、武器、假人和退出流程。
- 2026-11-03 21:52 Release 构建通过；安装插件哈希与构建产物一致。
- 未启动或操作游戏；普通房实际布局、玩家出生、地板覆盖、碰撞、HUD 和
  原有设施均未实机验证。

## 3B32.2 EnemyArcher 共享预判瞄准

**部分通过（阶段关闭；最终实机稳定性未验收）**

- 2026-11-04 00:08 Release 构建通过；插件和 patcher 均
  `0 warnings / 0 errors`。
- 安装插件与构建产物 SHA-256 一致：
  `6D40F9F74BFF561C674F8F76A7431F6AFD15A2DCC6DE0A2131E4077B12B9809C`。
- patcher SHA-256 保持
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品程序集确认新增 `EnemyArcherPredictiveAim`，并包含
  `AimAtTarget`、`ShootSingleArrow`、`ShootArrowRoutine` 三个 Harmony
  入口；后两者分别负责实际出箭角度和蓄力逐帧跟踪。
- 拦截计算读取玩家
  `PlayerFarming.playerController.unitObject.vx/vy`，箭速读取实际
  `Projectile.Speed × SpeedMultiplier`，预测时间上限为 `1s`。
- 编译产物包含 `0.18s` 锁定窗口、二次方程拦截求解、LOS 回退、玩家状态
  白名单、每波最新角度修正和限频锁定样本日志。
- 7 只 Archers 仍在血战统一门控下；非血战时三个补丁直接返回原版行为。
- 策划已确认 `/spawn 3`、`/spawn 5` 不再触发递归崩溃；修正版的持续直线
  命中、停步/换向落空、协程包装和预警观感仍待复测，不能宣告验收通过。

## 3B32.2 EnemyArcher 预判瞄准静态调查

**已通过（静态代码与资源分析；非实机）**

- `EnemyArcher.AimAtTarget()` 当前直接把瞄准角设为目标当前位置；
  `ShootSingleArrow()` 使用 `state.LookAngle` 生成直线投射物。
- 射击前有约 `1s` 蓄力，三连射每波重新瞄准；当前蓄力循环内没有逐帧更新
  瞄准角，因此仅替换 `AimAtTarget()` 会让箭头预判但预警线仍显示旧方向。
- `PlayerFarming.playerController.unitObject.vx/vy` 是公开可读的当前玩家速度，
  可用于拦截计算，且不依赖具体输入设备。
- 7 个 Archers 使用四种投射物：
  - `Arrow_Hitback`：序号 3、5、15、21，初始有效速度 `12×1=12`。
  - `Arrow Bell`：序号 23，初始有效速度 `25×1=25`。
  - `Arrow Burning Flame Archer Mutated`：序号 24，初始有效速度
    `12×0.5=6`，另有 `0.1` 减速和 `3s` 寿命。
  - `Arrow Wolf`：序号 29，初始有效速度 `12×1=12`。
- 当前 `Projectile.FixedUpdate()` 以
  `Speed × SpeedMultiplier` 移动；Burning Flame 的 `0.5` 倍率不能被忽略。
- 速度拦截可解二次方程 `|d+Vt|=vt`。无根、目标静止或投射物加速/追踪时
  应回退当前位置瞄准。
- 完整方案建议在蓄力期间显示预测线，出箭前 `0.15-0.20s` 锁定；箭不追踪，
  玩家停步、反向或换向可以骗过。
- 静态调查阶段未修改代码；后续实现与构建证据见上方 3B32.2 小节。

## 3B32.1 逐只敌人数值调整与独有 AI 静态可行性

**已通过（静态代码与资源分析；非实机）**

- 3B30 的 111 个普通小怪对应 111 个唯一 Prefab、111 个唯一 Addressable
  Key 和 61 个行为类；其中 41 个类为单例，20 个类服务其余 70 个变体。
- 当前 `UnitObject.EnemyType` 只有 67 个不同值。`0`、`1` 和 `6` 分别被
  至少 9、8 和 9 个变体使用，也存在不同行为类复用同值的情况，不能作为
  逐只 Profile 的唯一主键。
- 111 个 Prefab 的主行为组件平均约 65 个序列化字段，最少 34、最多 119；
  速度和攻击距离各只有 17 个不同值，关键节奏有 42 种。大量差异可由数据
  表达，但固定计时和动画流程仍需逐类接入。
- 攻击描述有 73 种不同文本，61 个变体包含至少一种重复描述。现有图鉴适合
  作为设计起点，但不足以自动推导 111 套独有 AI。
- 大范围反射调参存在初始化时机风险：部分参数在 `Awake/OnEnable/Start`
  读取，部分核心节奏以方法内常数或协程固定。
- 推荐 111 份可追溯 Profile 复用最多 61 个行为原型和共享能力组件；仅为
  确有新动作需求的敌人增加机制插件，而非创建 111 份重复 AI 脚本。
- 逐只正式实现难度高；111 只同批完成极高。应先做共享行为家族、单例复杂
  敌人、召唤/分段敌人三个垂直切片。
- 本轮未修改代码、未构建、未启动或操作游戏，不能视为实机可行性通过。

## 3B32.0 四类小怪 AI 静态可行性

**已通过（静态代码与资源分析；非实机）**

- 当前安装程序集 `Assembly-CSharp.dll` 中，`EnemyAI` 的 `Start` 与 `Update`
  均为空；实际行为分散在具体敌人类，不能作为统一 AI 基类复用。
- Mono.Cecil 统计得到 159 个 `UnitObject` 继承类型、114 个直接子类；
  93 个直接子类含 `IEnumerator` 方法，共约 829 个协程。
- 3B30 图鉴的 111 个普通小怪变体对应 61 个行为类；移动类型为地面 76、
  飞行 17、地下/钻地 11、固定炮台 7。
- 114 个直接子类中只有 7 个声明额外接口，未发现统一的 AI、攻击执行或
  动态角色接口；剑士、固定炮塔、宠物守卫分别有 17/4/17 个私有方法和
  11/2/7 个协程。
- 图鉴攻击描述中至少 10 个变体同时有近战与远程，5 个同时有近战与支援，
  4 个同时有远程与支援；现有的互斥四分类存在明显交叉。
- 动态条件可实现：`Health.OnDamaged` 可观察血量阶段；附近数量可基于当前
  房间、空间半径和存活普通敌人构建缓存；Boss 在场需处理
  `UnitObject.IsBoss` 与小 Boss 标记不完全统一的问题。
- 风险集中在运行中替换行为：禁用组件不停止协程，堆叠角色会残留攻击、
  弹幕、陷阱和无敌状态；启用组件也不会重新执行一次性的 `Start/Awake`。
- 推荐将四类作为战术 Doctrine，保留原生承伤、死亡、掉落、攻击表现，
  通过房间 Director 与有限行为适配器实现；先验证 2 至 3 个代表原型。
- 本轮未修改代码、未构建、未启动或操作游戏，不能视为实机可行性通过。

## 3B31.4 血战敌人基础血量倍率

**部分通过（Release 构建和静态检查；待实机）**

- 2026-11-03 00:40 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 安装 DLL 与构建产物 SHA-256 一致：
  `D99F73A05342E3AEEB33645E9F401B065C49C5157E47639FF105FEFE17B23263`。
- Bloody Battle 从 Extra Hard 数据创建独立运行时副本：
  - 单人 `EnemyHealthMultiplier=2.00`。
  - 合作 `EnemyHealthMultiplier=5.00`。
- 副本按源数据实例 ID 缓存，并设置 `HideFlags.DontSave`。
- 成品程序集确认独立副本和 `2f/5f` 常数存在；Extra Hard 原数据未被写回。
- 未启动或操作游戏；尚无实际血条或日志定量读数。

## 3B31.3 Bloody Battle 第五难度与功能门控

**部分通过（策划初步实机通过；待完整回归）**

- 2026-11-03 00:26 第二次修复版 Release 构建通过；插件和 patcher 均
  `0 warnings / 0 errors`。
- 安装插件与构建产物 SHA-256 一致：
  `6B86889C34516EDB5D3418981B700B8B9DBACCBC39C8873DE69847158153BC5F`。
- 自定义难度值 `(Difficulty)102` 追加到原生数组末尾，保存索引为 `4`；
  原有 `0-3` 索引不变。
- 成品程序集确认 `AllAvailableDifficulties` 追加第五项、
  `GetDifficultyLocalisation` 追加运行时词条、`LoadCurrentDifficulty`
  在血战时回落 Extra Hard 数据。
- 英文词条为 `Bloody Battle`，所有中文语言代码 `zh*` 的词条为“血战”。
- `UIDifficultySelectorOverlayController.OnShowStarted` 克隆 Extra Hard
  按钮作为第五项，并设置原生 `MMButton` 确认、点击和显式上下导航。
- `SaveInfoCard` 对保存索引 `4` 复用 Extra Hard 图标。
- 七武器所有 Harmony 行为入口均接入了 `BloodyBattleDifficulty.IsEnabled`
  或其受门控的辅助方法；三个 IL 转译入口在非血战时返回原生行为。
- 切换离开血战会恢复枪械装填时长并清除剑、枪、锁链、拳套、锤和流血残留。
- `ForceDifficulty` 静态路径不执行场景切换或 Addressables 重载；首次可能
  原生加载难度资源一次，后续只选择已加载数据。没有发现必然造成长时间加载
  的代码路径。
- 已生成敌人的 `Health` 不会因难度切换重新初始化；中途切换不会即时修改
  当前敌人血量。
- 未启动或操作游戏；菜单布局、双语显示、键鼠/手柄导航、存档图标、实际切换
  流畅度和清理观感均尚待策划实机验收。
- 首版实机日志已证明两个发布阻断错误：
  - `GetDifficultyLocalisation` 存在两个重载，旧补丁未指定参数签名，
    `PatchAll` 抛出 `AmbiguousMatchException` 并中止。
  - `currentDifficultyData` 是静态字段，旧代码错误使用实例
    `FieldRefAccess`，导致 `BloodyBattleDifficulty` 类型初始化失败。
- 类型初始化失败后的 `TypeInitializationException` 在
  `PlayerController.Update`、`PlayerWeapon.Update`、测试房临时存档创建和
  设置界面中持续重复，覆盖了测试房无法进入与旧存档设置卡死两项现象。
- 修复版改为明确的无参 `TargetMethod()`，静态字段改用
  `FieldInfo.SetValue(null, data)`，并在 Harmony 安装失败时解除本次补丁、
  清空实例和重置初始化状态。
- 修复版构建成功，但尚未重新启动游戏取得无异常日志；不能宣告实机通过。
- 第二次实机日志确认初始化补丁已成功安装，31 个目标方法均已应用；测试房
  可正常进入并运行七武器流程。
- 设置界面仍显示 `UI/Settings/Game/Difficulty/102` 并产生 4 次
  `IndexOutOfRangeException`。原因是 `GetDifficultyLocalisation` 原生结果
  已按第五难度返回 5 项，旧 Postfix 又追加词条形成 6 项。
- 修复版改为替换索引 4 的词条，并在数组长度异常时重建恰好 5 项；第二次
  Release 构建为 0 warnings、0 errors，安装哈希与构建产物一致。
- 同次日志仍有 138 条既有 `SkeletonAnimationLODGlobalManager.Update()`
  空引用，以及 10 个旧存档元数据备份 `meta_0.29x.mp` 越界读取失败。
  当前没有堆栈指向 3BMod，本次未处理，保留为后续观察项。
- 2026-11-03 00:33 策划复测当前安装版后反馈暂未发现问题。
- 最新日志确认 31 个 Harmony 目标方法全部安装，测试房可进入并完成七武器
  与调试设施流程；设置中多次切换全部五档均正常。
- 最新日志中补丁目标歧义、静态字段访问、类型初始化、难度数组越界、缺失
  方法/字段和 Harmony 异常计数均为 0。
- 最新日志所有异常堆栈均无 `BloodyBattleBalance` 帧；剩余 60 条
  `NullReferenceException` 全部来自既有
  `SkeletonAnimationLODGlobalManager.Update()`。
- 本轮仅作为策划初步实机通过；新游戏按钮布局、存档图标、七武器逐项开关、
  长战斗切换残留和手柄物理设备仍需完整回归。

## 3B31.1 四种难度对敌人血量的影响

**已通过（静态代码与资源分析；非实机）**

- 原生四档主难度为 `Easy=0`、`Medium=50`、`Hard=100`、
  `ExtraHard=101`。
- 单人模式的 `DifficultyData.EnemyHealthMultiplier` 为：

| 主难度 | 敌人血量倍率 |
| --- | ---: |
| Easy | `0.50` |
| Medium | `1.00` |
| Hard | `1.25` |
| Extra Hard | `1.50` |

- 合作模式使用各主难度的 `*_COOP` 资产：

| 主难度 | 敌人血量倍率 |
| --- | ---: |
| Easy | `1.00` |
| Medium | `2.00` |
| Hard | `2.50` |
| Extra Hard | `3.00` |

- 全部 12 个单人 `DifficultyData`（每档分别配 Easy/Medium/Hard 副难度）
  具有同一主难度的相同敌人血量倍率；自适应副难度不改变敌人血量。
- 合作模式启用时，`GetDifficultyData` 优先返回同主难度的 `IsCOOP` 资产，
  因此使用合作表。
- `Health.Awake -> Health.InitHP` 对非玩家单位执行：
  `totalHP = 基础HP / HalfHealth修正 × 难度倍率 ×
  DataManager.EnemyHealthMultiplier`。
- `Health.InitHP` 随后会为 `Team2` 增加层数固定生命与无尽层数加成；
  Boss 连续死亡两次后还会乘 `0.85`。
- 程序集与 `resources.assets` SHA-256 分别为
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`
  和
  `FA2715FF35C08DBBDE985FE76B65477D7320042F298D1D915CF9736EA9091705`。
- 只读复现命令：
  `Tools\python-unitypy\python.exe Tools\inspect-difficulty-data.py
  "Cult Of The Lamb_Data\resources.assets"`。
- 未启动或操作游戏；尚无实机血条读数证据。

## 3B31.0 序号 64 投射物速度作用域

**已通过（静态代码与资源分析；非实机）**

- 图鉴序号 `64` 为 `Enemy Forest Burrowing Worm`，Addressable Key
  `8c7b00f74009f4214b15fef408c9dcd8`。
- 对应 Prefab 中 `EnemyWormTurret.GravSpeed=-8`；图鉴移动速度 `0.05`
  来自基类 `UnitObject.maxSpeed`，不是弹丸参数。
- `EnemyWormTurret.ShootRoutine` 对每发弹丸调用
  `GrenadeBullet.Play(..., Random.Range(GravSpeed - 2f, GravSpeed + 2f), ...)`。
- `GrenadeBullet.Play` 把该参数写入当前弹丸实例的 `Grav`；
  `FixedUpdate` 只读取实例字段。全程序集的 20 个 `Play` 调用点均未读取
  `EnemyWormTurret.GravSpeed`。
- 因此修改序号 64 Prefab 的 `EnemyWormTurret.GravSpeed` 只影响该敌人的弹丸；
  修改共享 `GrenadeBullet` 私有的 `GravSpeed=0.2` 下落加速度才会影响全局。
- 程序集与资源包 SHA-256 分别为
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`
  和
  `12B2691B7B9E9A456A56788AA4C444F456AABEC4252AD1E05281293879642C5A`。
- 未启动或操作游戏；本结论尚待策划确认“掉落速度”所指字段。

## 3B30.1 小怪图鉴默认外观修正

**已通过（策划验收）**

- 原图鉴图片列确认为 Spine 散装图集纹理，不能直接辨认完整敌人。
- 从当前安装提取 38 个唯一 SkeletonData、对应 atlas、skel 和纹理，并使用
  官方 Spine 3.8 WebGL 运行时渲染；游戏文件报告的骨架版本为 `3.8.99`。
- 对每个 Prefab 应用默认 skin，优先选择 idle，其次主体动画，并在多个动画
  时间点中选择有效包围盒最大的待机姿态。
- 111 行均有非空完整外观；从透明边界裁切、等比例缩放并居中到固定缩略图。
- 110 行直接由匹配骨架渲染；`Enemy Forest Brute` 的 `Brute_Forest` skin 在
  当前安装资源中缺失，暂用同骨架 `Executioner` 外观兜底并在说明页标注。
- 已删除旧图集图片对象并重新导入修正版：2 个工作表、1 个筛选表、
  111 张嵌入图片；公式错误扫描为 0。
- 已渲染检查主表顶部、中段、底部及说明页，图片与对应行一致。
- 修正版交付：
  `C:\Users\lenovo\.codex\visualizations\2026\11\02\01a19c6b-75ad-7062-9c85-d09e8ce808fd\3B30\outputs\3B30.1\Cult_of_the_Lamb_全小怪默认外观图鉴_3B30.1.xlsx`
- 工作区副本：
  `D:\Steam\steamapps\common\Cult of the Lamb\ModDev\3B30_全小怪图鉴.xlsx`
- SHA-256：
  `1BDF672CC5E021FFEADBBA1E6CA02CEBBE7B85DCBAF1ACCAE33B289C6E2BD7B8`。
- 2026-11-02 23:23 策划确认 `3B30.1` 验收结束；正式文件名已恢复，临时重名
  副本已移除。

## 3B30 全小怪属性与静态精灵图鉴

**已通过（策划验收）**

- 2026-11-02 22:28 从当前安装资源静态提取，未启动或操作游戏。
- 基准程序集：
  `Cult Of The Lamb_Data\Managed\Assembly-CSharp.dll`
  SHA-256
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`。
- Addressables 索引：
  `Cult Of The Lamb_Data\StreamingAssets\aa\catalog.json`
  SHA-256
  `DE05001300F23EBA5735CC76453D447F6D94BB0CCE9BD760810335661BC8C475`。
- 扫描 388 个敌人相关 Prefab 记录，过滤 Boss、测试体、召唤物和机关后，
  输出 111 个可受伤普通小怪/变体，覆盖通用、地牢 1–5 和 Woolhaven DLC。
- Excel 包含 2 个工作表：`小怪图鉴` 与 `数据说明`；主表 111 行、20 列，
  含筛选表、冻结窗格、4 个汇总指标和每行一张静态 Spine 图集图。
- 35 张唯一 PNG 均验证有非透明像素；111 行均有可映射图片，无缺失。
- 中文名按英文资源名统一工作译名；普通小怪没有稳定的官方独立中文本地化名。
- 生命读取 `Health._totalHP`；移动速度读取 `maxSpeed`；攻击伤害以行为脚本
  基础命中值为主，特殊伤害及例外写入“伤害说明”。
- 已使用 Artifact Tool 重新导入生成文件：识别 2 个工作表、1 个筛选表、
  111 张图片；公式错误扫描为 0。
- 已渲染检查主表顶部、末段 28 行和说明页；未发现公式错误、空白图片或
  内容截断。
- 交付文件：
  `C:\Users\lenovo\.codex\visualizations\2026\11\02\01a19c6b-75ad-7062-9c85-d09e8ce808fd\3B30\output\Cult_of_the_Lamb_小怪图鉴_3B30.xlsx`
- SHA-256：
  `FEB4676F627A347D77E9BCA3FE7A3AE57415E78EC25EC02896C84D1B223F28DA`。
- 保留说明：图片是静态 Spine 图集纹理，不是运行时骨架拼装后的姿态立绘。
- 2026-11-02 22:46 策划明确确认 `3B30` 验收结束。
- 已将工作簿复制到
  `D:\Steam\steamapps\common\Cult of the Lamb\ModDev\3B30_全小怪图鉴.xlsx`；
  源文件与工作区副本 SHA-256 一致，均为
  `FEB4676F627A347D77E9BCA3FE7A3AE57415E78EC25EC02896C84D1B223F28DA`。

## 当前构建

**已通过**

- 命令：`.\build.ps1 -Configuration Release`
- 版本：插件、patcher 和程序集元数据均为 `v0.1.0`
- 时间：2026-11-02 21:14
- 结果：插件和 Startup patcher 均 0 warnings、0 errors
- 插件构建产物与安装 DLL 哈希一致：
  `3067AE008CDE6A29D04D600D37746C5B8B64546E0C298EB6F89E8A6C0C4122BC`
- patcher 构建产物与安装 DLL 哈希一致：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`
- 成品程序集确认插件和 patcher 均为 `AssemblyVersion 0.1.0.0`，
  `BepInPlugin` 版本均为 `0.1.0`；检查时未启动游戏。

## 3B29 测试房图鉴与直接获取

**已通过（策划实机验收）**

- 2026-11-02 21:14 Release 构建通过，插件和 patcher 均 0 warnings、
  0 errors；安装 DLL 与构建产物哈希一致。
- 插件哈希：
  `3067AE008CDE6A29D04D600D37746C5B8B64546E0C298EB6F89E8A6C0C4122BC`。
- 按 `N` 使用 `UIManager.TarotCardsMenuTemplate` 实例化原生
  `UITarotCardsMenuController`，以空展示列表打开完整图鉴而不解锁指定卡。
- 按 `M` 使用 `UIManager.RelicMenuTemplate` 实例化原生
  `UIRelicMenuController`，以空展示列表打开完整图鉴并启用原生默认导航。
- 图鉴条目启用 `MMSelectable.Confirmable`，绑定原生 `OnConfirm`，并为鼠标
  左键补充 `EventTrigger.PointerClick` 入口。
- 每次进入测试房、创建临时 `DataManager` 后，清空并填充
  `PlayerFoundTrinkets = DataManager.AllTrinkets`，填充
  `PlayerFoundRelics = EquipmentManager.RelicData` 中的全部有效类型，并开启
  `CanFindTarotCards`、`CanUnlockRelics`、合作和腐化收藏标记。
- 测试房按 `T` 调用原生 `UIManager.ShowDetailsMenu`，由原生
  `CharacterMenu.OnShowStarted` 从当前 `PlayerFarming.RunTrinkets` 生成塔罗列表。
- 塔罗图鉴、圣物图鉴和玩家详情关闭后，若 `HUD_Manager.Hidden` 为真，调用
  `HUD_Manager.Show(0, true)` 恢复原生 HUD。图鉴和玩家详情活动期间也阻断
  测试房退出输入。
- 塔罗牌获取调用 `TarotCards.UnlockTrinket` 与
  `TrinketManager.AddTrinket(new TarotCard(card, 0), player)`，保留原生即时
  效果、HUD 和事件。
- 圣物获取调用 `DataManager.UnlockRelic` 和
  `PlayerRelic.EquipRelic(data, true, true)`，保留原生解锁、装备、图标和事件。
- 按 `5` 调用 `TrinketManager.RemoveAllTrinkets()`，按清空前统计输出移除数。
- 图鉴打开及关闭后的短暂窗口阻断测试房退出输入；退出测试房时再次清空
  `TrinketManager`，避免静态塔罗状态跨会话残留。
- 成品程序集已确认上述六个测试房图鉴方法、全解锁字段写入和四个原生目标
  调用存在；状态机调用位于 `EnterTestRoom.MoveNext`。
- 2026-11-02 20:19 上一版 `Player.log` 记录：
  - 塔罗图鉴建立 80 个可点击条目，圣物图鉴建立 67 个可点击条目。
  - 成功记录 `Hearts2`、`Hearts3`、`Joker`、`MutatedResurrectFullHealth`、
    `LastChance`、`FrostedEnemies` 的获取，以及 6 张塔罗的清除。
  - 成功记录 `DealDamagePerFollower_Dammed` 的解锁与装备。
  - 未发现 3B29、Harmony、`MissingMethodException`、
    `MissingFieldException` 或图鉴相关空引用；既有空引用仍来自
    `SkeletonAnimationLODGlobalManager.Update()`。
- 日志证明上一版条目可点击获取，但未预置收藏列表，因此图鉴锁态显示不正确。
- 2026-11-02 20:19 更新后日志确认全解锁生效：
  `3BMod unlocked the complete test-room collections; tarots=85, relics=72.`
  - 塔罗图鉴建立 85 个可点击条目，圣物图鉴建立 72 个可点击条目。
  - 已记录 `Moon`、`Hearts3`、`Lovers2` 的获取和 3 张塔罗清除。
  - 已记录 `IgniteOnTouch_Familiar`、`FiftyFiftyGamble_Blessed` 的装备，
    并出现原生 `SetRelic`、`SetSubIcon` 和 VFX 日志。
  - 未发现 BepInEx、Harmony、`MissingMethodException` 或
    `MissingFieldException`；既有 `SkeletonAnimationLODGlobalManager`
    空引用仍不属于本任务。
- 成品程序集确认 `OpenCurrentTarotDetails` 调用
  `UIManager.ShowDetailsMenu`，`RestoreGameplayHud` 调用
  `HUD_Manager.Show`。
- 策划确认 `T` 当前塔罗详情和塔罗相关功能无问题；装备圣物后圣物 HUD
  仍消失。
- 最新 `Player.log` 没有 `3BMod restored the native gameplay HUD` 记录，
  说明 `HUD_Manager.Hidden` 不为真；日志同时确认：
  - 圣物图鉴建立 72 个条目。
  - `DestroyTarotGainBuff`、`DealDamagePerFollower_Dammed`、
    `DestroyTarotGainBuff_Blessed`、`FiftyFiftyGamble` 均触发原生
    `SetRelic`、`SetSubIcon` 和对应 VFX。
  - 未发现 BepInEx/Harmony/缺失 API 异常。
- 根因范围缩小到原生 `CurrentRelic` 槽位，而不是 `PlayerRelic.CurrentRelic`
  数据或整体 HUD 隐藏。
- 已加入 `RefreshNativeRelicHud`：按当前玩家查找原生 `CurrentRelic`，调用
  `Init(player)` 重建图标/充能状态，再调用
  `transition.MoveBackInFunction()` 将槽位移回，并启用图标。
- 成品程序集确认 `CurrentRelic.Init` 与
  `UI_Transitions.MoveBackInFunction` 调用存在。
- 策划复测日志仍报告圣物 HUD 消失，但新增诊断精确定位：
  `3BMod refreshed the native relic HUD after equip; relic=FiftyFiftyGamble_Dammed, active=False, scale=(1.00, 1.00, 1.00), transitionHidden=True.`
- `CurrentRelic` 对象查找正确，数据非空，缩放为 1；其 `activeInHierarchy`
  为 false，所以先前 `Init` 和 `MoveBackInFunction` 无法显示槽位。
- 测试房使用 `FollowerLocation.Base`，原生 Base HUD 会关闭地牢 HUD 父级；
  圣物槽位位于该层级。
- 修复新增 `ActivateHierarchy`，从 `CurrentRelic` 向上激活所有非激活父级，
  再执行 `Init`、`MoveBackInFunction`、启用图标，并输出
  `wasActive/activeSelf/active/scale/transitionHidden`。
- 成品程序集确认 `ActivateHierarchy -> GameObject.SetActive`、
  `RefreshNativeRelicHud -> CurrentRelic.Init` 和
  `UI_Transitions.MoveBackInFunction` 均存在。
- 层级激活修复版尚未实机验收；检查时游戏未运行。
- 2026-11-02 策划最终确认圣物 HUD 恢复生效：基于原生 `CurrentRelic` 槽位
  与父级层级的修复解决了装备圣物后 HUD 消失问题；`3B29` 全部验收标准通过。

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

## 3B36 ScuttleSwiper 突进蓄力与出手方向

**已通过（策划实机验收）**

- 目标为图鉴序号 `8/9/16/66/67`：`Enemy Forest Scamp`、
  `Enemy Forest Scamp - Scout Spawn`、`Enemy Shadow Scamp`、
  `Enemy Forest Chaser Worm`、`Enemy Forest Chaser Worm Big`。
- 当前 `Assembly-CSharp.dll` SHA-256：
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`。
- 原版 `EnemyScuttleSwiper.OnHit` 在 `CanBeInterrupted=true` 且攻击类型不是
  `NoReaction` 时执行 `StopAllCoroutines()` 并进入 `HurtRoutine`。
- 新前缀只在目标处于 `SignPostAttack`、攻击者为玩家且属于普通攻击时临时把
  `CanBeInterrupted` 设为 `false`；原方法继续结算受击、伤害和闪红，Finalizer
  恢复原值。重击、投掷重击、异常状态和其他来源保留原生打断。
- 原版 `AttackRoutine` 迭代器在蓄力循环结束后才选择
  `AttackTowardsPlayer=true/false` 两条突进分支。新 Transpiler 在该分支读取前
  插入 `RefreshDashDirection`，以 `TargetObject` 当前坐标刷新
  `state.LookAngle` 与 `state.facingAngle`。
- 目标识别兼容测试房 `[序号]` 前缀、数量后缀和游戏 `(Clone)` 后缀；过滤为
  精确 Prefab 名，不包含 `Enemy Forest Miniboss Mama Chaser Worm`、
  `EnemyScuttleScout` 和 `EnemyScuttleCharger`。
- 2026-11-05 01:12 执行 `.\build.ps1 -Configuration Release`，插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件构建产物与安装 DLL 哈希一致：
  `76B209B587CB5059B2A0F64BA903794763F0B0C1B6E369DA1E62A2422D58BEF4`。
- patcher 构建产物与安装 DLL 哈希一致：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品程序集确认 5 个目标名、`[3B36]` 日志、蓄力状态判断、
  `CanBeInterrupted` 临时保护与 Finalizer 恢复、迭代器查找、
  `AttackTowardsPlayer` IL 定位及方向刷新调用均已编译。
- 2026-11-05 01:18 策划反馈“验收完毕”，本任务按策划实机验收通过并关闭。
- 策划未提供逐项日志、场景或输入设备明细；不据此补写正式地牢、对象池或
  合作模式的具体验证结论。

## 3B37.0 剑格挡特殊暴击伤害调整

**已通过（策划实机验收）**

- 目标是仅在血战启用时，将剑重击蓄力格挡敌方近战后触发的特殊暴击总伤害，
  从当前原生 `3x·2` 调整为 `2x`，其中 `x` 是该次剑重击的基准伤害。
- 原版 `Swipe.OnTriggerEnter2D` 在暴击时先把本次 `Damage` 乘 `3`，执行一次
  承伤，随后再次以相同结果执行第二次承伤。
- 实现只在 `SwordHeavyCriticalPatch` 消费格挡资格后，将当前剑重击 Swipe 的
  预暴击 `Damage` 缩放到原值的 `2/(3×2)=1/3`，并继续设置
  `CritChance=1f`。原生两次 `×3` 后合计为 `2x`，暴击标记、双承伤次数、
  星星和音效链路保持不变。
- 2026-11-05 18:40 执行 `.\build.ps1 -Configuration Release`，插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件构建产物与安装 DLL 哈希一致：
  `DB087A657876191A9C6DF12803BEFE783C93E6A2BFB91732CB3E66E628B4958F`。
- patcher 构建产物与安装 DLL 哈希一致：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品程序集确认 `NativeCriticalDamageMultiplier=3f`、
  `NativeCriticalDamageApplications=2f`、`SpecialCriticalTotalMultiplier=2f`，
  `ApplySpecialCritical` 保存基准伤害、按 `1/3` 缩放 Swipe 并设置
  `CritChance=1f`。
- 静态预期：基准 `x=3.00` 时，特殊暴击应记录两次 `3.00` 的 `Crit` 承伤，
  合计 `6.00`；旧实现对应两次 `9.00`，合计 `18.00`。
- 实现与静态检查期间未启动或操作游戏；实际倍率、星星与音效表现、非格挡
  分支和其他武器隔离由策划实机验证。
- 2026-11-05 18:52 策划反馈“验收完毕，3B37.0可以关闭了”，本任务按策划
  实机验收通过并关闭。
- 策划未提供逐项日志、场景或输入设备明细；不据此扩写合作模式、正式地牢
  或手柄设备的独立验证结论。

## 3B37.1 流血结算不造成击退回归

**已通过（策划实机验收 + 日志复核）**

- 策划确认保留匕首流血的全部视觉、十层上限、`2.5s` 持续时间和每 `0.25s`
  一次聚合伤害；流血伤害对普通小怪和 Boss 均不得造成击退。
- 当前 `DaggerBleedDebuff.SettleDueTicks` 每次到期只调用一次
  `Health.DealDamage`，攻击类型为 `NoReaction`，立即结算，并带
  `DoesntChargeRelics` 标记。
- 当前流血代码不调用 `UnitObject.DoKnockBack`，也不生成随机方向。
- 修复前安装版为 2026-11-05 18:40 Release，插件 SHA-256 为
  `DB087A657876191A9C6DF12803BEFE783C93E6A2BFB91732CB3E66E628B4958F`。
- 原生 `Health.DealDamage` 仍会触发敌人的 `OnHit` 订阅者；需要策划实机确认
  普通小怪与 Boss 不会忽略 `NoReaction` 而额外施加位移。
- 2026-11-05 19:04 实机日志确认：10 只序号 3 的 `Enemy Forest Archer`
  流血按 `0.25s` 节奏持续结算，但策划实际观察到敌人被击退。
- 原版 `EnemyArcher.OnHit` 对非投射物攻击无条件执行
  `DoKnockBack(Utils.GetAngle(Attacker, target), KnockbackMultiplier, 0.5f)`；
  `AttackType.NoReaction` 不在返回或跳过条件中。
- `Health.DealDamage` 对当前流血参数仍会调用敌人的 `OnHit`；
  `[3B32.5]` 自动闪避补丁只处理普通玩家攻击，不使用 `NoReaction`，因此没有
  拦截这条原生反应链。
- 该击退方向实际由玩家位置到目标位置的连线决定；10 只敌人从不同位置被
  推开时，视觉上会呈现不同方向。`EnemyArcher.HurtRoutine` 完成后还可能随机
  `Teleport()`，属于额外的待隔离风险。
- 原始日志：
  `.test-captures/3b37.1-2026-11-05-19-04-player.log`，SHA-256
  `32F1CCF0E5EBF09675B2AB5B49636132DF181B8B20ABBDBF145291C369EB6A3F`。
- 修复版把每次流血结算包装为按目标建立、在 `finally` 中清理的临时作用域；
  作用域内两个 `UnitObject.DoKnockBack` 重载均被拦截。
- `EnemyArcher.OnHitEarly` 与 `EnemyArcher.OnHit` 在流血作用域且攻击类型为
  `NoReaction` 时直接跳过，避免受击状态、协程和随机 `Teleport()` 被流血触发。
- 2026-11-05 19:37 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物哈希一致。
- 修复版插件 SHA-256：
  `5C1DAC096CC4BC481FB683C08155FF67CBC802241DF0E2FF252001CADDF582A1`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品程序集确认血战门控、流血作用域、两个 `DoKnockBack` 目标签名及两个
  Archer 受击入口均已编译。
- 2026-11-05 19:42 修复后实机日志与本次构建程序集一致，启动记录确认
  `EnemyArcher.OnHitEarly`、`EnemyArcher.OnHit` 和两个
  `UnitObject.DoKnockBack` 均已挂载。
- 日志包含 `241` 条流血 tick 和 `69` 条
  `3BMod dagger bleed suppressed enemy reaction`；序号 3 的 Archer 未再执行
  `Archer hit result` 或 `Teleport()`。
- 序号 16 覆盖 10 个唯一 `Enemy Shadow Scamp` 实例和 `140` 条 tick；
  单个实例的 `expiresIn` 每次递减 `0.25s`，没有重复结算或位移相关日志。
- 日志中 `NullReferenceException` 共 `122` 条，均为既有问题：`120` 条来自
  `SkeletonAnimationLODGlobalManager.Update()`，`2` 条来自
  `Explosion.SpawnExplosion`；没有 `DaggerBleed` 或 Harmony 异常栈。
- 修复后原始日志：
  `.test-captures/3b37.1-fixed-2026-11-05-19-42-player.log`，SHA-256
  `2B7BDDB28F5D5B19DF714A2515859B3610647386117555ADFEF3BE45FC3969AD`。
- 2026-11-05 策划确认 `3B37.1` 验收完成。
- 日志中的逐实例对照证据覆盖序号 3 与序号 16；Boss 场景由策划综合验收
  结论覆盖，当前日志未提供可单独提取的 Boss 实例记录。

## 3B37.2 去除流血结算屏幕抖动

**已通过（策划实机验收）**

- 原生 `Health.DealDamage` 在 `ScreenshakeOnHit` 为真时调用
  `CameraManager.shakeCamera(ScreenShakeOnDieIntensity / 3f, true)`；
  流血每 `0.25s` 对每个目标执行一次承伤，因此会反复触发该抖动。
- 流血击杀路径还会在 `ScreenshakeOnDie` 为真时单独触发死亡屏幕抖动。
- 实现只在 `3B37.1` 的单次流血承伤作用域内保存并关闭
  `Health.ScreenshakeOnHit` 与 `Health.ScreenshakeOnDie`，
  在 `finally` 中恢复；没有修改全局 `CameraManager` 参数。
- 流血伤害、十层、`2.5s`、`0.25s` 结算节奏、染色、`BloodDrip` 和
  3B37.1 的击退抑制均未改变。
- 2026-11-05 19:49 执行 `.\build.ps1 -Configuration Release`，插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件构建产物与安装 DLL 哈希一致：
  `F1F3D038346EAE62B90EE8FB5A9FE36AE8E147897CFCEB8909A8FF216296D273`。
- patcher 构建产物与安装 DLL 哈希一致：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品程序集确认两个抖动标志在单次承伤前关闭，并在 `finally` 中恢复。
- 2026-11-05 19:56 策划确认 `3B37.2` 验收完成。
- 策划未提供逐项日志、场景或设备明细；日志级证据仅覆盖构建和静态检查，
  实机通过依据为策划明确反馈。

## 3B37.3 去除流血结算卡顿

**已通过（策划实机验收）**

- 原生 `GameManager.HitStop(float)` 会把 `Time.timeScale` 设为 `0`，按实时
  时间等待后恢复为 `1`；这是可见的全局打击停顿。
- 原生 `UnitObject.OnHit` 只排除 `Projectile`、`Poison`、`Burn` 和
  `NoHitStop`；流血使用的 `NoReaction` 仍会执行
  `GameManager.HitStop(0.05f × timeStopMultiplier)`。
- 原生 `UnitObject.OnDie` 也会在符合条件的死亡中调用
  `GameManager.HitStop`；流血击杀必须与普通受击一起处理。
- 实现复用 `3B37.1` 的单次流血承伤作用域，增加嵌套计数；承伤前计数加一，
  `GameManager.HitStop` 前缀在计数大于零时跳过，`finally` 中计数减一。
- 没有修改全局 `Time.timeScale`、普通攻击、重击、其他武器或非血战路径。
- 流血伤害、十层、`2.5s`、`0.25s` 结算、染色、`BloodDrip`、击退抑制和
  屏幕抖动抑制均未改变。
- 2026-11-05 20:31 执行 `.\build.ps1 -Configuration Release`，插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件构建产物与安装 DLL 哈希一致：
  `419D5BF7A569DFB5133101292371559376BEACE5E0D8F3D62B74F20D8327DE8E`。
- patcher 构建产物与安装 DLL 哈希一致：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品程序集确认 `GameManager.HitStop` 前缀和作用域计数已经编译。
- 2026-11-05 20:47 策划确认 `3B37.3` 验收完成；`3B37` 系列全部收尾。
- 策划未提供逐项日志或设备明细；实机通过依据为策划明确反馈。

## 3B38.0 EnemySimpleGuardian 攻击静态分析

**部分通过（仅静态证据；未修改玩法、未实机验证）**

- 当前安装 `Assembly-CSharp.dll` SHA-256 为
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`。
- 反编译确认 `EnemySimpleGuardian` 的实际攻击路径为近战突进、环形弹、
  回旋镖、图案弹幕和宠物召唤；具体行为由 Prefab 开关组合。
- 3B30 图鉴中的 4 个普通变体均为当前类或其子类：Simple Guardian `16 HP`、
  Enforcer `30 HP`、Executioner `16 HP`、Pet Guardian `40 HP`。
- 近战伤害触发使用固定 `1.0` 的 `Health.AttackTypes.Melee`；默认预警
  `0.5s`、伤害碰撞开启窗口 `0.25s`、单次状态 `0.5s`、默认 2 连击。
- 环形弹为 15 枚、半径 `0.75`、速度 `2.5`、加速度 `3.0`，每枚伤害 `1`；
  回旋镖为 20 枚、每枚伤害 `1`。
- Pet Guardian 的 3 个弹幕 Pattern 分别为 18 发、28 发、20 发；首次召唤
  时间为 `0.1-0.5s`，宠物从 Beam、Bullet Stream、Ground Smash 中随机选择。
- 静态确认环形弹与回旋镖共用全局冷却时间戳，任一新守卫 `OnEnable` 会重置
  全场时间戳；多只守卫的追击资格也只允许距离目标最近的实例。
- 回旋镖收尾会对每枚弹体调用 `EndOfLife`，且首枚调用两次；原版
  `EndOfLife` 会先播放音效和粒子再执行幂等销毁，存在重复收尾表现风险。
- 本任务未构建、未启动或操作游戏；所有强化建议均未实装，等待策划选型。

## 3B38.1 序号 18/19/20 守卫战斗强化

**已通过（策划实机验收）**

- 目标为序号 18 `Simple Guardian`、19 `Simple Guardian Enforcer` 和
  20 `Simple Guardian Executioner`，不包含 Pet Guardian、训练假人或 Boss。
- 近战预警使用 `0.75x`：原生 `0.5s` 变为 `0.375s`。
- 近战收招使用 `0.67x`：原生 `0.5s` 变为 `0.335s`。
- 移动速度使用 `1.20x`；远程施法前摇使用 `0.50x`。
- 环形弹前摇由 `1s` 变为 `0.5s`，回旋镖前摇由 `1.7666667s` 变为约
  `0.883333s`；远程冷却、弹数、投射物速度、伤害和近战二连击均未改变。
- 远程前摇改为在 `ProjectileRings`／`ProjectileBoomerangs` 原方法结束后
  启动前摇脉冲，将 Spine 播放速度设为 `2x`；到达 `0.5s`／约 `0.883333s`
  后恢复原速度。
- 该实现同时加快施法动画和原协程的累计时间，因此动画、闪白、音效触发与
  发射时刻保持一致；发射后的收招动画恢复原生速度。
- 2026-11-05 22:08 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物哈希一致。
- 插件 SHA-256：
  `C703F4C77FC100DA36ABC054C619E3DB946B38A727B873B56AA076FB2813DC2B`。
- patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品程序集确认近战倍率、两个远程入口补丁和 `2x` 动画脉冲组件均已编译，
  不再包含远程 iterator IL 转译。
- 前一版实机确认了逻辑计时缩短但动画时长未同步；本版改为
  `Spine.timeScale=2x` 动画脉冲，保留原协程阈值，使动画和发射时刻同步。
- 2026-11-05 策划确认 `3B38.1` 验收完毕。

## 3B38.2 测试房主菜单入口自恢复

**部分通过（主菜单入口与鼠标进入已实机确认；键盘导航待复验）**

- 2026-11-05 21:45 按策划授权启动游戏复现修复前问题：主菜单没有
  “测试房间”。
- 本次启动日志确认根因为 `3B38.1` 首次远程前摇转译器产生无效 IL；
  Harmony 在 `PatchAll` 期间回滚全部运行时补丁，测试房控制器初始化失败。
- 已修正 IL 栈结构，同时让 `TestRoomController` 在按钮缺失时每 `0.5s`
  调用已有 `CreateMainMenuButton()`，形成启动 patcher 之外的第二层恢复。
- 2026-11-05 21:46 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `E1FF2B84FD30390167D68C426F7753773196BA5EDCAE49858C8BBFDD8E42E8D0`。
- 21:47 实机确认主菜单出现“测试房间”；21:48 鼠标点击后成功进入测试房，
  武器试验菜单和控制台均正常显示。
- 截图：`.test-captures/3b38.2-main-menu-recovered.png`、
  `.test-captures/3b38.2-test-room-entered-verified.png`。
- 当前开发阶段优先键鼠；键盘导航仍列回归项，手柄在发布前统一适配。

## 3B38.3 序号 18/19/20 近战伤害判定框扩大

**已通过（策划实机验收）**

- 目标为序号 18/19/20；远程攻击、Pet Guardian、训练假人和 Boss 不应用。
- 三个目标 Prefab 的近战伤害均为原始半径 `1.25` 的
  `CircleCollider2D` 触发器。
- 第一段圆形判定半径直接设置为 `1.75`；第二段直接设置为 `2.50`。
- 在 `ColliderEvents.SetActive(true)` 后识别 `attack2` / `attack3` 并调整
  原生伤害碰撞半径；动画名不可用时以两次激活配对并在超过 `1s` 后重置。
- 攻击结束、敌人禁用或离开血战时恢复 Prefab 原始半径；伤害值和伤害窗口
  不变。
- 2026-11-05 22:35 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `42EB42FEA66BE376A4D9EB87C6ED1FABC16EE922B91F0EB538F7780D3BCB775E`。
- 成品程序集确认绝对半径 `1.75 / 2.50`、攻击段识别和 collider patch 均已
  编译。
- 2026-11-05 策划确认 `3B38.3` 验收完毕。

## 3B38.4 近战两段拆分后的 Spine 待机切换评估

**部分通过（仅静态动画证据；尚未实机验证拆分节奏）**

- 序号 18/19/20 共用 `DoorGuardians_2_SkeletonData`，仅默认 skin 不同。
- 使用当前 Spine 3.8.99 运行时解析：`attack2` 约 `1.333333s`、
  `attack3` 约 `1.266667s`、`idle` 约 `1.166667s` 且循环。
- SkeletonDataAsset 默认动画混合为 `0.2s`。
- `attack2` 只有一个 `0.5s` 的 `sfx-attack` 事件；`attack3` 有约 `0.433s`
  的 `sfx-attack` 和约 `0.5s` 的 `attack-hit`；`idle` 无攻击事件。
- 原生协程在每次攻击动画后都排队 `idle`。若不启动第二段，`attack2` 自然
  结束后会混合进入循环 `idle`；离线模拟在约 `1.4s` 已进入 idle 混合，
  约 `1.6s` 完成。
- 当前二连击在约 `0.71s` 就调用 `SetAnimation(attack3)`，只播放了
  `attack2` 的约 53%，同时清除了已排队的 idle，因此当前不会出现
  `attack2 -> idle`。
- 从 idle 再调用 `SetAnimation(attack3)` 会以默认 `0.2s` 从 idle 混合到
  第二段；Spine 层支持正常切换。
- 若拆分后只改状态而不等待动画，会出现逻辑已 Idle、Spine 仍在 `attack2`；
  若在 `0.71s` 主动切 idle，则会截断第一段剩余动作。
- 本任务未修改代码、未构建、未启动游戏；拆分节奏仍需策划决定后实机验证。

## 3B38.5 第一段近战结束后的远程切换

**已通过（策划实机验收）**

- 只对序号 18/20 包装原生 `FightPlayer`；序号 19 不进入该分支。
- 第一段 `attack2` 播放期间暂停原生协程推进，避免第二段在约 `0.71s`
  时提前覆盖第一段动作；`attack2` 自然结束后再判断玩家距离。
- 玩家仍在第二段近战范围 `<3.5` 内时恢复原协程，继续第二段 `attack3`。
- 玩家距离 `>=3.5` 时停止原攻击和第二段，调用原生 `ProjectileRings()` 强制
  释放一次环形弹。
- 强制攻击前写入 `LastSimpleGuardianRingProjectiles` 静态时间戳和
  `DataManager.LastSimpleGuardianRingProjectiles`，因此无视当前冷却触发后，
  后续正常远程攻击仍从本次触发时刻重新等待完整冷却。
- 强制环形弹沿用现有环形弹动画、2x 前摇、15 枚投射物和原生伤害。
- 2026-11-05 23:05 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `DDDCC73044327B3F7E74DB47E75BBFAFC2E10C215349453DB8D470BAEA81B3E5`。
- 成品程序集确认基础/处刑者 `FightPlayer` 包装、距离阈值 `3.5` 和
  `ProjectileRings` 反射入口均已编译。
- 未启动游戏；分支选择、动画切换和冷却刷新仍待策划实机验证。
- 2026-11-05 策划确认 `3B38.5` 验收完毕。

## 3B38.6 序号 18/20 远程攻击冷却减半

**已通过（策划实机验收）**

- 仅序号 18/20 将实例 `GlobalRingAttackDelay` 调整为原生值的 `0.50x`；
  当前 `10s` 配置对应 `5s`。
- 序号 19 回旋镖、Pet Guardian、训练假人和 Boss 不应用该倍率。
- 冷却原值随实例状态保存，在离开血战、敌人禁用和插件关闭时恢复。
- 3B38.5 的强制环形弹仍写入原生远程冷却时间戳，因此强制攻击后的普通
  环形弹也按当前减半后的 `5s` 周期重新计时。
- 2026-11-05 23:13 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `2782569FD167DD26907FBD71F4A3A2775A51DB484E88EA2189DB85E2B6AB4196`。
- 成品程序集确认实例冷却捕获、`0.5x` 应用分支和恢复路径均已编译。
- 2026-11-05 策划确认 `3B38.6` 验收完毕。

## 3B38.7 序号 18/19/20 近战预警随机化

**已回退（策划实机否决并关闭）**

- 策划实机体验后认为随机近战预警效果很差，要求回退 `3B38.7`。
- 已移除随机范围、实例随机器、当前 `TrackEntry` 动画缩放、诊断日志和相关
  生命周期调用。
- 序号 18/19/20 恢复 `3B38.1` 已验证的固定近战预警：
  原生 `0.5s × 0.75 = 0.375s`。
- `3B38.3` 的第一段半径 `1.75`、第二段半径 `2.5`，`3B38.5` 的 `3.5`
  距离分支，以及 `3B38.6` 的序号 18/20 远程冷却 `0.5x` 保持不变。
- 2026-11-05 23:35 执行回退后的 Release 构建，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `06F1C4B2832E14E2693021ED26E2B676251FE94813C3C60C604D92DF75F6BF12`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 Release 构建产物哈希一致。
- 成品程序集确认不再包含 `EnemySimpleGuardianMeleeWindupRandomizer`；源码确认
  不存在 `TryRandomizeMeleeWindup`、随机范围参数或 `[3B38.7]` 日志。
- 回退版本尚未另行实机复测；不把静态回退和构建成功写成实机验收。

## 3B38.8 测试房随机寻路目标修复

**已通过（策划确认关闭）**

- 最新修复前日志：
  `.test-captures/3b38.8-path-before-2026-11-05-23-44-player.log`，SHA-256：
  `CFD3001060642D0083ABB2D58608EB51501BC7018BA8E59BFF6A48B80A70D91C`。
- 日志中共 `102` 条 `No need pathfinding`，其中 `12` 条目标位于测试房范围
  之外；最低为 `(-18.11, -9.75, 0.00)`，与“左下方寻路”一致。
- 根因是 `EnemySimpleGuardian.GetPath()` 在多个守卫共享目标时，只让最近者
  追击，其他守卫调用 `BiomeGenerator.GetRandomPositionInIsland()`；原方法从
  世界原点计算岛屿范围，而测试房中心在约 `(1000, 1000)`。
- `3B33.4` 的 `givePath(forceIgnoreAStar=true)` 只绕开 A* 图，没有修正随机
  目标；修复前因此会沿直线正确前往错误的左下角坐标。
- 测试房现在保存实际可行走边界的副本；退出测试房、重新进入和恢复主菜单时
  清理该状态。
- 测试房内 `BiomeGenerator.GetRandomPositionInIsland()` 返回带 `2` 格安全
  内缩的房间内随机坐标。
- 测试房内 `BiomeGenerator.PointWithinIsland()` 用相同边界判断点是否有效，
  房间外目标会返回最近边界点。
- 三个回退（`givePath`、随机岛屿目标、岛屿点校验）都只在
  `TestRoomController.IsInTestRoom` 时启用；正式地牢不改变原生 A*。
- 2026-11-05 23:43 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `13565848D1E36256756116BEC758787BA483849D4DFAD664F9D88B18AB2E969D`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与构建产物哈希一致；成品程序集确认三个测试房补丁和
  `TryGetWalkableBounds` 均已编译。
- 2026-11-05 策划完成实机测试；修复后日志保存为
  `.test-captures/3b38.8-after-2026-11-05-23-48-player.log`，SHA-256：
  `D0C17298B26F2332E6EF43573CE760BAA398CE370194E30217D6860C5CDED151`。
- 日志确认 18、19、20 依次生成，三者均各有一条
  `Direct test-room pathing enabled`。
- `[3B38.8] Test-room random island target bounded` 已触发；一次随机目标为
  `(1008.61, 976.30)`，位于 `min=(989.72, 961.81)`、
  `max=(1009.98, 1005.55)` 内。
- 修复后共 `105` 条 `No need pathfinding`；按实际房间边界
  `x=987.72-1011.98`、`y=959.81-1007.55` 复核，房外目标为 `0`，实际范围
  `x=988.07-1009.81`、`y=972.70-1004.44`。修复前为 `105` 条中的
  `12` 条越界（修复前实际共 `102` 条）。
- `[3B38.7]` 随机预警日志为 `0`；18/19/20 均记录固定
  `meleeWindup=0.375s`，退出测试房时三个实例均执行恢复。
- `90` 个空引用异常块全部来自既有
  `SkeletonAnimationLODGlobalManager.Update()`；未发现 Harmony、补丁安装或
  3B38.8 相关异常。
- `PointWithinIsland` 回退本次未发生调用，只确认已编译，不能写成运行时验证。

## 3B38 系列收口

- 2026-11-05 策划要求关闭 3B38 系列全部任务。
- `3B38.0`：静态分析关闭，结论已用于后续任务。
- `3B38.1`、`3B38.3`、`3B38.5`、`3B38.6`、`3B38.8`：策划确认关闭。
- `3B38.2`：随 `3B38.1` 验收关闭。
- `3B38.4`：静态动画评估关闭，结论用于 `3B38.5`。
- `3B38.7`：随机近战预警被实机否决，已完整回退。
- 最终保留行为：近战固定预警 `0.375s`、两段判定半径 `1.75/2.5`、
  18/20 第一段后距离分支与环形弹冷却 `0.5x`、测试房房间内寻路回退。

## 3B39.0 测试房屏障眼整组生成

**已通过（策划实机验收）**

- 3B30 图鉴序号 `1` 为 `Enemy Barrier Eye`，序号 `2` 为
  `Enemy Barrier Eye Small`。
- 两个单独 Prefab 的根 `BarrierEnemy.barrierPartner` 均为空；原生
  `BarrierEnemy.Start()` 不会创建 `barrierPrefab`，因此单独生成不会出现激光。
- Addressable Key `f37b0ceb131ea4654ace86d74016df08` 指向原生
  `Group_EnemyScampBarrierTrio.prefab`。组内包含 1 个大屏障眼、2 个小屏障眼
  和 3 个森林 Scamp；三只屏障眼的 `barrierPartner` 已互相指向并闭合。
- 原有 `spawn <图鉴序号> [数量]` 语义不变；新增
  `spawn barrier [数量]`，分别生成 1 组或指定数量的原生整组。
- 2026-11-06 00:12 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `8BD6462538C26210189EBA0FA00470A0613D7DB7A4FC80B8A99F9C3B8BA74087`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件、patcher 分别与各自 `obj/Release` 构建产物哈希一致。
- 成品程序集确认原生整组资源键、`barrier` 命令常量、整组提示和
  `[3B39.0]` 请求日志均已编译。
- 生成句柄改为按 Addressable Key 缓存；原图鉴序号仍以 `#{index}` 标签
  生成和记录。
- 2026-11-06 策划实机反馈测试房地砖遮挡特效，相关表现路径已进入测试场景，
  但无法完成激光视觉验收；遮挡修复另立 `3B39.1`。
- 2026-11-06 14:27 策划明确验收 `3B39.0`；原生整组生成和最终可见表现符合
  任务要求。

## 3B39.1 测试房地板遮挡特效

**已通过（策划实机验收）**

- 测试房原有程序化地砖使用默认排序层、`sortingOrder=1`、`z=0.15`。
- 原生 `BarrierLineLightning` 的 `BarrierQuad` 使用 `Default` 排序层、
  `sortingOrder=0`，局部 `z=-0.432`；旧地砖因此覆盖激光。
- 游戏原生地面使用 `Ground` 排序层；全局顺序为 `Ground` 在
  `Default`、`Lighting`、`VFX` 和前景之前。
- 测试地砖现在使用 `Ground` 排序层、`sortingOrder=1`、`z=0`，保留在原生
  地面之上、单位和特效之下。
- 2026-11-06 00:22 执行 Release 构建，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `0A055C036EA801981DF362419EF487D3D967A9FB91378796AB1B8A3F2F8D0DF2`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致；成品程序集确认
  `Ground` 排序层和 `[3B39.1]` 日志已编译。
- 2026-11-06 14:27 策划明确验收 `3B39.1`；地砖覆盖、特效可见性和当前排序
  层级符合任务要求。

## 3B39.2 测试房 DVD 屏障眼原型

**已通过（策划实机验收）**

- `spawn dvd [数量]` 使用原生 `Group_EnemyScampBarrierTrio` 资源，生成后
  移除 3 个森林 Scamp，只保留 1 大 2 小屏障眼。
- 三只屏障眼保留 `EnemyBat` 组件和原生 `Health` 生命周期，但停止其 AI
  协程，关闭路径、攻击距离、攻击碰撞和身体接触伤害；独立方向由测试房控制器
  写入 `UnitObject.vx/vy`。
- 移动速度固定为 `4`，每组从四个对角方向中选取三个不同扇区，打到测试房
  边界时反射对应速度分量。
- 玩家生命池包含基础生命及各类额外心；只有 `Health.DealDamage` 真正立即
  结算、返回成功且生命池下降时，所属 DVD 组才灰化。
- 灰化持续 `2s`，期间移动继续，所有组内激光复制材质后设置常见颜色属性为
  灰色，并禁用 `DealDamageOnCollision`；恢复时还原材质、重新启用组件并
  清除 `DamageDealt`，使仍在激光内的玩家可以立即再次受伤。
- 灰化状态存放在每组自己的 `DvdBarrierEyeGroup`，`spawn dvd 2` 的两组
  不会互相影响。
- 2026-11-06 00:54 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `F6FDE4E8ADCE0BC31228BEECB18A19152984473FEAF04889076AE10F54869D1F`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致；成品程序集确认命令、
  移动、灰化、实际伤害判定和补丁方法均已编译。
- 首次实机日志：
  `.test-captures/3b39.2-bug-2026-11-06-00-58-player.log`，SHA-256：
  `C22716107507A23D5F3D2C0FD5687860E96758CAC05EC3B2514C0CD97C61F07D`。
- 首次实机失败：三条激光均未变灰；屏障眼飞出玩家可攻击的地图范围。
- 日志中出现 3 次 `Barrier partner added`，证明 DVD 组已生成；98 个空引用
  全部来自既有 `SkeletonAnimationLODGlobalManager.Update()`，未出现
  `[3B39.2]` 业务日志，也没有其他托管异常栈。
- 修复版把灰化改为隐藏原激光并显示同端点的灰色 LineRenderer；移动改为由
  测试房控制器直接推进坐标并强制夹在当前可行走边界内，原生移动持续禁用。
- 修复版增加 `[DEBUG-3b392]` 请求、初始化、实际伤害结算、灰化、恢复日志。
- 2026-11-06 01:03 修复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `B8995020F878243A5BC593BB2AFA8B4AE4429F0FACC9FDF85266A826E22AE012`。
- 修复版尚未实机；灰线显示、边界限制、2 秒恢复后的二次命中、单只死亡和
  退出清理均未验证。
- 第二次实机日志：
  `.test-captures/3b39.2-bug2-2026-11-06-01-04-player.log`，SHA-256：
  `581C8783C316481829126974009539F38F2627A52961E87856B880CEAADA36EB`。
- 第二次日志确认 DVD 组初始化成功，`eyes=3`、`speed=4.0`、
  `gray=2.0s`，矩形边界为 `x=988.47-1011.23`、`y=960.56-1006.80`。
- 即时激光伤害 9 次均返回 `success=True`，但玩家生命池始终
  `6.00 -> 6.00`；旧灰化条件因此未触发。
- 90 个空引用仍全部来自既有 `SkeletonAnimationLODGlobalManager.Update()`，
  没有其他托管异常栈。
- BUG1 修复为即时 `Health.DealDamage` 返回成功即触发灰化；BUG2 修复为对
  房间非触发墙体做圆形物理投射并按命中法线反射，矩形仅作兜底。
- 2026-11-06 01:19 第二次修复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `343791AD4E123F4DCE9F5A47703AD68629A801BF227F1B74645C2130BE52F612`。
- 第二次修复版尚未实机；墙体反弹、灰化和恢复均待复测。
- 第三次实机日志：
  `.test-captures/3b39.2-visual-2026-11-06-01-25-player.log`，SHA-256：
  `B384EF481E01683C98FD708520ECB979176DEAC8EB7DEA234B865B7CEAF1E64D`。
- 日志确认墙体反弹 28 次、`Laser hit accepted` 23 次、
  `Laser damage re-enabled` 23 次；25 个空引用仍全部来自既有
  `SkeletonAnimationLODGlobalManager.Update()`。
- 策划确认鼠标命中灰化和墙体反弹生效；剩余问题是灰线美术粗糙、激光端点
  与原眼球存在随连接距离变化的偏移。
- 视觉修复版隐藏 DVD 组原激光 Renderer，以双层 LineRenderer 直接从眼球
  中心绘制至伙伴中心；活动状态使用半透明红橙外辉光 + 暖白细核心，灰化状态
  使用深灰外辉光 + 浅灰核心，并加入轻微 9 段折线扰动。
- 2026-11-06 01:27 视觉修复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `15CCD52F3ACE0E33F451F7F87DF7016DDA980D035F31BA78F599F29F75B9573C`。
- 视觉修复版尚未实机；端点、双层激光和灰色质感等待策划确认。
- 第四次实机日志：
  `.test-captures/3b39.2-damage-range-2026-11-06-01-32-player.log`，SHA-256：
  `C5A3F5BC0AE0573473E1CD37196231C4F1956E1017ABCE0DA8D06204F7F006D9`。
- 日志确认墙体反弹 20 次、灰化 5 次、恢复 4 次；90 个空引用仍全部来自既有
  `SkeletonAnimationLODGlobalManager.Update()`，没有 DVD 相关异常。
- 策划确认视觉端点与双层激光修复通过，但原生不可见伤害碰撞体仍存在偏移。
- 判定修复版保留现有红色/灰色双层激光视觉，仅禁用 DVD 组原生伤害体；
  新增与视觉端点一致的不可见 `BoxCollider2D`，继续由原生
  `DealDamageOnCollision` 处理玩家命中。
- 2026-11-06 01:31 判定修复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `A30577C805D9C65EAB7A11BAB86939891C2DA4988F9466124A15C2542B93747F`。
- 判定修复版尚未实机；伤害范围与视觉线重合仍待策划确认。
- 策划实机确认伤害判定范围与红色双层激光已对齐，当前激光美术保持通过。
- 实机发现原生受击特效仍使用不可见判定线中点；现将 DVD 激光调用
  `Health.DealDamage` 时的 `AttackLocation` 改为玩家自身位置。
- 2026-11-06 01:38 受击特效坐标修复版 Release 构建通过，插件与 patcher
  均 `0 warnings / 0 errors`；插件 SHA-256：
  `3979FDAEEBA7438C4E4F6ABFA13BD6F5F00CC9B1515A65DD9203BE3556593A75`。
- 修复版尚未实机；受击特效位置待策划确认。
- 策划实机确认受击特效位置正确，伤害判定、灰化和恢复继续有效。
- 彩色激光已切回原生 `BarrierLineLightning` Renderer；灰色状态继续使用双层
  灰色 LineRenderer。
- 原版视觉按 `BarrierQuad` 网格局部范围动态校准长度和中心，再对齐到两端
  眼球；不修改判定、受击坐标或灰化逻辑。
- 2026-11-06 01:42 原版视觉恢复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `4658FEC0A71952D9B85DC1C9420C988C539ABCB3C972D65008A310C253FF1D2C`。
- 原版视觉恢复版尚未实机；外观和端点等待策划确认。
- 策划实机否决原版彩色网格方案，要求恢复自定义双层线并加入原版粒子。
- 现关闭原版激光的网格 Renderer，只启用原生 `ParticleSystemRenderer`；
  彩线继续使用红橙外辉光和暖白核心，灰化时关闭粒子并显示双层灰线。
- 原版粒子根节点继续使用 `BarrierQuad` 网格范围校准到眼球两端。
- 2026-11-06 01:46 原版粒子叠加版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `7FFD37E5D1B9B472EB7F044B9A7FC65B1460FB1D63998F3E4E9D8D3DEBCF579C`。
- 原版粒子叠加版尚未实机；组合效果等待策划确认。
- 策划实机反馈原版粒子不够明显，并出现在激光反向延长线上。
- 已完全关闭原版视觉粒子；新增自定义 `ParticleSystem`，在完整眼球连线的
  Box 区域内以 `34` 个/秒生成暖橙火花。
- 红激光加强为 `0.28` 宽红橙外辉光、`0.075` 宽暖白核心和 `0.14` 折线
  扰动；灰化状态关闭粒子并保留双层灰线。
- 2026-11-06 01:51 自定义粒子激光版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `36E3BFF87A1913EA5B24975F9D905F8A3BFE4B1CB5A291AC517CA64FEA7E285D`。
- 自定义粒子激光版尚未实机；粒子密度、危险感和位置等待策划确认。
- 策划要求大小屏障眼统一移速从 `4` 调整为 `2.5` 单位/秒。
- 2026-11-06 01:54 `MovementSpeed=2.5f` 版本 Release 构建通过，插件与
  patcher 均 `0 warnings / 0 errors`；插件 SHA-256：
  `B5E7257C2B512D1ACA54679D20CF546758255F9AC65E5CED32D936C960FDF71E`。
- `2.5` 移速版尚未实机；大小眼移动手感等待策划确认。
- 红激光升级为三层血红色：`0.46` 暗红外晕、`0.16` 鲜红主束、
  `0.045` 浅红高亮核心，并加入轻微宽度脉冲。
- 粒子发射提高到 `56` 个/秒、上限 `180`，增加血红火花、拖尾、生命周期色彩
  衰减和噪声扰动，仍沿完整眼球连线 Box 区域生成。
- 2026-11-06 02:00 血红激光优化版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `39F600FA43CB3CD5979C70AECEC815A91D22F4C2F2E719AD3A1D5B4EAE027648`。
- 血红激光优化版尚未实机；激光层次、粒子密度和危险感等待策划确认。
- 实机日志
  `.test-captures/3b39.2-purple-2026-11-06-02-04-player.log`，SHA-256：
  `DDBE4E944A2C3088E5B25CE71711EB041B95AFF583F975174498D60CEE586F7B`。
- 日志中没有 Shader 查找失败或材质加载异常。紫色来源是
  `ParticleSystemRenderer.trailMaterial` 未赋值；粒子主材质正常。
- 已为主粒子和拖尾设置同一个 `Particles/Additive` 材质，并记录 Shader、
  主材质和拖尾材质名称用于复测。
- 2026-11-06 02:04 拖尾材质修复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `F20E7FE27574A4293CAE4A66721CAECD2C4B74BC3741D3173B6381C15665D649`。
- 最新实机日志：
  `C:\Users\lenovo\AppData\LocalLow\Massive Monster\Cult Of The Lamb\Player.log`，
  2026-11-06 02:07，SHA-256：
  `D913897A93AC5C908DBBE175FB97EB955442433B25A8F2824A6D4DD90D4A7EEE`。
- 日志中的三条 `DVD spark material` 均记录
  `shader=Sprites/Default`、`particle=3B39.2 Laser Spark`、
  `trail=3B39.2 Laser Spark`；主粒子和拖尾材质都非空且同名，没有
  `Pink` 或 `magenta` 迹象。策划确认紫色修复方案通过。
- 同轮 `eyes=3`、`speed=2.5`、`gray=2.0s`；记录 `11` 次真实墙体反弹、
  `6` 次灰化和 `6` 次恢复。
- 2026-11-06 14:32 策划完成剩余边界测试并明确验收 `3B39.2`：多组独立灰化、
  单只死亡后的剩余激光、连续灰化和退出清理均符合任务要求。

## 3B39.3 屏障眼按生成时难度冻结变体

**已通过（策划实机验收）**

- `spawn eye [数量]` 在解析命令后读取一次
  `BloodyBattleDifficulty.IsEnabled`，把结果转换为
  `BarrierEyeVariant.Native/Dvd`；异步 Addressables 加载和生成回调只使用该
  捕获值，不重新读取实时难度。
- 血战开启时选择 DVD 变体，生成后移除 3 个 Scamp 并挂载
  `DvdBarrierEyeGroup`；血战关闭时选择原版变体，只移除 Scamp，不挂载 DVD
  控制器。
- 血战关闭时 `TestRoomSpawnConsole` 仍可打开，
  `spawn eye [数量]` 正常放行；`spawn barrier`、`spawn dvd` 和数字图鉴命令
  在解析后统一拒绝。血战开启时原有命令语义不变。
- 难度切换不遍历、销毁、转换或重建已生成组；DVD 组自身仍按
  `DvdBarrierEyeGroup` 状态运行，原版组不获得 DVD 控制器。
- 2026-11-06 12:02 执行 `.\build.ps1 -Configuration Release`；插件与 patcher
  均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `2067CDE9F267ECE8A179E662F893B999FAB46072688504CBC97F5C1C0B2D8CB3`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致。
- Mono.Cecil 静态检查确认成品程序集包含
  `SpawnBarrierEyeGroupAtPlayer`、`BarrierEyeVariant`、`spawn eye` 命令分支、
  `[3B39.3]` 请求日志和 `[DEBUG-3b393]` 生成日志。
- 现有工程没有可脱离 Unity 驱动难度、Addressables 和原生 `EnemyBat`
  生命周期的自动测试 seam，未编写实现耦合的伪单元测试。
- 2026-11-06 14:24 策划完成实机测试并明确验收：当前已生成屏障眼的模式保持
  不变，下一次 `spawn eye` 使用请求时的难度生成原版或 DVD 变体。

## 3B39.4 修复序号 3 弓手箭尾特效异常

**部分通过（VFX 资源池缺陷已修复；原版箭尾视觉问题暂缓）**

- 最新问题日志
  `C:\Users\lenovo\AppData\LocalLow\Massive Monster\Cult Of The Lamb\Player.log`
  含 `9` 次 `Explosion.SpawnExplosion` 空引用和 `10` 次
  `Projectile.OnRayEnter2D` 栈帧；已知 `SkeletonAnimationLODGlobalManager`
  噪声已排除。
- 根因是测试房投掷匕首/飞斧补丁创建的临时 `BiomeGenerator` 被销毁时执行了
  正式地牢的 `OnDestroy`，全局调用 `Explosion.Clear()` 和
  `LightningRingExplosion.Clear()`。
- 被玩家击回的箭矢会进入 `Projectile.OnRayEnter2D -> KnockedBack` 分支，
  在 `DestroyProjectile(false)` 前调用爆炸。爆炸资源已被清空时空引用会中断
  销毁流程，使投射物和火焰拖尾可能继续存活。
- 已用实例注册表标记测试房临时生成器；`BiomeGenerator.OnDestroy` 只对这些
  临时实例跳过全局清理，正式地牢生命周期不变。
- 测试房进入时预加载 `Explosion` 与 `LightningRingExplosion` 池并等待就绪；
  `Explosion.CreateExplosion` 增加仅测试房生效的缺资源保护，缺效果时仍允许
  投射物完成原生销毁。
- 未修改 `Arrow_Hitback` 的 `Bullet_Tail`、TrailRenderer、AraTrail、材质、
  Shader、箭速或弓手瞄准规则。
- 2026-11-06 14:42 Release 构建通过；插件与 patcher 均
  `0 warnings / 0 errors`。
- 插件 SHA-256：
  `7C099D40D08F68024B2E2AA8862FF1EDD2D007A9BE60D23918B67025E417A13F`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致；成品程序集包含临时生成器
  注册表、清理隔离、爆炸保护和 `[3B39.4]` 资源池日志。
- 修复后实机日志
  `C:\Users\lenovo\AppData\LocalLow\Massive Monster\Cult Of The Lamb\Player.log`
  （2026-11-06 17:24，SHA-256
  `6608D449C6403E2BF1F9F4420876EADEC02ED9F2CE7057412D60004DDDE79892`）
  中 `Explosion.SpawnExplosion=0`、`Projectile.OnRayEnter2D=0`，排除已知
  `SkeletonAnimationLODGlobalManager` 后其他空引用也为 `0`。
- 策划复测确认箭尾视觉异常仍存在；当前日志不能区分颜色、位置、方向、长度、
  残留时间、闪烁或重复拖尾等具体症状，需补充截图或短视频定位。
- 异常截图保存为
  `.test-captures/3b39.4-arrow-trail-abnormal-2026-11-06.png`，SHA-256
  `DFD46130A60A2E740F4673C5ECB277B0B7468F34D3D81B59EB2FCB05AA61ACA3`。
- 截图显示箭体方向正确，尾部为长串橙红色锯齿/菱形宽 Trail；没有紫色、
  材质丢失或空间位置错误。
- 源码与成品程序集检索均未发现 MOD 对 `EnemyArcher.Arrow`、`AraTrail`、
  `LQ_Trail`、`TrailRenderer`、`Bullet_Tail` 或箭尾材质的写入。
- 原生 `Arrow_Hitback` Prefab 内本身有启用的 `Ara.AraTrail` 和
  `Bullet_Tail_A` 视觉；当前截图与原生宽尾迹结构一致，但尚缺关闭血战后的
  同场景截图作为最终 A/B 对照。
- 策划关闭血战后同场景复测，箭尾问题仍完全相同。该 A/B 排除预测瞄准、
  闪避、房间协同和测试房爆炸池修复作为视觉来源，确认表现来自原版
  `Arrow_Hitback` 资源。
- 2026-11-06 策划要求先不修改，转入其他电脑测试；当前安装版与已完成的
  VFX 资源池修复保留，等待跨机器结果。

## 3B40.0 锤重击释放瞬间爆发移速

**已通过（策划实机验收）**

- 原 `Attacking + DoingHeavyAttack + Hammer` 释放阶段的固定 `0.5×` 移速
  覆盖已移除。
- 现实现按每名 `PlayerController` 独立保存释放计时；有方向输入时，总移速
  倍率严格为 `y=-10x²+2`，其中 `x=clamp01(释放后时间/1s)`，范围为
  `0≤x≤1`、`0≤y≤2`。普通重击从 `2.0×` 递减，约 `0.4472s` 起保持
  `0×` 到动作结束，攻击结束瞬间恢复原生移动。
- 无方向输入时持续把 `controller.speed` 与玩家 `UnitObject.vx/vy` 清零；
  有输入时按当前 `xDir/yDir` 设置 `forceDir` 并同步实体速度，不产生固定
  世界方向、自动冲刺或不可见位置偏移。
- 每次攻击结束、受击中断、切换武器或关闭血战后，状态表会结束或清理当前
  释放计时，不把上次爆发速度带入下一次攻击。
- 2026-11-06 21:38 执行 `.\build.ps1 -Configuration Release`；插件与
  patcher 均 `0 warnings / 0 errors`。
- 插件 SHA-256：
  `CEE404A11ADEE4C2763F22412D05D9EC1F04368ADF7A560D7E8FA5F16B21B51A`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致；反编译成品确认
  `ReleaseCurveDurationSeconds=1f`，`EvaluateSpeedMultiplier` 对
  `clamp01(elapsed / 1s)` 执行 `-10x²+2` 并限制到 `[0,2]`；每玩家独立计时、
  输入同步和离战清理入口均已编译。
- 直接读取游戏 `player-main.skel` 的 Spine 动画数据确认：普通
  `attack-heavy-hammer` 总时长 `1.000s`，`Hammer Heavy` 与
  `Attack Has Finished` 分别为 `0.100s/1.000s`；解锁
  `PUpgrade_HA_Hammer` 后的 `attack-heavy-hammer2` 总时长
  `1.266667s`，两个事件分别为 `0.366667s/1.266667s`。两套动画从重击事件
  到结束事件均为 `0.900s`，当前释放识别覆盖的是整个动作总时长。
- 现有工程没有可脱离 Unity 驱动玩家攻击状态机的测试 seam，因此本任务没有
  编写与私有字段实现耦合的伪单元测试。
- 2026-11-06 策划实机确认 `y=-10x²+2` 曲线效果满意并明确验收；任务关闭。
