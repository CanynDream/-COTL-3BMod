# 3BMod 开发工作日志

> 本文件是追加式历史档案，用于保留已完成的开发过程和详细证据索引。
> 新对话默认只读取当前的 `HANDOFF.md`、`DECISIONS.md`、
> `VERIFICATION.md` 和对应的 `TASKS/<任务编号>.md`。只有需要追溯历史时，
> 才按关键词查询本文件，不要整篇加载。

## 2026-11-09 23:30 验收关闭3B57.1

- 策划明确反馈“验收3B57.1”。
- 本次验收覆盖94玩家两次普通命中或一次重击的触发帧立即跳跃、跳过原生
  受击硬直/击退，以及继续使用3B57.0的6格落点和缩短浮空时间。
- 将任务、验证记录、长期决定和当前交接页更新为已验收；3B57.1关闭。
- 当前插件SHA-256：
  `30E9B81EF464AF9476CBCE8001EDF61DC2F1A767528DEEB473BFC492DB000FCE`。
- 3B57.0/3B57.1临时诊断输出待发布前统一清理。

## 2026-11-09 23:25 3B57.0转编号验收并实现3B57.1

- 策划要求将原94强化任务`3B56.1`转为`3B57.0`并验收；任务文档已移动，
  94运行日志和源码标签同步改为`[3B57.0]`与`3b57.0-runtime.log`。
- 新任务3B57.1要求94在玩家两次普通命中或一次重击时立即跳跃，不受受击硬直。
- 复核确认原生`EnemyPatroller.OnHit`在`JumpOnHit=false`时会停止协程并运行
  `ApplyForceRoutine`，因此触发帧必须在原生OnHit之前截获。
- 新增精确`EnemyPatroller.OnHit`前缀：普通玩家攻击累计2次；玩家重击首次触发。
  触发时停止旧协程、复位`ApplyingForce/DisableForces`、保留红闪与镜头，
  直接反射启动原生`DiveMoveRoutine`，不经过0.3秒延迟。
- 玩家来源覆盖直接/父级PlayerFarming、投掷斧、投掷匕首、Projectile.Owner和
  法术Owner；敌方及元素/环境伤害不累计。
- 2026-11-09 23:25 Release构建通过；插件与patcher均`0 warnings / 0 errors`。
  安装插件SHA-256：
  `30E9B81EF464AF9476CBCE8001EDF61DC2F1A767528DEEB473BFC492DB000FCE`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认普通计数、重击跳转、直接DiveMoveRoutine、停止旧协程和
  玩家来源解析。未启动游戏，等待策划实机验收。

## 2026-11-09 23:16 实现并构建3B56.1序号94强化

- 完成94身份预检：`Enemy Forest Patrol Worm Variant`的实际类为
  `EnemyPatroller`，程序集`Assembly-CSharp`。
- 原生`AttackTriggerRange=3`、固定跳跃落点4格、`MoveSpeed=6`，
  `DiveMoveRoutine`使用`Duration=distance/MoveSpeed`。
- 当前血战实例设为索敌半径4.5、落点6格、移动速度12；理论浮空时间由
  0.667秒缩短到0.5秒。新增`GetNewPlayerPosition`精确94前缀，保留原生方向、
  两次尝试、房间边界和物理可达性检查。
- 离战、禁用和插件关闭恢复原生字段；新增`3b56.1-runtime.log`。
- 2026-11-09 23:16 Release构建通过；插件与patcher均`0 warnings / 0 errors`。
  安装插件SHA-256：
  `768548AD165B79D1590849AE5D61BA5F49A6671D526BD39027765CDD8DA91C19`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认补丁、6格落点、双倍速度、1.5索敌倍率和恢复路径。
  未启动游戏，等待策划实机验收。

## 2026-11-09 23:14 验收关闭3B56.0

- 策划明确反馈“3B56.0验收”。
- 本次验收覆盖81/82正向10发、反向180°10发，以及两条弹道对应的原生预警、
  颜色闪烁、UI隐藏和离战清理。
- 将任务、验证记录、长期决定和当前交接页更新为已验收；3B56.0关闭。
- 当前安装插件仍包含`[3B56.0]`运行诊断，发布前统一清理。

## 2026-11-09 23:01 为3B56.0增加反向预警

- 策划首轮测试确认81/82正反双向弹道已可用，并要求补齐反向预警。
- 核对原生Aiming对象只有SpriteRenderer与HideIfUIDisabled，确认可安全复制；
  没有可冲突的炮塔状态机或单例订阅。
- 当前在每座81/82首次射击时按需复制同一父级下的原生Aiming，保持Sprite、
  材质、位置、缩放和UI隐藏组件，仅把副本旋转为本次反向弹道角度。
- 反向预警颜色与正向0.12秒闪烁同步；离战时隐藏，炮塔禁用和插件关闭时销毁。
- 2026-11-09 23:01 Release构建通过；插件与patcher均`0 warnings / 0 errors`。
  安装插件SHA-256：
  `4DFEA4941CC61CCB9E5CECEFBD4B035C09D71C7B5E06FEB2FF0158F609DA48AE`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认Aiming复制、反向180°定位、颜色同步、隐藏和销毁路径。
  未启动游戏，等待策划复测两侧预警。

## 2026-11-09 22:54 实现并构建3B56.0序号81/82双向十发

- 完成81/82身份预检：两个Prefab的射击组件均为
  `EnemyTurrret_HorizontalVertical`，程序集`Assembly-CSharp`，原生
  `ShotsToFire=5`；81动态转向、82强制向右。
- 新增精确81/82的`Update`前缀，在原生即将启动5发协程的当帧改为10个双向
  节拍；每个节拍正向和`LookAngle + 180°`反向各生成1枚，共20枚。
- 保留原生Arrow/Projectile、速度6、阵营、Owner、每发0.2秒、动画、瞄准、
  镜头抖动、方向及冷却；加入双向循环运行日志和离战清理。
- 2026-11-09 22:54 Release构建通过；插件与patcher均`0 warnings / 0 errors`。
  安装插件SHA-256：
  `D7A0B4AC9C301BA00872845CF98E42A1B8D5A1F3B803A4980C9A972EE67E6881`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认10发定义、正反两次投射物生成和精确补丁类型。未启动游戏，
  等待策划验证81四个象限和82左右双向。

## 2026-11-09 22:47 验收关闭3B55.0

- 策划在传送重复89修复后明确反馈“验收”。
- 本次验收覆盖87原生85召唤与额外84、传送起点和稳定落点各1只89、
  修复后不再在起点重复生成，以及3B55.0整体血战门控。
- 将任务、验证记录、长期决定和当前交接页更新为已验收；3B55.0关闭。
- 当前安装插件SHA-256：
  `247D9894F71031E6C1EF153EBBF71DBDD2ECF4ECFC19A91B2574B1711FBC2BBD`。
- 3B54/3B55临时诊断输出仍待发布前统一清理，不影响本次玩法验收。

## 2026-11-09 22:43 修复3B55.0传送起点重复89

- 策划首轮实机反馈部分87传送在起点生成2只89，真正落点没有89。
- 运行日志5个传送事件中4个起止坐标仅相距`0.01-0.04`，确认终点在原生
  `TeleportIE` 真正跳跃前就被提前登记。微小的物理位移触发旧`0.01`阈值，
  后续真实落点又被`TeleportEndpointQueued`拦截。
- 删除传送过程中的终点提前判定；只在原生`teleporting=false`后读取一次稳定
  落点，最终位移大于`0.1`才生成终点89。无位移时只保留起点89并记录跳过原因。
- 2026-11-09 22:43 Release构建通过；插件与patcher均`0 warnings / 0 errors`。
  安装插件SHA-256：
  `247D9894F71031E6C1EF153EBBF71DBDD2ECF4ECFC19A91B2574B1711FBC2BBD`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认新采样时机已编译。未启动游戏，等待策划复测。

## 2026-11-09 22:38 实现并构建3B55.0序号87强化

- 完成84/85/87/89身份预检。87 Prefab `Enemy Forest Jelly Spawner
  Explosive` 的 MonoScript 为
  `EnemyBlueJellySpawner`，与86同脚本但不同 Prefab；通过唯一85 GUID
  `d86f2679e7cf24493a62d5a336cd92fc` 保留精确资源签名识别。
- 新增 `EnemyBlueJellySpawner.Update` 后置补丁，通过原生 `spawning`
  `false -> true` 边沿额外生成1只84；不依赖私有 `SpawnEnemy` 补丁。
- 额外84复用87的 `spawnDuration`、当前位置、吐射、成长、阵营倍率、
  房间/宝箱登记、对象池和死亡计数。
- 使用原生 `teleporting` 状态记录每个传送事件；起点和最终落点各生成1只
  精确89。资源未就绪时按事件排队，每个位置只生成一次。
- 新增 `.test-captures/3b55.0-runtime.log`，记录87识别、资源加载、84、
  双端89和取消原因，避免依赖受ACL限制的系统日志。
- 2026-11-09 22:38 Release构建通过；插件与patcher均`0 warnings / 0 errors`。
  安装插件SHA-256：
  `EE43D00E1525B085791AB03F6F2B9EF304871F679D928D8F5AE5C7DFD26549F4`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认补丁类型、字段、85 GUID和插件/难度接线；没有 `SpawnEnemy`
  补丁依赖。未启动游戏，等待策划实机验收。

## 2026-11-09 22:18 验收关闭3B53.1

- 策划明确反馈“测试完毕，验收”。
- 本次验收覆盖88/89/90死亡点快照、89菱形、88四角星、90八角星速度梯度、
  玩家触发爆炸能够伤害玩家、90的16发密度和近身安全区。
- 将任务、验证记录、长期决定和当前交接页更新为已验收；`3B53.1`关闭。
- 当前安装版的`0.5`投射物伤害和星尖`4.0`/内凹`2.4`速度作为已验收基线保留。

## 2026-11-09 22:10 3B53.1最终速度梯度版本

- 移除不再使用的方向偏移变量，重新执行Release构建。
- 最终安装插件SHA-256：
  `031CD9F82BA39D0637354EBD7E8C722790CB54BADFC50F37F0973701F49FD126`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品仍为所有弹幕从`DeathPosition`快照同点生成，88/90星尖4.0、内凹2.4，
  89四发4.0。未启动游戏。

## 2026-11-09 22:09 3B53.1改为死亡点快照与速度梯度塑形

- 策划要求88/89/90死亡弹幕统一从自身死亡时的点位生成，并改用速度梯度实现
  菱形、四角星和八角星。
- `EnemyExploder.Explode` Prefix现在同时捕获`DeathPosition`、原`isHit`和
  全伤阵营状态；Postfix只使用该位置快照。
- 所有子弹`transform.position=DeathPosition`，不再加方向×半径或读取玩家
  位置。89四发等速4.0；88/90星尖4.0、内凹2.4，通过速度和角向骨架拉开形状。
- 2026-11-09 22:09 Release构建通过，插件与patcher均`0 warnings / 0 errors`。
  安装插件SHA-256：
  `7238EF8700CAF4F73FA609424F357001EE3CA6183FACB3AE9A14465408023191`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认`DeathPosition`快照、所有弹幕同点生成以及4/8/16发速度梯度
  分支均已编译。未启动游戏，等待策划测试形状与死亡点稳定性。

## 2026-11-09 21:58 实现3B53.1 88/89/90死亡爆炸弹幕

- 策划放弃旧东方式连锁减法方案，新目标为88/89/90玩家触发爆炸可伤害玩家，
  死亡爆炸分别生成菱形、四角星和八角星弹幕。
- 完成身份预检：三个Prefab的`m_Script`均指向脚本Bundle
  `3fcca9a4bda8ced84b8818f970eef896.bundle`中的
  `MonoScript(pathID=1684764440670839964, EnemyExploder, Assembly-CSharp)`。
- 新增`EnemyExploder.Explode`前后置补丁，仅对精确88/89/90生效：爆炸前保存并
  临时将`isHit`设为`false`，使原生Explosion使用KillAll全伤阵营；非目标、
  非血战或未实际爆炸时恢复真实原值。
- 使用私有`exploded`字段确认死亡爆炸完成，每只实例只生成一次弹幕。
- 89生成4发菱形，半径0.70、速度4.0；88生成8发四角星，星尖0.90/4.0、
  内凹0.50/2.4；90生成16发八角星，星尖1.00/4.0、内凹0.55/2.4。
- 弹幕复用原生`ArrowTurrets.prefab`和`Projectile`，伤害0.5，无追踪、
  无穿透、无二次爆炸；活动投射物在离战和插件关闭时回收。
- 首轮构建仅发现Vector2/Vector3类型转换问题，修正后通过。静态复查又修正了
  非目标Exploder的`isHit`恢复和非血战后缀生成门控。
- 2026-11-09 21:58 Release构建通过，插件与patcher均`0 warnings / 0 errors`。
  安装插件SHA-256：
  `759A885FEA3B25E428E5389669E57589E47C5AB4611FB529697C151565408603`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 未启动游戏，等待策划生成88/89/90进行形状、密度、玩家受伤和安全区测试。

## 2026-11-09 21:40 验收关闭3B54.0

- 策划明确反馈“3B54.0验收”。
- 本次验收覆盖固定三轮、原生召唤表现、86位置环形吐射、冷却中传送后正确
  进入下一轮、86爆炸减伤90%以及离战恢复。
- 将任务、验证记录、长期决策和当前交接页更新为已验收。
- 当前验收构建包含临时 `[DEBUG-3B54-*]` 与项目内运行日志输出；不改变
  玩法验收结论，发布清理作为后续独立维护事项。

## 2026-11-09 21:20 修复3B54.0传送打断后重复上一轮

- 策划确认生成角度已正确，但86每次传送后会重复上一批怪物。
- 根因：轮次索引原本在 `spawnCooldown` 结束后才推进。原生
  `EnemyBlueJellySpawner.TeleportIE` 在 `spawning=true` 时停止刷怪协程，
  冷却期间传送会跳过索引推进，下一次继续生成同一轮。
- 已改为本批怪物全部生成后、冷却等待前立即提交下一轮索引。
- 同时将 `spawnTime` 预先设置为“当前时间 + 剩余冷却 + 原生随机间隔”，
  保证正常节奏不变，传送中断时也等待完整下一轮间隔。
- 21:20 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `1720EC9135FA40BB87557A3FBEDE5C1E6112E4E8F14C8A1A205A45877AC6221D`。
- 未启动游戏，等待传送与轮次衔接实机复测。

## 2026-11-09 21:15 修复3B54.0生成方向单位错误

- 策划实机反馈环形角度不正确。复核原生
  `UnitObject.DoKnockBack(float angle, ...)`，确认其角度参数使用弧度。
- 当前代码对 `Mathf.Atan2` 结果乘了 `Mathf.Rad2Deg`，导致 `givePath` 路径
  方向正确，但生成瞬间吐射击退朝错误方向，视觉上破坏环形分布。
- 已改为直接传入 `Mathf.Atan2(direction.y, direction.x)` 的弧度值，并在
  `.test-captures/3b54.0-runtime.log` 记录每只生成方向角度。
- 21:15 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `4BF86F7A3BD4DADB08C3152F4C00F57C90E463AA076F499BF0442DD3C252A463`。
- 成品反编译确认击退调用前不再存在 `Rad2Deg`。未启动游戏，等待复测。

## 2026-11-09 21:01 3B54.0改用原生表现与等分环形方向

- 撤除序号86刷怪中的通用
  `EnemySpawner.CreateWithAndInitInstantiatedEnemy` 包装，避免序号11式通用
  召唤效果。
- 所有波次改为直接使用序号86当前 `transform.position` 生成，移除
  `GetRandomSpawnPosition`。
- 以86指向玩家的方向为0°，按 `step=360°/count` 等分：
  `0, +step, -step, +2step, -2step...`。5只为
  `0/+72/-72/+144/-144°`；3只为 `0/+120/-120°`；1只为 `0°`。
- 生成后复用序号86原生 `givePath`吐射、成长缓动、`spitOutForce`击退、
  伤害倍率继承、房间/宝箱登记和刷怪音效。
- 成品反编译确认通用生成包装已移除，环形方向和原生表现字段调用均已编译。
- 21:01 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `EAD7F5BB485959D81353BF52AF3E54E2708D015D224D7BDCB86DA6ECB938FC2A`。
- 未启动游戏，等待策划实机验收表现与角度。

## 2026-11-09 20:10 固化编号敌人身份预检规范

- 将 `3B54.0` 的根因教训写入根目录和 `ModDev/AGENTS.md`：编号敌人强化前
  必须证明 `图鉴序号 -> Addressable Key -> Prefab -> m_Script -> 精确类`
  全链路，不能根据显示名或相近类名推断。
- `docs/agents/engineering-workflow.md` 新增详细执行步骤、完成标准、成品
  反编译核对、无效果诊断最低分层和事故样例。
- 新规范明确区分“构建或 Harmony 安装成功”与“运行时实际目标类型正确”，并
  要求首次复测前日志至少能区分：插件未加载、组件未创建、补丁未进入、业务门槛
  拒绝。
- 系统日志不可读时，必须先建立游戏进程直接写入 `.test-captures/` 的证据文件，
  不用重复实机试错替代诊断设计。

## 2026-11-09 20:05 3B54.0失败复盘

- 策划确认正确类型版“至少功能生效了”，但明确表示对本次任务完成质量不满意。
  记忆为部分通过，不记为正式验收。
- 问题本质：把图鉴序号、Prefab 名称和运行时 MonoScript 类名错误地视为同义。
  序号86实际使用 `EnemyBlueJellySpawner`，实现却长期补丁到真实存在但无关的
  `EnemyJellySpawner`。Harmony 安装成功和补丁列表完整因此具有欺骗性。
- 首要失误：实现前没有走完整的
  `图鉴序号 -> Addressable Key -> Prefab -> m_Script -> 类名 -> 方法/字段`
  链路；只根据相似类名和反编译结果推断，导致后续所有假设建立在错误身份上。
- 诊断失误：首版日志放在目标判断之后，补丁没进入时无法区分“未调用”和“被
  条件拦截”；可读运行日志加入过晚，又遇到 `Player.log` ACL 问题，反馈闭环
  不够紧。
- 方案失误：在根因未证明前先后尝试 Mono 内联、独立驱动器、资源签名等方案，
  增加了代码波动和策划的重复测试成本，属于用架构变化掩盖身份识别错误。
- 沟通失误：多次要求策划复测，却没有在第一次失败后先提供不依赖 Harmony 的
  启动心跳和可读证据；对“已授权自行测试”的环境限制说明较晚。
- 正确做法已经验证：直接从 Prefab 解析 MonoScript，随后由成品反编译确认
  Harmony 目标；该静态证据比构建成功和补丁数量更有诊断价值。
- 当前未完成：临时 `[DEBUG-3B54-*]`、项目内日志写入、部分通过状态下的正式
  三轮/减伤/离战验收，以及诊断清理。

## 2026-11-09 19:57 修正3B54.0目标类型

- 生命周期版运行日志只出现模块初始化，没有任何 `EnemyJellySpawner`
  Enable/Update 记录。
- 直接解析序号86 Prefab 的 MonoScript，确认实际脚本类为
  `EnemyBlueJellySpawner`；此前补丁目标 `EnemyJellySpawner` 虽然存在且能
  安装，但不是序号86运行时实例的类。
- 将本机制全部 ConditionalWeakTable、字段引用、方法参数和 Harmony 类型目标
  切换到 `EnemyBlueJellySpawner`。
- 成品反编译确认 `OnEnable`、`Update`、`SpawnEnemy` 三个补丁均绑定正确类型。
- 19:56 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `61EA4C3B116F67A0827BC1F2F68A29D06B3842685C3451AA191CE4CF5F5B9EC2`。
- 未启动游戏，等待正确类型版本实机验证。

## 2026-11-09 19:53 增加3B54.0生命周期心跳

- 资源签名识别版复测后，`.test-captures/3b54.0-runtime.log` 仍只有 19:38
  的独立驱动器初始化记录，没有新增 Enable 或 Update 记录。
- 这说明执行缺失发生得比对象识别更早，当前不能继续假设是 Harmony 条件判断。
- 新增三个不依赖 Harmony 的日志点：`Plugin.Awake`、序号86模块初始化、
  `EnemyJellySpawner.OnEnable` 最外层，统一写入项目内运行日志。
- 19:52 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `CDE3DA710D2BBD1A9A3A2EDB9A561BD55426339B81E4CEFDA8674A0EEBA22E29`。
- 下一步只检查日志最末出现了哪个生命周期标记，以区分 DLL 未加载、组件未创建
  或 Harmony 方法未执行。

## 2026-11-09 19:47 增加序号86资源签名识别

- 回退版实测仍为原生行为。独立驱动器测试的
  `.test-captures/3b54.0-runtime.log` 只有初始化记录，没有发现目标，说明
  序号86识别失败而非刷怪计时失败。
- Prefab 对比确认86和87共享 `EnemyJellySpawner`：86的 `spawnableEnemies`
  指向序号89 GUID，87指向序号85 GUID。
- 恢复上一版 `Update`/`SpawnEnemy` 拦截，同时在名称匹配失败时用
  “单一项且 GUID=序号89”识别86。
- 增加 `[DEBUG-3B54-UPDATE-ENTER]`，记录实际对象名、规范化名称、名称匹配、
  资源项数量和首项 GUID。
- 将 Enter/Enable 诊断同步写入项目内 `.test-captures/3b54.0-runtime.log`，
  避免再次受 Player.log 权限影响。
- 19:47 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `E17316B7C39A5F475E9CA5AAB73DF562EA3A9FCF55D1E8C194C12E13A9B594A7`。
- 未启动游戏，等待复测。

## 2026-11-09 19:42 按要求回退3B54.0到上一版

- 策划重启电脑后复测独立驱动器仍无效，要求回退到上一版重新确认，并怀疑
  当前环境有异常进程影响结果。
- 撤回独立扫描驱动器及其运行时文件诊断，恢复上一版 `Update` 拦截、
  `SpawnEnemy` 后备拦截、`OnEnable/OnDisable` 状态管理和现有临时日志。
- 19:41 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。
- 回退版插件 SHA-256：
  `24FBC9F6E07F0DFE2E7E9A8D08C920D370C08082FAEECA282488C386A4449329`，
  与上一版哈希完全一致，证明不是混合回退。
- 未启动游戏，等待策划复测。

## 2026-11-09 19:33 改用独立驱动控制序号86轮次

- 19:28 再次实测未生效。Player.log 更新时间正常但 ACL 拒绝诊断账号读取，
  无法取得该轮内容；结合19:03可读日志无 `EnemyJellySpawner.SpawnEnemy`
  补丁诊断以及连续失败表现，继续依赖该类 Harmony 方法入口不可靠。
- 改为插件 `Update` 驱动的独立控制器。每 0.2 秒扫描 `Health.team2` 中的精确
  序号86；首次发现时保存并把实例 `spawnableEnemies` 清空，关闭原生随机刷怪。
- 控制器自行维护下一轮时间，沿用玩家距离、视野、房间激活、传送/攻击状态和
  原生刷怪延迟，按 `89×5 -> 88×3 -> 90×1` 调用既有生成协程。
- 离战、敌人离开活跃集合、禁用和插件关闭时恢复原生刷怪列表。
- 新增 `.test-captures/3b54.0-runtime.log`，由游戏进程直接写入项目证据目录，
  避免 Player.log ACL 阻止后续诊断。
- 19:31 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `14A625A6F4689BCEF8ED29D23FD9628FA48BD9F5BFDFB16FE72A6A124C5ACE50`。
- 未启动游戏；等待正常 Steam 实机验证。

## 2026-11-09 19:13 将3B54.0刷怪拦截前移到Update

- 第二轮日志时间 19:03，确认诊断版 DLL 已加载，三个资源均成功加载，测试房
  对象名 `#86 Enemy Forest Jelly Spawner`，但无任何
  `[DEBUG-3B54-SPAWN]`，同时继续原生生成序号89。
- 排除资源、血战门控和对象名错误，判断 Mono 内联私有
  `EnemyJellySpawner.SpawnEnemy`，使已登记的 Harmony 方法补丁未实际截获
  运行时调用。
- 新增 `EnemyJellySpawner.Update` Prefix，在原生更新判断前检查刷新时间、
  玩家目标、距离和三个 Prefab；条件成立时启动固定轮次并设置
  `spawning=true`，使原生同一帧跳过随机刷怪。
- 19:14 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `24FBC9F6E07F0DFE2E7E9A8D08C920D370C08082FAEECA282488C386A4449329`。
- 已获授权尝试自行启动游戏，但当前工具进程无法以与 Steam 相同权限上下文
  启动，游戏报 `Steamworks is not initialized` 并退出；未记作实机验证。
- 下一步等待正常 Steam 启动后检查 `[DEBUG-3B54-UPDATE]` 和
  `Sequence 86 round spawning`。

## 2026-11-09 18:34 诊断 3B54.0 首轮实机仍走原版刷怪

- 策划反馈序号86仍与原版一样。读取本次 Unity 日志：
  `C:\Users\lenovo\AppData\LocalLow\Massive Monster\Cult Of The Lamb\Player.log`。
- 日志确认插件加载、`[3B54.0]` 初始化日志和
  `EnemyJellySpawner.SpawnEnemy` Harmony 补丁均存在。
- 测试房实际生成 `#86 Enemy Forest Jelly Spawner`，随后多次生成原生序号89
  `Enemy Forest Jellyfish Exploder Baby(Clone)`；没有任何
  `[3B54.0] Sequence 86 round spawning`，说明固定轮次前缀未真正启动。
- 日志同时确认启动期对序号88/90执行 `CreatePool(20, true)` 会早于
  `CameraManager` 初始化，导致大量 `Explosion.OnEnable()` 空引用。已移除
  启动期建池，改为首次对象池使用时按需实例化。
- 新增临时 `[DEBUG-3B54-ENABLE]` 与 `[DEBUG-3B54-SPAWN]` 日志，记录真实
  对象名、归一化名称、血战状态、刷怪/传送状态、玩家目标和资源句柄就绪结果。
- 18:33 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。诊断版
  插件 SHA-256：
  `14382F78DF46F9EE066250CC5D8A425C35EA960F0718CED2BE10B8B0A161820F`。
- 未启动游戏。等待策划第二轮测试，以新增日志区分是 Prefix 未被调用，还是
  `IsEnabled`、对象名、目标玩家、资源就绪条件提前退出。

## 2026-11-09 18:24 实现并构建 3B54.0 序号86强化

- 新建 `TASKS/3B54.0.md`，将策划要求落为独立验收任务。
- 静态确认序号86原生刷怪只有 `SpawnDelay()` 一条入口，Prefab 的
  `spawnableEnemies` 当前只挂序号89，原生随机数量为 `1-2`。
- 新增 `EnemyJellySpawnerStrengtheningMechanic`，精确替换序号86的
  `SpawnEnemy` 执行入口，固定循环 `89×5 -> 88×3 -> 90×1 -> 89×5`。
- 通过 Addressables GUID 预载序号88/89/90；序号88/90建立原生对象池，
  序号89继续使用 Prefab 原生预载对象池。
- 自定义轮次复用原生出生位置、敌人注册、战斗房间/宝箱登记、死亡计数、
  成长动画、掉落设置和刷怪冷却；第三轮完成后轮次索引回绕。
- 对序号86增加爆炸伤害90%减伤。只在 `Health.DealDamage` 最终即时结算、
  攻击类型为 `Heavy` 且 Attacker 带原生 `Explosion` 时乘以 `0.1`，避免延迟
  队列重复减伤。
- 离战、敌人禁用和插件关闭时取消自定义轮次；资源失败时回退原生随机刷怪。
- 自审发现原生 `TeleportIE` 可停止刷怪协程；移除独立“轮次进行中”状态门槛，
  改为读取原生 `spawning`，避免传送打断后永久阻塞后续刷怪。
- 18:24 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。
  安装插件 SHA-256：
  `E94A5D7E99389820719549551CBB00F1D0E9B7B9C6B501C94D918C2CCEFB0F71`；
  patcher 保持
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 安装 DLL 与 `obj/Release` 哈希一致；成品反编译确认三轮定义、资源键、
  回绕、最终结算减伤和资源失败回退已编译。
- 未启动游戏，等待策划实机验证轮次衔接、同屏数量、性能、爆炸减伤及离战恢复。

## 2026-11-09 09:36 重新提交并标记 v0.2.0

- 上一本地标签 `v0.2.0` 指向旧提交 `5c06caf`；本次将已验收的
  `3B51.0`、`3B51.1`、`3B52.0`、`3B52.1`、`3B52.2` 代码与验证记录，
  序号14保留敌人记录，以及 `3B53.0` 静态草案文档组成新的发布提交。
- 最新 Release 构建为 2026-11-09 00:10，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256
  `2B8F21FFA5687E017E3C1D6222B6AEC122A8964450F96B13135150F3B3A90F2F`。
- 发布提交标题继续使用“小怪部分强化”，本地注释标签 `v0.2.0` 将移动到该
  新提交。

## 2026-11-09 00:49 3B53.0 确定八向星形速度包络方向

- 策划提供八向星形最终弹幕草图，并说明由最外圈到最内圈子弹速度递减，目标是
  形成爆炸视觉。草图保存为
  `.scratch/3b53.0-final-pattern-sketch.png`。
- 将草图解释为速度包络而非逐点填充：五个阶段共享八向骨架，内层慢、外层快，
  速度偏差把图案向外拉开形成星形爆裂。
- 推荐五层相对速度由内到外为
  `0.40 / 0.55 / 0.70 / 0.85 / 1.00`，统一从中心外 `0.65-0.75` 的安全
  半径发射；第一次连锁启用最内慢层，第五次启用完整五层。
- 共享首次连锁确定的方向旋转，保持前四阶段是最终形态的严格子集。
- 当前仍为静态设计建议，未修改运行时代码、未构建、未启动游戏。

## 2026-11-09 00:42 3B53.0 改为五阶段减法结构

- 策划提出第五次连锁爆炸作为弹幕最终形态，前四次只对最终形态做减法。
- 将该思路记录为 `3B53.0` 优先结构：每次爆炸依次启用第1至第5弹幕层，
  第五次及以后保持完整最终形态。
- 每一阶段只新增层，不修改已有层的角度、速度、伤害或行为；随机旋转种子在
  第一次连锁建立时固定，确保前四阶段是同一最终图案的严格子集。
- 建议最终形态由基础缺口环、交错慢环、反向旋转环、短瞄准扇形和最终收束层
  组成；先平衡完整第5层，再自然削减前四层。
- 本记录仍为静态设计建议，未修改运行时代码、未构建、未启动游戏。

## 2026-11-09 00:38 静态分析3B53.0 序号88/89/90连锁弹幕

- 新建 `TASKS/3B53.0.md`，仅做静态分析与方案建议，不修改运行时代码。
- 确认88/89/90全部使用 `EnemyExploder`；原版连锁由爆炸对范围内Team2造成
  `Heavy` 伤害，使其他Exploder进入自己的原生爆炸倒计时。
- 爆炸Attacker是 `Explosion` 对象，公开入口 `GetOrigin()` 可取得上一只爆炸
  敌人的Health，因此可沿因果链传播ChainState，而不是按时间或房间敌人数量猜。
- Prefab参数：88 `0.75s/6/1.5`，89 `0.75s/2/2.0`，90
  `0.60s/8/3.0`（引信/对敌伤害/半径）。
- 推荐首版弹数 `Clamp(2 + 已发生爆炸数, 3, 11)`，每次真实爆炸生成整圆环弹，
  使用原生 `ArrowTurrets` 投射物，初始半径 `0.65-0.75` 形成中心安全区。
- 建议投射物速度 `5.0`、伤害 `0.5`、无追踪；需策划确认弹数、形态、伤害和
  首炸是否发射。
- 未启动游戏、未构建、未修改代码。

## 2026-11-09 00:26 验收关闭 3B52.2

- 策划明确反馈“验收3B52.2”。
- 将 `TASKS/3B52.2.md` 标记为策划实机验收通过并关闭。
- 本次验收覆盖84 `60°/s` 制导、85爆炸半径 `3.0`、85冲刺速度 `0.4`、
  85首次冲刺前不自爆，以及玩家反击引爆85时使用全伤阵营并实际伤害玩家。
- 当前安装插件保持00:10构建，SHA-256：
  `2B8F21FFA5687E017E3C1D6222B6AEC122A8964450F96B13135150F3B3A90F2F`。
- 当前没有进行中的玩法任务；`3B49.0` 尾迹和 `3B48` 系列继续暂停。

## 2026-11-09 00:10 修复3B52.2 85前摇自爆与反击爆炸无伤

- 第二轮实机反馈：spawn出的85在首次冲刺前抽搐两下后自爆；玩家在冲刺中
  击爆85时，爆炸对玩家无伤害。
- 前摇自爆根因：85预热阶段仍会被原生近距爆炸倒计时调用
  `WithinDistanceOfTarget()`，测试房在玩家位置生成时尤其容易触发。
- 新增85首次冲刺前保护：`OnEnable` 重置、`ChargeAtTarget` 标记首次冲刺
  已开始；首次冲刺前 Prefix 跳过 `WithinDistanceOfTarget()` 的爆炸结算。
- 反击无伤根因：原生 `EnemyExploder.OnHit` 设置 `isHit=true`，
  `Explode()` 因此使用 `Health.Team.PlayerTeam`，不会伤害玩家。
- 85反击引爆前将 `isHit` 恢复为 `false`，使原生 `Explode()` 使用
  `Health.Team.KillAll` 全伤阵营；异常时恢复原值，84不受影响。
- 2026-11-09 00:10 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `2B8F21FFA5687E017E3C1D6222B6AEC122A8964450F96B13135150F3B3A90F2F`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认前摇拦截、冲刺后放行、`isHit=false` 和
  `explosionTeam=KillAll` 路径均已编译。未启动游戏，等待策划复测。

## 2026-11-08 23:54 修复3B52.2 85抽搐/提前爆炸并降速

- 策划实机发现85出现异常抽搐和提前爆炸，并要求将85冲刺速度降低20%。
- 根因是3B52.1玩家来源过滤中的
  `PlayerFarming.GetPlayerFarmingComponent(attacker)`：该方法对任何非玩家对象
  都会回退返回 `PlayerFarming.Instance`，于是敌方、陷阱等伤害被误判为玩家
  反击，触发 `AttackEnd/Explode`。
- 已删除宽松回退。当前只接受直接 `PlayerFarming`、飞斧/飞刀明确 owner、
  以及 `Bullet` 的明确玩家 spell owner；不再把任意攻击者映射到1P。
- 新增85专用冲刺速度管理：`chargeSpeed` 按原生值乘 `0.8`，当前
  `0.5 -> 0.4`；保存原生值并在离战、禁用、插件关闭时恢复。
- 85爆炸半径 `3.0` 和84 `60°/s` 制导保持不变。
- 2026-11-08 23:54 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `ECE645C1AE06471BC9A2078A729A756C62F0D06539D10F14B21EC79C6E6621EE`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认85 `chargeSpeed×0.8`、半径 `3.0`、60°制导和受击过滤修复
  均已编译。未启动游戏，等待策划复测抽搐/提前爆炸与降速手感。

## 2026-11-08 23:47 实现 3B52.2 制导强化与85爆炸扩大

- 策划验收 `3B52.1`，将任务标记为已通过并关闭。
- 新建 `TASKS/3B52.2.md`。为补偿3B52.1反击中断，将84冲刺最大制导速度
  从 `30°/s` 提升到 `60°/s`。
- 84继续保留3B52.0的首帧制导、原生冲刺速度、3B52.1中断和
  `0.35/0.22s` 反向短击退。
- 序号85 Prefab 原生 `explosionRadius=1.75`。新增实例级半径管理，只在血战
  的精确85实例中覆盖为 `3.0`，保存原生值并支持离战、禁用和插件关闭恢复。
- 85扩大范围只影响爆炸覆盖，不增加爆炸伤害；反击引爆、碰撞引爆和同实例
  其他原生爆炸入口共用该半径。
- 2026-11-08 23:47 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `EBCFD3523D8F7956E4B280B1E3B9F5251E1C84D8E3DF8048113F75E815079346`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认 `60°/s`、`explosionRadius=3.0`、精确目标过滤和原生半径
  恢复均已编译。未启动游戏，等待策划确认84可躲性与85反击引爆命中率。

## 2026-11-08 23:41 实现 3B52.1 序号84/85冲刺受击响应

- 策划验收 `3B52.0`，将该任务标记为已通过并关闭。
- 新建 `TASKS/3B52.1.md`。84冲刺期间受到玩家普通攻击或重击时中断并反向短
  击退；85在同等条件下立即爆炸。
- 两者共用 `EnemyJellyCharger.OnHit` 和 `chargeAttacking`。新增 OnHit
  Postfix，只在血战、精确84/85且冲刺状态中处理玩家武器伤害。
- 玩家来源覆盖直接 `PlayerFarming`、飞斧 owner、飞刀 owner，以及枪械
  `Bullet` 的玩家 spell owner；敌方、元素与持续伤害不进入。
- 84调用原生 `AttackEnd()` 后执行 `DoKnockBack(player, 0.35f, 0.22f,
  false)`，向攻击玩家反方向短距离弹开。
- 85调用原生 `AttackEnd()`；`canExplode=1` 分支立即调用原生
  `Explode()`，不等待0.4秒倒计时。
- 首轮构建只发现 `ThrownDagger` 没有公开 `playerFarming` 字段；已按实际
  `GetOwner()` API 修正，随后构建通过。
- 2026-11-08 23:41 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `505483B92882E7EB58C52B76E6A8701813AD8C9E72719DBBB0E04133FF0D1D37`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认原生 AttackEnd、84短击退、85即时爆炸分支和玩家武器来源
  过滤均已编译。未启动游戏，等待策划用普通攻击和重击分别测试84/85。

## 2026-11-08 23:29 修复 3B52.0 冲刺首段无制导

- 策划实机反馈序号84/85冲刺前段没有明显制导。
- 静态核对原生顺序：`EnemyJellyCharger.Update` Prefix 在
  `ChargeAtTarget` 将 `chargeAttacking` 置真之前执行，因此进入冲刺的首个
  Update 不满足制导条件；后续 Update 才生效。
- 原 `18°/s` 在84/85很短的冲刺距离内可见修正也偏小。
- 新增 `EnemyJellyCharger.ChargeAtTarget` Postfix，在原生设置
  `chargeAttacking=true`、锁定八方向并启动动画后立即执行首次弱制导；同一
  Update 后续的原生 `base.move()` 会使用修正后的朝向。
- 将最大转向速度从 `18°/s` 调整为 `30°/s`，仍保留有限转向和可躲闪空间。
- 2026-11-08 23:29 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `664318DC2D471930D7F76B2B59FE17712398FEEF639904995B4278A6152A5CEC`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`。
- 成品反编译确认 `ChargeAtTarget` Postfix 和 `30°/s` 已编译；没有写入原生
  冲刺速度字段。未启动游戏，等待策划复测首段响应和可躲闪性。

## 2026-11-08 23:20 实现 3B52.0 序号84/85冲刺弱制导

- 新建 `TASKS/3B52.0.md`。序列84/85分别为 `Enemy Forest Charger` 和
  `Enemy Forest Exploding Charger`，两者 Prefab 均使用
  `EnemyJellyCharger`。
- Prefab 核对：84 `chargeSpeed=0.3`、85 `chargeSpeed=0.5`，两者
  `chargeTime=1.5`；预热阶段由原生 `followPercentage` 控制锁定。
- 原生 `EnemyJellyCharger.Update` 在 `chargeAttacking=true` 后不再瞄准，
  只按锁定朝向和 `chargeSpeed` 调用原生移动。
- 新增 `EnemyJellyCharger.Update` Prefix。在血战、序号84/85、
  `chargeAttacking=true` 且目标为存活玩家时，以
  `Mathf.MoveTowardsAngle` 最多按 `18°/s` 修正
  `state.facingAngle/LookAngle`。
- 制导不写入原生 `speed`、`maxSpeed`、`moveVX`、`moveVY`、
  `chargeSpeed`、碰撞或爆炸字段；预热、伤害、冷却和结束流程不变。
- 增加目标、开始角、最大角速度和实际修正角日志；目标丢失、禁用、离战和
  插件关闭时清理状态。
- 2026-11-08 23:20 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `B4F47C9FD3973E8E6546F5212A5A6E0A5EF65746E1672100E24D61375E2332C4`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`；
  安装 DLL 与构建产物哈希一致。
- 没有启动或操作游戏；等待策划实机确认84/85的弱制导幅度、可躲闪性和
  爆炸冲刺表现。

## 2026-11-08 23:01 验收关闭 3B51.1

- 策划明确反馈“任务3B51.1验收完成”。
- 将 `TASKS/3B51.1.md` 标记为策划实机验收通过并关闭。
- 本次验收覆盖序号83双波尖刺、两波额外间隔 `0s`、第一波顺时针
  `10°/20°/30°/40°/50°`、第二波逆时针同等偏移，以及第二波结束后立即入土。
- 当前安装插件保持 22:57 构建，SHA-256：
  `B567579A74971F914526D4D662D6A09D17B1AA0091529A7BFD938D3C5E5756B3`。
- 当前没有进行中的玩法任务；`3B49.0` 尾迹和 `3B48` 系列继续暂停。

## 2026-11-08 22:57 优化 3B51.1 偏转角度与双波节奏

- 按策划要求将每向第2至第6根的偏移角度从 `5°/10°/15°/20°/25°` 扩大为
  `10°/20°/30°/40°/50°`；第一波顺时针，第二波逆时针。
- 两波之间的额外等待由 `1.0s` 改为 `0s`。第二波在第一波原生协程完成后
  立即开始，但两波自身仍保留原生攻击前摇、动画和逐枚生成时序。
- 双波全部结束后，序号83实例的原生 `MoveDelay` 从原来的 `1.5s` 覆盖为
  `0s`；下一帧进入原生消失/入土流程。实例保存的原生值仍会在离战、禁用和
  插件关闭时恢复。
- 2026-11-08 22:57 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `B567579A74971F914526D4D662D6A09D17B1AA0091529A7BFD938D3C5E5756B3`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`；
  安装 DLL 与构建产物哈希一致。
- 成品反编译确认 `WaveInterval=0`、`ClockwiseOffsetPerSpike=10`、
  `BurrowWaitSeconds=0`、`lastOffset=±50°` 和原生值恢复路径均已编译。
- 没有启动或操作游戏；等待策划确认瞬发衔接、扇面视觉和立即入土手感。

## 2026-11-08 22:51 实现 3B51.1 序号83双波偏转尖刺

- 策划验收 `3B51.0`：六向每向6枚、`1.5s` 入土等待和相关对象池表现通过；
  将 `TASKS/3B51.0.md` 标记为已通过并关闭。
- 新建 `TASKS/3B51.1.md`。新要求为一次尖刺攻击连续释放两波，间隔
  `1.0s`；第一波第2至第6根顺时针递增 `5°`，第二波逆时针递增。
- 使用原生 `SpawnSpikesInDirectionsIE` Postfix 包装第一波协程，结束后等待
  `1.0s`，再通过原生私有方法入口创建并运行完整第二波。
- 第二波调用使用实例级 `BypassTwoWaveWrapper` 防递归标记，防止再次套用
  双波包装。
- 每根尖刺保持原生径向距离 `index × 1.1`；`index=0` 的第一根位于破土点，
  后续位置按 `±index × 5°` 旋转。第一波使用负角度表示顺时针，第二波使用
  正角度表示逆时针。
- 每次攻击的两波分别读取原生随机六向起始角；每波内部各自的偏转方向固定。
- 2026-11-08 22:51 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `73941CBDF7BBC1B82446EBBEC9C2ED6D622EFAC05F9CF8BB9E434F2BAD8923E5`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`；
  安装 DLL 与构建产物哈希一致。
- 成品反编译确认两波包装、`1.0s` 间隔、防递归标记、私有原生波次入口、
  `±5°` 步进、原生径向距离和 `[3B51.1]` 波次日志均已编译。
- 没有启动或操作游戏；等待策划确认双波节奏、正反偏转画面、连续对象池
  复用以及第二波结束到入土等待的衔接。

## 2026-11-08 22:36 实现 3B51.0 序号83六向尖刺

- 新建 `TASKS/3B51.0.md`。策划要求序号83
  `Enemy Forest Burrowing Spiker Worm Variant` 破土后六向尖刺由当前表现
  提升为每向6枚，并把尖刺释放后到重新入土的等待缩短50%。
- 从 Addressable Bundle 核对 Prefab：`circleSpikeAmount=6`、
  `circleDelayBetweenSpikes=0.1`、`circleDistanceBetweenSpikes=1.1`、
  `circleSpikeDistance=3`、`MoveDelay=3.0`；对应脚本为
  `EnemyWormTurret`。
- 原生 `SpawnSpikesInDirectionsIE` 以随机起始角生成六向，每个方向调用
  `ShootSpikesInDirectionIE`；后者从破土位置出发并调用原生
  `GetSpawnSpike()` 创建 `EnemyBurrowingTrail`。
- 新增序号83专用 Harmony 前缀替换每个方向的尖刺协程：继续调用原生
  `GetSpawnSpike()`，保留原方向、1.1 间距和 0.1 间隔，每向循环固定为
  6枚。
- 新增实例级 `MoveDelay` 状态，血战时设置为原生值50%；当前对应
  `3.0s -> 1.5s`。离战、禁用与插件关闭时恢复，其他
  `EnemyWormTurret` 不受影响。
- 首轮 Release 构建先后暴露 `HashSet` 被按列表索引和精简项目缺少
  `System.dll` 引用的问题；改用项目现有敌人机制采用的 `List` 后通过。
- 2026-11-08 22:36 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。安装插件 SHA-256：
  `5895A71AF9465BC68C13D820DAAE8C0E191E3426DAE5A0F45F01B40C19BA47E2`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`；
  构建产物与安装 DLL 哈希一致。
- 成品反编译确认精确目标匹配、六向日志、`ShootSpikesInDirectionIE`
  替换、6枚循环、`0.5` 倍率、原生方法回退及所有恢复入口均已编译。
- 没有启动或操作游戏；等待策划实机确认每向6枚、间距、对象池压力和
  入土提速。

## 2026-11-08 22:21 再次压缩当前交接

- 将 `HANDOFF.md` 从 `75` 行压缩到当前精简版本，删除已验收任务的重复实现
  细节和暂停系列的完整参数，只保留当前状态、关键验收基线、构建/Git 状态、
  下一步和不可违反的操作规则。
- 保留序号14 `Enemy Forest Wizard` 的“游戏内未使用、Prefab 与测试房入口
  继续保留”决定。
- 详细机制继续放在对应 `TASKS/` 文档、`VERIFICATION.md` 和本工作日志中。

## 2026-11-08 22:19 标记序号14为保留敌人

- 策划将图鉴序号14 `Enemy Forest Wizard` 暂时标记为“游戏内未使用”，但要求
  保留 Prefab 和测试房生成入口，供以后开发新机制敌人时复用。
- 核对 Prefab 字段：使用 `EnemySummoner`，`Summon`、`FireBalls`、`Mortar`、
  `HealOthers` 均为关闭状态，召唤列表为空，单独生成时只有周期传送和近身
  逃离传送。因此当前无攻击行为是原版配置，不是测试房或 3BMod 回归。
- Prefab 的 `MinionProtector` 单独生成时保护目标为空，可能产生空引用；正式
  编组若补充目标，需在恢复该敌人时另行核对。
- 以后开发该敌人的新机制时，从空白攻击设计开始，不沿用当前传送行为作为成品
  基线，也不未经策划决定直接投入正式关卡。

## 2026-11-08 21:31 准备提交 v0.2.0

- 按策划要求将版本号统一升级为 `0.2.0`：插件与 patcher 的
  `BepInPlugin`、项目版本、AssemblyVersion、FileVersion、
  AssemblyInformationalVersion 和 README 当前版本全部同步。
- 将 `.scratch/` 与 Office `~$*` 临时锁文件加入 `.gitignore`，不纳入提交。
- 2026-11-08 21:31 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `2DE385542D7236E9CC6558EA840AB3262C4144C5E1DD033DA6CA5427EFF39896`；
  patcher SHA-256：
  `A5CDD628D4E17B3EF4AD21361522C84F84A0382E76AAFBC82B6C20BA2754141F`；
  构建产物与安装 DLL 哈希一致。
- 成品确认插件与 patcher 的 `BepInPlugin` 和程序集版本均为 `0.2.0`。
- 提交记录使用策划指定标题“小怪部分强化”。

## 2026-11-08 21:28 压缩当前交接

- 将 `HANDOFF.md` 从 `109` 行压缩到 `72` 行，保留当前可执行状态、3B50.0
  验收基线、当前构建哈希、3B49.0 暂停项、3B48 暂停摘要、Git 状态、风险和
  操作规则。
- 删除已验收任务的详细实现过程与暂停实验完整参数；这些内容继续保留在对应
  `TASKS/` 任务、`VERIFICATION.md` 和本工作日志中。
- 新对话入口保持不变：先读 `HANDOFF.md`、`DECISIONS.md`、
  `VERIFICATION.md`，再只读当前活动任务；历史细节按关键词查询本文件。

## 2026-11-08 21:21 验收关闭 3B50.0

- 策划明确回复“3B50任务验收”。
- 将 `3B50.0` 标记为策划实机验收通过并关闭任务。
- 本次验收覆盖锤重击原生半径 360° 判定、速度加成归零后伤害体消失、
  高于本次伤害时 33% 概率保留 0.01 生命、暴击双承伤不补杀，以及主菜单
  测试房间入口恢复。
- 当前安装插件仍为 21:15 构建，SHA-256
  `8AEE54B0250973C4999AECAF7DABD4553EFABEC9A455179265AC77FA3D81FD67`。
- `3B49.0` 继续暂停，箭尾问题没有因本次验收而重新开启。

## 2026-11-08 21:15 修复 3B50.0 Harmony 状态参数导致测试房消失

- 策划反馈 20:56 版本主菜单测试房入口消失。启动日志保存为
  `.test-captures/3b50.0-main-menu-missing-player.log`，SHA-256
  `1EBC8C6935F1DB760662AC9230FB9B83F2A7F7D164F7112050BB67DF0F33D244`。
- 日志根因：`Health.DealDamage` Prefix/Postfix 使用自定义状态参数名
  `preserveAtPointZeroOne`，Harmony 报参数不存在并安装失败；
  `EnsureRuntimeInitialized` 捕获后回滚，导致测试房按钮注入没有执行。
- 将 Prefix `out` 参数和 Postfix 输入参数改为 Harmony 保留名 `__state`，
  0.01 生命逻辑不变。
- 2026-11-08 21:15 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。
- 当前安装插件 SHA-256：
  `8AEE54B0250973C4999AECAF7DABD4553EFABEC9A455179265AC77FA3D81FD67`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`；
  安装 DLL 与 `obj/Release` 产物哈希一致。
- 成品程序集确认 Prefix `out bool __state` 与 Postfix `bool __state` 已编译。
- 未启动游戏；等待策划重启确认测试房入口恢复，再继续 3B50.0 机制测试。

## 2026-11-08 20:56 实现 3B50.0 锤重击 360° 与 0.01 生命

- 新建 `TASKS/3B50.0.md`，将旧的“33% 秒杀”替换为“当前生命高于本次重击
  伤害时，33% 概率只保留 0.01 生命”。
- 只读核对原生 `PlayerWeapon.AttackDealDamage`、`Swipe.Init`、
  `Health.DealDamage` 和释放速度曲线，确认原生半径来自
  `RangeRadius × RangeMultiplier`，速度加成在约 `0.4472136s` 归零。
- 新增 `HammerHeavy360DamageMechanic`：仅接管 Hammer 重击原伤害体，保留
  原生半径，禁用扇形 Collider，添加以玩家为圆心的圆形 Collider，并让
  伤害体持续到速度归零点。
- 概率机制继续使用 `Health.DealDamage` 前缀，但增加 `CurrentHP > Damage`
  条件。成功分支添加原生 `NonLethal` 并在 Postfix 精确设置 `HP=0.01`；
  同次攻击后续暴击承伤被压制。
- Boss/小 Boss 排除、同次攻击目标去重、非血战回退和离战/插件关闭清理保持。
- 2026-11-08 20:56 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。
- 当前安装插件 SHA-256：
  `9EF94B65458DED6437C03999B8485FC3E04AB81AF4593FF745318D2D383145CE`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`；
  安装 DLL 与 `obj/Release` 产物哈希一致。
- 成品程序集确认 `Swipe.Init` 前后置补丁、圆形 Collider、
  `0.4472136s` 清理、33% 概率、`NonLethal` 和 `HP=0.01` 已编译。
- 未启动或操作游戏；当前只记录实现和构建证据，等待策划实机验收。

## 2026-11-08 20:32 3B49.0 按策划要求暂停

- 策划实机反馈 20:27 安装版箭尾特效仍然存在问题。
- 策划明确要求先停止修改；立即停止代码、构建和追加测试步骤。
- 20:27 版不能视为通过。已通过的召唤四槽、逐槽补位和三向箭机制保持记录，
  未解决的箭尾问题继续明确保留。
- 当前任务暂停，没有进行中的代码工作；恢复前必须得到策划重新授权并先取得
  新的症状证据，不得继续猜测组件或参数。

## 2026-11-08 20:27 3B49.0 纠正为清理全部 AraTrail

- 策划复测 20:21 版后仍看到首箭正常、复用后异常；最新完整日志保存为
  `.test-captures/3b49.0-post-clear-player.log`，SHA-256
  `4603723E4BD0A213828997BC9BC67332A6812B327AD73F16D6F59946C8024064`。
  日志确认 `Projectile.OnEnable` 补丁已加载。
- 逐字段读取 `Arrow_Hitback` Prefab 后发现先前判断需要纠正：两个
  `TrailRenderer` 在 Prefab 中均 `m_Enabled=False`，上一版清理没有作用于
  实际可见尾迹。
- 实际尾迹是两个 `Ara.AraTrail`：`Arrow Image/Bullet_Tail` 上一个启用实例，
  根节点 `Bullet_Tail` 上另一个实例。原生 `Projectile.OnEnable` 只清理
  `Projectile.Trail` 指向的单个 `AraTrail`，复用时会留下另一实例的历史顶点。
- 将 `ClearPooledArrowTrails` 改为遍历全部 `Ara.AraTrail` 并调用
  `Clear()`；仍只匹配血战与精确 `Arrow_Hitback`，不写颜色、材质、宽度、
  时长、Shader、启用状态或角度。
- 2026-11-08 20:27 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。
- 当前安装插件 SHA-256：
  `0DCF753225F322021DD82D16D18141450AB4D8A38BFD815479ED1ACDE84C9D79`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`；
  安装 DLL 与 `obj/Release` 产物哈希一致。
- 成品程序集确认 `Projectile.OnEnable` 后置补丁和
  `GetComponentsInChildren<Ara.AraTrail>(true)` 已编译；等待策划复测。

## 2026-11-08 20:21 3B49.0 定位并修复 Arrow_Hitback 池化尾迹

- 策划复现顺序：序号3第一支箭正常，后续箭异常；同场序号11首批三向箭即
  异常。该模式把根因锁定到对象池复用，而不是三向箭角度或尾迹参数。
- 本次完整 `Player.log` 保存为
  `.test-captures/3b49.0-pool-reuse-player.log`，SHA-256
  `114F09A80F4498F0360058D13F856D91FAA5BB683C6E91EA0428BD6B5A4404C1`。
  日志中除既有 `SkeletonAnimationLODGlobalManager.Update()` 空引用噪声外，
  没有新的 `AraTrail`、`TrailRenderer` 或投射物异常。
- 原生 `ObjectPool.Spawn` 对复用对象先设置父级/局部位置再
  `SetActive(true)`，随后 `Projectile.OnEnable` 只对 `Trail`/`AraTrail`
  执行 `Clear`。
- UnityPy 检查 `79fb1863c058043e0c71bff2b034f0fe.bundle` 中的
  `Arrow_Hitback`，确认层级包含两个 `TrailRenderer`：
  `Arrow Image/Bullet_Tail` 与根节点下的 `Bullet_Tail`。这两个组件不受原生
  `Projectile.OnEnable` 清理，复用后保留旧顶点，符合首箭正常、后续异常的
  症状。
- 新增 `Projectile.OnEnable` 后置补丁：仅在血战启用且对象名精确为
  `Arrow_Hitback` 时，获取包括未激活子节点在内的全部 `TrailRenderer` 并
  `Clear()`。不写颜色、材质、宽度、时长、Shader 或角度。
- 2026-11-08 20:21 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。
- 当前安装插件 SHA-256：
  `4F10674675A076F66AFCFD67BF846525F1DFACA6A279B67D1A60E42C174D0694`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`；
  安装 DLL 与 `obj/Release` 产物哈希一致。
- 成品程序集确认精确名称判断、`GetComponentsInChildren<TrailRenderer>(true)`
  与 `Clear()` 已编译；召唤四槽、`DoSummon`、`±30°` 和离战清理保持。
- 等待策划复测序号3连续箭和序号11首批三向箭，当前不得记为通过。

## 2026-11-08 20:11 3B49.0 删除重复尾迹干预

- 策划实机确认四槽召唤、死亡补位、三向箭和命中流程均无问题；唯一未通过项
  是箭尾特效与原版不同。
- 只读反编译原生 `EnemySummoner.HandleAnimationStateEvent` 和
  `Projectile.OnEnable`：原生单发路径只执行对象池生成、设置位置和角度；
  `Projectile.OnEnable` 本身已经清空并重新启用 `AraTrail`。
- 因此前两版在生成后下一帧再次清空、重建尾迹属于重复干预，会改变原生尾迹
  首帧时序。该路径是当前唯一已证实的代码行为差异。
- 删除 `ResetArrowTrailAfterSpawn`、普通弓手 `ShootSingleArrow` 补丁、
  `LQ_Trail` 写入和所有尾迹状态操作。三支箭恢复为只设置原生
  `Position/Angle/team/Owner`。
- 2026-11-08 20:11 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。
- 当前安装插件 SHA-256：
  `A6C2082B3BBCCEFC5C5AD60502D8454EF569A86E34A95681335AFDC44CD2030C`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`；
  安装 DLL 与 `obj/Release` 产物哈希一致。
- 成品程序集确认尾迹重建和普通弓手补丁已消失，四固定槽、特殊 `DoSummon`
  、`±30°`、原生事件补丁和离战清理仍在。
- 当前不再允许通过改颜色、宽度或纹理参数继续猜测；等待策划重测原生尾迹。

## 2026-11-08 19:55 3B49.0 收回尾迹视觉试验并重建

- 复核发现 19:06-19:38 的连续截图对照没有写回任务检查点，且源码在 19:36
  额外加入了 `MultiShotSpawnOffset`、自定义 `LQ_Trail` 渐变/宽度/纹理模式和
  普通弓手出生点前移。
- 这些试验影响所有普通弓手的箭尾外观，超出 `3B49.0` 保持原生尾迹的规格，
  也没有策划验收；继续围绕截图调颜色和线宽收益很低，因此停止该视觉路线。
- 收回 19:36 试验，恢复既定方案：生成位置设置后的下一帧清空并重建原生
  高质量 `AraTrail`，同时关闭低质量 `LQ_Trail`；保留召唤四槽、逐槽补位、
  三向箭和离战清理。
- 19:06-19:38 的游戏画面仅作为助手侧视觉排查材料，不作为策划实机验收。
- 2026-11-08 19:55 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。
- 当前安装插件 SHA-256：
  `96FDF395997613EA3AD37E53221954E5B789F3601CC923E2FA0958E006A5C9DE`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`；
  安装 DLL 与 `obj/Release` 产物哈希一致。
- 静态核对确认 19:36 的实验参数已移除，四固定槽、`DoSummon` 替换、
  `±30°`、下一帧尾迹清理和离战清理仍在。
- 当前修正版等待策划复测，状态不得写成已通过。

## 2026-11-08 18:53 3B49.0 固定召唤槽与箭尾排查

- 策划明确序号11固定为 1 弓箭手、1 巡林者、2 剑士，共四个独立槽位；击杀
  某只召唤物后应补回该槽对应类型。
- 将上一版顺序队列改为四槽状态机，每个槽保存 `Pending/Occupant`。召唤物
  死亡回调清空自身槽，后续 `DoSummon` 每轮最多补两个空槽。
- 三向箭未直接写入 `AraTrail`、尾迹材质或尾迹宽度。对比原版路径后，当前
  唯一相关差异是 `Arrow_Hitback` 同帧多次从对象池启用，而
  `Projectile.OnEnable` 在调用方设置位置前就启动尾迹。
- 增加仅针对 `Arrow_Hitback` 的下一帧尾迹清空与重建，并关闭低质量
  `LQ_Trail`；普通弓手与序号11共用该修复。
- 2026-11-08 18:53 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。
- 当前安装插件 SHA-256：
  `68B7A55A803D5BAF289F2C7F03F18A177B995A438A6F9E42E7355B9FE0CE241F`；
  与 `obj/Release` 构建产物一致。
- 尚未实机；等待策划验证逐槽补位、普通弓手尾迹、序号11三向箭尾迹和
  `30°` 偏移。

## 2026-11-08 18:40 3B49.0 实机反馈修正

- 策划实机反馈序号11可达到 4 只召唤物，但组成为 3 只原版弓箭手和
  1 只巡林者；同时要求左右箭偏移由 `15°` 改为 `30°`。
- 核对上一轮 `Player.log`：三向箭日志正常，但没有任何
  `Forest Summoner queue armed` 记录。
- 失败日志保留在
  `.test-captures/3b49.0-prev-queue-failure-2026-11-08.log`，SHA-256
  `3CF47F12B4F92E8572CB133E2C8B21FC8CFA20B552A280429503DED1DADDE923`。
- 根因一：`OnEnable` 时 `Health.CurrentHP` 仍为 0，`ShouldApply` 的当前血量
  条件跳过了召唤列表覆盖。
- 根因二：原生 `DoSummon` 从 `EnemyList` 中有放回随机选择，即使目录生效也
  不保证两只剑士出现。
- 已移除首次应用时的当前血量条件，并新增序号11专用 `DoSummon` 替换。
- 召唤改为无放回顺序队列：弓箭手、巡林者、剑士、剑士；消费完四只后循环。
- 三向箭左右偏移改为 `30°`。
- 2026-11-08 18:39 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。
- 修正版安装插件 SHA-256：
  `A0E1DE162064F05A2EAA383CA7E9406770F8DAB5377137B5056E9564D39FD314`；
  与 `obj/Release` 构建产物一致。
- 修正版尚未实机，等待策划复测固定召唤顺序和 `30°` 三向箭。

## 2026-11-08 18:33 3B49.0 序号11双剑士召唤与三向箭

- 新建 `TASKS/3B49.0.md`，确认目标为 `Enemy Forest Summoner`，不扩展至
  序号7或其他 `EnemySummoner`。
- 从 Addressables 资源确认原召唤列表为 `Enemy Forest Archer` 与
  `Enemy Forest Scout - Scout Spawn` 两项，原最大同时存活数为 2。
- 新增 `EnemyForestSummonerVolleyMechanic`：运行时复制原召唤列表并追加两个
  序号12 `Enemy Forest Swordsman` GUID 条目，最大同时存活数改为 4。
- 自定义行动循环逐项保留原召唤、火球、迫击炮、治疗和传送计时逻辑，只改变
  召唤存活上限；离战或对象禁用时恢复原列表。
- `Fireball` 动画事件改为生成三支原生箭：中心瞄准事件时玩家位置，左右各
  `15°`。
- 2026-11-08 18:32 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`。
- 安装插件 SHA-256：
  `D157797B3573E4E3C350367EFF232E2F1CB737E74D2C9DD433576FD36A315669`；
  与 `obj/Release` 构建产物一致。
- 状态保持未验证；尚未启动游戏，等待策划在测试房实机检查召唤数量、三向箭
  视觉与命中、离战恢复和对象池复用。

## 2026-10-31 17:10 历史交接快照

# BloodyBattleBalance（3BMod）历史交接快照

最后更新：2026-10-31 17:10（Asia/Shanghai）

这段内容保留了当时“3BMod开发-6”中断后的完整交接快照。
文中的“新对话应先读完本文件”等联系上下文只代表当时流程，已经由顶部新的
分文件流程取代；当前操作规则以 `HANDOFF.md`、`DECISIONS.md`、
`VERIFICATION.md` 和活动任务文档为准。

## 1. 项目角色与方向

- 用户是游戏设计师和创意决策者。
- 助手是大肥鱼，负责实现、测试和如实报告风险。
- 项目名称：`BloodyBattleBalance`，简称 `3BMod`。
- 长期方向：提高敌人威胁、加入新武器机制、整体提高游戏难度。
- 目前仍未实现正式玩法层面的敌人强化或新武器系统。
- 当前主要工作围绕测试房间、七种原生武器和原生无限血量假人。

### 永久双输入要求

Steam 键鼠和手柄必须同时可用，这不是可选兼容层。

- 所有自定义菜单、弹窗、提示和交互都必须有键盘/鼠标路径与手柄路径。
- 优先复用游戏已有的 `UINavigator`、输入抽象、`Selectable` 和提示系统。
- 不得留下鼠标专属操作、键盘专属操作、卡焦点、错误图标或不可达按钮。
- 在实际条件允许时，两个输入环境都要回归。

### 当前阶段性优先级

- 设计师已明确暂时搁置手柄内容，当前阶段以键鼠开发和验证为主。
- 不要因为缺少实体手柄阻塞键鼠功能推进。
- 开发时继续保留输入抽象和中立架构，不新增鼠标专属或键盘专属的必要操作。
- 手柄导航、提示、图标、焦点切换和实体手柄回归统一留到最后适配阶段。

### 用户已明确叫停的事项

- 停止继续修复标题页“移动鼠标也会进入主菜单”的问题。
  - 不要重新应用旧 guard。
  - 不要在 `MainMenuController.StartInput()` 开头直接 `ret`。
  - 除非用户再次明确要求，不要继续调查该 BUG。
- 停止继续修 TortoiseGit 资源管理器覆盖图标。
  - 未经用户再次明确授权，不要修改相关注册表。

## 2. 权威路径

- 游戏根目录：
  `D:\Steam\steamapps\common\Cult of the Lamb`
- Git 仓库：
  `D:\Steam\steamapps\common\Cult of the Lamb\ModDev`
- 游戏主程序集：
  `Cult Of The Lamb_Data\Managed\Assembly-CSharp.dll`
- BepInEx：`BepInEx\5.4.23.6`
- 插件日志：`BepInEx\LogOutput.log`
- Unity 日志：
  `C:\Users\lenovo\AppData\LocalLow\Massive Monster\Cult Of The Lamb\Player.log`
- 已安装插件：
  `BepInEx\plugins\3BMod\BloodyBattleBalance.dll`
- 已安装启动 patcher：
  `BepInEx\patchers\3BMod.StartupPatcher.dll`
- 本地 COTL_API 参考仓库：
  `ModDev\ThirdParty\COTL_API`

## 3. 当前运行和构建状态

- 插件版本：`0.0.1`
- Startup patcher 版本：`0.0.1`
- 最近一次 Release 构建：2026-10-31 17:07
- 构建结果：0 warnings、0 errors
- 已安装插件 DLL 时间：2026-10-31 17:07
- 已安装 patcher DLL 时间：2026-10-31 17:07
- 最近实机测试后，游戏进程仍在运行，并已完成伤害数字验证。
- 当前源码没有标题页输入门控实验残留。

构建命令：

```powershell
cd "D:\Steam\steamapps\common\Cult of the Lamb\ModDev"
.\build.ps1 -Configuration Release
```

Visual Studio SDK 或复制 DLL 可能需要脱离受限沙箱执行。

## 4. 已实现的启动与主菜单行为

Startup patcher 修改生成器类型：

`LoadMainMenu/<RunSplashScreens>d__9.MoveNext`

启动流程：

1. 跳过开发 Logo。
2. 跳过 Devolver 视频。
3. 跳过手柄推荐提示。
4. 等待约 1.5 秒。
5. 跳转正常 `Main Menu` 场景。
6. 显示游戏原生的“按任意键开始”标题页。
7. 玩家确认后执行 `MainMenuController.StartInput()`。
8. 显示主菜单。
9. 显示标题为 `3BMod / 策划验收` 的原生欢迎弹窗。

主菜单新增原生风格 `测试房间` 按钮，位置在 `成就` 和 `结束` 之间。
按钮克隆自原生菜单按钮，并显式接入：

`成就 → 测试房间 → 结束`

欢迎弹窗关闭后，键盘焦点会恢复；本轮已再次用 `E` 进入测试房间。

## 5. 测试房间功能

进入测试房间后：

- 加载 `Base Biome 1`。
- 在 `(1000, 1000, 0)` 实例化：
  `Assets/_Rooms/Boss Room Dungeon 1_1.prefab`
- 使用 Boss 战房尺寸。
- 关闭门、宝箱和场景装饰。
- 在完整可行走范围内铺设地砖。
- 玩家放在房间中央。
- 关闭镜头边界限制并调整测试视角。
- 生成七件原生 1 级武器：
  - 剑
  - 匕首
  - 斧
  - 锤
  - 拳套
  - 流星锤
  - 枪（Blunderbuss）
- 七件武器横向间距保持 `2.2`；整排高度为房间中心上方 `10` 个世界单位。
  本次修复前为上方 `8`，两端武器虽显示但无法稳定进入交互范围；修复后实际
  生成日志为 `3BMod weapon row: y=993.6799`。
- 拾取一件后立即装备，并隐藏全部七件武器。
- 全部隐藏约 3 秒后，七件武器重新生成。
- 测试房间在临时 `DataManager.UnlockedUpgrades` 中加入原生
  `PUpgrade_HeavyAttacks`，不通过 Harmony 覆写 `UpgradeSystem.GetUnlocked`。
- 武器重击完整使用游戏原生 `PlayerWeapon` 蓄力、瞄准、动画事件、
  `FaithAmmo.CanAfford/UseAmmo` 和伤害流程。
- 进入测试房间时将原生无障碍设置
  `SettingsManager.Settings.Accessibility.UnlimitedFervour` 设为 `true`。
- 无限热诚只在测试房会话内生效；退出时恢复玩家进入前的设置值。
- ESC 或手柄暂停/取消路径打开原生确认框：
  - 标题：`测试房间`
  - 内容：`是否退出测试房间`
  - 按钮：`是`、`否`
- `否` 关闭确认框并恢复房间。
- `是` 清理测试对象并返回主菜单。
- 测试数据使用临时重置的 `DataManager`。
- `AllowSaving=false`、`DisableSaving=true`。
- 退出时恢复原 `DataManager`、存档槽和加载状态。
- 退出时释放 Addressables 房间资源和假人资源。
- 左上角显示原生 `UI Text PopUp` 字体和材质制作的
  `3BMOD / 武器试验` 菜单。
- 武器试验菜单当前提供 `[ 1 ] 100% 暴击` 开关，并实时显示“开启/关闭”。
- 切换暴击时，玩家头顶显示原生气泡式提示“暴击：开”或“暴击：关”。
- 开启时通过 Harmony postfix 将 `PlayerWeapon.GetCritChance()` 的返回值限制为
  `1f`，保留原版暴击伤害、受击标记和特效流程。
- 暴击强制只在测试房间、菜单实例存在且开关为开启时生效；离开测试房间或
  菜单销毁会自动关闭。

原生本地化中，只有斧的默认 1 级名称明确是“叛教者的屠斧”；其余六件默认
1 级武器使用各自系列名。例如锤为“起乱者之槌”。当前实现按真实游戏数据
生成七种 1 级武器，没有伪造不存在的“叛教者”变体。

## 6. 原生无限血量假人：本轮完成项

用户最后的明确设计要求：

> 直接创建假人实体，给它无限血量，不要再自己拼一套复杂受击物理。

当前实现严格按这个方向完成：

- Addressables 资源：
  `Assets/Prefabs/Enemies/All/Enemy Simple Guardian.prefab`
- 生成的是原版 `Enemy Simple Guardian` 实体。
- 使用原版敌人的碰撞体、受击事件和受击表现。
- 关闭该实体上的 `UnitObject` 行为脚本和协程。
- 停止其主动移动和主动攻击。
- 冻结所有子刚体的位置与旋转，关闭重力并清空速度。
- 从实体的 `Health` 组件启用无限血量保护。
- `GodMode = Health.CheatMode.Immortal`，防止受伤死亡。
- 假人总血量设为 `1,000,000`。
- `TestTrainingDummy.LateUpdate()` 每帧将 `HP` 恢复为 `totalHP`。
- 订阅原生 `Health.OnDamaged`，记录真实承伤。
- 在同一个原生 `Health.OnDamaged` 回调中用 `UITextPopUp.Create()` 显示伤害值，
  因此只有假人真正进入承伤流程才会飘字，不通过动画、音效或碰撞猜测命中。
- 飘字数值直接使用回调收到的 `damage`，格式为 `-4.8`、`-6` 等；普通攻击
  为白色、重击为橙色、穿透为青色、暴击为红色，暴击额外带 `!`。
- 0.2 秒内的连续多段伤害在 5 个横向位置和 3 行之间循环错开，避免完全重叠。
- 原有结构化命中日志继续保留，飘字用于现场反馈，日志作为精确数据源。
- 日志格式：

```text
3BMod training-dummy hit: weapon=Hammer, damage=4.80, attack=Heavy, flags=0.
```

此前尝试过但已废弃的方向：

- 仅生成攻击木桩 `AttackDummy.png`。
- 手动添加 `BoxCollider2D` 和 `Health`。
- 在 `OnTriggerEnter2D` 中自行识别 `Swipe`。
- 对全局 `Health.DealDamage` 打补丁。
- 不同静态/运动学/动态刚体组合。

这些方案容易得到“特效命中但 Health 不承伤”的假成功，不能继续沿旧路线
重复排查。

中间曾使用错误的 Addressables 路径：

`Assets/Prefabs/Enemies/All/Enemy Forest Swordsman.prefab`

实机报 `InvalidKeyException`，因为该预制体的主地址含
`Assets/Resources_moved/...`。该问题已通过改用可直接解析的
`Enemy Simple Guardian` 地址解决，不要重新使用旧的 Swordsman 地址。

## 7. 实机验证结果

已验证：

- Release 构建成功，0 warnings、0 errors。
- BepInEx 与 Harmony 正常加载。
- Startup patcher 被 BepInEx 识别。
- 标题页可进入。
- 原生欢迎弹窗可显示和关闭。
- 主菜单 `测试房间` 按钮可见、可点击、键盘可聚焦。
- `E` 可关闭欢迎框并进入测试房间。
- Boss 尺寸房间、满地砖、七武器和 3 秒重生已完成过实机验证。
- ESC 确认框文字、默认焦点、`是`/`否` 路径已完成过实机验证。
- 退出测试房间后可返回主菜单。
- 测试房间前后现有存档 JSON 的长度、时间和 SHA-256 完全一致。
- 新原生守卫假人成功生成：

```text
3BMod spawned native-enemy training dummy Assets/Prefabs/Enemies/All/Enemy Simple Guardian.prefab at (999.85, 997.18, 0.00), layer=9, health=1000000/1000000.
```

- 装备 1 级锤后，键盘重击真实命中假人。
- 本次原生重击恢复后再次用键盘 `Space` 连续实测：

```text
3BMod enabled native heavy attacks in disposable test data.
3BMod heavy-attack readiness: unlocked=True, unlimitedFervour=True, fervour=54.0, cost=10, canAfford=True, specialsDisabled=False.
3BMod training-dummy hit: weapon=Hammer, damage=4.80, attack=Heavy, flags=0.
3BMod heavy-attack readiness: unlocked=True, unlimitedFervour=True, fervour=54.0, cost=10, canAfford=True, specialsDisabled=False.
3BMod training-dummy hit: weapon=Hammer, damage=6.00, attack=Heavy, flags=Penetration.
```

- 两次重击前后热诚均为 `54.0`，证明测试房的无限热诚路径生效。
- 每次实际按键都会输出 `heavy-attack readiness` 诊断，便于后续验证其他武器
  的解锁、热诚和消耗状态。
- 连续承伤后假人仍在场，没有死亡、消失或进入死亡流程。
- 玩家和假人碰撞、镜头、武器重生未出现因本次假人改造引起的新阻断。
- 浮动伤害数字已完成键鼠实机视觉验证：
  - 锤命中时日志记录
    `weapon=Hammer, damage=4.80, attack=Heavy, flags=0`，截图显示橙色 `-4.8`。
  - 键盘 `K` 和鼠标左键均已取得上述真实承伤与飘字记录。
  - 穿透重击记录 `damage=6.00, attack=Heavy, flags=Penetration`，截图显示
    青色 `-6`。
  - 飘字的数值、颜色和出现位置与真实承伤记录一致。
  - 本地证据：
    `.test-captures/training-dummy-damage-sequence-2.png`、
    `.test-captures/training-dummy-damage-sequence-4.png`、
    `.test-captures/damage-number-normal-4.png`、
    `.test-captures/damage-number-mouse-2.png`。
- 武器排上移后，最左侧剑已通过键盘 `E` 实际装备成功。
- 最右侧枪已进入原生拾取事件，日志记录
  `WEAPON SET Blunderbuss  1`，因此位置不可达问题已解除。
- 旧 `UpgradeSystem.GetUnlocked` 重击查询补丁已移除。
- Harmony 现在挂载 6 个测试房目标：

```text
Interaction_WeaponPickUp.OnInteract
Interaction_WeaponPickUp.OnSecondaryInteract
Interaction_WeaponPickUp.IndicateHighlighted
BlunderAmmo.Init
ThrownAxe.SpawnThrowingAxe
ThrownDagger.SpawnThrownDagger
```

- 已修复斧头重击后玩家卡死。原版 `ThrownAxe.SpawnThrowingAxe()` 直接访问
  `BiomeGenerator.Instance.CurrentRoom.generateRoom.transform`；测试房的
  `BiomeGenerator.Instance` 为空，飞斧尚未生成便抛出空引用，导致斧重击协程
  等待的 `thrownAxe` 回调永远不会完成。
- `TestRoomThrownAxePatch` 只在测试房且生成器上下文不完整时，临时提供指向
  测试房真实 `GenerateRoom` 的 `BiomeGenerator`，调用结束后立即恢复原静态
  实例并销毁临时对象。飞斧仍由原版 Addressables 预制体和伤害逻辑生成。
- 修复后已通过键盘 `Space` 连续执行两次斧重击，两次均输出：

```text
3BMod supplied the test room as the biome context for a thrown axe.
3BMod restored the biome generator after spawning a thrown axe.
```

- 两次扔斧后均能用方向键立即移动，玩家不再卡死；本次会话没有再次出现
  `at ThrownAxe.SpawnThrowingAxe` 空引用。
- 同样的测试房生成器缺失也影响匕首重击。原版四参数
  `ThrownDagger.SpawnThrownDagger(Vector3, float, Sprite, GameObject)` 在
  飞刀生成前访问 `BiomeGenerator.Instance.CurrentRoom.generateRoom.transform`
  并抛出空引用。
- `TestRoomThrownDaggerPatch` 采用与飞斧相同的临时测试房生成器上下文，飞刀
  继续由原版 Addressables 预制体和伤害逻辑生成，调用结束后恢复原静态实例。
- 匕首重击已用键盘 `Space` 连续实测两轮，每轮生成 6 把飞刀；全部实例化调用
  都输出临时上下文提供、恢复成对日志：

```text
3BMod supplied the test room as the biome context for a thrown dagger.
3BMod restored the biome generator after spawning a thrown dagger.
```

- 两轮匕首重击后均可立即用方向键移动，本次会话没有再次出现
  `at ThrownDagger.SpawnThrownDagger` 空引用。
- 历史问题：旧重击解锁补丁曾把参数误命名为 `upgrade`，而游戏方法实际参数名
  是 `Type`，Harmony 在安装时抛出 `Parameter "upgrade" not found` 并中止整个
  `PatchAll`。该补丁现已移除，当前 Harmony 清单不再包含它。
- 枪械补丁已改为单独安装，单个补丁失败不会再阻断测试房其余 Harmony 目标。
- 测试房控制器会在启动器提前加载插件、`Plugin.Awake()` 未必执行的情况下
  自行安装运行时补丁。
- 最右侧枪已通过键盘 `E` 成功拾取并装备。
- `BlunderAmmo.Init` 在临时 `BiomeGenerator`（地点 `None`）存在时完成初始化，
  随后临时对象和原静态实例均按预期恢复：

```text
3BMod supplied a temporary biome generator for blunderbuss initialization.
Current dungeon location is None
3BMod restored the biome generator after blunderbuss initialization.
3BMod equipped test weapon: Blunderbuss, level=1.
```

- 当前实机日志中 `at BlunderAmmo.Init` 异常次数为 0。
- 枪械普通攻击已真实命中假人 3 次：

```text
3BMod training-dummy hit: weapon=Blunderbuss, damage=2.59, attack=Bullet, flags=0.
3BMod training-dummy hit: weapon=Blunderbuss, damage=2.59, attack=Bullet, flags=0.
3BMod training-dummy hit: weapon=Blunderbuss, damage=2.05, attack=Bullet, flags=0.
```

- 伤害数字构建启动后，枪械重击也已取得真实承伤记录：

```text
3BMod training-dummy hit: weapon=Blunderbuss, damage=6.00, attack=Heavy, flags=Penetration.
```

- `100% 暴击` 菜单已完成安装版键鼠实机验证：
  - 进入测试房间后菜单显示在左上角，默认“关闭”。
  - 键盘 `1` 可切换为“开启”，再次按 `1` 可关闭。
  - 开启后拾取 1 级锤并执行重击，日志记录：

```text
3BMod 100% critical toggle: enabled=True.
3BMod intercepted test weapon pickup: Hammer.
3BMod equipped test weapon: Hammer, level=1.
3BMod training-dummy hit: weapon=Hammer, damage=14.40, attack=Heavy, flags=Crit.
```

  - 同一次挥锤触发了两次真实原生承伤，因此日志中有两条相同的
    `damage=14.40, attack=Heavy, flags=Crit`；不是飘字代码重复。
  - 截图中红色 `-14.4!` 与上述原生 `Crit` 标记一致。
  - 关闭暴击后，普通锤重击恢复为橙色 `-4.8`，不再带 `!`。
  - 本地证据：
    `.test-captures/cheat-menu-installed-final-0.png` 至
    `.test-captures/cheat-menu-installed-final-6.png`、
    `.test-captures/cheat-menu-crit-off-attack-3.png`。
- 当前运行日志确认新增 Harmony 目标
  `PlayerWeapon.GetCritChance` 已成功安装，当前 Harmony 共挂载 7 个方法。
- 测试房重新加载并完成伤害数字验收后，最新日志段没有新增空引用或参数异常。
- 测试房进入 `Base Biome 1` 后，原生 `HUD_Hearts.faithAmmo` 可能尚未绑定
  测试玩家。现已显式调用 `FaithAmmo.Init(testPlayer)`；日志确认
  `container=True`，此前枪械重击触发的 `FaithAmmo.DoShake()` 空引用已消失。

游戏内当前输入绑定：

- Attack：键盘 `K`，鼠标左键
- Interact：键盘 `E`，鼠标左键
- Interact2：键盘 `M`，鼠标右键
- HeavyAttack：键盘 `Space`

## 8. 未完成与不能宣称完成的部分

- 当前机器没有连接 XInput 手柄，未做物理手柄真机回归。
- 假人尚未用手柄实际攻击路径测试。
- 七种武器尚未逐一完成普通攻击、重击和特殊攻击整轮回归。
- 本轮新增的枪械普通攻击命中来自键盘 `K`。
- 枪械重击已经取得真实承伤，但多枚弹丸的完整伤害拆分、瞄准稳定性和整轮
  武器验收仍需继续，因此不能宣称枪械重击的完整玩法验收已经结束。
- 鼠标左键攻击已在游戏切回前台后取得独立真实命中；Codex 与游戏窗口焦点
  竞争仍会影响自动化输入，后续测试前必须先确认游戏处于前台。
- 活动输入设备切换和手柄 glyph 刷新尚未完整验证。
- 武器试验菜单目前只接入了键盘 `1` 的直接输入，尚未接入统一输入抽象或手柄
  切换路径；这是最后手柄适配阶段必须补齐的明确缺口，不能宣称双输入已完成。
- `100% 暴击` 已完成键盘锤重击开启/关闭验证，尚未覆盖七种武器的暴击整轮、
  鼠标触发切换或手柄触发切换。
- 测试房间仍显示普通 HUD、房间目标和 DLC 激活通知；用户未要求隐藏。
- `Player.log` 出现过无关的
  `SkeletonAnimationLODGlobalManager.Update()` 空引用。它发生在场景过渡期，
  与本次假人生成成功后的命中日志分开；若后续重新出现，应单独排查。
- 尚未创建正式敌人难度倍率、新敌人攻击编组或新武器玩法。

## 9. 战斗系统技术结论

- `HealthPlayer.DealDamage` 是玩家受击的统一入口，适合后续做“敌人对玩家
  伤害”缩放；必须保留原方法的防御、无敌、减伤、伤害队列和死亡处理。
- `Health.DealDamage` 同时处理玩家输出、环境伤害和友军伤害。直接做全局
  倍率范围过宽，不适合作为第一个正式平衡入口。
- `DifficultyData.PlayerDamageMultiplier` 是玩家输出倍率。
- `DifficultyData.EnemyHealthMultiplier` 是敌人血量倍率。
- 没有现成的敌人攻击伤害倍率或敌人攻击频率倍率。
- `DifficultyManager.GetPlayerDamageMultiplier()` 被 `PlayerWeapon.GetDamage()`
  用于玩家武器输出，不是敌人攻击伤害。
- `EnemyAI` 是基础标记类型；实际攻击逻辑分散在 `EnemySwordsman`、
  `EnemyHopper`、`EnemyBrute` 和各 Boss 子类中。
- 敌人攻击频率没有安全的单一全局补丁点，后续需要按行为原型分组。
- `PlayerWeapon.GetDamage()` 是玩家最终武器伤害的集中入口。
- Harmony 前缀参数应使用目标方法真实参数名，或使用 `__0` 等位置参数；
  参数名不匹配会在 `PatchAll` 时中止整个批次，不能只看编译是否通过。
- `BlunderAmmo.Init` 只从 `BiomeGenerator.Instance` 读取
  `DungeonLocation`；在测试房提供一个临时生成器并在 finalizer 恢复即可，
  不需要伪造正式地牢状态。
- 测试房使用 Base HUD 时，`FaithAmmo.Init(player)` 必须显式完成，否则
  UnlimitedFervour 的可支付检查会因 `playerFarming == null` 失败并进入
  `FaithAmmo.DoShake()`。
- 新武器攻击状态机、输入动作和表现仍需单独实现。
- COTL_API 适合注册物品、遗物、塔罗牌、敌人等，但不能自动解决原版敌人
  攻击节奏或武器状态机修改。

## 10. 原版测试设施调查结论

正式包保留了不少开发资源，但没有现成可用的开发者菜单：

- `Cheat Console` 预制体存在，但正式代码没有实例化入口，运行时命令表也不完整。
- `Dungeon Sandbox` 场景存在，包含普通地牢和 Boss Rush，但当前正式解锁路径
  未确认。
- `Assets/_Rooms/Boss Test Room.prefab` 包含多个 Boss 和小 Boss，可通过
  Addressables 加载。
- Addressables 还包含 `D5 Enemy Test.prefab` 等测试房间。
- 旧 `CheatCode`、性能测试 UI 和菜单测试器多数缺少零售版入口。

因此继续扩展 3BMod 自己的测试房间比尝试启用残缺 Cheat Console 更可靠。

## 11. 源码结构

- `BloodyBattleBalance\Plugin.cs`
  - BepInEx 插件入口。
  - GUID：`local.cultofthelamb.bloodybattlebalance`。
  - 提供可重复调用的运行时 Harmony 自初始化，供 BepInEx `Awake()` 和
    启动器提前加载插件后的测试房路径共同使用。
  - 做 Harmony 预检、注册主菜单场景回调。
- `BloodyBattleBalance\HarmonySmokeTest.cs`
  - 验证 Harmony patch/unpatch。
- `StartupPatcher\StartupPatcher.cs`
  - 跳过启动内容。
  - 在主菜单 `StartInput()` 尾部注入测试房间按钮和欢迎弹窗。
- `BloodyBattleBalance\TestRoom\TestRoomController.cs`
  - 测试房间入口和生命周期。
  - Boss 房、地砖、镜头、武器、假人、FaithAmmo HUD 初始化、退出确认、
    存档隔离。
- `BloodyBattleBalance\TestRoom\TestTrainingDummy.cs`
  - 订阅原生 `Health.OnDamaged`。
  - 每帧恢复假人血量。
  - 用原生 `UITextPopUp` 显示浮动伤害值，并保留结构化命中日志。
- `BloodyBattleBalance\TestRoom\TestRoomCheatMenu.cs`
  - 在测试房左上角创建原生字体/材质的武器试验菜单。
  - 管理 `100% 暴击` 状态、键盘 `1` 切换和玩家头顶状态提示。
- `BloodyBattleBalance\TestRoom\TestRoomAlwaysCriticalPatch.cs`
  - Harmony postfix 覆写 `PlayerWeapon.GetCritChance()` 的返回值。
  - 仅在测试房菜单开启时返回 `1f`，继续使用原版暴击承伤和表现。
- `BloodyBattleBalance\TestRoom\TestRoomGameplayPatches.cs`
  - 向一次性测试数据写入原生重击解锁标记。
  - 不再包含 Harmony 补丁或查询期返回值覆写。
- `BloodyBattleBalance\TestRoom\TestRoomBlunderAmmoPatch.cs`
  - 在 `BlunderAmmo.Init` 前提供临时 `BiomeGenerator`，并在调用后恢复。
- `BloodyBattleBalance\TestRoom\TestRoomThrownAxePatch.cs`
  - 在测试房内为 `ThrownAxe.SpawnThrowingAxe` 提供真实房间生成器上下文。
  - 修复飞斧生成前空引用造成的玩家重击状态卡死。
- `BloodyBattleBalance\TestRoom\TestRoomThrownDaggerPatch.cs`
  - 在测试房内为四参数 `ThrownDagger.SpawnThrownDagger` 提供真实房间生成器
    上下文。
  - 修复多把飞刀生成前的空引用。
- `BloodyBattleBalance\TestRoom\TestWeaponPickupPatches.cs`
  - 拦截主/副交互并直接装备测试武器。
- `BloodyBattleBalance\TestRoom\TestWeaponPickupWatcher.cs`
  - 兼容原版拾取图标逻辑。
- `BloodyBattleBalance\TestRoom\TestWeaponPickupMarker.cs`
  - 标记测试房武器类型。
- `build.ps1`
  - 构建插件和 patcher，并复制到 BepInEx。

## 12. 开发工具

工具目录：`ModDev\Tools`

- dnSpyEx 6.6.0：反编译、调试。
- ILSpy 11.2：反编译和工程导出。
- AssetRipper 2.0.0：Unity 资源和场景导出。
- UnityPy 1.25.4：Addressables、AssetBundle、SerializedFile 分析。
- Mono.Cecil：IL 和调用链检查。

入口：

```powershell
.\Tools\dnSpy.cmd
.\Tools\ILSpy.cmd
.\Tools\AssetRipper.cmd
.\Tools\UnityPy.cmd --version
```

可以直接查询 Addressables：

```powershell
.\Tools\UnityPy.cmd .\Tools\inspect-addressables-catalog.py `
  "..\Cult Of The Lamb_Data\StreamingAssets\aa\catalog.json" `
  "Enemy Simple Guardian"
```

工具二进制和下载缓存由 Git 忽略。不要上传游戏原始程序集或提取资源。

## 13. COTL_API 参考

- 路径：`ModDev\ThirdParty\COTL_API`
- 上游：`https://github.com/Khaomi/COTL_API.git`
- 本地提交：`deb3501`
- 版本：`0.3.5`
- 许可证：MIT
- 目标框架：`net472`
- 游戏版本存在差异，升级或使用前必须重新核对字段和 API。
- 该目录是嵌套 Git 仓库，已被本项目 `.gitignore` 排除。
- 不要把 3BMod 改动提交到上游 COTL_API。

## 14. Git 状态

- 仓库：`D:\Steam\steamapps\common\Cult of the Lamb\ModDev`
- 分支：`main`
- 本地 HEAD：`fb6723e`
- `origin/main` 当前也指向 `fb6723e`
- 远端：
  `https://github.com/CanynDream/-COTL-3B-Mod-resource`
- Release commit：`c06e91b`
- 标签 `v0.0.1` 已推送

当前工作区有未提交改动，绝不能擅自丢弃：

```text
 M .gitignore
 M AGENTS.md
 M BloodyBattleBalance/BloodyBattleBalance.csproj
 M BloodyBattleBalance/Plugin.cs
 M HANDOFF.md
 M StartupPatcher/StartupPatcher.cs
 M StartupPatcher/StartupPatcher.csproj
?? BloodyBattleBalance/TestRoom/
?? Tools/find-unity-assets.py
?? Tools/inspect-addressables-catalog.py
?? Tools/inspect-unity-assets.py
?? Tools/inspect-unity-object.py
```

`.test-captures/` 已加入 `.gitignore`，用于保留本地实机截图但不提交。

当前没有进行 commit、push 或 PR 操作。

## 15. GitHub 环境注意事项

- Git for Windows：`2.56.0.windows.4`
- TortoiseGit：`2.19.1.0` 64-bit
- Git 用户名：`CandyDream`
- 邮箱：`2399294447@qq.com`
- GitHub 用户名：`CanynDream`
- GCM 有 GitHub 授权，GitHub CLI 本身不一定已登录。
- GitHub HTTPS 可能依赖 VPN。
- 如果出现 `Failed to connect to github.com:443`，先检查 VPN，不要先怀疑权限。

## 16. 下一对话的起始步骤

1. 完整读取根目录 `AGENTS.md`、`ModDev\AGENTS.md` 和本文件。
2. 运行：

```powershell
cd "D:\Steam\steamapps\common\Cult of the Lamb\ModDev"
git status --short --branch
```

3. 不要删除、reset 或 checkout 当前未提交改动。
4. 不要重新修标题页鼠标误触。
5. 不要修改 TortoiseGit 图标或相关注册表，除非用户明确重新授权。
6. 如果用户要求继续当前回归，优先补测：
   - 有实体手柄时的测试房间按钮、确认框和攻击路径。
   - 七种武器的普通攻击、重击和特殊攻击；枪械重击已有真实命中记录，但
     仍需完成多弹丸伤害和整轮武器验收。
   - 活动输入设备切换后的焦点和图标。
7. 如果需要继续开发正式玩法，从“敌人对玩家伤害”或单一敌人行为原型开始，
   不要直接在全局 `Health.DealDamage` 上做宽范围倍率。
8. 每次改玩法后都要同时考虑键鼠、手柄、存档隔离和测试房间回归。

新对话可直接使用以下开场：

> 先完整读取 `ModDev\HANDOFF.md`，然后从“下一对话的起始步骤”继续。
> `HANDOFF.md` 是当前权威上下文，里面记录了已完成项、未验证风险和未提交改动。

## 2026-10-31 17:15 上下文治理

- 将原 603 行单文件交接快照归档为本工作日志，完整保留历史内容。
- 新建 114 行的当前 `HANDOFF.md`，只保存当前状态、下一步和风险。
- 新建 `DECISIONS.md`，集中保存长期设计决定和叫停事项。
- 新建 `VERIFICATION.md`，按“已通过/部分通过/未验证”记录证据。
- 新建 `TASKS/_TEMPLATE.md` 和 `TASKS/3B11.md`，实行可独立验收的任务编号。
- 将里程碑立即检查点、按需查询工作日志、控制日志读取范围写入根目录和
  `ModDev/AGENTS.md`。
- 文档拆分不改变游戏代码、安装 DLL 或未提交代码状态。

## 2026-10-31 17:24 3B12 暴击次数调查

- 对照当前 `Assembly-CSharp.dll` 的 SHA-256
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`。
- 确认 `PlayerWeapon` 把暴击概率传入原生 `Swipe`，`Swipe.OnTriggerEnter2D`
  在暴击时先调用一次 `DealDamage`，随后又执行通用调用，合计两次伤害；
  非暴击仅执行通用调用一次。
- 测试房只通过 Harmony 将暴击概率设为 `1f`，没有复制原生伤害或受击特效；
  假人每次 `OnDamaged` 只创建一个飘字。
- 原有实机截图和日志中的两条 `-14.4!` 与两次真实承伤对应。
- 因原版行为就是两次伤害，按设计师条件不改游戏代码；本轮只新增任务和
  检查点文档。

## 2026-10-31 17:50 3B13 远程假人构建

- 新建 `3B13` 任务，目标是独立于近战假人的原生远程攻击假人。
- 选择 `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Turret.prefab`；
  其 `EnemyTurrret` 天然原地并循环调用原生箭矢发射协程。
- 在 `TestRoomController` 新增独立生成、无限生命、扩大索敌、节奏调整、
  受击日志和退出清理。
- Release 构建和安装成功，0 warnings、0 errors；插件哈希
  `9DE8AB6F31752020737DBCF169D7E0E8239AD31B01D902A9970897DF9B0E3A9C`。
- 实机尚未验证；游戏进程需重启以加载新 DLL。

### 17:52 首次实机失败

- 测试房、近战假人、武器和菜单正常生成。
- 远程炮台生成失败：展示路径
  `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Turret.prefab` 不是有效
  Addressables 键。
- Catalog 中该资源的 GUID 键为
  `eb26325c4f4eb45a0b90cfbff4561d82`；代码已切换，待重新构建验证。

### 17:53 修复构建

- GUID 键修复后 Release 构建成功，0 warnings、0 errors。
- 插件哈希更新为
  `2699253A7D451C61C907480298212E95B5B90FBC7A90D5EFB4842659E0A5983A`。

### 17:55 首次实机通过

- 重启加载 17:53 构建后，原版炮台在 `(1005.85, 980.68)` 成功生成。
- 日志确认 `health=1000000/1000000, shots=1, interval=0.25`。
- 间隔约 3 秒的画面中炮台位置不变，并持续出现原生箭矢/弹道。
- 证据：`.test-captures/3b13-fixed-testroom-0.png`、
  `.test-captures/3b13-fixed-testroom-1.png`。

### 18:01 退出与重进

- 通过原生退出确认框选择“是”，成功返回主菜单。
- 再次进入测试房后只出现一个新炮台，并恢复原生箭矢攻击。
- 未观察到上一轮炮台或弹丸残留。
- 自动化输入无法可靠持续控制角色移动，因此尚未直接攻击远程假人验证受击后
  的射击循环。

### 18:05 炮台身位调整构建

- 将远程炮台位置改为近战假人同排右侧 3 个玩家碰撞体宽度。
- 玩家身位宽度按角色实际 `Collider2D.bounds.size.x` 计算，缺失时回退到 1。
- 生成日志增加玩家身位宽度、身位倍数和两假人中心距离。
- Release 构建成功，0 warnings、0 errors；插件哈希
  `BB40EB41A25AFDDDECA13497F88DC2FEC9EEA265C25AD98C4CF652F3686688D1`。

## 2026-10-31 18:43 3B13 实机验收完成

### 18:17 炮台节奏修复构建

- 0.25 秒连发下，玩家在拾取武器和靠近炮台前连续被击杀，交互验收不可达。
- 将 `TimeBetweenShooting` 调整为 1.5 秒、`ShootDelayTime` 调整为 0.5 秒；
  原版 `EnemyTurrret` AI、`ShootArrowRoutine` 和箭矢保持原生流程。
- Release 构建和安装成功，0 warnings、0 errors；插件哈希
  `B4788EF72C714F8A33E0F8DDFC334B58F01F4FA24C3E63129941F9933D05CD8A`。
- 重启后日志确认炮台 `(1001.65, 997.18)`、近战假人 `(999.85, 997.18)`、
  玩家体宽 `0.60`、中心距 `1.80`，即精确 3 身位。

### 18:31 手动受击验证

- 设计师开启游戏内置免伤，手动靠近并装备锤，重击炮台。
- 日志出现 6 条真实承伤：
  `weapon=Hammer, damage=4.80, attack=Heavy, flags=0.`。
- 炮台未死亡、未位移，射击循环继续；此次结果证明测试房没有伪造炮台承伤。
- 早期死亡测试中点击“继续”会进入不适配临时场景的原版死亡房流程并黑屏；
  该问题已记录为测试房后续风险，不混入炮台实现。

### 18:37 持续射击观察

- 受击约 6 分钟后再次截图，画面仍有两枚持续飞行的原生弹丸。
- 当前动画帧中未观察到旧炮台残留或弹丸不可控堆积。

### 18:38 最终构建

- 再次执行 Release：插件和 patcher 均 0 warnings、0 errors。
- 插件安装 DLL 与构建产物哈希一致：
  `B4788EF72C714F8A33E0F8DDFC334B58F01F4FA24C3E63129941F9933D05CD8A`。
- patcher 安装 DLL 与构建产物哈希一致：
  `D3CE3C1A000A83966F2D1693A729FE7C769D23A91DF87793532AD57258D9BB45`。

### 18:42 退出与重进

- Esc 打开原生退出确认框，选择“是”后返回主菜单标题页。
- 关闭欢迎弹窗后进入“测试房间”，测试房正常重建。
- 最新日志只生成一个新炮台，位置和 `health=1000000/1000000,
  shots=1, interval=1.50` 均恢复；画面重新出现原生弹丸。
- `3B13` 键鼠验收完成并关闭；手柄回归仍按项目规则留到最终适配阶段。

## 2026-10-31 22:49 3B14 高速弹丸扫掠加固

- 恢复中断点时确认项目中没有名为 `3B15` 的任务或日志条目；实际未完成任务
  为 `3B14`，因此按该任务继续。
- 复核飞斧实现发现，仅检查子弹当前帧位置仍可能漏掉子弹与飞斧在两帧之间
  交叉的高速穿透情况。
- 为活跃 `Projectile` 保存上一帧位置，同时以飞斧位移线段、子弹位移线段、
  双方碰撞半径进行相交或最近距离判断。
- 静态确认 `Projectile.DestroyProjectile(true)` 可绕过 `Destroyable` 标记，
  禁用碰撞并回收弹丸；该路径不调用 `EndOfLife` 的爆炸或场景命中逻辑。
- 22:49 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `D82C3250469F71D45D0AC61FB9820FE5BEF2585F566C877137ECB5C918D8F5E2`。
- 实机对射验收待执行。

## 2026-10-31 22:57 3B15 炮塔攻击开关

- 设计师反馈炮塔持续攻击会阻断飞斧验收，要求参照键盘 `1` 暴击开关，
  新增键盘 `0` 炮塔攻击开关。
- 武器试验菜单新增 `[ 0 ] 炮塔攻击 开启/关闭`，菜单状态与玩家头顶提示同步。
- 关闭时停止原生 `EnemyTurrret` 的全部协程并禁用组件更新；炮台实体、生命、
  受击和位置不变。重新开启时触发原生 `OnEnable` 和 `GetNewTarget()`，恢复
  索敌与 1.5 秒原生射击循环。
- 将炮塔实例由测试房控制器注入菜单，退出/销毁时清理引用。
- 22:57 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `EE4CC1990DC9100284A0FA339A08885422E6592DBCA99EB15E25AA2FB40ECDBD`。
- 当前游戏实例仍加载 22:49 构建；开关实机验收待重启后执行。

## 2026-10-31 23:40 3B16 近战假人攻击开关

- 设计师确认 `3B15` 炮塔开关已实机验收并关闭。
- 新任务 `3B16` 要求按 `9` 开关近战假人攻击，同时保持不可移动、无限血量。
- 程序集复核确认 `EnemySimpleGuardian.FightPlayer()` 会追击、攻击突进并启用
  `ColliderEvents`；仅重新启用组件无法满足固定位置要求。
- 新增 `TestStationaryAttackDummy`：默认关闭原生守卫组件；开启时恢复原生
  状态机与近战伤害碰撞，同时设置 `maxSpeed=0`、`SpeedMultiplier=0`、
  `UsePathing=false`、刚体 `FreezeAll`，并在每帧末恢复锚点位置。
- 关闭时停止全部协程、停用伤害碰撞、清理路径和移动量，再禁用原生组件；
  无限生命仍由既有 `ConfigureTrainingDummyHealth` 和 `TestTrainingDummy` 维持。
- 菜单新增 `[ 9 ] 近战假人攻击 开启/关闭`，支持主键盘和小键盘 `9`，
  状态与玩家头顶提示同步。
- 23:33 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `F429C143C41178B85A5435790F85351D229E58D8A61159AD6F177457D9333F04`。
- 当前游戏实例仍加载旧 DLL；原生近战命中、固定位置、攻击中途关闭和退出重进
  的实机验收待重启后执行。

## 2026-11-01 00:17 3B17 剑重击蓄力机制

- 新建 `3B17`：剑重击蓄力期间免疫敌方近战，且该次剑重击必定暴击。
- 程序集复核确认剑重击蓄力可由原生 `DoingHeavyAttack`、
  `HoldingForHeavyAttack` 和武器主类型 `Sword` 共同识别。
- 首次构建因 `HoldingForHeavyAttack`、`Swipe.AttackType` 和 `Swipe.CritChance`
  是私有字段而失败；已改为 `AccessTools.FieldRefAccess` 读取和写入，未修改
  游戏程序集。
- 在 `HealthPlayer.DealDamage` 前只拦截具备 `UnitObject` 攻击者的
  `Melee/Heavy` 伤害；投射物、毒、冰、火和场地伤害保持原流程。
- 在 `Swipe.Init` 后仅对主类型为剑且 `AttackType=Heavy` 的实体挥击设置
  `CritChance=1f`，保留原生暴击流程，不影响剑普攻或其他武器。
- 00:17 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `DCF3E82DF5D657C2D007E20CE69BA375022F18FB043841F18BB0EA16B7923C80`。
- 当前游戏进程仍加载 23:41 构建；实机免疫、暴击和负向回归待重启后执行。

## 2026-11-01 00:34 3B17 条件暴击修复

- 设计师将目标改为：仅当本次剑重击蓄力挡下至少一次敌方近战，该次重击才
  必定暴击；并要求修复后不由助手实机测试。
- 用户 00:17 版实机日志确认 `HealthPlayer.DealDamage` 拦截和 `Swipe.Init`
  覆盖均会触发，但旧实现会无条件强制每次剑重击暴击，不符合新目标。
- 每次调用原生 `DoAttackRoutine(true,false)` 时清空该玩家本次蓄力记录；
  免伤成功时记录“已挡近战”，剑重击 `Swipe.Init` 只消费该记录一次。
- 未记录免伤时不修改 `Swipe.CritChance`，保留原版暴击概率；资格不会从上次
  蓄力继承。
- 00:34 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `FEB2A0A8E3E665267E93C780DD742B20744CD9C5E1CBD7CA2482594ED0E21858`。
- 按设计师要求未启动或操作游戏；实机交付验收待执行。

## 2026-11-01 00:37 3B17 原生暴击星效提示

- 设计师要求成功格挡后使用游戏现有“下次攻击必定暴击”的闪光星星提示。
- 程序集确认玩家武器上的 `CriticalTimer` 使用原生 `"charged"` 星星动画和
  `crit_ready` 音效，作为该提示复用入口。
- 成功格挡时激活 `CriticalTimer` 并调用 `UpdateCharging(1f)`；只记录本机制
  临时激活的显示，释放或取消蓄力时关闭。原本已激活的暴击计时器不归本机制
  清理，避免覆盖武器词条或塔罗状态。
- 00:37 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `759604B27703F9A4376705E5EE79CDE0736DFF380D711CD8A84A7D5812A0E2AD`。
- 为让星星在重复触发时仍可见，临时自管显示每帧恢复原生
  `CriticalTimer.canvasGroup.alpha=1` 后再播放 `"charged"`；重新构建后插件
  哈希为
  `988C89D1E74D2827A7C5BCFD7D2F1997399777E95703FEFDA6B0E14BD43F1F99`。
- 按设计师要求未启动或操作游戏；星星显示与清理待实机验收。

## 2026-11-01 00:45 3B17 间歇失效与星星可见性修复

- 用户实机日志中三次剑重击格挡均成功输出免伤、星效调用和条件暴击；其余
  未触发样本没有敌人近战格挡记录。
- 星星不可见的确定原因是格挡后立即释放时，`Swipe.Init` 在同一帧关闭了临时
  激活的 `CriticalTimer`，没有机会渲染。
- 星星提示改为至少保留 0.5 秒，即使立即释放或取消蓄力也能看见。
- 为消除动作阶段差异，剑重击免疫窗口由 `HoldingForHeavyAttack` 扩展到整个
  `DoingHeavyAttack` 剑攻击动作。
- 敌方攻击分类改为：只要攻击者是 `UnitObject` 且伤害不是投射物/子弹/毒/
  冰/魅惑/电/火，即按近战接触伤害拦截。
- 00:45 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `8C0CA1EE4BB2CB6F3034DA93C3AB3082559EC99AFDA1854A9F03632C7F24B132`。
- 按设计师要求未启动或操作游戏；修复版待实机验收。

## 2026-11-01 00:50 3B17 暴击音效去重

- 设计师反馈格挡后的 `crit_ready` 音效连续播放。
- 原因确认：视觉维持每帧调用原生 `UpdateCharging(1f)`；原生逻辑会暂时禁用
  星星图标，下一次调用再次启用时重复播放音效。
- 视觉刷新改为先手动启用原生星星图标，再调用 `UpdateCharging(1f)`，因此
  原生更新器不会重复播放；`crit_ready` 改由本机制在每次蓄力首次格挡时
  单独播放并记录。
- 00:50 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `AC3E185EE975A77374D44018D49A6482163FC988E81C8813AAB6E1551E838126`。
- 按设计师要求未启动或操作游戏；音效次数与星星可见性待实机验收。

## 2026-11-01 00:58 3B17 星星不显示诊断

- 00:52 启动实例日志中所有成功格挡都执行了 `critical star displayed`，且
  `soundPlayed=True`，没有相关异常。
- 每次日志均为 `temporaryVisual=False`，说明原生 `CriticalTimer` 根节点
  已经激活；旧逻辑据此认为不需要维护，未持续启用根节点内部的星星图标。
- 视觉状态改为独立于根节点的 `CriticalVisualActive`：无论根节点是否原本
  激活，格挡后都维护内部星星；只有本机制曾激活根节点时才在结束后关闭它。
- 00:58 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `AAAEB9EBFE2ECC0AE6192EF1E9E03EC979DC07941F94539E1A74DB63A5AFE28F`。
- 按设计师要求未启动或操作游戏；星星维护修正待实机验收。

## 2026-11-01 01:32 3B18 枪械弹药恢复减速

- 新任务 `3B18`：将枪械弹药恢复速度调整成原版的 50%。
- 程序集确认 `BlunderAmmo.FixedUpdate` 按私有字段
  `blunderRechargeTimerReload` 累积恢复，原版默认间隔为 `0.6s`。
- 新增 `BlunderbussAmmoRecoveryPatch`，在 `BlunderAmmo.Init` 前缀把实例间隔
  调整为原值的 2 倍，即速度 50%；使用 `ConditionalWeakTable` 保证每实例只
  应用一次，重复初始化不会继续叠加。
- 未修改弹匣容量、消耗、恢复事件、伤害、暴击或枪械攻击动作。
- 01:32 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `78FA40FC81E30EDACCE4223D909FC5502211BAB51ECC23D671574F00D54B1CC1`。
- 按设计师要求未启动游戏；实际恢复节奏由设计师实机验收。

## 2026-11-01 01:37 3B19 空弹取消枪械恢复进度

- 新任务 `3B19`：枪械无弹药时尝试开火，清零并取消当前弹药恢复进度。
- 程序集确认 `PlayerWeapon.DoBlunderbussAttack()` 直接调用
  `BlunderAmmo.UseAmmo()`；空弹分支返回 `false`，但不重置
  `blunderRecharge`。
- 新增 `BlunderbussEmptyFirePatch`，仅在 `UseAmmo()` 返回失败后把原生恢复
  累计归零，同时立即把径向进度归零；成功射击和最后一发后的恢复保持原流程。
- 01:37 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `7E67933697BBCD7FFAC8B55350C5D317742C82E7486E5601E17ABA1B6BFD1332`。
- 按设计师要求未启动游戏；空弹取消效果由设计师实机验收。

## 2026-11-01 01:42 3B19 目标修正为保留恢复进度

- 设计师更正原版行为：空弹尝试会重置恢复进度，新机制要求不重置。
- 完整调用链确认 `DoBlunderbussAttack()` 在 `UseAmmo()` 失败后调用
  `JamBlunderbuss()`；原版正是在后者把 `blunderRecharge` 清零并播放时间环
  归零 tween。
- 3B19 改为在 `JamBlunderbuss()` 前后保存并恢复 `blunderRecharge`，撤销时间环
  归零 tween 并恢复原比例；空弹音效、卡壳和短暂停仍保留。
- 修正初版编译时补充游戏自带 `DOTween.dll` 引用，随后 01:42 Release 构建
  成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL 与构建产物哈希一致。
  插件哈希：
  `31A74ECE691CB18099E8BD692C617352D60143468E467EC73D48E0E6EC276CDC`。
- 按设计师要求未启动游戏；恢复进度保留行为待实机验收。

## 2026-11-01 01:43 3B20 炮塔默认停止射击

- 新任务 `3B20`：测试房每次进入时，远程炮塔默认处于攻击关闭状态。
- 在原生 `EnemyTurrret` 组件随 GameObject 激活前执行 `StopAllCoroutines()` 并
  设置 `enabled=false`，避免初始 `OnEnable` 和延迟齐射。
- 菜单在炮塔关闭后初始化，因此默认状态为“炮塔攻击：关闭”；现有键盘 `0`
  开关和原生 1.5 秒射击流程保持不变。
- 01:43 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `35A85974204BC1C7D42C6F2794DBAA7441D6D0B9752D792D29189153F099E396`。
- 按设计师要求未启动游戏；默认关闭与按 `0` 恢复射击由设计师实机验收。

## 2026-11-01 01:55 3B19 空弹卡壳优化

- 设计师要求保留原版空弹音效，把 `0.5s` 卡壳缩短为 `0.2s`，动画同步为
  `0.2s`，且卡壳期间继续恢复弹药进度。
- `JamBlunderbuss()` 后统一设置 `blunderJam=0.2s`，并重设枪械图标缩放动画
  为 `0.2s`；径向恢复环保持当前比例，不再播放归零动画。
- 新增 `BlunderAmmo.FixedUpdate()` 前后处理：原生恢复逻辑运行前暂时旁路
  `blunderJam` 的提前返回，运行后按帧消耗剩余卡壳时间，因此恢复计时不会暂停。
- `DoBlunderbussAttack()` 空弹返回后按 `no-ammo` Spine 动画自身时长调整
  `TimeScale`，确保动画总时长匹配 `0.2s`；原版空弹音效未修改。
- 01:55 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `0A10537EEA2BF38E92E152768A7A9ECCA2687DF4007E8C99AB3ADD0B5BB3B16A`。
- 按设计师要求未启动游戏；卡壳时长、动画和持续恢复由设计师实机验收。

## 2026-11-01 01:59 3B19 卡壳延长到 0.3 秒

- 按设计师要求，把空弹卡壳时长由 `0.2s` 延长到 `0.3s`。
- 同步调整 `blunderJam` 计时、枪械图标缩放动画和 `no-ammo` Spine 动画
  `TimeScale` 的目标时长；空弹音效保持不变。
- 卡壳期间继续累计原生恢复进度，仍不清零或暂停恢复。
- 01:59 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `A981FE48A88D722DDCE8E54DF0875131AEAA133B773D68D2AA41BFCA3B6346C9`。
- 按设计师要求未启动游戏；0.3 秒卡壳与持续恢复由设计师实机验收。

## 2026-11-01 02:04 3B19 重击空弹同步 0.3 秒

- 设计师反馈重击空弹卡壳仍接近 `0.5s`。
- 反编译确认普通与重击都经过 `JamBlunderbuss()`，但
  `DoBlunderHeavyAttack()` 之后另有固定 `WaitForSeconds(0.55f)`，因此重击
  仍会多锁约半秒。
- 为只在空弹失败时缩短，`DoBlunderbussAttack()` postfix 记录本次重击结果；
  对 `DoBlunderHeavyAttack` 的迭代器 IL 做条件替换，失败返回 `0.3s`，成功
  仍返回原生 `0.55s`。
- 修复初次构建缺少 `System.Reflection.Emit` 命名空间；补齐后 02:04 Release
  构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL 与构建产物哈希
  一致。插件哈希：
  `43DE65631772155D9ED2596BFA67A2CB4C5A5584A4355F4AFF2C7729A7F659D9`。
- 按设计师要求未启动游戏；普通/重击空弹时长与成功重击回归待实机验收。

## 2026-11-01 02:07 测试职责与上下文交接

- 开发标准新增：除策划明确要求外，所有测试均由策划完成并反馈；大肥鱼仅做
  实现、构建、静态检查和准备测试步骤，不自行启动或操作游戏测试。
- 同一规则已同步写入根目录和 `ModDev/AGENTS.md`，并记入 `DECISIONS.md`。
- `HANDOFF.md` 已压缩为 109 行，覆盖当前目标、验收状态、最新构建、已实现
  行为、精确下一步、风险、Git 状态和新对话入口。
- 最新构建仍为 02:04，插件哈希
  `43DE65631772155D9ED2596BFA67A2CB4C5A5584A4355F4AFF2C7729A7F659D9`。
- 所有未关闭任务保持未验收状态；最后一次策划反馈后的重击空弹修复尚待反馈。

## 2026-11-01 02:13 3B14-3B20 总体验收

- 策划确认 `3B14` 至 `3B20` 全部内容实机验收通过，暂未发现 BUG，准予通过。
- 已关闭 `3B14`、`3B16`、`3B17`、`3B18`、`3B19`、`3B20` 六个任务。
- `VERIFICATION.md` 对应章节已标记为“已通过（策划实机验收）”，未补充策划
  未提供的具体数值或截图。
- `HANDOFF.md` 已更新为当前无进行中功能任务，等待下一项需求；后续仅保留
  七武器整轮回归、枪械多弹丸和发布前手柄回归等全局事项。

## 2026-11-01 02:20 3B21 删除主界面测试环境提示窗口

- 新任务 `3B21`：删除启动后覆盖主界面的自定义测试环境提示窗口。
- 定位到提示窗口由 `StartupPatcher` 在主菜单 `StartInput()` 尾部通过确认
  窗口模板实例化并显示；已删除标题、正文、`Configure()`、`Show()` 及不再
  需要的 UI 成员解析。
- 保留 `TestRoomController.InjectMainMenuButton()` 与 patcher
  `AddTestRoomButton()` 两层按钮注入，测试房间入口、启动跳过和运行时功能
  不变。
- 源码中已无原提示窗口标题、正文和 `PatchWelcomePopup` 路径。
- 02:20 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `43DE65631772155D9ED2596BFA67A2CB4C5A5584A4355F4AFF2C7729A7F659D9`；
  patcher 哈希：
  `52C95F64AB61AED3C9969499D2666D2BF54324D3B12283122C79BD7FA807625B`。
- 按设计师要求未启动游戏；提示窗口删除和主菜单入口仍待策划完整重启验收。

## 2026-11-01 02:50 3B22.0 近战假人试装原生流血外观

- 新任务 `3B22.0`：在游戏资源中查找能够显示在敌人身上的流血外观。
- 程序集字段确认 `EnemyFleshSwarmer` 有原生
  `ParticleSystem BloodDrip` 引用；资源目录确认其来源为
  `Assets/Prefabs/Enemies/DLC/Enemy Fire Flesh Swarmer.prefab`。
- 按设计师决定直接试装，不继续做全量 bundle 外观筛选：通过 Addressables
  键 `30c995e27740a8c42a95cf117c1e3989` 加载来源 prefab，复制
  `BloodDrip` 字段所指向的粒子对象到近战假人并持续播放。
- 未启用 `Health.BloodOnHit` 的一次性命中喷血，以区分“附着在敌人身上的
  流血”和命中特效。
- 初次编译缺少 `UnityEngine.ParticleSystemModule.dll` 引用，补齐后 02:49
  Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。插件哈希：
  `0042309E021ACEB540C87A42FE1D06B4356C75AA349C53C2A76CACAC5991DAD5`。
- 按设计师要求未启动游戏；粒子位置、缩放、浓度、持续表现和退出重进由策划
  实机判断。

## 2026-11-01 02:56 3B21、3B22.0 验收与 3B22.1 血红色提示

- 策划确认 `3B21` 主界面测试环境提示窗口已删除，任务关闭。
- 策划确认 `3B22.0` 原生 `BloodDrip` 流血特效符合预期，任务关闭。
- 新任务 `3B22.1`：流血中的近战假人全身使用
  `RGB(198, 50, 53)` 血红色提示状态。
- 确认 `SimpleSpineFlash.Tint` 受辅助设置“闪烁效果”开关限制，不适合作为
  常驻状态提示，因此新增 `TestBleedingTint`。
- 新组件收集假人全部带 `SkeletonAnimation` 的 `MeshRenderer`，在初始化及
  每帧 `LateUpdate()` 中向 `_Color` 材质属性写入精确
  `Color32(198, 50, 53, 255)`；不改全局材质，并在受击闪光覆盖后自动恢复。
- 02:55 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `FAAD00EEFFA73EE80F1B48C51588BDEFB073D79DBE883F69A1F3869E78F4D87E`。
- 按设计师要求未启动游戏；全身色相、覆盖范围和受击恢复待策划实机反馈。

## 2026-11-01 03:07 3B22.1 排除流血视觉对象物理组件

- 策划反馈近战假人的受击判定框可能变大。
- 静态检查确认 `TestBleedingTint` 只读取/写入 `Renderer` 材质属性块，没有
  修改假人自身碰撞体。
- 主要风险位于 `BloodDrip` 视觉克隆：直接复制来源 GameObject 子树可能把
  原敌人附带的 `Collider2D` 或 `Rigidbody2D` 一并带入测试房。
- 激活克隆前新增物理清理：先立即禁用再删除全部 `Collider2D` 和
  `Rigidbody2D`，并在附加日志中记录移除数量。
- 03:07 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `59F7285F604B37C6421B099D86A6994DA0492F3DF74E0142CE68E5A30BC9EF91`。
- 按设计师要求未启动游戏；可通过日志 `strippedPhysicsComponents` 确认克隆
  带入了多少物理组件，并由策划回归不同距离的受击判定。

## 2026-11-01 03:24 3B22.1 进一步隔离流血视觉组件

- 最新实机日志确认 `BloodDrip` 克隆原先携带的两个非视觉组件为
  `AssignCollisionPlaneOnSpawn` 与 `TriggerSoundOnParticleCollision`；没有发现
  克隆上的 `Collider2D`、`Rigidbody2D` 或 `Health`。
- 为排除组件在克隆后、清理前执行 `Awake/OnEnable` 的副作用，改为先把来源
  `BloodDrip` 临时设为 inactive，再复制到假人。
- 克隆保持 inactive，完成纯视觉白名单裁剪后才激活；只保留 Transform、
  ParticleSystem、Renderer 和 MeshFilter。
- 假人承伤日志增加 `playerDistance`，后续可直接查看每次命中的实际世界距离。
- 03:24 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `3C985FBA45F19CE57297434FD18C9AAFFF762077A6C7D07798DC89D31F1FA17D`。
- 按策划要求未启动游戏；受击距离与视觉隔离由策划下一轮实机验证。

## 2026-11-01 15:41 3B22.1 将流血视觉移出假人层级

- 策划再次实机确认近战假人受击距离异常；最新日志显示视觉克隆已剥离
  `AssignCollisionPlaneOnSpawn` 和 `TriggerSoundOnParticleCollision`，当前树中
  没有附带 `Collider2D`、`Rigidbody2D` 或 `Health`。
- 为彻底排除新增视觉对假人层级、组件枚举或碰撞收集的影响，新增独立的
  `3BMod 流血提示` 根节点，染色控制器和 `BloodDrip` 都挂在该节点下。
- 近战假人子树现在只保留 3B22 之前的原生敌人组件和测试控制组件。
- 生成日志新增 `collidersBeforeVisuals` 与 `collidersAfterVisuals`，完整记录
  假人碰撞体类型、启用状态、中心和尺寸；受击日志继续记录 `playerDistance`。
- 15:41 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `876DF5855A40863E5ECD17D6EE050A4F52FB4919A198D61AC87764D609B6DC6B`。
- 按策划要求未启动游戏；受击距离由策划下一轮实机确认。

## 2026-11-01 15:49 3B22.1 增加血液特效开关

- 策划要求在测试菜单增加血液特效开关，默认关闭，便于分离“只改色”和
  “改色 + 血液粒子”两种情况。
- 菜单新增 `[ 8 ] 血液特效 开启/关闭`，同时支持主键盘和小键盘 `8`，并
  显示玩家附近切换提示和结构化日志。
- `BloodDrip` 粒子改为按需异步加载；关闭时销毁粒子对象并释放 Addressables
  资源，血红色全身染色始终保留。
- 使用请求版本号处理快速连续开关，防止旧异步加载完成后重新附加粒子。
- 15:48 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `E92462CA6CF67333B3B97F053A59A5247D92153048ED54F8B2FDFCC8074A9A44`。
- 按策划要求未启动游戏；默认纯改色与按 `8` 后两种状态由策划对照测试。

## 2026-11-01 15:55 暂时关闭全部 3B22 效果

- 策划关闭粒子后仍确认受击距离异常，要求暂时关闭全部 3B22 功能，以测量
  未执行 3B22 前的近战假人真实受击范围。
- 新增诊断总开关并设为关闭：不创建血红色染色节点，不加载或挂载
  `BloodDrip`，测试菜单隐藏 `8` 血液特效项。
- 保留全部 3B22 代码和开关实现，便于基线确认后直接恢复进行 A/B 测试。
- 15:55 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `8E6E09A597EA73CCA4A8AE3FBFF356C314AA021BF9E449898068C4DA66E14D15`。
- 按策划要求未启动游戏；当前安装版的原始颜色与受击范围由策划验证。

## 2026-11-01 16:00 恢复 3B22 视觉进度

- 基线诊断结束，恢复近战假人 `RGB(198, 50, 53)` 全身染色。
- 恢复测试菜单 `[ 8 ] 血液特效 开启/关闭`；BloodDrip 默认关闭，按 `8`
  按需加载和停止粒子。
- 16:00 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `419256F6FB636030D291D507E41AA6FD588775F40A730A45EFA4A9DEAA2CEE07`。
- 按策划要求未启动游戏；恢复后的视觉效果由策划继续验收。

## 2026-11-01 16:03 合并 3B22 流血视觉功能

- 策划明确染色和血液粒子属于同一个功能，不应通过测试菜单解耦。
- 移除测试菜单 `[ 8 ]` 血液特效项、相关状态、反馈、异步切换与请求版本逻辑。
- 在生成近战假人时同时创建全身染色和 `BloodDrip`；退出时由同一清理路径
  销毁视觉根节点并释放 Addressables 资源。
- 16:03 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `A67228BEF4F3595890067EB78AE16CAD890F11A7F931C81D50EA631C562C6CF1`。
- 按策划要求未启动游戏；合并后的常驻视觉由策划最终验收。

## 2026-11-01 16:08 修复 BloodDrip 未附加

- 策划实机发现近战假人只有血红色染色，没有血液粒子。
- 最新日志显示假人生成和染色成功，但没有
  `3BMod attached native blood-drip effect` 记录，也没有加载失败警告。
- 根因是 `AttachBloodDripEffect()` 在近战假人生成协程内执行，而
  `inTestRoom` 要在两个假人和菜单全部创建后才置为 `true`；附加协程加载完成
  后检查该标志并提前退出。
- 移除过晚初始化的 `inTestRoom` 检查，改为只验证 `dummyRoot` 和
  `bleedingEffectRoot` 是否存在；退出时两者被销毁，仍可正确中止附加。
- 16:08 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `5AF6F6ACA597A5CDD6EEF474B0275912EA2ECE289BDD1E2F9741914D83C84A6A`。
- 按策划要求未启动游戏；修复版血液粒子由策划实机确认。

## 2026-11-01 16:12 3B22 总体验收并交接

- 策划确认 `3B22` 全部任务通过验收：近战假人全身血红色染色与原生
  `BloodDrip` 共同显示，退出重进、受击表现和受击范围均正常。
- 关闭 `3B22.0` 与 `3B22.1`；当前没有进行中的功能任务。
- 最终安装版为 16:08 Release 构建，插件哈希
  `5AF6F6ACA597A5CDD6EEF474B0275912EA2ECE289BDD1E2F9741914D83C84A6A`，
  patcher 哈希
  `52C95F64AB61AED3C9969499D2666D2BF54324D3B12283122C79BD7FA807625B`。
- 压缩更新 `HANDOFF.md`，下一步转为等待新任务、七武器整轮回归和发布前
  双输入回归。

## 2026-11-01 16:43 实现 3B23 匕首重击流血

- 策划确认 `3B23` 规则：直接伤害减半；每把成功命中的飞刀加一层，最高
  十层；整组共享 `2.5s` 持续时间，任意有效命中刷新；每 `0.25s` 聚合跳伤。
- 动态数值定为直接伤害 `0.5H`、每层每次跳伤 `0.1H`；基础 `H=1.5` 时
  `x=0.15`，四层完整持续理论总伤害 `9.00`，对应原版基础六把飞刀全中。
- 新增 `DaggerBleedDamagePatch`，仅在 `Health.DealDamage` 的攻击者为玩家
  `ThrownDagger` 时减半直接伤害；同一飞刀与同一敌人去重后再加层。
- 新增每敌人独立的 `DaggerBleedDebuff`，使用固定 `0.25s` 相位聚合跳伤，
  最后一跳后清除；跳伤使用 `NoReaction` 与 `DoesntChargeRelics`。
- 新增 `DaggerBleedTint`，按层数在敌人 Spine 网格原色与
  `RGB(198, 50, 53)` 之间插值；十层达到目标血红色。
- 删除 `TestBleedingTint`、`BloodDrip` 资源加载/克隆和近战假人常驻染色，
  改为只在实际流血状态存在时染色。
- 16:43 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `A6DF91582883693004EE94CFC81ABE229BA203912EEACDDAD8977DBA8565FE77`。
- 按测试职责未启动游戏；`3B23` 等待策划实机验收。

## 2026-11-01 18:22 分析 3B23 首次运行日志

- 策划实机运行后，只读检查最新 `Player.log`；未启动或操作游戏。
- 当前测试房动态单段原始伤害 `H=2.25`，日志所有匕首重击直接伤害均从
  `2.25` 减为 `1.125`，每层 `x=0.225`，与动态规则一致。
- 四层跳伤记录 `0.900`，十层记录 `2.250`；满层额外命中记录
  `stacks=10/10, added=False`，同时刷新到期时间。
- 满层窗口从 `expiresIn=2.45s` 到 `0.20s` 共 10 次聚合跳伤，随后输出
  `reason=duration elapsed` 并清除；近战与远程假人独立计时和清除。
- 所有跳伤均有一条对应 `NoReaction`/`DoesntChargeRelics` 的测试假人承伤
  记录。连续伤害跳字来自真实的直接命中和 `0.25s` 流血流，不是同一事件
  被重复执行；策划已明确暂不优化显示。
- 日志未出现旧假人常驻染色或 `BloodDrip` 加载记录，也未发现新的 `3B23`
  相关异常。启动阶段的 `SkeletonAnimationLODGlobalManager.Update()` 空引用
  为既有风险。
- `3B23` 核心机制记录为部分通过；颜色、闪白兼容、实际敌人死亡清理和最终
  验收仍待策划反馈。

## 2026-11-01 19:07 实现 3B23.1 血滴速度

- 策划验收通过 `3B23.0`，并将 `TASKS/3B23.md` 归档为
  `TASKS/3B23.0.md`。
- 新任务 `3B23.1` 定义：流血期间使用原生 `BloodDrip`，动画速度按
  `0.25 × (层数 + 1)`；1 层 `0.50`、2 层 `0.75`、3 层 `1.00`，
  10 层 `2.75`，不改变敌人本体动画。
- `DaggerBleedDebuff` 现会在首次叠层时异步加载 Flesh Swarmer 的
  `BloodDrip`，按当前敌人视觉根节点附加纯视觉克隆。
- 每次叠层和满层刷新更新全部子粒子系统的 `simulationSpeed`；流血到期时
  停止加载、销毁克隆并释放 Addressables 句柄。
- 19:07 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装 DLL
  与构建产物哈希一致。插件哈希：
  `541DD0483D2908BCEE69ED97DD6E0B7C7B839736B83230D0C46C3966294E956B`。
- 按测试职责未启动游戏；`3B23.1` 等待策划验证 1/3/10 层速度、位置和清理。

## 2026-11-01 19:18 验收 3B23.1

- 策划完成实机测试后，只读检查最新 `Player.log`；未由大肥鱼启动游戏。
- 近战与远程假人均成功附加原生 `BloodDrip`，日志显示每个目标有 2 个粒子
  系统；1 至 10 层速度依次为
  `0.50/0.75/1.00/1.25/1.50/1.75/2.00/2.25/2.50/2.75`。
- 十层额外命中保持 `animationSpeed=2.75`，状态记录 `added=False` 且刷新
  持续时间。
- 两个假人的速度和层数独立；流血到期后均清除。未出现血滴加载失败或
  `3B23.1` 新增异常。
- 策划验收通过并关闭 `3B23.1`；当前没有进行中的功能任务。

## 2026-11-01 20:34 调查 3B24.0 小怪硬直与控制

- 策划新增只读调查任务：搜索原版敌人眩晕、倒地、美术资源；随后明确范围
  扩展为所有能对小怪造成硬直的效果，并排除 Boss/小 Boss。
- 未编译、未启动游戏、未修改原版程序集、预置体、美术资源或存档。
- 简体中文可见文本未发现“眩晕”“硬直”“倒地”作为独立机制名；实际存在
  “冻结”“击退”“支配”描述，“击倒”只用于击败语境。
- 代码与预置体确认普通受击打断约 `0.5s`，蹦跳怪/血肉爬怪短硬直
  `0.2s`，施法投射物硬直约 `2s`，雪原狗一次性倒地 `2.25s`，
  冲锋遁地虫撞墙硬直 `1s`，分段虫头部受击停控 `0.5s`、切分新头眩晕
  `1s`，人形怪 `Cower` 倒地约 `3s + 0.633s`。
- `AddIce` 是速度 `10%`、动画 `25%` 的减速冻结，默认 `3s`；
  `AddFreezeTime` 才是真正全局停时。`AddCharm` 会改阵营并默认持续 `5s`。
- 已核对 `knockback/stagger` 人类参考动画、目标小型敌人的 Spine 动画名、
  `HitFX`、冻结/支配群体 VFX 及各自的 Ice/Charm 状态计时预制体。
- 结论写入 `TASKS/3B24.0.md`、`VERIFICATION.md` 与 `DECISIONS.md`；
  等待策划决定是否采用。

## 2026-11-01 20:45 评估锤重击 3 秒硬控

- 只读核对锤重击、`Swipe`、`Health.DealDamage`、`UnitObject.DoKnockBack`
  和小怪各类原生硬直入口；未修改、未编译、未启动游戏。
- 锤重击识别简单：可组合 `AttackType=Heavy`、玩家当前武器为锤和
  `DoingHeavyAttack`；每个 `Swipe` 对每个目标去重可避免暴击双承伤重复触发。
- 原版没有统一的单体 `StartStun(duration)`。`AddIce(3)` 现成安全但不是完全
  硬控；`AddFreezeTime` 能暂停移动与 Spine，但需自行计时、清理并处理全局
  停时遗物冲突；逐怪原生动画需要按多个怪物家族分别接入。
- 评估结论：基础命中接入容易；统一 3 秒真硬控为中等难度；逐类原生眩晕/
  倒地表现为中高难度。建议先做统一可刷新硬控，再做分族动作优化。

## 2026-11-01 20:49 简化锤重击单次硬直评估

- 策划取消统一 3 秒和动作时长要求：只需目标具备兼容原生方法与美术时，
  由锤重击触发一次。
- 原生重击已经会触发短 Vulnerable、普通打断、低血狗倒地、人形 `Cower`
  击飞和分段虫停控；额外适配集中在施法者 `DoStunned`、未过门槛的狗倒地
  和冲锋虫撞墙眩晕。
- 推荐按普通小怪白名单逐类型适配，`Swipe.Init` 标记锤重击，每个挥击对每个
  目标只触发一次；所需方法或 Spine 动画不存在时直接跳过。
- 评估结论：整体中低难度；不做任意反射调度，也不增加通用硬控兜底。

## 2026-11-01 20:56 实现 3B24.1 假人移动与快捷键

- 拆分测试房近战假人的移动和攻击状态：`2` 控制移动，`3` 控制近战攻击，
  `4` 控制炮塔攻击；移除旧 `9`、`0` 分支。
- 移动关闭时恢复测试房初始位置并冻结刚体；移动开启时恢复原生守卫寻路、
  原始速度和刚体运动。
- 移动开启但攻击关闭时，通过攻击延迟和远程攻击类型开关抑制攻击，保持两者
  独立。
- 菜单增加移动状态行和反馈，状态栏改为 `1 / 2 / 3 / 4`。
- 20:56 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `853DB9DA475058FD6FFEA885A50E83DA24CEB05E1E6F94C1A992450AD895334F`。
- 按测试职责未启动游戏；20:56 安装构建交由策划实机验收。

## 2026-11-01 21:15 验收并关闭 3B24.1

- 策划确认 `3B24.1` 当前实现验收通过并关闭任务。
- 已验收 `2` 假人移动、`3` 假人攻击、`4` 炮塔攻击，以及旧 `0`、`9`
  失效和移动/攻击独立流程。
- 当前没有进行中的功能任务；最新安装版仍为 20:56 Release 构建。

## 2026-11-01 21:25 实现 3B25.0 锤重击半速移动

- 先建立 `TASKS/3B25.0.md`，再开始实现；保留全部既有未提交改动。
- 静态核对原版发现锤重击前 `0.5s` 每帧清零速度，之后在
  `ChargingHeavyAttack` 状态固定使用 `RunSpeed × 0.7`。
- 新增玩家控制器后置补丁和 `DoHammerHeavyAttack.MoveNext` 后置补丁：仅当
  当前武器为锤且处于重击蓄力并有移动输入时，以当时
  `GetPlayerMaxSpeed() × 0.5` 为实际速度。
- 不修改 `RunSpeed`、全局输入、时间缩放或其他武器状态；重击结束后停止
  覆盖，交回原生移动状态机。
- 首次构建依次修正了私有方法名引用和私有字段直接访问，随后 21:25 Release
  构建成功，插件与 patcher 均 0 warnings、0 errors，安装文件哈希一致。
- 按测试职责未启动游戏；任务保持进行中，等待策划实机验收。

## 2026-11-01 21:33 修订 3B25.1 释放阶段半速移动

- 策划将 `3B25.0` 修订为 `3B25.1`；旧版蓄力阶段半速方案未验收并由新方案
  取代，任务文件已改名。
- 移除 `DoHammerHeavyAttack.MoveNext` 后置补丁和蓄力状态接管，恢复原版蓄力
  阶段移动行为。
- 释放阶段按 `Attacking + DoingHeavyAttack + 当前武器为锤` 判断；有方向
  输入时按当时有效正常移速的 50% 覆盖速度，同时按输入覆盖 `forceDir` 并
  同步 `UnitObject.vx/vy`，无输入时停止。
- 21:33 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `71646D3CB11E2895BF9C733A714EE1838B5822819FBD0F2BC811BD905E6A59D5`。
- 按测试职责未启动游戏；`3B25.1` 等待策划实机验收。

## 2026-11-01 21:43 验收并关闭 3B25.1

- 策划确认锤重击蓄力阶段、释放后到攻击结束的半速移动及恢复行为验收通过。
- `3B25.1` 已关闭；最新实机验收版本仍为 21:33 Release 构建。

## 2026-11-01 21:51 实现 3B25.2 概率秒杀普通小怪

- 新建 `TASKS/3B25.2.md` 后开始实现，保留全部既有未提交改动。
- 在 `Health.DealDamage` 前缀识别玩家锤重击，限制为 `Heavy`、存活
  `Team2` 目标；每个玩家按 `TimeOfAttack + Health` 去重，同一轮重击对同一
  目标最多一次判定。
- 每次使用 `0–99 < 33` 判定；成功时把本次伤害提升到目标当前生命值，继续
  使用原版死亡、掉落和回调流程。
- Boss 通过 `UnitObject.IsBoss` 排除；Guardian 小 Boss 额外检查
  `isMiniBoss`。Jelly Boss 配置资源确认 Boss 与小 Boss 实例标记为真。
- 21:51 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `26157397AB1BF3E7DEA20B9741F31A3BB76A6693C9BDE3F67BE079AEB2ED2DA7`。
- 按测试职责未启动游戏；`3B25.2` 等待策划实机验收。

## 2026-11-01 22:00 分析 3B25.2 实机日志

- 只读分析 21:58 最新 `Player.log`，未启动或操作游戏。
- 日志共 21 次有效秒杀判定：9 次 `instant-kill`、12 次
  `normal-damage`，当前样本成功率 42.86%；样本不足以评估 33% 精度。
- 同一 `attackTime` 下多次出现两个不同目标各自独立判定；未发现同一目标在
  同次攻击内重复掷骰。测试房 100 万生命假人成功分支承伤提升到
  `1000000`，失败分支保持普通 `6.00`。
- 正式房间两只森林虫已进入判定，但原版锤重击 `27.63` 已高于其当前生命值
  `9.5/11`，无法单独验证秒杀分支。
- 本次日志没有 Boss/小 Boss 目标，排除规则仍待正式房间验证。
- 未发现 3B25.2 相关异常；启动仍为既有 Skeleton LOD 空引用，结束时出现
  DOTween safe mode 13 个错误汇总。任务保持进行中，实机状态记为部分通过。

## 2026-11-01 22:02 分析 Boss Rush 日志

- 只读核对 `Boss Rush_SHOWN` 至当前日志末尾，未启动或操作游戏。
- Boss Rush 段记录 40 次锤重击释放，仅 4 次普通小怪秒杀判定，目标全部为
  森林虫；Boss 目标判定为 0 次。
- 同期出现 2 次 Boss/小 Boss 死亡回调日志、Jellyfish Boss 的受击/死亡
  音效路径事件及 `KILL_BOSS_1` 成就解锁，支持 Boss 未被秒杀排除。
- 日志仍有 199 条缺失脚本警告、6 条 Jellyfish 受击 FMOD 事件缺失；未发现
  3B25.2 相关异常。Boss 死亡后另有 2 条 static body `MovePosition` 警告。
  未遍历全部 Boss/小 Boss，任务保持部分通过。

## 2026-11-01 22:05 暂时验收并关闭 3B25 系列

- 策划确认 3B25 系列暂时通过并结束。
- `3B25.1` 的锤重击释放阶段半速移动、`3B25.2` 的普通小怪 33% 秒杀与
  Boss/小 Boss 排除均已关闭。
- 未遍历全部 Boss/小 Boss，且 33% 概率样本不足，保留为后续回归风险。
- 当前没有进行中的功能任务。

## 2026-11-01 22:24 实现 3B26 拳套重击命中无玩家反弹

- 新建 `TASKS/3B26.md` 后开始实现，保留全部既有未提交改动。
- 只读核对原版拳套重击：首次伤害由 `HandleAnimationStateEvent` 直接结算，
  后续连段通过原生 `CreateSwipe` 结算。
- 命中回调查到根源：目标 `Health.DontCombo` 为真时调用
  `PlayerController.CancelLunge(combo.HitKnockback)`；参数非零时
  `CancelLunge` 使用当前朝向的反方向调用 `UnitObject.DoKnockBack`。
- 新增 `GauntletHeavyHitRecoilPatch`，仅在 `DoingHeavyAttack`、当前武器
  `PrimaryEquipmentType == Gauntlet(400)` 且命中反弹参数非零时把参数归零；
  不覆盖玩家坐标，不修改全局伤害、碰撞、输入或敌方正常击退。
- 22:23 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `E6AB7D519164A69456E7DB454A1642D324B8E5E3FB4042E69CE7ADB613F72D2F`。
- 成品程序集确认 Harmony 目标为 `PlayerController.CancelLunge`，并包含
  `DoingHeavyAttack`、`PrimaryEquipmentType` 和 `Gauntlet(400)` 条件。
- 按测试职责未启动游戏；`3B26` 等待策划实机验收。

## 2026-11-01 22:33 验收关闭 3B26 并实现 3B26.1

- 策划确认 `3B26` 实机验收通过并关闭；拳套重击命中不再反弹玩家位置，
  既有伤害、动作和输入行为正常。
- 新建 `TASKS/3B26.1.md` 后开始实现，保留全部既有未提交改动。
- 核对原版拳套重击共有 `S1 - Deal Damage` 与
  `S2 - Deal Damage 1…5` 六个伤害事件；首段直接结算 `Heavy` 伤害，
  后续段由 `PlayerWeapon.CreateSwipe` 生成异步 Swipe。
- 按整次攻击的原生段序号设置倍率：`100%/110%/120%/130%/140%/150%`。
  同段多目标共享倍率；倍率在 `CreateSwipe` 调用时固化到初始
  `BaseDamage`，避免异步命中时读取后续段号。未修改距离、范围、动画或碰撞。
- 新增 `GauntletHeavyDamageRampEventPatch` 与
  `GauntletHeavyDamageRampSwipePatch`，并提供带段号和前后伤害的调试日志。
- 22:32 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `AF213860E6B8B5ABA90167013C72E9E4C8146A15E94B6698606F459744DF7B5F`。
- 成品程序集确认两个 Harmony 目标、可修改 `BaseDamage` 参数和 `0.10`
  倍率步长均已编译。
- 按测试职责未启动游戏；`3B26.1` 等待策划实机验收。

## 2026-11-01 22:41 排查并修复 3B26.1 首次未生效

- 策划报告 `3B26.1` 未生效；只读检索 22:36 最新 `Player.log`，未启动游戏。
- 日志确认插件与段事件补丁均正常挂载，`S2 - Deal Damage 1–4` 的段号识别
  和倍率日志正常，但没有 `gauntlet-heavy damage ramp applied`。
- 根因一：重击后续 Swipe 的原始伤害日志为 `damage=1.50, attack=Melee`；
  `CreateSwipe` 实参是 `Melee(0)`，首次补丁错误要求 `Heavy(1)`，所以缩放
  条件全部被拦截。
- 根因二：本局 `S1 - Deal Damage` 出现 0 次，实际重击段从
  `S2 - Deal Damage 1` 开始；不能统一把 `S2-1` 当成实际第 2 段。
- 修复移除 `AttackType == Heavy` 条件，并增加 `DoAttackRoutine` 新重击
  重置。出现 `S1` 时 `S2-1` 为第 2 段；没有 `S1` 时 `S2-1` 为实际第 1 段。
- 22:40 修复版 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；
  构建产物与安装 DLL 哈希一致。插件哈希：
  `C034024CE19BEFEF0C59278F4B34B7444CA0DB3E36609C67EAB97710C31AAE91`。
- 成品程序集确认 `DoAttackRoutine`、`HandleAnimationStateEvent` 和
  `CreateSwipe` 三个 Harmony 目标，以及 `0.10` 倍率步长已编译。
- 修复版等待策划复测。

## 2026-11-01 22:47 修复 3B26.1 真实伤害段计数

- 策划反馈第二次实机伤害仍有问题；只读检索 22:43 最新 `Player.log`。
- 日志确认倍率已生效为 `1.50 / 1.65 / 1.80 / 1.95`，但正对距离约
  `2.49` 的首次真实命中直接为 `1.65`，因为前一个动画段挥空；同一轮重击的
  后续动画序列又会从 `S2-1` 开始，导致倍率回退为 `1.65`。
- 根因：此前按生成动画事件和 Swipe 缩放，错误地把挥空段计入，也错误依赖
  会重启的 `S2` 标签。改为在 `Health.DealDamage` 中按实际承伤帧计数。
- 同一帧多目标与暴击双承伤共享一个段倍率；新承伤帧才增加 `0.10`。
  每次 `DoAttackRoutine` 新重击重置计数。
- 22:46 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `0A10C90444EBAEBF735F8F62E97C6F3AB17150E26C189FD6B333D2E0B5B76ABB`。
- 成品程序集确认 `DoAttackRoutine` 重置补丁与 `Health.DealDamage` 前缀，
  状态包含 `SuccessfulSegment`、`LastDamageFrame` 和 `0.10` 倍率步长。
- 按测试职责未启动游戏；真实承伤段版本等待策划复测。

## 2026-11-01 22:57 结束 3B26.1 部分验收并实现 3B26.2

- 策划结束 `3B26.1` 当前部分验收，改立 `3B26.2`：每次命中敌人为本次重击
  后续段增加 `10` 个百分点，形成周围敌人越多后续伤害越高的效果。
- 保留真实承伤路径，移除固定段序增伤。当前承伤帧开始时先结算上一帧
  `PendingHitCount × 0.10`，再对本帧全部目标使用固定倍率。
- `TargetsHitThisFrame` 以 `Health` 去重：同段多敌人分别累计，同一敌人的
  暴击双承伤或同帧重复回调只计一次；空挥不进入承伤路径。
- 每次 `DoAttackRoutine` 新重击清零段数、待结算命中、增伤和目标集合。
- 22:56 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `5861D4684CBA2982CEBE173FEC6DF3A798542FC4B7E129C763EE682C0E0B468D`。
- 成品程序集确认 `HashSet<Health> TargetsHitThisFrame`、
  `PendingHitCount`、`LaterSegmentBonus` 和 `0.10` 命中增伤步长已编译。
- 按测试职责未启动游戏；`3B26.2` 等待策划实机验收。

## 2026-11-01 22:59 分析 3B26.2 实机日志

- 只读分析 22:59 最新 `Player.log`，未启动或操作游戏。
- 单目标重击记录 `1.50 / 1.65 / 1.80 / 1.95 / 2.10`，对应
  `100%/110%/120%/130%/140%`，符合每段命中一个敌人的累计方式。
- 连续双目标记录 `1.50 / 1.80 / 2.10 / 2.40 / 2.70 / 3.00`，对应
  `100%/120%/140%/160%/180%/200%`；同一段的两个目标倍率一致。
- 部分段只命中一个敌人时，后续倍率只增加 `0.10`；每次新重击均输出重置
  记录。近战与远程假人被作为两个不同目标分别计数。
- 本次日志没有暴击样本，尚不能验证同一敌人暴击双承伤只计一次命中。
- 未发现 3B26.2 新增异常；任务状态更新为部分通过，等待暴击去重和最终验收。

## 2026-11-01 23:03 分析暴击日志并关闭 3B26.2

- 只读分析 23:02 最新 `Player.log`，未启动或操作游戏。
- 日志共 96 条拳套承伤：`newHit=True` 48 条、同目标同帧暴击重复
  `newHit=False` 48 条；所有重复保持同段同倍率，没有额外累计。
- 单目标暴击基础 `4.50` 按 `1.00–1.50` 递增到 `6.75`；双目标双暴击全段
  从 `4.50` 按 `1.00/1.20/1.40/1.60/1.80/2.00` 递增到 `9.00`。
- 7 次新重击均独立输出重置记录；近战与远程假人作为不同目标正确共享同段
  倍率并分别推动后续增伤。
- 未发现 3B26.2 新增异常。本次没有普通攻击和其他武器样本，隔离由静态
  条件 `DoingHeavyAttack + Gauntlet(400) + Team2` 保证。
- 策划实机测试和日志已覆盖本任务核心验收标准，`3B26.2` 验收关闭。

## 2026-11-01 23:13 最终验收当前任务并压缩交接

- 策划确认当前任务已验收；`3B26.2` 保持已关闭，当前没有进行中的功能任务。
- 将 `HANDOFF.md` 从 119 行压缩到 88 行，只保留当前目标、团队测试规则、
  已验收机制摘要、最新构建/实机证据、开放风险、三步下一步、Git 状态和
  硬性禁止项。
- 详细实现与失败修复过程继续保存在任务、`VERIFICATION.md` 和本工作日志；
  新对话默认不整篇加载 `WORKLOG.md`。
- 本次只整理文档，没有代码或构建变更；最新安装版仍为 22:56 Release 构建，
  插件哈希 `5861D4684CBA2982CEBE173FEC6DF3A798542FC4B7E129C763EE682C0E0B468D`。

## 2026-11-01 23:38 实现 3B27.0 锁链重击无敌结束后可翻滚

- 策划澄清“流星锤”对应项目中的锁链 `EquipmentType.Chain`，不是锤
  `EquipmentType.Hammer`；新建 `TASKS/3B27.0.md`。
- 只读核对原生 `PlayerFarming.DodgeRoll()` 与
  `PlayerWeapon.DoChainHeavyAttack()`：锁链重击保持 `Attacking`，原生翻滚
  只将输入写入 `DodgeQueued` 并提前返回，而无敌计时在落地后先于约 `0.5s`
  收尾结束。
- 新增 `ChainHeavyRollUnlockPatch`。仅在当前锁链重击、`DoingHeavyAttack`、
  `Attacking` 且 `UntouchableTimer <= 0` 时，于存在当帧输入或排队输入时
  临时设置 `CurrentAttackState = CanBreak`，让原生 `DodgeRoll()` 接管；
  失败时恢复 `Begin`，不修改无敌时长或其他武器。
- 23:38 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `186B81F6220BACF8E8A13806AB44E56AEE0BEA68DF4928B2F8C81AAEB2DE71D9`。
- 成品程序集确认 Harmony 目标、隔离条件和失败回滚均已编译。
- 按测试职责未启动游戏；`3B27.0` 等待策划实机验收。

## 2026-11-01 23:51 验收 3B27.0 并实现 3B27.1

- 策划确认 `3B27.0` 实机验收成功，锁链重击无敌结束后的翻滚行为符合需求，
  任务关闭。
- 新建 `TASKS/3B27.1.md`：锁链重击后的首次普通攻击必定使用连击终结攻击。
- 只读确认原版 `PlayerWeapon.DoAttackRoutine` 以 `CurrentCombo` 选择动画、
  突进、伤害和范围，并在攻击结束后循环推进索引；`WeaponData.Combos`
  最后一项即原生连击终结攻击。
- 新增 `ChainHeavyFinisherComboMechanic`：
  - `PlayerController.MakeUntouchable` 在锁链重击正式释放后记录一次待生效
    状态；此时必须为锁链、`DoingHeavyAttack` 和 `Attacking`，充能中断
    发生在此之前，不会触发。
  - `PlayerWeapon.DoAttackRoutine` 仅在非强制重击时消费该状态，并把
    `CurrentCombo` 设为 `Combos.Count - 1`；状态不可叠加且失败时清除。
  - 不直接播放动画、不复制伤害，也不修改连击数据。
- 23:50 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `5A3C90E7564BA42B1CD3B9923F2B8BBFBDEC24DDCC096F8607DCA0F84AB5F06F`。
- 成品程序集确认两个 Harmony 目标、锁链隔离条件和
  `Combos.Count - 1` 索引写入均已编译。
- 按测试职责未启动游戏；`3B27.1` 等待策划实机验收。

## 2026-11-01 23:55 修复 3B27.1 全武器无法攻击

- 策划报告 3B27.1 安装后所有武器无法攻击；只读检查最新 `Player.log`，
  未启动游戏。
- 日志从 23:53 起持续出现：
  `MissingFieldException: Field 'PlayerWeapon.playerFarming' not found`。
  根因是 `ChainHeavyFinisherComboMechanic` 对该公开属性执行了字段反射，
  类型初始化在每次 `DoAttackRoutine` 前缀中抛异常，导致所有普通攻击中断。
- `PlayerWeapon.playerFarming` 在正式程序集中是公开属性，底层字段名为
  `_playerFarming`。修复直接使用原版公开属性，不再反射访问；终结攻击
  逻辑保持不变。
- 23:55 修复版 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；
  构建产物与安装 DLL 哈希一致。插件哈希：
  `40BACF5220348CCAD9EE18BF2D69F5F2E7A850F0FD55F2D34CAB63A967F3BCB7`。
- 成品程序集确认错误字段反射已移除；按测试职责未启动游戏，等待策划确认
  普通攻击恢复并继续验收 3B27.1。

## 2026-11-02 00:04 验收 3B27.1 并实现 3B27.2

- 策划确认 `3B27.1` 验收完成：所有武器普通攻击正常，锁链重击后的首次
  普通攻击为连击终结攻击，任务关闭。
- 新任务 `3B27.2`：锁链重击无敌结束后即可普通攻击，首击仍为连击终结；
  禁止无敌结束前输入的翻滚排队并在结束时自动释放。
- 只读核对原生 `PlayerWeapon.Update`：普通攻击只在
  `Moving`、`Dodging`、`Stealth` 等非 `Attacking` 状态接收，因此需主动结束
  剩余锁链重击状态，不能只修改连击索引。
- 新增 `PlayerWeapon.Update` 前置补丁：无敌归零、当帧普通攻击输入且待终结
  状态存在时，停止剩余锁链重击协程、清除 `DoingHeavyAttack`，将状态交还
  `Moving`，再由原版同帧流程启动普通攻击；3B27.1 前缀随后写入最后一段
  连击索引。
- 修改翻滚补丁：无敌期间持续清除 `DodgeQueued`，无敌结束后仅接受当帧新按
  下的翻滚；原有的结束后翻滚能力保留。
- 00:03 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `36F6FD5759C61B220652F217C0815ACE0F353D68980660C25C763A920BA8868C`。
- 成品程序集确认攻击窗口、翻滚队列清理和三个相关 Harmony 目标均已编译。
- 按测试职责未启动游戏；`3B27.2` 等待策划实机验收。

## 2026-11-02 00:15 验收 3B27.2 并实现 3B27.3

- 策划确认 `3B27.2` 验收完成：无敌结束后普通攻击、终结首击、旧翻滚输入
  丢弃及结束后新翻滚正常，任务关闭。
- 新任务 `3B27.3`：锁链重击强制终结攻击在伤害判定完成后即可立即翻滚。
- 只读确认原生普通攻击伤害由 Spine 事件 `Attack Deal Damage` 执行；此时
  `CurrentCombo` 尚未推进，可用最后索引精确识别本次强制终结攻击。
- 在强制终结活动状态下增加伤害事件后置补丁；只在非重击、锁链、
  `CurrentCombo == Combos.Count - 1` 时设置
  `CurrentAttackState = CanBreak`，随后由原生翻滚接管。
- 未接锁链重击的普通终结攻击和其他武器不满足活动标记，保持原版节奏。
- 00:15 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `1B45D165FD4E0A674693D3F21BB7300E2EA7A65DB47A3B088F41134AE3C4F50E`。
- 成品程序集确认 `HandleAnimationStateEvent` 后置补丁、`Spine.Event`
  参数、严格事件名及 `CanBreak` 写入均已编译。
- 按测试职责未启动游戏；`3B27.3` 等待策划实机验收。

## 2026-11-02 00:22 修复 3B27.3 伤害前即可翻滚和移动

- 策划实机发现锁链重击后的终结攻击在造成伤害前仍可翻滚，并可提前移动。
- 只读核对确认原版动画事件顺序允许 `Attack Can Break` 早于
  `Attack Deal Damage`；`DodgeRoll()` 会通过可中断攻击状态提前执行，
  `MoveFromCanBreakState()` 也会提前把玩家切到 `Moving`。
- 增加两个前置锁：强制终结攻击等待伤害期间，`DodgeRoll` 直接返回 false
  并清除 `DodgeQueued`；`MoveFromCanBreakState` 直接返回 false，不切换移动。
  `Attack Deal Damage` 后置补丁完成时清除 `ForcedFinisherActive`，两把锁
  在同一节点解除。
- 未接锁链重击的普通终结攻击、其他武器、heavy flow 不满足活动标记，
  不应用两把锁。
- 补充锁状态校验：非 `Attacking`、非锁链、重击状态或非最后连击索引会立即
  清除强制终结活动标记，防止受击或换武器后永久禁止翻滚与移动。
- 00:23 修复版 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；
  构建产物与安装 DLL 哈希一致。插件哈希：
  `7AC74B3F4C03AA12C1F2006502171E9B5B0CD0A7A18B2F3625649D0E9F51EE7A`。
- 成品程序集确认两个前置方法均返回 `bool`，等待伤害时拦截原生翻滚和移动，
  `Attack Deal Damage` 后置补丁清除活动标记后放行；异常中断会清除标记。
- 按测试职责未启动游戏；修复版等待策划复测。
- 策划复测仍可在伤害前翻滚/移动。根因是原版在 `Attack Can Break` 后先推进
  `CurrentCombo`，前置锁检查“最后索引”时误判并清除活动标记。
- 已移除前置锁中的索引条件，只保留 `Attacking + 锁链 + 非重击`；最后一段
  校验继续保留在伤害事件后置补丁中，此时索引尚未推进。
- 00:32 修正版 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；
  构建产物与安装 DLL 哈希一致。插件哈希：
  `D22553C61D1741E2BC819D4E341D5EC0425D90EA8A9D7FE22C721D09AC769DE2`。

## 2026-11-02 00:37 撤回 3B27.3 全部实现

- 策划要求回退 `3B27.3` 的全部改动，恢复到 `3B27.2` 验收行为。
- 删除 `ChainHeavyFinisherComboMechanic` 中的 `ForcedFinisherActive`、
  `OnAttackDamageEvent`、`IsAwaitingFinisherDamage`，以及
  `HandleAnimationStateEvent` 后置补丁、伤害前 `DodgeRoll` 锁和
  `MoveFromCanBreakState` 锁。
- 保留 3B27.1 的终结首击和 3B27.2 的无敌结束攻击/翻滚窗口，不触碰
  `ChainHeavyRollUnlockPatch` 的 3B27.2 行为。
- 00:36 回退版 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；
  构建产物与安装 DLL 哈希一致。插件哈希：
  `DD8D0E57340A0E42E866D0C4AE7F01C938E5875C07CC128D18598BA18B172622`。
- 成品程序集确认 3B27.3 的三个 Harmony 目标及相关状态字段均已消失；
  按测试职责未启动游戏。

## 2026-11-02 00:50 修复 3B27.2 翻滚后终结攻击被吞

- 策划报告 3B27.2 在无敌结束瞬间翻滚时，翻滚末尾普通攻击被吞；翻滚后
  立刻普通攻击不播放终结动画并锁住移动。
- 只读检查最新安装版，确认只加载 3B27.0–3B27.2 目标，3B27.3 无残留。
- 根因假设与代码路径吻合：锁链重击通过 `DoAttackRoutine` 启动独立子协程；
  翻滚调用 `StopAttackRoutine()` 未终止该子协程，其延迟写回 `Idle` 可覆盖
  翻滚后的终结普通攻击。
- 修复在两条路径增加清理：
  - 翻滚解锁原生翻滚前调用 `PlayerWeapon.StopAllCoroutines()`。
  - 强制终结普通攻击写入最后连击索引前再次调用 `StopAllCoroutines()`。
- 00:49 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `17AB3D1EA5097B6F6C76A4727061D21DB193864B08D6B4D50782B8AD193C2265`。
- 成品程序集确认两个协程清理点均已编译；按测试职责未启动游戏，等待策划
  复测。

## 2026-11-02 00:56 验收 3B27.2.1 并实现 3B27.4

- 策划确认 `3B27.2.1` 验收完成：翻滚末尾和翻滚后的终结普通攻击恢复，
  动画与移动状态无残留，任务关闭。
- 新任务 `3B27.4`：锁链重击仅在实际命中敌人后，才允许无敌结束瞬间翻滚。
- 新增 `ChainHeavyEnemyHitTracker`：
  - 每次新强制重击开始时清零。
  - `Health.DealDamage` 前缀仅在攻击者为玩家、当前武器为锁链且
    `DoingHeavyAttack` 时判断目标。
  - 有效目标要求 `Team2`、非玩家/友军、启用且存活、具备 `UnitObject`；
    排除 `BreakableObject`、`BreakableDecorationObject`、`BreakableTile`。
- `ChainHeavyRollUnlockPatch.ShouldUnlockRoll` 增加本次有效敌人命中条件；
  空挥或仅命中可破坏物时继续受原生 `Attacking` 限制。
- 00:55 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `80C4B0482113F8F1A01AA5F6169D05AD8517F6D0ED7518B678E7BEAD7FC9B1DF`。
- 成品程序集确认命中记录、目标过滤、新重击清零和翻滚门槛均已编译。
- 按测试职责未启动游戏；`3B27.4` 等待策划实机验收。

## 2026-11-02 00:59 验收并关闭 3B27.4

- 策划确认命中敌人可立即翻滚，空挥和仅命中场景可破坏物不会开放瞬间
  翻滚，`3B27.4` 实机验收通过并关闭。
- 当前没有进行中的功能任务；今日功能开发结束。
- 将 `HANDOFF.md` 压缩为当前目标、已验收机制、最新构建/实机、开放风险、
  三步下一步和 Git 状态，减少新对话恢复所需上下文。
- 本次不新增代码或构建；最新安装版仍为 2026-11-02 00:55 Release 构建，
  插件哈希
  `80C4B0482113F8F1A01AA5F6169D05AD8517F6D0ED7518B678E7BEAD7FC9B1DF`。

## 2026-11-02 18:12 实现 3B28 枪械重击机制

- 新任务 `3B28`：枪械重击只伤害路径第一名敌人；击杀返还 1 发弹药；
  伤害由瞬发原版 `50%` 到最大蓄力 `200%`；蓄力不再慢放。
- 静态拆解原生 `DoBlunderHeavyAttack`：
  - 准星 `xHeavyAimingScale` 从 `1f` 按 `Time.deltaTime * 2f` 增长，
    最大 `2.5f`。
  - 蓄力循环每帧调用 `GameManager.SetTimeScale(0.4f)`。
  - 释放时消耗 1 发弹药，`swipeHeavy` 带 `Penetration` 并可命中多个目标。
- 新增 `BlunderbussHeavyChargeMechanic`：
  - 新重击开始前把准星距离重置为 `1f`，瞬发伤害稳定为 `50%`。
  - 通过 `BlunderBussEnemyCallBack` 转译替换原生重击基础伤害为
    `HeavyBlunderbussDamage × 0.5…2.0`。
  - `Swipe.OnTriggerEnter2D` 前缀按离玩家距离锁定首名有效敌人，后续敌人
    直接跳过原生承伤；候选目标遵守原生 2D 层碰撞矩阵。
  - 每次重击独立记录射击状态；首名敌人死亡时调用原生 `AddAmmo()` 返还 1 发，
    并在命中后立即消费状态，防止未击杀/普通攻击串用退款。
- 新增 `DoBlunderHeavyAttack.MoveNext` 转译，只把蓄力循环
  `SetTimeScale(0.4f)` 的常量改为 `1f`；原生 0.55 秒重击收尾转译保持不变。
- 18:08 首次 Release 构建通过但出现 2 个方法比较警告；改为 `Equals` 后
  构建成功，插件和 patcher 均 0 warnings、0 errors。
- 18:11 补入首目标候选的原生 2D 层碰撞矩阵过滤后再次构建成功，仍为
  0 warnings、0 errors。
- 最终插件构建产物与安装 DLL 哈希一致：
  `DA14EC3CA1F141CCBF17FC8FA9E4876B031A4F590BEB7302527CFC514C061985`；
  patcher 哈希保持
  `52C95F64AB61AED3C9969499D2666D2BF54324D3B12283122C79BD7FA807625B`。
- 成品程序集确认五类 3B28 补丁全部存在；检查时游戏未运行，按测试职责未启动
  游戏。`3B28` 等待策划实机验收。

## 2026-11-02 18:20 3B28 三项实机验收

- 策划实机确认以下三项通过：
  - 枪械重击只伤害路径上离玩家最近的第一名有效敌人。
  - 瞬发重击为原重击伤害 `50%`，最大蓄力为 `200%`，中间线性提升。
  - 重击蓄力期间 `0.4` 倍时间缩放已移除，游戏保持正常速度。
- 策划尚未确认“重击击杀返还本次消耗的 1 发弹药”，因此 `3B28` 保持部分
  验收，不关闭。
- 同步更新任务、验证记录、交接和玩家说明；玩家说明只加入已验收的单目标、
  距离蓄伤和无慢放，不把待验证的击杀回弹写成现有机制。
- 本次不新增代码或构建；安装版仍为 18:11 Release 构建，插件哈希
  `DA14EC3CA1F141CCBF17FC8FA9E4876B031A4F590BEB7302527CFC514C061985`。

## 2026-11-02 18:26 修复 3B28 回弹与恢复进度

- 策划复测报告枪械重击击杀未返还弹药，且重击成功消耗子弹后正在恢复的
  子弹进度被清零。
- 日志显示最新补丁已挂载。反编译与源码核对确认两个确定性根因：
  - `BlunderBussEnemyCallBack` 在目标死亡后调用，`CurrentHP` 已为 0；旧退款
    逻辑却要求 `CurrentHP > 0`，因此击杀目标提前返回。
  - 原生 `BlunderAmmo.UseAmmo()` 成功开火时设置 `blunderRecharge = 0f`。
- 新建 `3B28.1` 修复任务：
  - 将 `IsLivingEnemy` 与 `IsEnemyUnit` 分离。首目标仍要求存活，伤害后回调查找
    击杀目标时不再排除死亡状态。
  - 重击开火前保存 `blunderRecharge`，成功开火后恢复累计和环形进度。
  - 退款只依赖本次枪械重击的独立射击状态，不再要求回调时
    `DoingHeavyAttack` 仍为真。
  - 退款回调核对首目标进入伤害前预锁定的 `AttackTarget`，避免目标死亡后
    组件禁用或状态变化导致再次漏判。
  - 普通枪击仍使用原生 `UseAmmo()` 重置行为；空弹失败不恢复进度。
- 18:24 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `2801A86DB9E46B60A2EE8D9E41FFD305B70FD8A9EFB711D02D01CF085B191BAC`。
- 成品程序集确认存活/身份拆分、重击前进度保存、后置恢复与原生 `AddAmmo()`
  退款均存在；按测试职责未启动游戏，等待策划复测。

## 2026-11-02 18:41 普通枪击同样保留恢复进度

- 策划补充：普通攻击消耗子弹时也会清除正在恢复的弹药进度。
- 恢复进度保存从仅重击扩展到所有 `DoBlunderbussAttack`：
  - `BeginShot` 对普通和重击都保存开火前 `blunderRecharge`。
  - `FinishShot` 在所有成功开火后恢复累计和环形 UI；空弹失败不恢复。
  - 原生 `BlunderAmmo.UseAmmo()` 不被全局改写，其他武器与弹药系统不受影响。
- 重击退款仍只认本次重击进入伤害前预锁定的 `AttackTarget`；仅该目标在本次
  伤害回调中死亡时调用原生 `AddAmmo()`。间接伤害或后续死亡不退款。
- 18:40 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `BD62D36A5A67C4F84B6FF1470DD610375834A59B9D3B758CC155F396DB8686B0`。
- 成品程序集确认 `FinishShot` 对普通和重击统一恢复累计与环形 UI；按测试
  职责未启动游戏，等待策划复测。

## 2026-11-02 18:57 验收 3B28.1 并实现 3B28.2

- 策划确认 `3B28.1` 验收完成：重击直击击杀首目标返还 1 发，普通枪击与
  重击成功消耗子弹后均保留恢复进度；`3B28.1` 与 `3B28` 关闭。
- 新任务 `3B28.2`：将原均匀 `50%→200%` 曲线改为分段曲线：
  - 进入蓄力后 `0→0.5s`：`50%→100%`。
  - `0.5→0.75s`：`100%→200%`。
- 根据 `xHeavyAimingScale = 1 + t × 2`，分段阈值映射为准星
  `2.0` 达到 `100%`，准星 `2.5` 达到 `200%`。
- 修改 `GetScaledHeavyDamage`：准星 `1→2` 使用 `0.5→1.0` 插值，
  `2→2.5` 使用 `1.0→2.0` 插值；不修改蓄力时长、范围或其他武器。
- 理论采样：`0s=50%`、`0.25s=75%`、`0.5s=100%`、`0.625s=150%`、
  `0.75s=200%`。
- 18:55 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `4521103F86227046F3A55ED0BC89B3C695A9C7688583BB697A36CDEA7E6C742A`。
- 成品程序集确认两段插值均已编译；按测试职责未启动游戏，等待策划实机验收。

## 2026-11-02 19:05 检查 3B28.2 实机日志

- 策划完成实机测试后，检查 18:57 最新 `Player.log`。
- 日志在 18:55 构建安装后生成，共记录：
  - 22 次 `Blunderbuss + Heavy + Penetration` 命中。
  - 2 次普通枪械 `Bullet` 命中。
- Harmony 方法列表包含枪械普通/重击、弹药、Swipe 和迭代器目标；未发现
  MissingMethod、MissingField、Harmony 或 IL 编译异常。
- 日志中的重复空引用仍全部来自既有
  `SkeletonAnimationLODGlobalManager.Update()`，与本次枪械改动无关。
- 当前 `training-dummy hit` 只记录最终伤害、攻击类型、flags 和玩家距离，
  没有记录蓄力时间、准星 `xHeavyAimingScale` 或曲线倍率；最终伤害还受原生
  距离衰减影响，因此不能从日志反推五个精确采样点。
- 测试假人保持 `1,000,000 HP`，本次日志没有发生击杀，不能作为回弹证据；
  `3B28.1` 回弹仍以先前策划验收为准。
- `3B28.2` 保持待验收；日志已证明运行稳定，精确曲线结果等待策划确认或增加
  倍率诊断后复测。

## 2026-11-02 19:02 增加可复现蓄力曲线诊断

- 设计师无法稳定手动控制位置与蓄力时间，不能可靠命中五个理论时间点。
- 将曲线计算提取为 `GetDamageMultiplier(scale)`，新增两类 `Debug.Log`：
  - 插件初始化时输出 `0/0.25/0.5/0.625/0.75s` 五个公式检查点。
  - 每次枪械重击命中时输出真实 `xHeavyAimingScale`、换算蓄力时间、伤害
    倍率、原生基础伤害和缩放后基础伤害。
- 验证不再要求精确卡时：对假人做多次不同按住时长的重击，以任意采样点验证
  `0–0.5s` 和 `0.5–0.75s` 两条线性关系及交界连续性。
- 19:01 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `FEE665C23880047561C534848C445BA48D6A8D9BEFE8925BFD9C6C9132062CC8`。
- 成品程序集确认启动检查点、命中采样和 `Plugin` 初始化调用均已编译；按测试
  职责未启动游戏，等待策划执行任意蓄力采样。

## 2026-11-02 19:06 定量验收 3B28.2

- 策划完成诊断构建测试，检查最新 `Player.log`。
- 启动检查点精确输出：
  `0s=50%`、`0.25s=75%`、`0.5s=100%`、`0.625s=150%`、`0.75s=200%`。
- 本次日志共取得 21 个真实重击命中采样：
  - 第一段 `0–0.5s` 共 11 个。
  - 第二段 `0.5–0.75s` 共 10 个。
  - 满蓄力端点 6 个。
- 按 `0–0.5s: 50+100t`、`0.5–0.75s: 100+400(t-0.5)` 计算，全部采样最大
  绝对误差为 `0.02` 个百分点，属于日志两位小数舍入。
- 21 条重击均无 `Crit` flags。实际假人承伤反算缩放基础伤害和距离衰减后，
  玩家伤害系数为 `1.198–1.204`，对应原生 `1.2` 增伤。
- 62 条异常全部为既有 `SkeletonAnimationLODGlobalManager.Update()` 空引用；
  未发现枪械、Harmony、IL 编译或反射异常。
- `3B28.2` 端点、两段斜率、交界连续性和实际承伤链路均通过，任务关闭。
- 曲线诊断日志暂留用于开发期回归；发布前移除或由正式调试开关控制。

## 2026-11-02 19:32 实现 3B28.3 满蓄力锁定提示

- 设计师选择先试“机械锁定”：一次性金白准星脉冲、短机械音和轻触觉。
- 静态核对 `CurseChargeBar.SetAimingRecticuleScaleAndRotation` 每帧设置原生
  准星尺寸，`ProjectileChargeTarget` 可用于短暂染色。
- 新增 `BlunderbussFullChargeCue`：
  - 准星 `x >= 2.49` 且当前为枪械重击蓄力时触发一次。
  - `0.16s` 正弦包络脉冲到约 `1.1` 倍，峰值向金白色靠拢。
  - 保留原生 `event:/weapon/blunderbuss_heavy_load_full`，叠加一次
    `event:/weapon/metal_small`。
  - 调用原生 `MMVibrate.Haptic(LightImpact)` 一次。
  - 每个 `CurseChargeBar` 独立记录状态，`ShowProjectileCharge` 时重新武装。
- 新增 `ShowProjectileCharge` 前缀和
  `SetAimingRecticuleScaleAndRotation` 后置 Harmony 补丁；未修改伤害、蓄力
  时间、准星上限或输入路径。
- 19:31 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `1E07FAA9040BB9FE9593FB6F86E18B69B94C0BAE8FD0BCECCA323A88A2AE84D2`。
- 成品程序集确认提示状态、脉冲、音效、触觉和两个 Harmony 目标均存在；按
  测试职责未启动游戏，等待策划实机验收。

## 2026-11-02 19:41 实现 3B28.4 满蓄力恶魔蓄能提示

- 设计师记录第一版机械锁定方案，要求尝试第二版“恶魔蓄能”并进行对比。
- 保留统一满蓄触发入口，替换视听觉表现：
  - 复制 `PlayerVFXManager.chargingParticles` 作为临时粒子模板，放在玩家
    前方约 `0.75`。
  - 圆形发射半径 `0.8`，使用 `-3` 径向速度向中心汇聚。
  - 起始颜色在暗红与金色间随机，生命周期渐变到金色并淡出。
  - 粒子寿命 `0.22s`，效果对象 `0.45s` 后自动销毁。
  - 准星余烬色脉冲缩短到 `0.14s`、幅度 `1.08`。
  - 音效由 `metal_small` 改为 `metal_heavy`；触觉由轻提升为中强度。
- 第一版 `3B28.3` 实现与构建记录保留，当前安装切换为第二版。
- 19:41 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `77C5F84CFF47A264395E2B0565C254587DE5AA1F1C8BCEE63D0E2E3A414099F1`。
- 成品程序集确认粒子模板复用、向内汇聚配置、音效、触觉和自动销毁均存在；
  按测试职责未启动游戏，等待策划实机对比。

## 2026-11-02 19:45 实现 3B28.5 满蓄力极简强化提示

- 设计师继续尝试第三版“极简强化”，当前安装由第二版切换为第三版。
- 删除第二版临时粒子、`metal_heavy` 叠加音和 `MediumImpact` 触觉。
- 仅保留一次暖白准星闪烁：
  - `ProjectileChargeTarget` 以正弦包络向暖白色靠拢，持续 `0.12s`。
  - 不改变准星尺寸、方向、伤害或蓄力时间。
- 通过原生 `PlayOneShotWithInstanceCleanup` 叠加同款
  `event:/weapon/blunderbuss_heavy_load_full`，音量设为 `0.55`，提高现有
  满蓄音辨识度。
- 首次构建因缺少 `FMODUnity` 程序集引用失败；向插件项目补充游戏自带
  `FMODUnity.dll` 引用后重新构建。
- 19:44 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希：
  `6CE096E1DAD66D8C6D62003942DD24A808C636AA47BDE322C9E3BB2E68FC6556`。
- 成品程序集确认粒子、额外金属音和触觉均消失，闪光、音效实例及 `0.55`
  音量存在；按测试职责未启动游戏，等待策划实机对比。

## 2026-11-02 19:47 最终选定第一版满蓄力锁定提示

- 策划决定最终采用 `3B28.3` 第一版“机械锁定”方案。
- 恢复以下最终表现：
  - 准星 `0.16s` 正弦脉冲到约 `1.1` 倍。
  - 峰值向金白色靠拢，结束恢复原生颜色和尺寸。
  - 保留原生满蓄音，叠加一次 `event:/weapon/metal_small`。
  - 原生 `MMVibrate.Haptic(LightImpact)` 一次。
- 删除第三版的同款满蓄音叠加及 `FMODUnity` 引用；第二版的粒子和低频金属音
  不进入最终版本。
- 19:46 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；构建产物
  与安装 DLL 哈希一致。插件哈希恢复为第一版记录的：
  `1E07FAA9040BB9FE9593FB6F86E18B69B94C0BAE8FD0BCECCA323A88A2AE84D2`。
- `3B28.3` 关闭为最终方案；`3B28.4`、`3B28.5` 保留为未采用候选记录。

## 2026-11-02 19:52 3B28 系列收尾与上下文压缩

- 策划确认 3B28 系列收尾，准备开启新对话。
- 最终任务状态：
  - `3B28`、`3B28.1`、`3B28.2`、`3B28.3` 均已验收并关闭。
  - `3B28.4`、`3B28.5` 为已记录但未采用候选。
- 当前安装为最终选定的 `3B28.3` 第一版机械锁定提示，插件哈希
  `1E07FAA9040BB9FE9593FB6F86E18B69B94C0BAE8FD0BCECCA323A88A2AE84D2`。
- `HANDOFF.md` 已压缩并清理“待验收机制”遗留项，明确无进行中任务，保留
  构建哈希、最近实机、开放风险、三步下一步和未提交 Git 状态。
- 新对话恢复只需读取 `HANDOFF.md`、`DECISIONS.md`、`VERIFICATION.md` 和
  新任务文档；历史细节按关键词查本文件。

## 2026-11-02 19:57 发布 v0.1.0 Git 版本

- 按策划要求将当前七件武器的平衡与优化、测试房、任务记录、工具和验证文档
  全部纳入 Git 发布提交。
- 插件与 Startup patcher 的 BepInPlugin 版本、程序集版本和文件版本统一为
  `0.1.0`/`0.1.0.0`；补充程序集属性，避免发布 DLL 仍显示 `0.0.0.0`。
- 19:56 Release 构建通过，插件和 patcher 均 0 warnings、0 errors。
- 插件哈希：
  `D632826F164FD2EAB9A94D3731B55FC1310BBBB0DDEE5E7C56D28BC8F52C98EE`。
- patcher 哈希：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品程序集确认两个 BepInPlugin 均为 `0.1.0`，AssemblyVersion 均为
  `0.1.0.0`；按测试职责未启动游戏。

## 2026-11-02 20:16 实现 3B29 测试房图鉴与直接获取

- 测试菜单新增 `N` 原生塔罗牌图鉴、`M` 原生圣物图鉴、`5` 销毁全部塔罗牌。
- 原生 `UITarotCardsMenuController` 和 `UIRelicMenuController` 通过
  `UIManager` 模板实例化；空展示列表用于打开完整图鉴而不是单品解锁界面。
- 图鉴条目启用 `MMSelectable.Confirmable` 并绑定 `OnConfirm`；为鼠标左键
  补充 `EventTrigger.PointerClick`。
- 塔罗牌点击调用 `TarotCards.UnlockTrinket` 和
  `TrinketManager.AddTrinket`，直接应用原生即时效果。
- 圣物点击调用 `DataManager.UnlockRelic` 和
  `PlayerRelic.EquipRelic(data, true, true)`，直接解锁并满充能装备。
- 图鉴打开/关闭期间阻断测试房退出判定；退出测试房再次清空
  `TrinketManager`，避免静态塔罗状态跨会话残留。
- 20:16 Release 构建通过，插件和 patcher 均 0 warnings、0 errors；插件哈希：
  `6BAC999ABB4916DDA76B1DFDB11FF46824FC84910E90EFBA6489EF0D2B15C6DC`。
- 检查时游戏未运行；实际布局、鼠标点击、获取/装备、取消关闭和连续操作
  尚未验证，等待策划实机反馈。

## 2026-11-02 20:20 修复 3B29 测试房图鉴未全解锁

- 策划实机反馈图鉴条目未全部解锁。
- `Player.log` 确认上一版没有 3B29/Harmony/缺失 API 异常；塔罗图鉴建立
  80 个可点击条目、圣物图鉴建立 67 个可点击条目，并记录塔罗获取、清除和
  圣物装备成功。
- 根因是测试房临时 `DataManager` 只重置存档，没有预置
  `PlayerFoundTrinkets` 和 `PlayerFoundRelics`，原生图鉴因此按空收藏显示锁态。
- 现在每次进入测试房时执行 `UnlockAllCollections`：
  - 清空并填充全部 `DataManager.AllTrinkets`。
  - 清空并填充 `EquipmentManager.RelicData` 中全部非 `None` 类型。
  - 开启基础、合作和腐化收藏测试标记。
- 20:20 Release 构建通过，插件和 patcher 均 0 warnings、0 errors；插件哈希：
  `0C4761E2765CCD3FF4D38D903DE956085FE78F9FD533328720F119B2A8CEAB2E`。
- 成品程序集确认 `UnlockAllCollections` 由 `EnterTestRoom.MoveNext` 调用，
  所有收藏字段写入均存在；检查时游戏未运行，等待策划复测。

## 2026-11-02 20:28 恢复圣物 HUD 并加入当前塔罗原生详情

- 策划确认图鉴功能无阻塞问题，但反馈使用圣物后原生 UI 消失，并需要查看
  当前持有的塔罗牌。
- 20:19 更新后 `Player.log` 确认全解锁生效：塔罗 `85`、圣物 `72`；两图鉴
  分别建立 85、72 个可点击条目。
- 日志确认 `Moon`、`Hearts3`、`Lovers2` 获取，3 张塔罗清除，以及
  `IgniteOnTouch_Familiar`、`FiftyFiftyGamble_Blessed` 的 `SetRelic`、
  子图标和 VFX 执行；未发现 BepInEx/Harmony/缺失 API 异常。
- 测试菜单新增 `T`，调用原生 `UIManager.ShowDetailsMenu` 打开游戏原有玩家
  详情；原生 `CharacterMenu` 从 `RunTrinkets` 生成当前塔罗列表。
- 塔罗图鉴、圣物图鉴和玩家详情关闭后，检查 `HUD_Manager.Hidden`；若隐藏，
  调用原生 `HUD_Manager.Show(0, true)` 恢复。
- 所有活动原生菜单加入测试房输入阻断，避免关闭菜单同帧误触退出确认。
- 20:28 Release 构建通过，插件和 patcher 均 0 warnings、0 errors；插件哈希：
  `D8EDCFB9AD4EB3285CF3A791550E1F208EAD12911F820C7D9F50B25D6A01690B`。
- 成品程序集确认 `ShowDetailsMenu` 与 `HUD_Manager.Show` 调用存在；检查时
  游戏未运行，HUD 恢复和 `T` 详情等待策划实机反馈。

## 2026-11-02 20:33 直接刷新原生圣物槽位

- 策划复测确认塔罗与 `T` 玩家详情正常，但圣物 HUD 仍消失。
- 最新日志没有整体 HUD 恢复记录，证明 `HUD_Manager.Hidden` 不为真；圣物
  数据、`SetRelic`、`SetSubIcon` 与 VFX 均已执行，问题限定在
  `CurrentRelic` 槽位状态。
- 新增 `RefreshNativeRelicHud`：
  - 按当前 `PlayerFarming` 查找已加载的原生 `CurrentRelic`。
  - 重新调用原生 `CurrentRelic.Init(player)`，重建图标、充能条和子图标。
  - 调用原生 `UI_Transitions.MoveBackInFunction()` 将槽位移回。
  - 输出圣物类型、槽位激活、缩放和 transition 隐藏状态。
- 圣物装备后和圣物图鉴关闭后各刷新一次。
- 20:33 Release 构建通过，插件和 patcher 均 0 warnings、0 errors；插件哈希：
  `68A53ECA25AD4482EAD67DF3FDD3B530D0588C49C1802E46962D2137297FD3D9`。
- 成品程序集确认 `CurrentRelic.Init` 与
  `UI_Transitions.MoveBackInFunction` 调用存在；检查时游戏未运行，等待策划
  用持续型圣物复测。一次性圣物原版消耗后允许消失。

## 2026-11-02 21:14 激活圣物 HUD 父级层级

- 策划复测仍看不到圣物 HUD。新增日志给出：
  `relic=FiftyFiftyGamble_Dammed, active=False, scale=(1,1,1), transitionHidden=True`。
- 根因确认：对象查找、圣物数据和缩放均正常，但 `CurrentRelic` 的
  `activeInHierarchy` 为 false。测试房使用 Base 位置，原生 Base HUD 会关闭
  地牢 HUD 父级；槽位不在激活层级中时，`MoveBackInFunction` 不会执行。
- 新增 `ActivateHierarchy`：从 `CurrentRelic` 逐级向上，只激活原本非激活
  的父级 GameObject，然后调用原生 `CurrentRelic.Init` 和图鉴槽位
  `MoveBackInFunction`。
- 诊断日志新增 `wasActive`、`activeSelf`，下次可直接验证层级是否恢复。
- 21:14 Release 构建通过，插件和 patcher 均 0 warnings、0 errors；插件哈希：
  `3067AE008CDE6A29D04D600D37746C5B8B64546E0C298EB6F89E8A6C0C4122BC`。
- 成品程序集确认 `ActivateHierarchy` 的 `SetActive(true)` 位于初始化与动画
  调用之前；检查时游戏未运行，等待策划复测。

## 2026-11-02 21:17 3B29 验收关闭

- 策划最终实机确认圣物 HUD 恢复生效，`3B29` 全部验收标准通过并关闭。
- 确认最终方案：
  - 测试房图鉴每次进入全解锁。
  - `N` 塔罗图鉴、`M` 圣物图鉴，点击直接获取/装备。
  - `T` 打开原生玩家详情查看当前塔罗。
  - `5` 清空当前塔罗。
  - 圣物槽位先激活 `CurrentRelic` 父级，再走原生初始化和移入动画。
- 当前没有进行中的功能任务；等待策划提出下一项任务。

## 2026-11-02 22:28 完成 3B30 全小怪属性与静态精灵图鉴

- 只进行本地资源静态提取，未启动游戏。
- 建立 Addressables 容器索引，解决敌人 Prefab 直接地址缺失及共享依赖包
  分散的问题；扫描 388 个敌人相关 Prefab 记录。
- 排除 `isBoss=1` 的 `Enemy Spider Monster`、测试预置体、无 Health 机关、
  召唤钟、身体段和两个非独立小怪陷阱，最终输出 111 个可受伤普通小怪/变体。
- 从 Unity 序列化组件提取 `Health._totalHP`、`UnitObject.maxSpeed`、
  `VisionRange`、攻击距离/保持距离、攻击节奏和敌人类行为参数。
- 对照 `Assembly-CSharp` 中的 `DealDamage`、投射、召唤、自爆、冲锋、
  断节与复活逻辑，为每只小怪撰写自然语言攻击方式。
- 从当前安装提取 35 张唯一 Spine 主图集 PNG；每个小怪行嵌入一张静态图，
  共享图集的变体显示相同资源。
- 生成两个工作表：`小怪图鉴` 与 `数据说明`；主表 111 行、20 列，包含
  Addressable Key、预置体资源地址和精灵图集资源名。
- Artifact Tool 回读确认 111 张图片、1 个筛选表和 0 个公式错误；已渲染检查
  主表顶部、底部及说明页。
- 交付 SHA-256：
  `FEB4676F627A347D77E9BCA3FE7A3AE57415E78EC25EC02896C84D1B223F28DA`。
- 风险：中文名为工作译名；静态图为图集纹理而非拼装立绘；距离字段在无专用
  配置时回退到交战/索敌半径。

## 2026-11-02 22:46 3B30 验收关闭

- 策划确认 `3B30` 验收结束。
- 工作簿已复制到 `ModDev/3B30_全小怪图鉴.xlsx`，源文件与工作区副本
  SHA-256 一致：
  `FEB4676F627A347D77E9BCA3FE7A3AE57415E78EC25EC02896C84D1B223F28DA`。
- 后续所有小怪强化任务直接以该工作簿、资源地址和 Addressable Key 为基准。

## 2026-11-02 23:22 完成 3B30.1 默认外观修正

- 策划反馈原图鉴使用 Spine 图集纹理，无法辨认怪物完整外观。
- 使用当前安装的 `spine-runtimes` 3.8 官方 WebGL 运行时，从 38 个唯一
  SkeletonData 生成 111 张默认外观 PNG。
- 每个 Prefab 使用其初始 skin；动画优先 idle，其次主体动画，并在多个时间点
  中选择有效包围盒最大的待机姿态。
- 图片从透明边界裁切、等比例缩放并居中到 160×116 缩略图。
- `Enemy Forest Brute` 的原 skin `Brute_Forest` 在当前安装资源中缺失，暂以
  同骨架 `Executioner` 外观兜底，并在图鉴说明页明确标注。
- 修正版完成重新导入验证：111 张图片、1 个筛选表、0 个公式错误；顶部、
  中段、底部和说明页均已渲染检查。
- 原工作簿被 Excel 占用，修正版另存为
  `ModDev/3B30_全小怪图鉴_默认外观.xlsx`。
- 交付 SHA-256：
  `1BDF672CC5E021FFEADBBA1E6CA02CEBBE7B85DCBAF1ACCAE33B289C6E2BD7B8`。

## 2026-11-02 23:23 3B30.1 验收关闭

- 策划确认默认外观修正版通过。
- 已将修正版复制回正式文件名 `ModDev/3B30_全小怪图鉴.xlsx`，哈希与导出文件
  一致：
  `1BDF672CC5E021FFEADBBA1E6CA02CEBBE7B85DCBAF1ACCAE33B289C6E2BD7B8`。
- 已移除通过 `_默认外观` 后缀保存的临时重名副本，后续只维护正式图鉴文件。

## 2026-11-02 23:46 3B31.0 序号 64 投射物速度作用域调查

- 从已验收小怪图鉴确认序号 `64` 为 `Enemy Forest Burrowing Worm`，对应
  `Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Burrowing Worm.prefab`，
  Addressable Key `8c7b00f74009f4214b15fef408c9dcd8`。
- Prefab 中包含两个容易混淆的速度值：基类
  `UnitObject.maxSpeed=0.05`，以及敌人发射参数
  `EnemyWormTurret.GravSpeed=-8`。前者是图鉴记录的移动速度，后者才进入
  弹丸调用。
- `EnemyWormTurret.ShootRoutine` 每次生成 `GrenadeBullet` 时传入
  `Random.Range(GravSpeed - 2f, GravSpeed + 2f)`；当前 Prefab 下约为
  `-10` 到小于 `-6`。
- `GrenadeBullet.Play` 把传入值保存到当前实例的 `Grav`，没有写静态字段或
  共享配置。全程序集共有 20 个 `GrenadeBullet.Play` 调用点，均按各自调用参数
  初始化弹丸。
- `GrenadeBullet` 自身另有私有 `GravSpeed=0.2`，在 `FixedUpdate` 中作为
  所有同类弹丸共用的下落加速度；修改它才会影响全局。
- 静态结论：只改序号 64 的 `EnemyWormTurret.GravSpeed` 不会影响其他敌人；
  会改变该敌人的弹丸初始纵向速度、滞空时间和按源码计算的横向落点。
- 基准程序集 `Assembly-CSharp.dll` 与资源包
  `6fe4425ce1cde8989f5ddd4b1099d3a8.bundle` 的 SHA-256 分别为
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`
  和 `12B2691B7B9E9A456A56788AA4C444F456AABEC4252AD1E05281293879642C5A`。
- 本任务未改运行时代码或游戏资源，未启动游戏，等待策划确认字段语义后关闭。

## 2026-11-02 23:48 3B31.1 四种难度对敌人血量的影响

- 从 `resources.assets` 定位到 16 个 `DifficultyData`：四档主难度各有普通、
  合作及 Easy/Medium/Hard 副难度组合。
- 四档枚举为 `Easy=0`、`Medium=50`、`Hard=100`、`ExtraHard=101`。
- 单人敌人血量倍率为 Easy `0.5`、Medium `1.0`、Hard `1.25`、
  Extra Hard `1.5`。
- 合作模式倍率为 Easy `1.0`、Medium `2.0`、Hard `2.5`、
  Extra Hard `3.0`。
- 同主难度下，副难度 Easy/Medium/Hard 不改变敌人血量；合作资产因
  `CoopManager.CoopActive` 检查而优先生效。
- `Health.Awake` 对非玩家单位调用 `InitHP`，先做 HalfHealth、难度倍率和
  `DataManager.EnemyHealthMultiplier` 三项乘算，再为 `Team2` 加入层数固定
  HP、无尽层数加成；Boss 连败保护再乘 `0.85`。
- 新增 `Tools/inspect-difficulty-data.py`，从 `resources.assets` 按只读方式
  提取所有难度资产的关联难度、合作标记和敌人血量倍率。
- `Assembly-CSharp.dll` 与 `resources.assets` 的 SHA-256 分别为
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`
  和 `FA2715FF35C08DBBDE985FE76B65477D7320042F298D1D915CF9736EA9091705`。
- 未启动游戏；等待策划确认后关闭。

## 2026-11-03 00:08 实现 3B31.3 Bloody Battle 第五难度

- 新增自定义难度枚举值 `(Difficulty)102`，通过 Harmony 追加到原生
  `AllAvailableDifficulties` 尾部；保存索引为 `4`，不改变现有四档索引。
- 血战暂复用 Extra Hard 的 DifficultyData；合作模式回落到 Extra Hard
  合作数据，因此当前单机/合作敌人血量倍率分别为 `1.5/3.0`。
- 在 I2 Localization 运行时源中增加难度名和说明词条；英文
  `Bloody Battle`，`zh*` 语言显示“血战”。
- 难度选择浮层在 Extra Hard 之后克隆第五个原生 `MMButton`，复用极难
  按钮图标和选中美术，并补齐点击、确认和显式上下导航。
- 设置中的横向难度选择器通过追加后的原生难度数组自动获得第五项；存档卡片
  对索引 `4` 复用 Extra Hard 图标。
- 建立统一 `BloodyBattleDifficulty.IsEnabled` 门控，以
  `DifficultyManager.PrimaryDifficulty` 为唯一来源。
- 七武器所有机制和三个运行时转译入口接入门控。非血战时，枪械恢复速度、
  空弹节奏、重击伤害曲线、慢动作、单目标、击杀回弹、剑/链/拳套/锤/飞斧
  机制均恢复原生行为。
- 增加切离血战清理：恢复弹匣装填时长，关闭满蓄和剑暴击提示，清除锁链、
  拳套、锤状态；流血在下一帧自行清理并释放 Addressables。
- 测试房进入时强制临时存档使用血战，退出时恢复进入前难度；测试房菜单和
  武器拾取也受血战门控。
- Release 构建通过，插件/patcher 均 0 warnings、0 errors。安装插件与构建
  产物哈希一致：
  `163239E37A39CF3503E4111871520403A5B19CF610016847938254BAE18548DF`。
- 静态评估：原生 `ForceDifficulty` 不重载场景；切换门控无新增异步加载，
  未发现必然长时间加载路径。已生成敌人不会即时重算血量。
- 未启动游戏；等待策划验证菜单布局、双语、存档图标、功能开关和切换流畅度。

## 2026-11-03 00:16 修复 3B31.3 初始化崩溃与卡死

- 策划实机报告测试房无法进入、旧存档打开设置卡死。检查最新
  `Player.log` 后确认两个发布阻断错误。
- 第一处：`DifficultyManager.GetDifficultyLocalisation` 同时存在无参和带
  `Difficulty` 参数重载，旧 `HarmonyPatch` 未指定签名，`PatchAll` 抛出
  `AmbiguousMatchException`。
- 第二处：`DifficultyManager.currentDifficultyData` 是静态字段，旧代码用
  `FieldRefAccess` 按实例字段访问，导致 `ArgumentException: Field must not
  be static` 及随后永久性的 `TypeInitializationException`。
- 测试房失败路径落在 `SaveAndLoad.ResetSave -> MetaData.Default ->
  AllAvailableDifficulties`；设置卡死路径落在 `GameSettings.OnShowStarted ->
  GetDifficultyLocalisation`，同时武器与控制器每帧补丁持续重复抛错。
- 修复：难度本地化补丁改用显式无参 `TargetMethod()`；静态字段改用
  `FieldInfo.SetValue(null, data)`。
- Harmony 安装失败路径增加 `UnpatchSelf`、清空实例和重置
  `isInitialized`，避免补丁半安装后永久跳过后续恢复。
- 修复版 Release 构建成功，插件和 patcher 均 0 warnings、0 errors；安装
  插件与构建产物哈希一致：
  `FAFAB20B668DBB1611F1EC2136D9231714613FB397B725B06BD0B16BEDDA43B9`。
- 未启动或操作游戏；需要策划完全退出并重启后复测日志和两项原始故障。

## 2026-11-03 00:28 修复第五难度本地化路径与设置越界

- 第二次实机日志确认上轮 Harmony 初始化修复已生效：31 个目标方法均成功
  安装，测试房恢复并可执行七武器流程。
- 设置界面出现 `UI/Settings/Game/Difficulty/102`，连续右切时
  `GameSettings.OnDifficultyChanged` 抛出 4 次
  `IndexOutOfRangeException`。
- 根因：原生无参 `GetDifficultyLocalisation` 已经遍历追加后的五档难度，
  返回长度 5，最后一项为 `UI/Settings/Game/Difficulty/102`；旧 Postfix
  未替换该项，反而再追加 BloodyBattle 词条，使设置选择器拥有 6 项。
- 选择器第 6 项索引为 5，但 `AllAvailableDifficulties()` 只有 5 项，因此
  切换时报数组越界；同时索引 4 的原始本地化键被作为路径直接显示。
- 修复为用运行时词条替换第五难度对应索引；如果数组长度异常，则按
  `AllAvailableDifficulties()` 重建完全同长度的数组，保证显示项和索引一一对应。
- 第二次修复版 Release 构建通过，插件和 patcher 均 0 warnings、0 errors；
  安装插件与构建产物哈希一致：
  `6B86889C34516EDB5D3418981B700B8B9DBACCBC39C8873DE69847158153BC5F`。
- 未启动或操作游戏；需要重启后复测设置五档连续切换。

## 2026-11-03 00:35 3B31.3 第二轮实机日志检查

- 策划复测反馈暂未发现问题，最新日志时间 00:33，安装插件哈希为
  `6B86889C34516EDB5D3418981B700B8B9DBACCBC39C8873DE69847158153BC5F`。
- Harmony 成功安装 31 个目标方法；无补丁目标歧义、静态字段访问、类型初始化、
  难度数组越界、缺失方法/字段或 Harmony 异常。
- 测试房成功进入；日志记录七武器、无限生命假人、炮塔、图鉴和测试环境补丁
  的实际运行。
- 旧存档设置多次切换全部五档；血战进入时启用枪械恢复减速，切离时恢复
  原版 `0.60s`，再次切回时恢复 `1.20s`，未出现卡死。
- 全部异常堆栈均未出现 `BloodyBattleBalance` 帧；60 条空引用均来自既有
  `SkeletonAnimationLODGlobalManager.Update()`。
- 记录为策划初步实机通过，不关闭任务；新游戏按钮、存档图标、七武器逐项
  完整回归、长时间切换和手柄实体设备仍未覆盖。

## 2026-11-03 00:43 实现 3B31.4 血战敌人血量倍率

- 血战仍以 Extra Hard 数据作为其他参数来源，但不再直接使用共享原资产。
- 通过 `Object.Instantiate<DifficultyData>` 生成运行时副本，按
  `IsCOOP` 设置血战敌人基础血量倍率：单人 `2.00`、合作 `5.00`。
- 副本按源资产实例 ID 缓存，设置 `HideFlags.DontSave`，不会修改 Extra Hard
  或持久化到游戏资源。
- 成品程序集确认 `2f/5f`、独立副本和
  `DifficultyManager.currentDifficultyData` 写回路径存在。
- Release 构建通过，插件/patcher 均 0 warnings、0 errors；安装插件与构建
  产物哈希一致：
  `D99F73A05342E3AEEB33645E9F401B065C49C5157E47639FF105FEFE17B23263`。
- 未启动游戏；等待策划用同种敌人对照血战与 Extra Hard。

## 2026-11-03 00:46 今日收尾与上下文压缩

- 今日新增并初步验证第五难度“血战”；修复了 Harmony 目标歧义、静态字段
  反射、半初始化、本地化数组越界和设置界面显示路径的问题。
- 策划初测确认测试房、旧存档设置五档切换正常；当前无 3BMod 异常栈帧。
- `3B31.4` 已将血战敌人基础血量设为单人 `2.00×`、合作 `5.00×`，并通过
  Release 构建和成品程序集检查；该构建尚未实机验证。
- 当前安装版本：插件 `D99F73A0...B23263`，patcher
  `FA0807A8...BCA072`。
- 已确认默认单人开发；合作模式问题留到全部功能落地后集中处理。
- 恢复工作时先读 `HANDOFF.md`、`DECISIONS.md`、`VERIFICATION.md` 和
  `TASKS/3B31.4.md`；按交接页“下一步”继续，不加载本日志全文。

## 2026-11-03 19:45 完成 3B32.0 四类小怪 AI 静态评估

- 策划提出战斗、游击、回避、炮塔四类小怪 AI，并按血量、附近小怪数量和
  Boss 在场动态切换；本轮只做静态评估。
- 确认 `EnemyAI` 是空标记；原生行为分布在 114 个直接 `UnitObject` 子类，
  其中 93 个使用协程，实际高度依赖各类私有字段、动画和清理流程。
- 已验收图鉴的 111 个普通变体对应 61 个行为类，且至少 10 个混合近战与
  远程、9 个混合支援与近战/远程；当前四类定义不是互斥能力模型。
- 评估结论：条件判断与有限战术策略层为中等难度；为所有来源类实现四类
  完整替换为高至极高；直接全量改造 111 个变体不建议作为首版。
- 推荐先保留原生攻击与死亡流程，以房间 Director、四类 Doctrine 和少量
  行为适配器验证 2 至 3 个代表原型；切换只能发生在行为安全点并带迟滞。
- 本轮未修改代码、未构建、未启动游戏；新增 `TASKS/3B32.0.md`，等待策划
  确定首版范围。

## 2026-11-03 19:52 完成 3B32.1 逐只小怪独有 AI 静态评估

- 复核 111 个普通小怪 Prefab、Addressables 主键、行为类与序列化字段，
  评估逐个调整数值并增加独有 AI 的实现方式。
- 111 个变体对应 111 个唯一 Prefab/Key，但只有 61 个行为类；41 个为单例，
  其余 20 个共享 70 个变体。
- `UnitObject.EnemyType` 只有 67 个不同值，多个不同敌人及不同行为类复用
  同值，不能承担逐只 AI 的唯一身份。
- 图鉴有 73 种攻击描述，61 个变体含重复描述；现有行为文本不能直接生成
  111 套完整独有规格。
- 主行为组件平均约 65 个序列化字段，具备较强数值配置空间；但核心计时、
  动画和协程仍有方法内常量，必须逐类建立可调字段与接入时机。
- 结论：长期逐只设计可行；推荐 111 份 Profile + 61 个行为原型/能力适配器，
  不建议创建 111 份重复 AI 脚本。整体难度高，素材完整则更高。
- 本轮未修改玩法代码、未构建、未启动游戏；新增 `TASKS/3B32.1.md`。

## 2026-11-03 21:04 完成 3B32.2 EnemyArcher 预判瞄准静态评估

- 策划提出让 7 个 `EnemyArcher` 根据玩家直线移动计算预判命中，类似吃豆人；
  本轮只评估实现与强化方案。
- 当前 `AimAtTarget()` 直接瞄准目标当前位置，蓄力约 `1s`；三连射逐波重新
  瞄准，弩狼以 40 度扇形同时发射 3 箭。
- 玩家当前速度可直接读取公开的
  `PlayerFarming.playerController.unitObject.vx/vy`。
- 7 个变体使用四种投射物，有效初始速度分别为 `12`、`25`、`6`、`12`；
  不能使用单一固定箭速。
- 基础拦截公式难度低到中等；预警线逐帧一致、最后锁定、状态过滤、多波
  重新预测及合作目标使完整实现为中等难度。
- 推荐“持续显示预测点到出箭，最后 `0.15-0.20s` 锁定，箭不追踪”；玩家需在
  锁定前停步、反向或换向，沿直线继续跑则被拦截。
- 本轮未修改代码、未构建、未启动游戏；新增 `TASKS/3B32.2.md`。

## 2026-11-03 21:17 实现 3B32.2 EnemyArcher 共享预判瞄准

- 策划确认采用“蓄力期间跟随预测、出箭前短锁定、箭不追踪”的强化版本；
  原始指定编号 `3B28.2` 已被枪械任务占用，本次并入 `3B32.2`。
- 新增 `EnemyArcherPredictiveAim`，使用玩家公开速度与投射物有效箭速解
  直线拦截二次方程。
- 预测时间上限 `1s`；目标静止、异常状态、无有效解或预测线被遮挡时回退
  当前位置。
- 原协程通过包装器逐帧更新 Aiming；最后 `0.18s` 冻结预测点。
  `ShootSingleArrow` 在实际出箭前修正扇形中心并保留各箭原始偏移。
- 7 只 Archers 的全部行为只在血战难度启用；非血战由补丁直接返回原流程。
- Release 构建通过，插件和 patcher 均 0 warnings、0 errors；安装插件与
  构建产物哈希一致：
  `8B90D313F29245219B996F7DD50113EE55115BF402879B6388E67BD39211AC88`。
- 成品反编译已确认三个补丁入口、拦截公式、实际箭速读取和锁定窗口；
  未启动或操作游戏，等待策划实机验收。

## 2026-11-03 21:30 实现 3B32.3 普通关卡测试房与 3B32.4 生成控制台

- 测试房主 Prefab 从 Boss 房改为
  `Assets/_Rooms/CombatRoom.prefab`；原有测试地板、七武器、假人、图鉴、
  临时存档和退出流程保留。
- 新增 111 条怪物图鉴序号到 Addressable Key 的静态映射；逐行对比 Excel
  后，序号、唯一 Key 和资源名均无差异。
- 测试房新增回车控制台；`/spawn <序号>` 按玩家当前世界位置直接实例化原始
  Prefab，不套用训练假人的无限血量或固定 AI。
- 控制台打开时暂停模拟，Esc 关闭；支持错误提示、最近命令反馈、资源句柄
  缓存和离房统一清理。
- 首次增量编译暴露 IMGUI 模块引用和局部变量名冲突；补上
  `UnityEngine.IMGUIModule.dll` 引用并修正后，最终 Release 构建通过。
- 插件和 patcher 均 0 warnings、0 errors；安装插件与构建产物哈希一致：
  `1D2085733159D3732CCA83277C938C53C329A1C5DAA643A3479A5CEEAAC6C425`。
- 未启动或操作游戏；普通房布局、控制台、暂停生成和 111 只兼容仍待策划实机。

## 2026-11-03 21:50 诊断 3B32.2–3B32.4 首次实机崩溃

- 21:41 游戏原生崩溃；WER 记录 `ntdll.dll+0x4a612` 访问冲突
  `0xc0000005`，崩溃转储位于 `AppData\Local\CrashDumps`。
- 普通房替换后日志显示房间边界尺寸为零、只有一个 Collider，测试地板生成
  0 块；`CombatRoom.prefab` 不能作为已完成普通关卡直接实例化。
- 崩溃前最后业务日志为 `EnemyArcher.CloseCombatAttack()`；没有对应托管异常栈。
- 本运行没有预判锁定日志，也没有 `/spawn` 成功日志；不能宣称两个新功能
  已执行或已导致崩溃。
- 116 条启动期 Skeleton LOD 空引用属于既有问题，本次没有 3BMod 栈帧。
- 修复顺序应先改为有效普通房/恢复稳定边界，再测控制台，最后验弓手预判。

## 2026-11-03 21:53 撤回 3B32.3 普通房切换

- 按策划要求只撤回普通房改动，测试房主 Prefab 恢复为
  `Assets/_Rooms/Boss Room Dungeon 1_1.prefab`，边界日志恢复
  `boss-room bounds`。
- `3B32.4` 控制台、111 条图鉴映射、生成与清理逻辑全部保留。
- 原 `CombatRoom` 方案标记撤回，后续需选择可直接实例化且有完整碰撞的
  普通关卡，不再直接使用当前房间生成模板。
- 撤回后的 Release 构建通过，插件和 patcher 均 0 warnings、0 errors；
  安装插件与构建产物哈希一致：
  `3AB30F1020BB4BED840206E39B8016041DB9135836F62B0E82C3904E7759DF60`。

## 2026-11-03 22:06 回退后第二次实机崩溃

- Boss 房回退生效：边界恢复为约 `24.26×47.74`、5 个 Collider，
  生成 288 块地板；此前零边界问题已消失。
- 游戏仍以完全相同的 `ntdll.dll+0x4a612`、`0xc0000005` 崩溃，
  新转储为 `Cult Of The Lamb.exe.39944.dmp`。
- 第二次日志最后业务行仍是 `EnemyArcher.CloseCombatAttack()`；
  没有预判锁定、生成成功或 3BMod 托管异常栈。
- 普通房替换不是本次复发的唯一原因；下一步优先禁用弓手预判三个补丁做
  A/B，若仍复现再隔离新控制台。
- 策划补充：实际输入 `/spawn 3`，森林弓手成功出现；在该弓手近战攻击结束
  后游戏卡死并崩溃。生成、加载和实例化链路已确认生效，问题落在生成后 AI。
- 近战结束后弓手会返回 `WaitForTarget`、`ChasePlayer`，随后进入由
  `EnemyArcherPredictiveAim` 包装的 `ShootArrowRoutine`，因此弓手预判补丁
  成为第一隔离对象。
- 对照测试：`/spawn 6` 正常，只有缺失 `Brute_Forest` 皮肤；`/spawn 5`
  仍在近战结束后以相同原生地址崩溃。由此锁定 EnemyArcher 射击路径。
- 根因：`ShootArrowRoutinePatch.Prefix` 通过原方法 `MethodInfo.Invoke`
  调用已补丁入口，会递归进入自身。改为 `Harmony.GetOriginalMethod` 取得
  未补丁方法后调用，消除无限递归。
- 修复版 Release 构建通过，插件和 patcher 均 0 warnings、0 errors；安装
  插件与构建产物哈希一致：
  `EA6B825DC290782F20F97A9CC6B6AC400426DD5D6BE7DA3C86F7F3792A63389C`。
- 策划复测 `/spawn 3`、`/spawn 5` 不再崩溃，但预判命中不稳定。静态复核
  确认锁定阶段没有计算最后 `0.18s` 的玩家继续位移，导致匀速目标也会被
  略微瞄向身后；另存在投射物前方 `0.5` 格生成点和根节点瞄准误差。
- 已修正预判：锁定点加入剩余锁定时间的玩家位移，目标改用 Collider 中心，
  并按前方 `0.5` 格发射点迭代方向；锁定样本同时写入 Unity 日志。
- 修正版 Release 构建通过，插件和 patcher 均 0 warnings、0 errors；安装
  插件与构建产物哈希一致：
  `8E5F86851225B688830F0A9FCF2782AB2FAFE6CC310183B456F7FDEDC3FB191C`。

## 2026-11-03 22:53 验收 3B32.4 并实现 3B32.5 首次攻击闪避

- 策划确认 `3B32.4` 验收完成并关闭。
- 新增 `EnemyArcherFirstHitDodge`，7 只弓手实例各自获得一次首击闪避。
- 通过 `OnHitEarly` Prefix 拦截玩家首次普通攻击，停止当前协程后调用原版
  `DodgeOnHitIE`，保留后撤、无敌和反击射击。
- 原 Prefab 缺少 `dodgeGhost`，代码在 Spine 节点补挂原版 `SkeletonGhost`。
- `OnEnable` 重置一次性状态；重击、持续伤害和控制效果不消耗首闪。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装插件与
  构建产物哈希一致：
  `DBA63D1474766CCC866D97D04ACA46F637654A7EF1282C970FC123401B2BFA3B`。
- 未启动游戏，等待策划实机验证。

## 2026-11-03 23:00 收紧 3B32.5 重击排除并重新构建

- 静态核对原版伤害路径：`Health.DealDamage` 在 `OnHitEarly` 后再次检查
  `invincible`，首闪协程启动时同步设无敌，本次承伤会在检查处返回。
- 复核发现拳套、回旋斧和飞刀的承伤类型分别可能为 `Melee` 或
  `Projectile`，单看 `AttackTypes.Heavy` 会误消耗首闪。
- `PlayerWeapon.DoingHeavyAttack` 为真时不再触发首闪；专用 `ThrownAxe`
  与 `ThrownDagger` 投射物也明确排除。
- 反射启动原版 `DodgeOnHitIE` 的路径增加异常捕获；失败时恢复未消耗状态
  并回退原版受击，避免异常抛入伤害流程。
- Release 重建通过，插件与 patcher 均 0 warnings、0 errors；安装插件与
  构建产物哈希一致：
  `A005716FE8D03EDBC7585258637B054A3499B7A5BAC6498609C95843C772238F`。
- 未启动游戏，3B32.5 尚未验收；拳套、回旋斧和飞刀重击不消耗首闪等待
  策划实机确认。

## 2026-11-03 23:19 修复 3B32.5 紫色残影

- 策划实机确认首击闪避可以触发，但弓手闪避残影呈紫色。
- 日志记录到 `[3B32.5] EnemyArcher first normal attack dodged`，没有新增
  `BloodyBattleBalance` 异常；紫色来自动态 `SkeletonGhost` 的材质 Shader。
- Asset 调查确认游戏自有 Ghost Shader 为
  `Assets/Art/Shaders/AmplifyShaderEditor/Spine/Skeleton_ASE_v1_SoftAlphaTest_Ghost.shader`，
  运行时名为 `Skeleton_ASE_v1_SoftAlphaTest`，并包含 `SkeletonGhost` 使用的
  `_Color` 属性。已有 `Oogler_Material_Ghost` 引用的也是该 Shader。
- 不再依赖 `Shader.Find("Spine/Special/SkeletonGhost")`；插件启动时显式通过
  Addressables 预加载游戏 Ghost Shader，弓手 `OnEnable` 与首次闪避时确保请求。
- Shader 未就绪或 `isSupported=false` 时关闭动态 `SkeletonGhost`，仍保留
  原版闪避的无敌、后撤和反击，不显示紫色材质。
- Release 重建通过，插件与 patcher 均 0 warnings、0 errors；安装插件与
  构建产物哈希一致：
  `4B6AC5E1852C8F02DE3EC4E25C97B67F6B0D1DADEDE0B2F82C7D56A71A8C76F1`。
- 未启动游戏；等待策划复测紫色残影是否消失及正确残影观感。

## 2026-11-03 23:29 调整 3B32.5 残影颜色与时长

- 策划复测确认紫块已消失，但残影变成黑色，且完整发射约一秒显得过长。
- 根因是动态 `SkeletonGhost` 只替换了 Shader，仍使用默认颜色/叠加参数，
  没有复用游戏玩家残影已验证的视觉配置。
- 现在从当前玩家的 `PlayerController._skeletonGhost` 复制 Shader、颜色、
  additive、textureFade、排序和 Z 偏移。
- 弓手残影只发射 `0.22s`，淡出速度提高到 `20`；后撤、无敌与反击射击
  仍使用原版 `DodgeOnHitIE` 时长。
- Release 重建通过，插件与 patcher 均 0 warnings、0 errors；安装插件与
  构建产物哈希一致：
  `A5448E935D52300B485D0F61DF294B01C0D8B468D67E6AD9E177F72FBB56B89D`。
- 未启动游戏；等待策划复测黑色与拖尾长度是否达到可接受观感。

## 2026-11-03 23:39 将 3B32.5 改为每弓手独立 5 秒冷却

- 策划确认调整后的闪避特效观感可接受。
- 闪避方案由“每个实例首击必闪一次”改为“每个实例独立 `5s` 冷却”。
- `NextDodgeTime` 按 `EnemyArcher` 实例保存在 `ConditionalWeakTable`，
  `OnEnable` 时重置为闪避就绪。
- 成功启动原版闪避后设置 `Time.time + 5f`；冷却期间普通攻击返回原版受击。
- 重击、持续伤害、控制效果、场景伤害和非玩家来源攻击不触发也不刷新冷却。
- 冷却从成功触发闪避的时刻开始，初始状态为就绪；后撤、无敌、反击和现有
  残影配置保持不变。
- Release 重建通过，插件与 patcher 均 0 warnings、0 errors；安装插件与
  构建产物哈希一致：
  `59AE7F37E7F39210C08E83AEB23CF0AA8FAEF156ADAF5A2CC2E2847ADF7DFB05`。
- 未启动游戏；等待策划验证同一弓手的 `5s` 冷却及多弓手独立计时。

## 2026-11-03 23:49 修复弓手闪避后偶发漏伤害

- 策划复测日志多次记录 3、5、29 号弓手成功闪避；闪避协程期间没有对应的
  `DodgeOnHitIE` 托管异常。
- 旧日志没有记录 `EnemyArcher` 的 `DealDamage` 返回值或生命值变化，无法
  直接锁定漏伤害调用，因此先消除无敌标志被其他协程提前清理的时序风险。
- 闪避成功时显式设置 `health.invincible=true`，并记录基于实际
  `dodgeDuration / Spine.timeScale` 的实例无敌截止时间。
- 新增仅针对 `EnemyArcher` 的 `Health.DealDamage` 前缀守卫；闪避期内返回
  false，并输出攻击者、伤害类型、伤害值和当前 HP。
- Release 重建通过，插件与 patcher 均 0 warnings、0 errors；安装插件与
  构建产物哈希一致：
  `FA273DF699A4D30D5A8CBC182C350CE9AD0B1301D5A43C8590B503A0C6333C64`。
- 日志中另有重复的 `Explosion.SpawnExplosion` 空引用，来源为投射物碰撞；
  当前未发现它修改弓手生命值，保留为独立观察项。
- 未启动游戏；等待策划复测漏伤害是否消失，并检查是否出现伤害拦截日志。

## 2026-11-03 23:54 核对闪避伤害守卫与弓手受控行为

- 最新日志记录 18 次弓手闪避和 3 次闪避期伤害拦截，拦截覆盖 3 号与
  29 号弓手；新增守卫已实际执行。
- 日志中的 `Explosion.SpawnExplosion` 空引用由上一轮的 9 次降为 2 次，
  仍属于投射物碰撞路径的独立问题。
- 29 号 `Enemy Crossbow Wolf` 带 `Cower`，`CanCower=true`、
  `HitsNeededToEndStagger=1`；倒地时禁用 `EnemyArcher` AI，受击闪避处理器
  因此暂不运行，这正是用户观察到的“眩晕期间不触发无敌”。
- 资源核对确认 3、5、24 号也带 `Cower`，且均为一次受击可结束倒地。
  因此该行为不是 29 独有，只是不同弓手是否进入倒地状态取决于其受击流程。
- 推荐统一规则：所有弓手在 `Cower`、硬直、击退等无法行动期间均不触发
  自动闪避，也不开始或刷新 `5s` 冷却；等待策划确认后实现。

## 2026-11-04 00:01 统一 3B32.5 弓手硬控闪避规则

- 策划确认统一采用硬控期间不闪避、不消耗或刷新冷却的规则。
- `EnemyArcher` 层新增受控判断：AI 禁用、`Health.IsIced`、
  `Cower.Staggered`、`CoweringActivated`、`HitThrown`、`KnockBack`、
  `Grabbed` 和 `KnockedOut`。
- 普通 `HitLeft`、`HitRight`、`HitRecover` 不在抑制列表中，保留短暂受击后
  的闪避机会。
- 受控跳过不写 `NextDodgeTime`；同一段控制状态只输出一次
  `[3B32.5] Archer auto-dodge suppressed` 日志。
- Release 重新构建通过，插件与 patcher 均 0 warnings、0 errors；安装插件与
  构建产物哈希一致：
  `6F4C47C678AF5EC35D2EFD7B49601057DB972DCD814F6B93938F571C9A14738C`。
- 未启动游戏；等待策划验证硬控抑制、起身恢复和普通受击闪避未被误伤。

## 2026-11-04 00:08 诊断异常击飞眩晕分支

- 00:06 实机仍反馈“异常击飞并眩晕，而不是闪避”；该轮日志有 16 次闪避、
  1 次闪避期伤害拦截、0 次 `Archer auto-dodge suppressed`。
- 因此现有证据不能把异常归因到新增硬控判断；样本可能来自 5 秒冷却、
  `Cower` 已禁用 AI 后的原版受击路径，或伤害越过 `OnHitEarly` 的路径。
- 新增 `Archer dodge skipped by cooldown`：记录冷却剩余、AI enabled 与状态机。
- 新增 `Archer hit result`：用 Harmony 状态记录 HP 前后、伤害是否落地、攻击
  类型、AI 状态、状态机与冷却剩余。
- Release 重建通过，插件与 patcher 均 0 warnings、0 errors；安装插件与
  构建产物哈希一致：
  `6D40F9F74BFF561C674F8F76A7431F6AFD15A2DCC6DE0A2131E4077B12B9809C`。
- 未启动游戏；等待策划用诊断版复现并反馈日志。

## 2026-11-04 00:10 确认异常击飞来自 Cower

- 最新日志：4 次闪避、4 次冷却跳过、8 次攻击结果、0 次硬控抑制、
  0 次闪避期伤害拦截。
- 序列确认第一击闪避并进入 `5s` 冷却；冷却期间后续命中可造成正常伤害。
- 进入 `Cower` 后日志显示 `enabled=False, state=CustomAnimation`，此时
  `EnemyArcher.OnHitEarly` 未订阅，所以不会触发闪避，这是已确认的设计行为。
- `Cower` 被一次命中结束时会重新启用 AI，但该次命中的伤害结算发生在
  AI 仍禁用时，因此本次仍不能闪避；下一次普通攻击会重新闪避。
- 本次样本没有发现闪避期漏伤害。异常观感来自原版 `Cower` 的击飞与眩晕，
  若需调整应另做弓箭手受控表现，不应修改闪避冷却判定。

## 2026-11-04 00:13 验收关闭 3B32.5

- 策划确认原版 `Cower` 的击飞和眩晕表现可以接受，不需要调整闪避或硬控判定。
- `3B32.5` 每弓手独立 `5s` 冷却、硬控期间不闪避、闪避期伤害守卫及起身后
  恢复闪避均按最终方案验收通过。
- 当前诊断日志保留用于后续回归；发布前必须移除或正式门控。

## 2026-11-04 00:16 关闭全部 3B32 系列任务

- 策划决定将 `3B32.0` 至 `3B32.5` 全部按阶段关闭。
- `3B32.0`、`3B32.1` 为静态评估关闭，没有实施 AI 改造。
- `3B32.2` 为阶段关闭，不宣称最终命中手感和边界状态通过。
- `3B32.3` 为撤回关闭，普通房方案不再继续。
- `3B32.4`、`3B32.5` 保持策划实机验收通过。
- 部分问题只能在实际游玩中暴露，现阶段暂不处理；未来重启需另立任务。

## 2026-11-04 00:21 移除 spawn 指令前导斜线

- 新任务 `3B33.0` 将测试房怪物生成控制台的语法由 `/spawn xx` 改为 `spawn xx`。
- `TestRoomSpawnConsole` 统一使用 `CommandName = "spawn"`，初始提示、清空
  输入提示、标题帮助和未知命令反馈不再显示前导斜线。
- 旧 `/spawn` 不再匹配命令名，会进入未知命令分支；没有保留隐藏兼容路径。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `63EA9EA270850292C273DC5A5EA1BF09048647555D8EB1022CEC19B8DADEAA0E`。
- 未启动游戏；等待策划验证 `spawn 3` 成功及 `/spawn 3` 被拒绝。

## 2026-11-04 00:24 spawn 指令增加可选生成数量

- 新任务 `3B33.1` 将语法扩展为 `spawn xx [yy]`：未输入 `yy` 时默认为 1，
  显式 `yy` 必须是正整数。
- 控制台用法提示、参数数量校验和错误反馈已同步更新。
- `TestRoomController` 对同一序号只执行一次 Addressables 加载，再按数量
  批量实例化；每个后续生成之间让出一帧。
- 批量生成体名称包含 `当前/总数`，最终反馈记录实际生成数量。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `198FF5DE20B2F4287B6FBD80B3AB71DC800FD560B70066DE934F01B1F6285A3B`。
- 未启动游戏；等待策划验证默认 1 个、显式多个和非法数量路径。

## 2026-11-04 00:28 控制台方向键切换指令历史

- 新任务 `3B33.2` 为生成控制台增加会话级指令历史。
- 所有非空提交均记录原文；打开和关闭控制台只重置浏览游标，不清空历史。
- 上方向键从最近一条向更早指令浏览，到最早一条后保持。
- 下方向键切换到后续指令；位于最新一条或尚未开始时循环到第一条。
- 方向键 KeyDown 在文本输入框处理前调用 `Event.Use()`，并用选中的历史覆盖
  输入框当前任意文本。
- 控制台标题增加 `Up/Down: command history` 操作提示。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `8654BD6F58CA592F95E481BBC7B15C1F7FF2660958802E586E3930A4831880F5`。
- 未启动游戏；等待策划验证方向键、循环、覆盖文本和关闭重开行为。

## 2026-11-04 00:35 修复历史切换全选并验收 3B33.0/3B33.1

- 策划实机验收 `3B33.0` 与 `3B33.1`，两者已按验收状态关闭。
- `3B33.2` 首次实机确认方向键切换可用，但切换后输入框会全选文本。
- 修正版在 `GUILayout.TextField` 绘制后取得当前 IMGUI `TextEditor`，写入
  当前输入文本，再调用 `MoveTextEnd()` 和 `SelectNone()`，确保光标位于
  末尾且不会全选。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `B874FFD873D56ACD929298C8CB656F9567051D5317BE300692248AB24FEC7924`。
- 成品程序集确认包含 `TextEditor.MoveTextEnd` 与 `TextEditor.SelectNone`
  调用。
- 未启动游戏；等待策划复测 `3B33.2` 的光标与选择状态。

## 2026-11-04 18:15 实现弓手房间级协同射击

- 新任务 `3B33.3` 为普通 `EnemyArcher` 增加房间级协同协调器。
- 普通射击启动前必须申请令牌，同一房间最多 2 名弓手同时占用。
- 双弓手同时开火时分别使用中心预测和横向封路车道；调整瞄准点后保留 LOS
  检查。
- 近战接敌时最多每 4 秒把原版近战攻击替换为 `Teleport()` 撤退，并尝试由
  另一名空闲弓手执行原版掩护射击；掩护结束后该弓手自身冷却 5 秒。
- 多弓手追击同一目标时，`FindPath` 目标被改写到玩家周围的分散弧位，距离
  限制在 4.5 至 6.5 格。
- `InternalStopAllCoroutines` 与 `OnDisable` 会清理普通和掩护令牌，避免受击、
  闪避、禁用、死亡和对象池复用残留。
- 首轮构建发现掩护协程辅助方法位于 Harmony 嵌套类、外层不可见；已把原版
  协程创建与包装方法提升到外层后重新构建通过。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `BAC568DFE6772B3487F737BB7D48823A3535E61BE6AF3913300AA10CB470E9B7`。
- 成品程序集确认 `CloseCombatAttack`、`FindPath`、`OnDisable`、
  `InternalStopAllCoroutines` 四个 Harmony 入口。
- 未启动游戏；等待策划验证并发上限、掩护射击、瞄准车道和分散站位。

## 2026-11-04 19:18 根据实机日志修复弓手令牌与撤退协程

- 首次实机日志只有 6 条 `[3B33.3]`：1 条初始化、5 条无掩护撤退；没有
  `Fire token granted` 或 `Predictive aim locked`。
- 日志有 11 次 `routine is null`，异常栈都位于 `EnemyArcher.ChasePlayer`
  对 `CloseCombatAttack()` 返回值调用 `StartCoroutine` 的位置。
- 根因一：`CloseCombatAttack` 是返回 `IEnumerator` 的原版方法，Harmony 前缀
  返回 false 时未写 `__result`，使调用方收到 null。
- 根因二：弓手追击时私有 `MyState=Idle`、公开状态通常为 `Moving`；旧判断
  额外要求公开状态也必须是 `Idle`，因此正常射击请求长期排队且掩护候选被
  大面积排除。
- 修复后允许 Idle、Moving、冬季移动和搬运移动状态申请射击/执行掩护，并继续
  拒绝受击、控制、CustomAnimation 等状态。
- `CloseCombatAttack` 前缀在跳过原方法时写入 `EmptyCoroutine()`；成品 IL
  已确认非空结果。
- 增加 `[3B33.3] Fire token requested` 日志，并在无掩护日志中输出活动令牌数。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `590F6B4897D9ED5997F027BE93B418A494A9F67F8C7B179CD4FAC8884956F09B`。
- 未启动游戏；等待策划复测。

## 2026-11-04 19:22 复测日志确认空协程修复但未覆盖射击

- 最新日志中 `routine is null` 为 0，修复版的空协程问题已消失。
- `[3B33.3]` 只有初始化和 4 次 `Archer retreated without cover`，每次都显示
  `active=0/2`。
- 本轮没有 `Fire token requested`、`Fire token granted`、`Predictive aim
  locked` 或 `roomLane` 日志，说明玩家持续近战压制，弓手没有进入远程射击。
- 当前只能确认异常修复；并发上限、掩护、车道和分散站位仍无实机证据。
- 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-19-22-player.log`，SHA-256
  `B38C973A4612DDEB6F84B9364881532699E102733A377C74CB50ECD5816EFB59`。
- 下一轮测试应在生成弓手后先退出近身范围，等待其开始远程射击，再单独触发
  一名弓手的近战撤退与另一名弓手的掩护。

## 2026-11-04 19:33 修复弓手阵位访问死亡成员

- 第二次复测仍无射击请求；玩家反馈弓手会站着不动，受击闪避后才开始移动。
- 日志出现 1 次 `EnemyArcherRoomCoordinator+FormationPathPatch.Prefix` 空引用，
  堆栈位于 `TryGetFormationPoint` 遍历房间弓手缓存的 `member.transform`。
- 弓手列表每 0.25 秒刷新，成员在缓存期间死亡后仍被访问，异常终止了对应
  `ChasePlayer` 协程，因此该弓手不再追击，直到受击闪避启动新的协程。
- 修正版在阵位方向求和前先检查成员是否仍然有效，死亡或禁用成员直接跳过。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `18B384341920E81A70891C7C9A17F32B6AFB8003445DFD41BE5B99A17661969D`。
- 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-19-31-player.log`，SHA-256
  `AFD5315DA89D9AAF6100F1F8DB14E87C45C74CD391003EE380AD81AFE38D6334`。
- 未启动游戏；等待策划重启后复测移动、令牌和掩护。

## 2026-11-04 19:37 为分散阵位增加路径可达回退

- 修复死亡成员访问后，实时游戏中仍出现四名弓手全部停止且无新异常。
- 判断为分散阵位候选落在 NavGraph 外或无路径，`FindPath` 得到空路径后弓手
  不再移动。
- 最新实现先调用原版 `UnitObject.IsPathPossible` 验证候选阵位；不可达时保留
  `FindPath` 的原生目标，并限频记录 `Formation target rejected`。
- 四弓手静止且无异常的实时日志保存为
  `.test-captures/3b33.3-2026-11-04-19-36-player.log`，SHA-256
  `86589C5F1B527D1AA5B2A6283F1030FEBBB9A521051811C89ABA52127D060569`。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `2B4C20305259639C97B23AB1A5ED6CD40941CE5BBD7D0ACD4EAE5843A08F9773`。
- 未启动游戏；等待策划重启确认移动恢复和阵位回退日志。

## 2026-11-04 19:43 临时停用会导致弓手卡死的阵位改写

- 19:42 实时日志中四个弓手的阵位候选全部被 `IsPathPossible` 拒绝，但弓手仍然
  全部停止，说明当前测试房环境下改写 `FindPath` 本身仍不可靠。
- 日志没有新的 `FormationPathPatch` 空引用，也没有射击令牌请求。
- 当前构建通过 `EnableFormationSpread=false` 临时停用阵位改写；初始化会记录
  `Formation spread temporarily disabled`，弓手使用完整原生追击路径。
- 射击令牌、近战撤退掩护等其余协调逻辑保留。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `098A0143618A88324D31CEAE4DE154F99776B70DA3E6B8A679D69FE0D950D02E`。
- 19:42 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-19-42-player.log`，SHA-256
  `57356C9663A113F5A948120FD991D670097C1F38260077E8859E5449678C6D35`。
- “多弓手分散站位”仍未实现；本任务不得整体验收通过。

## 2026-11-04 19:50 修复翻滚尾段射击状态并确认测试房寻路污染

- 19:46 日志确认阵位改写已停用，但弓手在翻滚后仍可能停在
  `CustomAnimation`，且没有射击请求。
- 原生 `DodgeOnHitIE` 结束时会调用 `ShootArrowRoutine(3f, 4f, false)`。
  旧令牌入口只接受 Idle/Moving，无法放行该无蓄力射击，导致状态不恢复。
- 最新射击租约记录是否允许从 `CustomAnimation` 启动；仅 `hasCharge=false`
  的翻滚尾段允许，普通蓄力射击仍要求 Idle/Moving。
- 射击请求日志现在先于可用性判断输出，记录 available、state 和
  `allowCustomAnimation`。
- 测试房怪物普遍朝左下角移动，说明寻路图与自定义地板/世界坐标没有可靠对齐。
  该基础问题会让追击、距离和掩护结果失真，应另立测试房基础设施任务。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `5A290F4025B12E7E02BC5FECE8A482B76C847A51554AA8BB25661F75B14CA6C1`。
- 19:46 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-19-46-player.log`，SHA-256
  `1F427E5FEA76EE9A6FA503D59C17B869B3B2D62437D541C62C6AF3CAC4AB10B0`。
- 未启动游戏；等待策划重启复测翻滚恢复与射击请求。

## 2026-11-04 19:54 新增测试房专用直接寻路

- 策划确认测试房怪物会朝左下角移动，并将其设为最高优先级问题，新建
  `3B33.4`；其他敌人行为验收暂停。
- 测试房位于 `(1000,1000)` 附近，正式 A* 图没有可靠覆盖自定义地板；敌人
  `givePath` 会拿到错误最近节点或无路径。
- 新增 `TestRoomDirectPathingPatch`，只在测试房会话内把
  `UnitObject.givePath` 的 `forceIgnoreAStar` 设为 `true`，让敌人沿原版无 A*
  直线路径移动。正式地牢不受影响。
- 每个敌人首次使用回退时记录一次
  `[3B33.4] Direct test-room pathing enabled`；进出测试房会清理诊断集合。
- 将回退诊断改为 `Debug.Log` 后重新 Release 构建，插件与 patcher 均
  0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `92D28FEC326CEB81FADBCC39519B0EC3B0596FB4983C9DE4F0C466E15766FF45`。
- 未启动游戏；等待策划验证测试房移动。

## 2026-11-04 20:08 验证测试房直接寻路并增加翻滚恢复

- 20:07 日志确认测试房直接寻路已对两名 Forest Brute、一名无限血量假人和四名
  弓手生效，共 7 条 `Direct test-room pathing enabled`。
- 测试房通用寻路不再从 A* 图取得错误节点；左下角污染基本消失。
- 弓手仍出现 13 次翻滚且没有 `Fire token requested`；部分停留在
  `CustomAnimation`。
- 为 3B33.3 增加翻滚恢复守卫：在 dodgeDuration + 0.75 秒后，若仍处于
  `CustomAnimation`、未无敌且私有 MyState=Idle，则停止残留协程并恢复寻敌。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `0C9025F7E68B9D542F702A59EB0106DFFF0C50D9882C2C92A3C0232CC7776814`。
- 20:07 原始日志保存为
  `.test-captures/3b33.4-2026-11-04-20-07-player.log`，SHA-256
  `2F6B51281CDA8D2B36B1E0F4558D62E966954139D1A0724F6B71E1398326738D`。
- 未启动游戏；等待策划复测弓手恢复和射击入口。

## 2026-11-04 20:21 改为独立弓手翻滚恢复监视器

- 20:20 日志仍有 5 次翻滚、0 次恢复日志、0 次射击请求。
- 直接寻路已覆盖四名弓手，测试房 A* 不再是当前静止问题的来源。
- 之前恢复逻辑作为弓手自身协程启动，会被同一 GameObject 上的
  `StopAllCoroutines` 一并停止，因此从未执行恢复检查。
- 新增独立的 `EnemyArcherMovementWatchdog` MonoBehaviour，与弓手协程分离。
  仅对刚翻滚过的弓手追踪 `CustomAnimation` + 私有 `MyState=Idle` 状态。
- 非无敌卡住 `0.75s` 或无敌卡住 `3s` 后，停止残留协程、恢复 Idle 并重新
  寻敌；成功时输出 `Recovering stalled post-dodge Archer`。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `9ADBE2098FED717AAF1228DC1BABA99E56363DCF7F9B5002814D050F5BC6F93C`。
- 20:20 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-20-20-player.log`，SHA-256
  `93C576D58A1BE82E1CCC5D224F45485F9E8A33C3F7A963A7DBCB734D84462AEC`。
- 未启动游戏；等待策划复测翻滚恢复与后续射击。

## 2026-11-04 20:27 扩展监视器覆盖受击闪避和近战撤退

- 20:23 日志仍有 4 次翻滚，没有 `Recovering stalled` 或射击请求。
- 检查确认“翻滚”来源不只有受击闪避，近战阶段的 `Teleport()` 撤退也会播放
  翻滚动画；旧监视器只追踪受击闪避，漏掉了撤退状态。
- 监视器现在为两类动作分别布防：
  - `Dodge recovery watchdog armed`
  - `Retreat recovery watchdog armed`
- 撤退后 `1.5s` 若仍为 `Teleporting`、`UsePathing=false`、无敌或停留在
  `CustomAnimation`，恢复 Idle、寻路、碰撞分离和寻敌。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `2507226158E77DDC97B4C3E1FE12EBC8BC8E9AB673781C63AE46EA7A2D5D397D`。
- 20:23 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-20-23-player.log`，SHA-256
  `45E5CA7BD438B851F68D7CBA1261D0E54EB8D43BCC260F017D1B3F7719CEF603`。
- 未启动游戏；等待策划复测撤退、闪避和射击。

## 2026-11-04 20:31 撤退完成后显式重启追击

- 20:30 日志记录 6 次 `Retreat recovery watchdog armed`，没有恢复或射击请求。
- 原因已定位：原版 `TeleportRoutine` 在正常结束且有视线时不会调用
  `DoWaitForTarget()`，而是依赖仍在运行的外层 `ChasePlayer` 继续 AI。
- 3B33.3 的 `CloseCombatAttack` 前缀替换会让外层追击提前结束，因此撤退动作
  完成后弓手停在 Idle，且监视器误把该状态视为已安全完成。
- 修正版在撤退监视器检测到动作正常完成时显式调用 `DoWaitForTarget()`，并记录
  `Restarting targeting after retreat`。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `A80D14F5F0492497253F1E38AB1DE1BB4E88CB41A8AE11E661F0B27AAAB296FA`。
- 20:30 原始日志保存为
  `.test-captures/3b33.4-2026-11-04-20-30-player.log`，SHA-256
  `35E3786F8CA462636C7E27C22C139039BD486DAC7D07BA281C1753445A99D1A9`。
- 未启动游戏；等待策划复测撤退后追击恢复和射击请求。

## 2026-11-04 20:44 验收关闭 3B33.4

- 策划实机反馈：3B33.4 测试中弓手可以正常移动。
- 测试房直接寻路和弓手撤退/翻滚后的移动恢复按实机结果验收。
- `3B33.4` 正式关闭，`3B33.3` 恢复验收。
- 3B33.3 仍需验证射击令牌、交叉车道和掩护；分散站位因当前临时停用仍未完成。

## 2026-11-04 20:34 日志确认弓手移动恢复

- 最新日志记录四名弓手均启用测试房直接寻路。
- `Restarting targeting after retreat` 出现 8 次，覆盖多次近战撤退。
- `Recovering stalled post-dodge Archer` 出现 2 次，记录状态均为
  `CustomAnimation`、`UsePathing=true`、`invincible=false`。
- `routine is null`、`FormationPathPatch` 异常和阵位空引用均为 0。
- 弓手在撤退或翻滚后的移动恢复路径已实际执行，测试房整体寻路问题基本解决。
- 本轮没有 `Fire token requested/granted`、预测瞄准或掩护日志，仍需在安全
  中距离等待远程射击后验证 3B33.3 的令牌、车道和掩护。
- 20:34 原始日志保存为
  `.test-captures/3b33.4-2026-11-04-20-34-player.log`，SHA-256
  `814EF1C54A5AB6C3A2AE3E39210A8B40527CAFFBB1C7FADE3F9DD68C11C11D56`。

## 2026-11-04 20:51 让房间令牌接管原生全局射击延迟

- 20:50 日志仍无 `Fire token requested/granted`；玩家看到只有一只弓手射击。
- 根因是房间令牌只限制并发，但原版 `EnemyArcher.LastArcherShot` 与
  `GlobalShotDelay` 仍在令牌之前把全局射击节奏限制为单弓手。
- 最新修正仅在血战启用时把弓手 `GlobalShotDelay` 设为 `0`，由房间令牌管理
  最多两只并发；离开血战时恢复每个实例的原始值。
- `OnEnable` 重新应用当前难度配置，避免对象池复用残留。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `60BAFFBCE98D2B1FF93912450BBAF44C615DF02E29B39B8FA276F31D624A77B2`。
- 20:50 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-20-50-player.log`，SHA-256
  `AA8C7DC045C011B5E80B856BE306F203A6D2EDD76C74F4075D351F6896A98834`。
- 未启动游戏；等待策划复测令牌并发与房间冷却。

## 2026-11-04 20:58 为实际箭矢增加令牌硬守卫

- 20:55 玩家观察到所有弓手射击，但日志中 `Fire token requested/granted` 仍为 0。
- 这说明实际箭矢路径没有经过当前令牌包装，单靠协程入口无法保证并发上限。
- 最新版在 `EnemyArcher.ShootSingleArrow` 增加 Prefix：没有该弓手当前已发放
  令牌时返回 false，不生成箭矢，并限频记录
  `Blocked Archer arrow without token`。
- 在 `ShootArrowRoutine` 入口增加 `ShootArrowRoutine intercepted` 日志，用于
  确认原始射击协程是否进入包装。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `55C5E9520056B4FE1EAC4D6930D71DE0BAC91937568BF96FC4D2BD2AB915EF6E`。
- 20:55 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-20-55-player.log`，SHA-256
  `41588EF5EB92D2FCE5D8153034B7EEA5CC2C73294794E705043F4BDB75E9E286`。
- 未启动游戏；等待策划复测实际箭矢并发和令牌日志。

## 2026-11-04 21:04 修正射击令牌申请时序

- 21:01 实机日志：四名弓手均播放正常射击动画，但没有任何箭射出。
- 计数：`ShootArrowRoutine intercepted=18`、`Fire token requested=0`、
  `Fire token granted=0`、`Blocked Archer arrow without token=18`。
- 原生反编译确认 `ShootArrowRoutine` iterator 第一帧立即设置
  `CURRENT_STATE=CustomAnimation`。旧版在 `RunShootRoutine` iterator 体内申请
  令牌，而 iterator 在 Harmony 前缀返回时不会立即执行，因此请求被推迟到状态
  改变之后并且实际从未发生。
- 最新版在 `ShootArrowRoutinePatch.Prefix` 中同步调用
  `RequestNormalShoot`，再把已持有申请的 `RunShootRoutine` 写入 `__result`。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `BE13A32C979F110FD5D94B5BBC7ECDE0034E534D1EE5E08A827ABFACC02B92DB`。
- 成品程序集确认 `Prefix` 中先调用 `RequestNormalShoot`，后调用
  `RunShootRoutine`。
- 21:01 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-21-01-player.log`，SHA-256
  `9903DED8C8EBF3B46C31F42B49F1105A04F9CBA7DF9CC3E0ECF3C93A4BA0994B`。
- 未启动游戏；等待策划复测实际箭矢、令牌并发、车道和掩护。

## 2026-11-04 21:10 改用 Postfix 包装射击 iterator

- 21:05:41 Steam 启动了新的游戏进程，晚于 21:04 构建，排除旧进程未重启。
- 21:07 日志仍为 `ShootArrowRoutine intercepted=13`、
  `Fire token requested=0`、`Fire token granted=0`、
  `Blocked Archer arrow without token=13`。
- 反编译 Harmony 2.9 确认 `Harmony.GetOriginalMethod` 的参数是替换方法；
  旧代码传入原方法时返回 null，Prefix 直接返回 true，原版协程继续执行，所以
  有射击动画但所有实际箭矢被守卫拦截。
- 删除 `Harmony.GetOriginalMethod` 路径。`ShootArrowRoutine` 补丁改为 Postfix，
  直接接收并包装原方法返回的 iterator；iterator 尚未 MoveNext，状态仍可在
  `CustomAnimation` 切换前通过令牌申请。
- 掩护射击先安装 cover 租约，再通过已补丁的原方法生成 wrapper；Postfix 优先
  消费预授权 cover 租约。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `F621CD24DFF964C2102F72C396FDDD317118E3E07BA303CDB7C484198135B406`。
- 成品程序集确认 Postfix 使用
  `TakePreparedCoverLease` / `RequestNormalShoot` → `RunShootRoutine`，且成品
  中不再存在 `Harmony.GetOriginalMethod`。
- 21:07 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-21-07-player.log`，SHA-256
  `24EC9E64257258D48AEB94580D1B02AC9FEE21A3D549066B3BA3F252BB98752B`。
- 未启动游戏；等待策划复测实际箭矢与令牌并发。

## 2026-11-04 21:14 箭矢、令牌与掩护射击实机恢复

- 策划实机确认箭矢恢复正常。
- 21:14 日志记录 `ShootArrowRoutine intercepted=35`、
  `Fire token requested=31`、`Fire token granted=31`、
  `Blocked Archer arrow without token=0`、`Predictive aim locked=34`。
- 并发日志始终为 `active=1/2` 或 `active=2/2`，没有超过房间令牌上限；双弓手
  同时持牌样本出现相反车道 `lane=-1` 与 `lane=1`。
- 同轮有 4 次 `Cover fire started` 和 4 次 `Cover fire ended`，结束均记录
  `cooldown=5s`；另有 2 次撤退因没有合格掩护者而正常记录无掩护。
- 普通射击、令牌申请/发放、双车道和掩护生命周期已有实机日志证据。
- 交叉线与掩护的视觉手感仍待策划确认；多弓手分散站位仍硬编码停用，3B33.3
  不能整体关闭。
- 21:14 原始日志保存为
  `.test-captures/3b33.3-2026-11-04-21-14-player.log`，SHA-256
  `F4FFB170DF019099A5A262AEBF0087ED0D61F381A8C051EB26E2318CFDFF41B4`。

## 2026-11-04 21:17 重新启用多弓手分散站位

- 策划确认最多两只同时开火、交叉线和掩护箭的视觉手感可接受。
- 将 `EnableFormationSpread` 重新设为开启；初始化会记录
  `Formation spread enabled`。
- 测试房没有覆盖其 `(1000,1000)` 世界坐标的 NavGraph，旧版
  `IsPathPossible` 会拒绝全部阵位。测试房现在直接接受阵位，由 3B33.4 的直接
  寻路负责移动；正式地牢仍执行原生 A* 可达性检查。
- 新增限频 `Formation target applied` 日志，记录弓手、候选点、原生目标、
  房间弓手数和测试房标志。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `3289C676C32FF2D0DDA578CAEA7694BA10C403D83F5EA47FF72388DB2229AB76`。
- 成品程序集确认分散阵位已无条件启用、测试房可达性分支已放行、阵位应用日志
  已包含。
- 未启动游戏；等待策划验证分散站位和移动稳定性。

## 2026-11-04 21:25 修复闪避后待机与 Hit 状态令牌悬挂

- 21:21 分散站位实机中，策划报告部分弓手长时间待机，闪避后仍未恢复行为。
- 日志记录 `Formation target applied=26`、`Formation target rejected=0`，
  证明阵位改写生效；同时有 13 次 `Dodge recovery watchdog armed`、0 次恢复。
- 根因一：闪避开始时公开状态通常仍为 `Idle`，旧监视器首帧把 Idle 当作已恢复
  并停止跟踪，实际闪避及其后续反击尚未完成。
- 根因二：无蓄力闪避反击的令牌请求可能出现在 `HitLeft/HitRight`，旧发放条件
  只接受 Idle/Moving 系列或 `CustomAnimation`，请求可在追击协程结束后永久等待。
- 监视器现在读取原生 `dodgeDuration`，等待闪避动作结束后再观察射击、近战或
  撤退动作；1.5 秒无动作则停止残留协程并重新寻敌，动作持续 6 秒也强制恢复。
- 无蓄力射击租约允许从 `CustomAnimation`、`HitLeft`、`HitRight` 启动；
  普通蓄力射击仍只接受 Idle/Moving 系列。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `04A79BAA5BE9ED6690C49924C3FAED29096642C587C6930112139BBCD7FC2D1D`。
- 21:21 原始日志保存为
  `.test-captures/3b33.3-formation-2026-11-04-21-21-player.log`，SHA-256
  `647A349323836DA009D917B390E299AB4832A07CFED2EC4FCD6867F3D13EC005`。
- 未启动游戏；等待策划复测分散站位、闪避恢复和阵位稳定性。

## 2026-11-04 21:31 验收关闭 3B33.3

- 策划最终实机反馈：分散站位、最多两只并发、交叉线、掩护和闪避恢复的体感
  均无问题。
- 最终日志：`Formation target applied=101`、
  `Formation target rejected=0`、`Dodge recovery watchdog armed=27`、
  `Recovering stalled post-dodge Archer=1`、
  `Restarting targeting after retreat=15`。
- 射击入口 295 次、令牌请求 290 次、发放 287 次；所有发放记录的最大并发为
  `2/2`。掩护射击开始/结束各 5 次，`routine is null=0`。
- 2 次中断后残留射箭调用被令牌硬守卫拦截，没有出现第三支并发箭矢或卡死。
- 空引用仍来自既有 `SkeletonAnimationLODGlobalManager.Update`、
  `Explosion.SpawnExplosion` 与 `Projectile.OnRayEnter2D`，没有 3BMod 栈帧。
- 21:31 原始日志保存为
  `.test-captures/3b33.3-formation-2026-11-04-21-31-player.log`，SHA-256
  `F0C900B106B6387132BBFE9508232CA234EADF5D903F036C8C5B8BB7B1B4AF3D`。
- `3B33.3` 按策划实机结果正式关闭。

## 2026-11-04 21:54 修复普通受击后的弓手行动悬挂

- 外部玩家强度测试反馈仍有部分弓手长时间原地待机。
- 21:52 日志中阵位应用 27 次、拒绝 0 次；射击请求 45 次、发放 40 次；
  闪避布防 10 次、主动恢复 0 次。
- 明确停滞样本：4 号弓手在 `HitLeft` 状态发起普通射击请求后，直到日志结束
  都没有获得令牌、射击、移动或恢复记录。
- 根因是既有监视器只覆盖闪避与掩护撤退，没有覆盖普通受击后追击协程结束、
  射击请求悬挂在受击状态。
- 所有弓手现在在 `OnEnable` 后启用通用行动存活检查，每 0.25 秒观察位置、
  `ShootDelay`、`CloseCombatCooldown`、私有 Archer 状态和射击租约。
- 请求等待超过 2.5 秒仍未发放，或没有租约且动作计时/位置连续 2 秒不推进时，
  停止残留协程、恢复 Idle 并重新寻敌。冻结、`Cower`、击飞和抓取期间不干预。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors；安装 DLL 与
  构建产物哈希一致。
- 插件 SHA-256：
  `F113EF6D3CC767C7582EEA0BA7FC4E4424CDDD6F3225538E6C6FAF1E5367B413`。
- 21:52 原始日志保存为
  `.test-captures/3b33.3-external-2026-11-04-21-52-player.log`，SHA-256
  `7773F1E34997D5D09FF52A2968671AC8E1D2CB49F147AF0BC834E3837F8E6DB9`。
- 未启动游戏；等待策划和外测玩家复测普通受击、闪避与掩护后的行动恢复。

## 2026-11-04 22:00 确认蓄力闪烁为原版预警

- 玩家观察到弓手闪避后射击蓄力、近战蓄力期间有白色闪烁，怀疑仍有无敌。
- 原生 `ShootArrowRoutine` 的蓄力分支每帧调用
  `SimpleSpineFlash.FlashWhite(Progress / 1f)`；原生 `CloseCombatAttack`
  也在近战蓄力期间调用 `SimpleSpineFlash.FlashWhite`。
- 闪避的无敌和后撤由原版 `DodgeOnHitIE` 执行；闪避结束后启动反击射击并立刻
  调用 `CleanupDodgeCoroutine` 清除 `health.invincible`。
- 21:56 启动的 21:54 构建日志记录 22 次闪避、12 次闪避期伤害拦截、22 次
  冷却期正常不闪避。
- 所有闪避期拦截都在闪避开始后约 1 秒内，对应冷却剩余约 4.02-5.00 秒；
  之后蓄力或射击状态下伤害正常扣除，未发现无敌延续到后续动作。
- 同轮通用行动恢复触发 1 次 `Recovering stalled Archer AI`，表明普通受击/
  射击悬挂恢复逻辑已开始执行。
- 结论：白色闪烁是原版攻击预警，不是新增持续无敌 BUG。
- 22:00 原始日志保存为
  `.test-captures/3b33.3-invincible-2026-11-04-22-00-player.log`，SHA-256
  `DF18B4AF12E454FC3D4F518685B80E4C485B51FCFBCA0F3A5828A61902A24D33`。

## 2026-11-04 22:00 收口 3B33 系列

- 策划确认 21:54 构建最终表现可接受，`3B33.3` 验收关闭。
- 通用行动恢复在 21:56 实机中实际触发 1 次。
- 射击/近战蓄力的白色闪烁经代码和日志确认属于原版攻击预警，不是无敌 BUG。
- `3B33.0`、`3B33.1`、`3B33.3`、`3B33.4` 已实机验收关闭。
- `3B33.2` 由策划决定暂缓，代码保留但不记为验收通过。
- 3B33 系列任务完成；当前等待新任务，工作区继续保留全部未提交改动。

## 2026-11-04 22:42 实现 3B34.0 近战轮转决斗

- 策划要求只开发通用近战轮转决斗，不添加或减少多段斩，并防止多只
  `EnemySwordsman` 一起追击与攻击。
- 新增房间协调器，按当前房间和相同目标收集精确类型的普通剑士；单只或不同
  目标保持原版。
- `FightPlayer` Postfix 包装原版 iterator，以一张房间攻击令牌限制同一时刻
  最多一名剑士执行完整追击与近战流程，等待队列按请求顺序轮换。
- 非当前攻击者通过 `FindPath` Prefix 前往玩家周围 `4.5-6.5` 格外圈；阵位
  使用多个角度候选并检查路径，测试房沿用直接寻路。
- 请求等待 `3s`、攻击租约 `12s`、攻击启动无动作 `0.75s`、位置与状态计时
  连续 `2s` 不推进时触发恢复；格挡、闪避、非攻击受击、死亡、禁用和难度
  关闭也会清理令牌。
- 没有读取或修改 `DoubleAttack`；伤害、动画、攻击碰撞和原版近战状态机保持
  不变。
- 22:41 最终 Release 构建通过，插件与 patcher 均 0 warnings、0 errors；
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `D6ECC09C76C613FAA8A15E5728D86C06CFE386FF9931794AD1A77F36533415B3`。
  未启动游戏，等待策划键鼠实机验收。

## 2026-11-04 22:51 核对 3B34.0 首批实机日志

- 策划反馈测试 1/2/3 暂时没有问题；测试 4/5 仍需实机执行。
- 测试 1 在测试房出现 4 名森林剑士。日志记录 30 次外圈阵位应用、0 次拒绝、
  24 次请求和 16 次授予；所有活跃记录不超过 `1/1`，确认多剑士实际轮换。
- 测试 2 出现 2 名二连斩剑士。日志记录 4 次阵位应用、0 次拒绝、7 次请求和
  5 次授予；活跃记录不超过 `1/1`，策划确认二连斩段数保持原版。
- 测试 3 单只剑士未进入房间攻击队列，符合单只回退设计；策划实机确认正常。
- 两份日志没有 `EnemySwordsmanRoomCoordinator`、`FightPlayerPatch` 或
  `FormationPathPatch` 异常栈，也没有 `Recovering`。
- 请求等待 `3s` 超时在测试 1 出现 7 次、测试 2 出现 1 次；之后均能重新排队，
  未造成策划可感知的站桩。该超时保留为后续调参项。
- 原始日志保存为 `.test-captures/3b34.0-2026-11-04-22-46-player.log` 和
  `.test-captures/3b34.0-2026-11-04-22-48-player.log`。

## 2026-11-04 22:54 提速 3B34.0 蓄力轮换

- 策划要求当前剑士进入攻击蓄力时，另一名剑士立刻开始轮换；不改变攻击段数。
- 房间令牌语义从“完整攻击占用”拆成“未蓄力追击许可”和“已提交攻击”：
  `SignPostAttack` 首次出现时标记 `Committed` 并立即开放下一名。
- 已提交攻击仍保留在活动列表并接受超时、无进度和受控清理；只是不占用新的
  追击许可。
- 二连斩第二段不会重复开放轮换；没有等待者时，攻击结束仍保留 `0.35s`
  后备交接。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors。插件 SHA-256：
  `16D0544DE87679B8ABBE59F4A4190AA268F0DA02EE5EF42A9C87CE2368C072F8`。
- 未启动游戏；新版需要复测蓄力即时交接、攻击密度和原有异常清理。

## 2026-11-04 23:19 增加追击超时与独立范围反击

- 策划指出玩家可持续溜一名追击剑士，其他待命剑士不会反击。
- 新增未蓄力追击超时：许可获得 `1.75s` 后仍未进入 `SignPostAttack`，停止
  原协程、退出追击并立即开放下一次轮换。
- 待命剑士新增独立 `Opportunity` 攻击租约；玩家进入保存的原版攻击范围且
  存在视线时，跳过随机攻击延迟并在下一逻辑帧进入原版 `FightPlayer` 蓄力。
- 范围反击不占用或转移追击许可；同一房间最多两名并行，新反击间隔 `0.3s`。
- 每名剑士反击后冷却 `2.5s`，且离开攻击距离额外 `0.5` 格后才重新武装，
  避免原地无限反击。
- 攻击距离在首次观察时缓存并限制在 `2.5-4.5` 格，规避原版运行时
  `AttackWithinRange=float.MaxValue` 的误触发风险。
- 普通追击者在获得追击许可时关闭范围反击武装，避免正常攻击后立即以独立
  反击身份继续出刀。
- 最新 Release 构建通过，插件与 patcher 均 0 warnings、0 errors。插件
  SHA-256：
  `A57CEC62D950E98224C12ADFDED6086E8462AE812F2C81B0A3CB07396102CFFB`。
- 未启动游戏；等待策划验证溜怪、即时范围反击、并行上限和攻击压力。

## 2026-11-04 23:39 核对追击超时与独立反击实机日志

- 策划完成实机测试并请求检查异常。
- 当前 23:18 构建加载正常；`Chase timed out` 26 次，均约 `1.75-1.99s`；
  蓄力轮换 35 次，阵位拒绝 0 次，独立反击 45 次且并发峰值 `2/2`。
- 没有发现 3B34.0 协调器、`FightPlayer` 或阵位补丁异常栈，也没有普通攻击
  启动或动作停滞恢复。
- 发现 4 次独立反击触发后未及时进入蓄力，拖到通用 `12s` 租约上限：
  森林剑士两名、二连斩剑士两名。
- 根因是 `Opportunity` 租约被排除在 `1.75s` 追击超时之外，而原版
  `FightPlayer` 启动后仍会追击逃离的玩家。
- 已提交攻击最多同时出现 3 名；属于轮换提速后的预期压力，仍待策划手感判断。
- `Uploading Crash Report` 在上一构建日志中也出现且无本任务托管栈，暂不能
  归因；日志未记录 `gameplay features disabled`，切离血战仍待复测。
- 最新原始日志保存为 `.test-captures/3b34.0-2026-11-04-23-35-player.log`，
  SHA-256 `A4856D6BEE389C36B43EF509E564F86BAE83F7E777E1A18311CD20C38868BDD6`。

## 2026-11-04 23:41 修复机会攻击长追击

- 为独立机会攻击增加 `OpportunityCommitTimeout=1.1s`。
- 机会攻击在首次进入 `SignPostAttack` 前超时，日志输出
  `Opportunity commit timed out`，随后停止追击、重新寻敌并回外圈。
- 首次蓄力通过 `EnteredWindup` 记录；进入蓄力后不再受短超时约束，原版
  多段斩、伤害帧和收招保持完整。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors。插件 SHA-256：
  `E319CB10A9F39A6963E2F0D656609872091E2D302574E178BE6FF545D354AD70`。
- 未启动游戏；等待复测 4 次 `12s` 长追击是否消失以及短超时是否误伤正常攻击。

## 2026-11-04 23:47 验证 3B34.0 并新增 3B35.0 难度切换

- 3B34.0 修复版日志记录 12 次 `Opportunity commit timed out`，年龄约
  `1.15-1.26s`；`Recovering attack lease timeout` 已降为 0。
- 同轮记录 16 次追击超时、20 次蓄力轮换、34 次独立反击，并发峰值 `2/2`；
  阵位拒绝和三类停滞恢复均为 0，没有本任务异常栈。
- 新建 `3B35.0`：测试房菜单按 `B` 在血战和原生 Extra Hard 之间切换。
- `B` 处理位于血战输入门控之前，关闭血战菜单仍可重新开启；关闭时其他测试
  开关显示“不可用”。
- 切换同步临时 `DataManager.MetaData.Difficulty` 和
  `DifficultyManager.ForceDifficulty`，退出测试房仍恢复进入前原始难度。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors。插件 SHA-256：
  `4EADBE86BB01A44C6E7EA0709C2C20282BBF155A903EBC50400B93E310AAD3E0`。
- 未启动游戏；等待验证双向切换、菜单可用性和退出恢复。

## 2026-11-04 23:53 验收 3B35.0 难度切换

- 策划实机完成 3 轮 `B` 键双向切换。
- 3 次关闭均切到 `ExtraHard`、保存索引 `3`；3 次开启均切到血战 `102`、
  保存索引 `4`。
- 关闭血战后菜单仍能继续响应 `B`，关闭期间 3B34 协调日志停止，重新开启后
  恢复。
- 退出测试房后记录 `Force Difficulty - Medium`，恢复进入前难度。
- 未发现菜单、切换方法或 3B35.0 异常栈。
- 原始日志保存为 `.test-captures/3b35.0-2026-11-04-23-51-player.log`，
  SHA-256 `F818762C05EDD3312DAB609D0D8D6C477041C13AFC5339F96CE0106C1DD2717D`。
- `3B35.0` 验收关闭；已生成敌人不重算血量列为已知限制。

## 2026-11-05 00:05 实现 3B34.1 剑士追击加速

- 新建 `3B34.1`：剑士进入有效追击状态时，当前移动速度提高为 `1.5×`。
- 原版 `move()` 会把速度限制到 `maxSpeed`，因此运行时保存并临时放大
  `maxSpeed`，不修改 `SpeedMultiplier`，保留冻结和冰缓乘区。
- 初版曾按 `WaitAndTaunt` 与 Idle/Moving 常驻判定，策划指出待命不应提速；
  已收敛为只包裹普通 `FightPlayer`，原地待命和外圈阵位保持原速。
- 进入首次 `SignPostAttack`、独立范围反击、受击、闪避、死亡、禁用、对象池
  重用和难度关闭时恢复原速度。
- Release 构建通过，插件与 patcher 均 0 warnings、0 errors。插件 SHA-256：
  `2F956E31148D728D1B6B621DECD52D66AC78390F6DDB58EBE8E1E285F1DF3D47`。
- 未启动游戏；等待策划验证追击观感、蓄力恢复和异常清理。

## 2026-11-05 00:29 验收 3B34 与 3B35

- 策划明确验收 `3B34.0`、`3B34.1` 和 `3B35.0`。
- `3B34.0`：近战追击许可、蓄力帧轮换、追击超时、独立范围反击及
  `1.1s` 提交超时均通过实机。
- `3B34.1`：确认只在追击移动阶段提高到 `1.5×`，正常待命和外圈保持原速。
- `3B35.0`：`B` 键在血战与 `ExtraHard` 间双向切换及退出恢复通过实机。
- 正式地牢窄房间、合作模式、对象池极限场景和手柄等价输入仍保留为发布前
  回归风险，不写成已验证。

## 2026-11-05 01:13 实现 3B36 ScuttleSwiper 突进机制

- 新建 `3B36`，覆盖图鉴序号 `8/9/16/66/67` 的 5 个直接
  `EnemyScuttleSwiper` 敌人。
- 静态反编译确认原版蓄力阶段受 `CanBeInterrupted` 控制；普通玩家攻击会
  停止全部协程并进入受击恢复。
- 新机制在 `SignPostAttack` 内只对玩家普通攻击临时关闭打断，伤害和受击表现
  继续由原 `OnHit` 与 `Health` 流程结算；Finalizer 恢复打断标志。
- 新 Transpiler 在原版 `AttackRoutine` 迭代器的 `AttackTowardsPlayer` 分支前
  插入方向刷新，使两类突进都采用出手帧的玩家位置。
- 按 5 个精确 Prefab 名过滤，兼容测试房名称前缀、数量后缀和 `(Clone)`；
  排除同基类小 Boss 与 `EnemyScuttleScout`、`EnemyScuttleCharger`。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `76B209B587CB5059B2A0F64BA903794763F0B0C1B6E369DA1E62A2422D58BEF4`。
- 未启动游戏；等待策划验证蓄力承伤、重击打断、出手追踪与其他目标隔离。

## 2026-11-05 01:18 验收关闭 3B36

- 策划反馈“验收完毕”。
- `3B36` 按策划实机验收通过并关闭。
- 未提供逐项日志、场景或输入设备明细，不扩写未明确报告的验证项。

## 2026-11-05 14:17 准备 3B37

- 压缩 `HANDOFF.md` 为当前状态、验收摘要、构建基线、风险和下一步。
- 建立 `TASKS/3B37.md` 占位任务，等待策划补充目标与验收标准。
- 当前没有实现中的任务，最新安装版继续作为下一任务回归基线。

## 2026-11-05 18:10 接入 Agent 工程技能工作流

- 将已安装的 `mattpocock-skills` 工作方法适配到 3BMod 现有任务和上下文体系。
- 保留本地 `TASKS/` 作为权威任务追踪，不迁移到 GitHub Issues；技能中的纵向
  切片映射为独立任务及其阻塞依赖。
- 新增 `GLOSSARY.md`、`docs/agents/engineering-workflow.md`、
  `docs/agents/issue-tracker.md`、`docs/agents/triage-labels.md`、
  `docs/agents/domain.md` 和 `docs/adr/README.md`。
- 在游戏根目录与仓库内 `AGENTS.md` 同时加入技能入口；项目测试责任、禁止自行
  启动游戏、双输入基线、血战门控和存档隔离继续覆盖技能通用默认值。
- 更新任务模板，加入阻塞依赖与非目标字段；长期决定与当前交接已同步。
- 静态验证确认所有配置文件存在、两处 Agent 指针一致，`git diff --check` 通过。
- 本次仅修改工作流文档，没有修改插件源码、构建产物或游戏文件，因此未构建、
  未启动游戏，也没有新增实机验证结论。

## 2026-11-05 18:40 实现 3B37 剑格挡特殊暴击伤害

- 策划定义剑重击基准伤害为 `x`，当前格挡近战后的特殊暴击为 `3x·2`，
  要求特殊暴击总伤害改为 `2x`，美术与音效保持不变。
- 静态反编译确认原生 `Swipe.OnTriggerEnter2D` 在暴击时先乘 `3` 并承伤一次，
  随后再以相同数值承伤一次。
- 仅在现有格挡资格消费后的剑重击 Swipe 上，将预暴击 `Damage` 从 `x`
  缩放为 `x/3`；原生两次乘 `3` 后得到 `x+x=2x`，并继续强制
  `CritChance=1f`。
- 未改格挡判定、星星、音效、双承伤结构、其他剑攻击或其他武器。
- 规范与规格双轴审查未发现阻塞性偏差；采纳方法命名建议后重新构建。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `DB087A657876191A9C6DF12803BEFE783C93E6A2BFB91732CB3E66E628B4958F`。
- 未启动游戏；等待策划验证 `x` 与特殊暴击实伤、视觉音效和其他分支隔离。

## 2026-11-05 18:52 验收关闭 3B37.0

- 策划反馈“验收完毕，3B37.0可以关闭了”。
- `3B37.0` 按策划实机验收通过并关闭；任务文档重命名为 `TASKS/3B37.0.md`。
- 本次验收确认剑格挡后的特殊暴击采用 `2x` 总伤害，星星与音效表现保持
  原实现。
- 未提供逐项日志、场景或设备明细；不扩写合作模式、正式地牢或手柄设备的
  独立验证结论。

## 2026-11-05 18:59 建立 3B37.1 流血流回归

- 策划确认完全保留匕首流血的染色、`BloodDrip`、十层、`2.5s` 持续时间和
  `0.25s` 聚合结算，要求流血伤害对普通小怪和 Boss 均不造成击退。
- 静态核对确认当前流血只调用一次 `Health.DealDamage`，攻击类型为
  `NoReaction`，带 `DoesntChargeRelics`，并且没有调用
  `UnitObject.DoKnockBack` 或生成随机方向。
- 本轮无需修改插件源码；未构建、未启动游戏。
- 保留风险：不同敌人的 `OnHit` 订阅者会收到 `NoReaction` 伤害通知，需策划
  在普通小怪与 Boss 上通过实际位置变化确认不会额外击退。

## 2026-11-05 19:07 诊断 3B37.1 流血击退

- 策划生成 10 只序号 3 的 `Enemy Forest Archer`，实机确认流血伤害产生击退。
- 原始日志保存为
  `.test-captures/3b37.1-2026-11-05-19-04-player.log`，SHA-256
  `32F1CCF0E5EBF09675B2AB5B49636132DF181B8B20ABBDBF145291C369EB6A3F`。
- 日志按 `0.25s` 连续记录多次 `3BMod dagger bleed tick`；没有对应
  `[3B32.5] Archer hit result`，因为该补丁把 `NoReaction` 排除在普通攻击
  统计之外。
- 静态反编译确认 `EnemyArcher.OnHit` 不检查 `NoReaction`，对当前
  `NoReaction` 流血攻击仍会执行 `DoKnockBack`；这是本次击退的直接原因。
- 视觉上的不同方向来自各 Archer 与玩家相对位置不同；`HurtRoutine` 结束后
  还有概率执行随机 `Teleport()`，也需在修复中隔离。
- 本轮只做日志和代码诊断，没有修改插件源码、未构建、未启动游戏。

## 2026-11-05 19:37 修复 3B37.1 流血击退

- 流血承伤改为由 `DaggerBleedMechanic.DealTickDamage` 执行，并在单次
  `Health.DealDamage` 前后建立目标级临时抑制作用域。
- 作用域使用 `ConditionalWeakTable`、嵌套深度和 `try/finally` 清理；
  两个 `UnitObject.DoKnockBack` 重载在作用域内均被拦截。
- 对 `EnemyArcher.OnHitEarly` 与 `OnHit` 增加仅在流血作用域和
  `NoReaction` 下生效的前缀，阻止弓手受击链和随机 `Teleport()`。
- 视觉、十层、`2.5s`、`0.25s` 聚合伤害、直接伤害、其他武器及非血战行为
  均未改变。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `5C1DAC096CC4BC481FB683C08155FF67CBC802241DF0E2FF252001CADDF582A1`。
- 双轴审查已执行；规范文档滞后项已更新，规格边界已收窄为“无物理位置
  击退”，不扩大为统一移除所有敌人的非位移受击表现。
- 未启动游戏；等待策划复测 10 只序号 3、普通小怪与可用 Boss。

## 2026-11-05 19:44 验收关闭 3B37.1

- 策划确认 `3B37.1` 验收完成，并说明实机同时生成 10 只序号 3 与
  10 只序号 16 敌人。
- 修复后日志保存为
  `.test-captures/3b37.1-fixed-2026-11-05-19-42-player.log`，SHA-256
  `2B7BDDB28F5D5B19DF714A2515859B3610647386117555ADFEF3BE45FC3969AD`。
- 日志记录 `241` 条流血 tick 与 `69` 条流血受击反应抑制；序号 3 没有
  Archer hit-result、`Teleport()` 或相关异常，修复后的受击链确实被跳过。
- 序号 16 覆盖 10 个唯一实例、`140` 条 tick；单实例到期时间按 `0.25s`
  递减，没有重复结算或击退相关异常。
- 122 条空引用均为既有 `SkeletonAnimationLODGlobalManager` 和
  `Explosion.SpawnExplosion` 问题；没有 DaggerBleed 或 Harmony 异常栈。
- `3B37.1` 按策划实机验收通过并关闭。

## 2026-11-05 19:49 实现 3B37.2 去除流血屏幕抖动

- 策划报告多目标流血时每 `0.25s` 的结算导致屏幕抖动过频，要求完全去除。
- 静态核对确认原生 `Health.DealDamage` 会在每次命中时按
  `ScreenshakeOnHit` 调用 `CameraManager.shakeCamera`，死亡时另按
  `ScreenshakeOnDie` 触发死亡抖动。
- 在 3B37.1 的单次流血承伤作用域内保存并关闭两个目标标志，调用结束后在
  `finally` 中恢复；未修改全局相机参数或其他攻击流程。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `F1F3D038346EAE62B90EE8FB5A9FE36AE8E147897CFCEB8909A8FF216296D273`。
- 未启动游戏；等待策划验证单目标、多目标、流血击杀与其他攻击的抖动隔离。

## 2026-11-05 19:56 验收关闭 3B37.2

- 策划确认 `3B37.2` 验收完成。
- 流血结算引起的命中与死亡屏幕抖动已移除，其他来源的正常抖动按要求保留。
- 本任务按策划实机验收通过并关闭；未提供逐项日志或设备明细。
- 当前没有进行中的任务，交接页已压缩并为下一任务准备。

## 2026-11-05 20:31 实现 3B37.3 去除流血结算卡顿

- 策划报告流血每次结算仍有受击式全局卡顿，要求单独移除。
- 静态核对确认 `GameManager.HitStop` 会把 `Time.timeScale` 设为 `0`，等待
  实时时间后恢复；`UnitObject.OnHit` 不排除 `NoReaction` 并调用
  `HitStop(0.05 × timeStopMultiplier)`，击杀时 `OnDie` 另调用
  `HitStop(0.1 × timeStopMultiplier)`。
- 在流血单次承伤作用域内增加嵌套计数，并对 `GameManager.HitStop` 增加前缀；
  计数大于零时跳过停顿，`finally` 中保证计数恢复。
- 未修改全局时间缩放、普通攻击、重击、其他武器或其他来源的打击停顿。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `419D5BF7A569DFB5133101292371559376BEACE5E0D8F3D62B74F20D8327DE8E`。
- 未启动游戏；等待策划验证单目标、多目标、流血击杀和普通攻击打击感。

## 2026-11-05 20:47 验收关闭 3B37 系列

- 策划确认 `3B37.3` 验收完成。
- 流血结算不再触发 `GameManager.HitStop`，普通攻击和其他来源的打击停顿保留。
- `3B37.0`、`3B37.1`、`3B37.2`、`3B37.3` 均已由策划实机验收关闭。
- `3B37` 系列全部收尾；当前没有进行中的任务。
- 交接页已压缩，后续从新任务文档重新进入工作流。

## 2026-11-05 21:04 EnemySimpleGuardian 静态分析

- 新建 `3B38.0`，只读分析 `EnemySimpleGuardian` 的全部攻击路径和强化方向。
- 当前 `Assembly-CSharp.dll` 哈希仍为
  `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA`。
- 反编译确认近战、环形弹、回旋镖、图案弹幕、宠物召唤和子类
  `EnemySimpleGuardianExecutioner` 的覆写流程。
- 结合 3B30 图鉴与 Prefab 数据，确认 4 个普通变体的生命、攻击开关、
  攻击距离、预警、连击和投射物参数。
- 发现全局静态攻击计时器跨房间复用、环形弹与回旋镖共享冷却、回旋镖首枚
  弹体重复 `EndOfLife`，以及弹幕重算只读取 `PlayerFarming.Instance` 等风险。
- 推荐先实现房间级攻击预算与清理修正，再分别强化 Executioner 近战、
  Simple Guardian 环形控场、Enforcer 回旋逼位和 Pet Guardian 宠物组合。
- 本轮未修改玩法代码、未构建、未启动游戏；等待策划选择首批方向。

## 2026-11-05 21:38 实现 3B38.1 序号 18/19/20 强化

- 策划指定只强化序号 18/19/20，并要求保留近距二连斩、远距投射物。
- 按指定比例实现：移动速度 `1.20x`、近战预警 `0.75x`、近战收招 `0.67x`、
  远程施法前摇 `0.50x`。
- 新增按 Prefab 名称识别的目标机制；测试房序号前缀和 `(Clone)` 后缀会被
  规范化。Pet Guardian、训练假人和 Boss 不进入强化。
- 环形弹和回旋镖通过三个独立 iterator `MoveNext` 转译入口缩短累计时间
  阈值；动态倍率同时检查目标实例和血战状态，非血战保持原生前摇。
- 没有修改远程冷却、弹数、投射物速度、伤害或二连击段数。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `F34BE036B141D39D9F9CAFA0FF76C05887370CFD21A2F3F57EFBB2D8E8E06F6A`。
- Mono.Cecil 确认三个目标 iterator 均有 `<>4__this`，且三个前摇阈值各唯一
  匹配；后续收招等待常量不会被替换。
- 安装 DLL 与构建产物哈希一致；未启动游戏，等待策划实机验证。

## 2026-11-05 21:49 修复测试房入口与远程前摇 IL

- 策划报告测试房消失并授权启动游戏排查。
- 首次实机复现确认主菜单没有“测试房间”。日志显示
  `<ProjectileRingsRoutine>d__96.MoveNext` 在 Harmony 安装时出现
  `InvalidProgramException`，导致 `PatchAll` 整体回滚，测试房控制器未能
  完成初始化。
- 根因是远程前摇转译器替换阈值常量时减少了 `blt` 比较所需的左操作数。
  修复为保留原常量，并在其后插入
  `AdjustRangedWindup(nativeWindup, guardian)`，恢复
  `elapsed < adjustedThreshold` 的栈结构。
- 重新执行 Release 构建，插件与 patcher 均 `0 warnings / 0 errors`；插件
  SHA-256 为
  `E1FF2B84FD30390167D68C426F7753773196BA5EDCAE49858C8BBFDD8E42E8D0`。
- 修复后启动日志确认三个 iterator `MoveNext` 全部挂载，无
  `InvalidProgramException`；主菜单恢复“测试房间”。
- 已用鼠标实际进入测试房，武器试验菜单和控制台正常显示。截图保存为
  `.test-captures/3b38.2-main-menu-recovered.png` 与
  `.test-captures/3b38.2-test-room-entered-verified.png`。
- 增加运行时主菜单按钮补建与警告去重，作为启动 patcher 之外的恢复路径。
- 18/19/20 的实际战斗表现尚未测试，等待策划验收。

## 2026-11-05 22:08 修复远程施法动画未同步缩短

- 策划反馈 `3B38.1` 只缩短了远程攻击逻辑前摇，施法动画仍保持原时长。
- 根因是上一版只折半 iterator 的累计时间阈值，没有改变 Spine 动画播放速度。
- 移除三个远程 iterator 的 IL 转译，改为在 `ProjectileRings` 和
  `ProjectileBoomerangs` 原方法结束后启动前摇脉冲。
- 前摇脉冲临时把目标守卫的 `Spine.timeScale` 设为原值的 `2x`；环形弹
  `0.5s`、回旋镖约 `0.883333s` 后恢复原速度。原协程也使用
  `Spine.timeScale`，因此动画与发射时刻同步缩短。
- 脉冲组件在血战关闭、敌人禁用或目标失效时立即恢复原 `timeScale`。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `C703F4C77FC100DA36ABC054C619E3DB946B38A727B873B56AA076FB2813DC2B`。
- 安装 DLL 与构建产物哈希一致；本版尚未启动，等待策划检查动画同步。

## 2026-11-05 22:21 验收 3B38.1 并实现 3B38.3 近战判定框

- 策划确认 `3B38.1` 验收完毕；动画与前摇计时同步的 `Spine.timeScale=2x`
  方案随之关闭。
- “测试房入口自恢复”记录最终归入 `3B38.2`，随 `3B38.1` 验收关闭。
- 新 `3B38.3` 只处理序号 18/19/20 的近战伤害判定框：第一段圆形半径
  调整为 `1.75`，第二段调整为 `2.50`；近战触发距离保持原生 `< 3`。
- 三个 Prefab 的原生伤害触发器都是半径 `1.25` 的圆；本版按策划要求直接
  指定第一段半径 `1.75`、第二段半径 `2.00`，不使用面积倍率换算。
- 在原生 `ColliderEvents.SetActive(true)` 后识别 `attack2/attack3` 并调整
  `CircleCollider2D.radius`；动画名异常时使用两次激活配对和 `1s` 超时回退。
- 伤害值、伤害窗口、二连击段数、远程攻击和其他敌人均未改变。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `42EB42FEA66BE376A4D9EB87C6ED1FABC16EE922B91F0EB538F7780D3BCB775E`。
- 未启动游戏，等待策划实测两段命中边界与恢复正常。

## 2026-11-05 22:48 评估近战两段拆分后的 Spine 待机切换

- 策划确认 `3B38.3` 验收关闭。
- 新建 `3B38.4`，只读分析第一段 `attack2` 到 `idle` 的切换可行性。
- 三个目标共用 `DoorGuardians_2_SkeletonData`；解析 Spine 3.8.99 数据得到
  `attack2=1.333333s`、`attack3=1.266667s`、循环 `idle=1.166667s`，
  默认混合 `0.2s`。
- 原生代码在每段攻击开始时调用 `AddAnimation(idle,true,0)`。若不启动第二段，
  `attack2` 自然结束后可正常混合到 idle；离线状态机模拟在约 `1.4s` 进入
  idle 混合，约 `1.6s` 完成。
- 当前二连击在约 `0.71s` 调用 `SetAnimation(attack3)`，只播放了 attack2 的
  约 53%，并清除队列中的 idle，所以当前实际看不到第一段到 idle 的过渡。
- 从 idle 调用 `SetAnimation(attack3)` 同样使用默认 `0.2s` 混合，可正常
  进入第二段。
- 未修改代码、未构建、未启动游戏；拆分时是否需要保留可见 idle 间隔由策划
  决定。

## 2026-11-05 22:57 实现 3B38.5 第一段后强制远程

- 策划接受 `3B38.4` 的动画可行性结论，并要求序号 18/20 在第一段近战后
  根据玩家距离决定继续第二段或改为强制环形弹。
- 通过 `FightPlayer` 后置包装暂停原生协程，让第一次 `attack2` 完整播放；
  不再在约 `0.71s` 时提前切换到 `attack3`。
- `attack2` 结束后重新检查目标玩家距离：`<3.5` 时继续第二段，`>=3.5` 时取消
  第二段并调用原生 `ProjectileRings()`。
- 强制环形弹不受冷却限制；触发前同步刷新
  `LastSimpleGuardianRingProjectiles` 和
  `DataManager.LastSimpleGuardianRingProjectiles`。
- 序号 19 明确排除；伤害、投射物数量、环形弹动画和 3B38.3 判定框不变。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `DDDCC73044327B3F7E74DB47E75BBFAFC2E10C215349453DB8D470BAEA81B3E5`。
- 安装 DLL 与构建产物哈希一致；未启动游戏，等待策划验证距离分支和冷却。

## 2026-11-05 23:13 实现 3B38.6 远程冷却减半

- 策划确认 `3B38.5` 验收关闭，并要求序号 18/20 的远程攻击冷却减半。
- 在目标守卫实例状态中保存原生 `GlobalRingAttackDelay`，仅序号 18/20
  应用 `0.5` 倍率；当前配置由 `10s` 变为 `5s`。
- 序号 19 的回旋镖冷却、Pet Guardian、训练假人和 Boss 保持不变。
- 离开血战、敌人禁用和插件关闭时恢复原生冷却值。
- 3B38.5 的强制环形弹仍刷新同一原生冷却时间戳，因此随后普通环形弹也按
  减半后的 `5s` 周期计时。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `2782569FD167DD26907FBD71F4A3A2775A51DB484E88EA2189DB85E2B6AB4196`。
- 安装 DLL 与构建产物哈希一致；未启动游戏，等待策划实机验收。

## 2026-11-05 23:22 实现 3B38.7 近战预警随机化

- 策划要求序号 18/19/20 每次近战预警在 `0.25-0.75s` 随机，并让本次动画
  长度与随机前摇匹配。
- 新增实例级随机器，只在从非 `SignPostAttack` 进入该状态时随机一次；
  `attack2` 与 `attack3` 分别重新抽取，不逐帧重抽。
- 使用当前 Spine 轨道 `TimeScale=剩余动画时长/剩余随机前摇`，使当前攻击
  动画在逻辑前摇结束、原生伤害碰撞开启时恰好播放完毕，并消除脚本更新顺序
  可能造成的一帧进度差。
- 未修改全局 `Spine.timeScale`，移动、远程攻击和其他轨道不受影响；离开预警、
  禁用、回收或关闭血战时恢复轨道速度和原始 `AttackSignpost`。
- 对照程序集 IL 确认原生顺序为本轮切换状态和攻击动画、下一轮累计计时，
  随机器不会误读上一段或 `idle` 动画。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `6392309FBE668CDD95CF854ED685D15358C602819B16A4E7D2D21F0AC0F0BA9C`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与构建产物哈希一致；未启动游戏，等待策划实机验收。

## 2026-11-05 23:25 验收 3B38.6 并收口检查点

- 策划确认 `3B38.6` 验收完毕；序号 18/20 环形弹冷却减半正式关闭。
- 更新 `3B38.6`、`3B38.7` 任务记录、验证页、长期决策与当前交接页。
- 当前 `3B38.7` 保持“等待实机验收”，不得记为通过。
- 补充审查后把轨道速度改为按剩余动画时长与剩余前摇计算，并为每次成功随机
  输出诊断日志；需重新构建最终的 `3B38.7` 产物。

## 2026-11-05 23:26 最终构建 3B38.7

- 首次在受限环境执行 Release 构建时，MSBuild 因无法读取 Windows SDK 目录
  而退出；在正常权限下重跑后完成，不属于源码编译错误。
- 插件与 patcher 均 `0 warnings / 0 errors`。
- 重新构建的插件哈希仍为
  `6392309FBE668CDD95CF854ED685D15358C602819B16A4E7D2D21F0AC0F0BA9C`，
  patcher 哈希仍为
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 `obj/Release` 构建产物哈希逐一一致；产物可重复。

## 2026-11-05 23:28 收紧 3B38.7 动画同步并重新构建

- 审查发现若脚本更新顺序让攻击轨道先于随机器推进一帧，按总动画时长和总前摇
  计算可能留下约一帧的动画尾差。
- 改为以 `剩余动画时长 / 剩余前摇` 写入当前 `TrackEntry.TimeScale`，即使轨道
  已先推进一帧也会重新对齐到同一伤害触发时刻。
- 每次成功随机都会输出 `elapsed`、目标前摇、动画时长、当前轨道时间和速度，
  便于策划统计多轮随机值。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `73ADCA12EB09B1A905193E8716B6A6B467F756EF66E93FA8E79A996AF9F0F186`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 `obj/Release` 构建产物哈希一致；未启动游戏，等待策划实机验收。

## 2026-11-05 23:35 实机否决并回退 3B38.7

- 策划实机体验后认为随机近战预警效果很差，要求回退 `3B38.7`。
- 移除随机前摇组件、`0.25-0.75s` 范围、当前 `TrackEntry` 动画缩放、诊断日志
  以及 Apply/Restore 中的生命周期调用。
- 序号 18/19/20 恢复 `3B38.1` 已验收的固定近战预警：原生 `0.5s` 的 `0.75x`，
  即 `0.375s`。
- `3B38.3` 判定框、`3B38.5` 距离分支和 `3B38.6` 远程冷却保持不变。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `06F1C4B2832E14E2693021ED26E2B676251FE94813C3C60C604D92DF75F6BF12`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 `obj/Release` 构建产物哈希一致；成品程序集不再包含
  `EnemySimpleGuardianMeleeWindupRandomizer`。
- 未启动游戏；回退版本等待策划重启确认固定预警恢复。

## 2026-11-05 23:44 修复 3B38.8 测试房随机寻路目标

- 策划报告测试房生成 18、19 后再生成 20，敌人会异常前往左下角，并要求作为
  `3B38.8` 一并修复测试房寻路风险。
- 修复前日志保存为
  `.test-captures/3b38.8-path-before-2026-11-05-23-44-player.log`；共 `102`
  条 `No need pathfinding`，其中 `12` 条目标在测试房范围外，最低为
  `(-18.11, -9.75, 0.00)`。
- 根因是多个 `EnemySimpleGuardian` 共享目标时，非最近守卫调用
  `BiomeGenerator.GetRandomPositionInIsland()`；该方法从世界原点计算岛屿范围，
  不识别约 `(1000, 1000)` 的测试房。`3B33.4` 只绕开 A*，因此直线前往了错误
  的左下角目标。
- 测试房控制器现在保存当前可行走边界并提供只读查询，进入、退出和恢复主菜单
  时更新或清理。
- 测试房内随机岛屿目标改为带 `2` 格安全内缩的房间内随机坐标。
- 测试房内 `PointWithinIsland` 改为按房间边界校验；房外点返回最近边界点。
- 原有直接寻路保留；三个回退全部只在测试房启用，正式地牢 A* 不变。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `13565848D1E36256756116BEC758787BA483849D4DFAD664F9D88B18AB2E969D`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 `obj/Release` 构建产物哈希一致；未启动游戏，等待策划实机验证
  18/19/20 的群体游走与修复后坐标日志。

## 2026-11-05 23:48 分析 3B38.8 修复后日志

- 策划完成实机测试；日志保存为
  `.test-captures/3b38.8-after-2026-11-05-23-48-player.log`，SHA-256：
  `D0C17298B26F2332E6EF43573CE760BAA398CE370194E30217D6860C5CDED151`。
- 18、19、20 依次生成，三者均各有一条直接寻路启用日志。
- `[3B38.8]` 随机目标回退触发，示例目标 `(1008.61, 976.30)` 位于房间内
  `min=(989.72, 961.81)`、`max=(1009.98, 1005.55)`。
- 修复后 `105` 条 `No need pathfinding` 全部位于实际房间边界内；实际范围
  `x=988.07-1009.81`、`y=972.70-1004.44`，房外计数为 `0`。修复前同口径为
  `12` 条越界。
- `PointWithinIsland` 回退没有在本次测试中触发，只保留编译证据。
- `90` 个空引用异常块全部来自既有 `SkeletonAnimationLODGlobalManager`，没有
  Harmony、补丁安装或 3B38.8 相关异常。
- `[3B38.7]` 日志为 `0`；18/19/20 均使用固定 `0.375s` 预警，退出时正常
  恢复。日志层面通过，等待策划最终验收。

## 2026-11-05 23:52 关闭 3B38 系列并准备新对话交接

- 策划确认 `3B38.8` 结果可接受，并要求关闭 3B38 全部任务。
- `3B38.0` 改为静态分析完成关闭；`3B38.8` 改为策划确认通过关闭。
- `3B38.1`、`3B38.2`、`3B38.3`、`3B38.4`、`3B38.5`、`3B38.6`
  保持既有验收/静态关闭结论；`3B38.7` 保持实机否决并回退关闭。
- 当前无进行中任务。最新构建仍为 23:43 Release，插件 SHA-256：
  `13565848D1E36256756116BEC758787BA483849D4DFAD664F9D88B18AB2E969D`。
- `HANDOFF.md` 压缩为本轮结束状态、已验证能力、关键风险和下一任务入口；
  详细历史保留在 `TASKS/3B38.*.md`、`VERIFICATION.md` 与本日志。

## 2026-11-06 00:12 实现 3B39.0 屏障眼整组生成

- 策划反馈 3B30 图鉴序号 `1`、`2` 的屏障眼会在游戏中组合出现，并用连接
  激光伤害玩家，要求确认测试房的正确生成方式。
- 核对序号资源：`1` 是 `Enemy Barrier Eye`，`2` 是
  `Enemy Barrier Eye Small`。两个单独 Prefab 的 `BarrierEnemy.barrierPartner`
  都为空，单独实例化不会进入创建激光的分支。
- 在 Addressables 中定位原生整组
  `Group_EnemyScampBarrierTrio.prefab`，Key 为
  `f37b0ceb131ea4654ace86d74016df08`。组内是 1 大、2 小共三只屏障眼，
  `barrierPartner` 已形成闭合连接；组内另有 3 个已互连的森林 Scamp。
- 保留原 `spawn <图鉴序号> [数量]`，新增 `spawn barrier [数量]` 直接加载
  原生整组，避免手工拼装和错误配对。
- `TestRoomController` 的生成资源缓存和退出释放改为按 Addressable Key 管理；
  单怪与整组共用原有位置、父级和清理流程。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `8BD6462538C26210189EBA0FA00470A0613D7DB7A4FC80B8A99F9C3B8BA74087`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品程序集已确认组资源键、`barrier` 命令和 `[3B39.0]` 请求日志存在。
- 安装插件、patcher 分别与各自 `obj/Release` 构建产物哈希一致；项目规范
  与任务规格静态双轴审查无阻塞问题。
- 未启动游戏；激光显示、伤害、两次整组生成和退出清理等待策划实机反馈。
- 2026-11-06 策划实机反馈测试房地砖遮挡特效；相关表现路径已进入场景，
  但激光视觉验收无法完成。遮挡静态根因与修复另立 `3B39.1`。

## 2026-11-06 00:22 修复 3B39.1 测试房地板遮挡特效

- 策划反馈测试房地砖挡住特效，要求换成能看见特效的地砖。
- 静态核对发现当前程序化地砖在 `Default` 层、`sortingOrder=1`、
  `z=0.15`；屏障眼激光的 `BarrierQuad` 在 `Default` 层、
  `sortingOrder=0`、局部 `z=-0.432`，因此地砖稳定覆盖激光。
- 仅替换地砖贴图不能解决深度和排序问题，因此把测试地砖移入游戏原生
  `Ground` 排序层，排序值 `1`，高度改回 `z=0`。
- `Ground` 全局层序位于默认单位层、阴影、Lighting、VFX 和前景之前，
  地砖保留在地表，同时激光、攻击预警、命中和粒子特效可以显示在其上方。
- 未修改地砖碰撞、可行走边界、寻路回退、房间预制体或正式地牢。
- 增加一次性 `[3B39.1]` 地砖排序日志，便于实机核对。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `0A055C036EA801981DF362419EF487D3D967A9FB91378796AB1B8A3F2F8D0DF2`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 未启动游戏；地面覆盖、特效可见性、碰撞和退出清理等待策划实机反馈。

## 2026-11-06 00:54 实现 3B39.2 DVD 屏障眼原型

- 策划确认测试房 DVD 原型规则：独立方向、仅 1 大 2 小屏障眼、关闭其他
  攻击、命中后整组灰化 2 秒且移动继续。
- 原生屏障眼实际使用 `EnemyBat`；保留组件和 `Health` 生命周期，停止 AI
  协程、路径、攻击距离、攻击碰撞和身体伤害，再用 `UnitObject.vx/vy`
  写入独立反弹速度。
- 新增 `spawn dvd [数量]`，复制原生组后移除 Scamp，并为每组添加独立
  `DvdBarrierEyeGroup`。移动速度 `4`，生成时从四个对角方向中取三个不同
  扇区。
- 激光命中后整组材质复制并灰化，`DealDamageOnCollision` 禁用 2 秒；恢复时
  还原材质、重新启用伤害并清除原生 `DamageDealt`，确保仍接触的玩家立即再次
  受伤。
- 首版伤害检测实际命中排队事件时会过早灰化并吞掉首次命中；核对
  `Health.DealDamage` 后改为只在 `dealDamageImmediately=true`、返回成功且
  玩家生命池实际下降时触发灰化。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `F6FDE4E8ADCE0BC31228BEECB18A19152984473FEAF04889076AE10F54869D1F`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与各自 `obj/Release` 构建产物哈希一致；未启动游戏，等待策划
  实机验证移动、灰化、恢复、二次命中、多组、单只死亡和清理。

## 2026-11-06 01:03 诊断并修复 3B39.2 首次实机失败

- 策划实机反馈 BUG1：激光命中后三条激光均没有变灰；BUG2：屏障眼会飞出
  玩家无法攻击的地图外。
- 保存首次失败日志
  `.test-captures/3b39.2-bug-2026-11-06-00-58-player.log`，SHA-256：
  `C22716107507A23D5F3D2C0FD5687860E96758CAC05EC3B2514C0CD97C61F07D`。
- 日志中 `[3B39.2]` 为 0，出现 3 次 `Barrier partner added`；98 个空引用
  全部为既有 `SkeletonAnimationLODGlobalManager.Update()`，没有其他托管
  异常栈。现有业务日志走 `Plugin.Log`，Unity `Player.log` 未捕获，因此
  修复版另加 `Debug.Log` 前缀 `[DEBUG-3b392]`。
- 灰化不再依赖未知 Shader 颜色属性：灰化时隐藏原激光 Renderer，改为绘制
  与眼睛当前连接端点同步的灰色 LineRenderer；恢复时隐藏灰线并还原原渲染。
- 运动不再依赖原生 `EnemyBat` 移动步进：持续设置 `UnitObject.DisableForces`，
  由测试房控制器按速度和固定步长直接推进 Rigidbody/Transform，再每步夹取到
  当前房间可行走边界。
- 修复版 Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `B8995020F878243A5BC593BB2AFA8B4AE4429F0FACC9FDF85266A826E22AE012`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 未启动游戏；等待策划复测灰线、边界、恢复和清理，并提供新日志。

## 2026-11-06 01:19 第二次日志定位并修复 3B39.2

- 第二次实机仍无改进；保存日志
  `.test-captures/3b39.2-bug2-2026-11-06-01-04-player.log`，SHA-256：
  `581C8783C316481829126974009539F38F2627A52961E87856B880CEAADA36EB`。
- 日志确认 DVD 组已初始化：`eyes=3`、速度 `4`、灰化 `2s`，矩形边界为
  `x=988.47-1011.23`、`y=960.56-1006.80`。
- BUG1 根因：9 次即时激光伤害均为 `success=True`，但生命池始终 `6->6`；
  灰化触发条件错误地要求生命池下降。现改为即时 `Health.DealDamage` 成功
  即触发灰化，闪避/无敌/前置拦截的 `false` 仍不会触发。
- BUG2 根因：矩形包围盒包含不规则测试房墙体之外的区域。现每步对房间
  `Default`、`Obstacles`、`Island` 的非触发 Collider2D 做圆形投射，按命中
  法线反射；矩形夹取仅作最后兜底。
- 增加墙体反弹诊断日志，记录眼睛、墙体、Layer、法线和反弹点。
- 第二次修复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `343791AD4E123F4DCE9F5A47703AD68629A801BF227F1B74645C2130BE52F612`。
- 未启动游戏；等待策划复测并提交新日志。

## 2026-11-06 01:27 优化 3B39.2 激光端点与灰度表现

- 第三次实机日志
  `.test-captures/3b39.2-visual-2026-11-06-01-25-player.log`，SHA-256：
  `B384EF481E01683C98FD708520ECB979176DEAC8EB7DEA234B865B7CEAF1E64D`。
- 日志确认 28 次真实墙体反弹、23 次灰化、23 次恢复；25 个空引用仍全部来自
  既有 `SkeletonAnimationLODGlobalManager.Update()`，无 DVD 异常。
- 策划确认灰化和墙体逻辑生效，但灰色为单条粗线，且原激光端点随距离偏离
  眼球。原激光继续受 Prefab 枢轴和缩放影响，因此不再保留其 Renderer 表现。
- DVD 组激光改为永久隐藏原生 Renderer，使用两条 LineRenderer：
  半透明红橙外辉光和暖白细核心；灰化时切换为深灰外辉光和浅灰核心。
- 九段折线加入轻微 Perlin 扰动，但首尾点直接使用眼睛与伙伴 Transform，
  从结构上消除端点偏移。
- 视觉修复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `15CCD52F3ACE0E33F451F7F87DF7016DDA980D035F31BA78F599F29F75B9573C`。
- 未启动游戏；等待策划复测美术表现和端点。

## 2026-11-06 01:31 修复 3B39.2 伤害范围偏移

- 第四次实机日志
  `.test-captures/3b39.2-damage-range-2026-11-06-01-32-player.log`，SHA-256：
  `C5A3F5BC0AE0573473E1CD37196231C4F1956E1017ABCE0DA8D06204F7F006D9`。
- 日志确认视觉修复版的墙体反弹、灰化和恢复正常；90 个空引用仍全部来自既有
  `SkeletonAnimationLODGlobalManager.Update()`，无 DVD 异常。
- 策划确认视觉端点已修复，但原生伤害碰撞仍偏移。按策划要求不修改当前
  红/灰双层激光美术，只替换不可见伤害几何。
- 每个 DVD 激光边新增 `Only Collider With Player` 层的不可见
  `BoxCollider2D`，位置/旋转/长度直接由两端眼球中心计算，宽度与 `0.075`
  细核心一致；原生 `DealDamageOnCollision` 继续负责伤害反馈。
- 原生偏移伤害体永久禁用；灰化状态同时禁用新判定体，恢复时重置
  `DamageDealt` 后重新启用。
- 判定修复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `A30577C805D9C65EAB7A11BAB86939891C2DA4988F9466124A15C2542B93747F`。
- 未启动游戏；等待策划验证伤害范围。

## 2026-11-06 01:38 修复 3B39.2 受击特效位置

- 策划确认伤害判定范围与红色双层激光已经对齐，当前激光美术通过，
  不再修改红色或灰色激光表现。
- 实机发现玩家受击特效显示在不可见伤害线中点，原因是原生
  `DealDamageOnCollision` 把判定体位置作为 `AttackLocation` 传给
  `Health.DealDamage`。
- 在 DVD 激光伤害补丁的 Prefix 中把 `AttackLocation` 改写为玩家自身位置；
  伤害值、判定体、灰化、击退和 HitStop 均不变。
- 受击特效坐标修复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `3979FDAEEBA7438C4E4F6ABFA13BD6F5F00CC9B1515A65DD9203BE3556593A75`。
- 未启动游戏；等待策划复测特效位置。

## 2026-11-06 01:42 恢复 3B39.2 原版激光视觉

- 策划确认受击特效位置正确，要求把彩色激光暂时改回原版效果查看。
- 彩色状态重新启用原生 `BarrierLineLightning` Renderer；灰色 2 秒状态继续
  使用当前双层灰色 LineRenderer。
- 为保留已修复的端点，读取原生 `BarrierQuad` 网格局部边界，按当前两端眼球
  距离动态校正激光可视父对象的长度和中心；不改原生材质、粒子、伤害判定或
  受击特效坐标。
- 原版视觉恢复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `4658FEC0A71952D9B85DC1C9420C988C539ABCB3C972D65008A310C253FF1D2C`。
- 未启动游戏；等待策划确认原版外观和端点。

## 2026-11-06 01:46 回退原版网格并叠加原版粒子

- 策划实机否决原版彩色网格方案，要求恢复自定义双层激光，并在其上加入
  原版激光粒子。
- 彩色状态恢复红橙外辉光 + 暖白细核心；原版 `MeshRenderer` 保持关闭，
  仅启用原版 `ParticleSystemRenderer`。
- 原版粒子所在根节点继续按 `BarrierQuad` 网格范围校准长度和中心，保持
  两端对准眼球；灰色状态关闭粒子并显示双层灰线。
- 原版粒子叠加版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `7FFD37E5D1B9B472EB7F044B9A7FC65B1460FB1D63998F3E4E9D8D3DEBCF579C`。
- 未启动游戏；等待策划确认组合表现。

## 2026-11-06 01:51 改为自定义高亮粒子激光

- 策划反馈原版粒子不明显，且出现在激光反向延长线上。
- 完全关闭原版 Renderer 和原版 ParticleSystem，不再依赖其枢轴。
- 每条激光建立独立自定义粒子系统，沿两只眼球中心的 Box 区域每秒生成
  `34` 个暖橙火花；盒体中心、旋转和长度每帧直接由当前端点计算。
- 红激光提高外辉光与核心对比度，扰动幅度提升到 `0.14`，自定义折线仍锁定
  眼球中心；灰化时关闭粒子，保留双层灰线。
- 自定义粒子激光版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `36E3BFF87A1913EA5B24975F9D905F8A3BFE4B1CB5A291AC517CA64FEA7E285D`。
- 未启动游戏；等待策划确认粒子密度、危险感和位置。

## 2026-11-06 01:54 调整 DVD 屏障眼移速

- 策划要求把大眼睛和小眼睛的统一移速从 `4` 调整为 `2.5` 单位/秒。
- 只修改 `MovementSpeed`，反弹、激光、伤害、灰化和粒子表现不变。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`；插件
  SHA-256：
  `B5E7257C2B512D1ACA54679D20CF546758255F9AC65E5CED32D936C960FDF71E`。
- 未启动游戏；等待策划确认移动手感。

## 2026-11-06 02:00 优化血红激光与粒子

- 策划反馈红激光本身和粒子仍过于潦草，要求使用血红配色。
- 激光升级为三层：`0.46` 暗红外晕、`0.16` 鲜红主束和 `0.045`
  浅红高亮核心，并加入宽度脉冲与更明显的折线变化。
- 粒子提高到 `56` 个/秒、上限 `180`，颜色改为深红到亮红，增加拖尾、
  生命周期色彩衰减和噪声扰动。
- 粒子 Box 继续按当前眼球连线中心、旋转和长度更新，不再依赖原版粒子位置。
- 血红激光优化版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `39F600FA43CB3CD5979C70AECEC815A91D22F4C2F2E719AD3A1D5B4EAE027648`。
- 未启动游戏；等待策划确认美术表现。

## 2026-11-06 02:04 修复血红粒子紫色贴图

- 实机日志
  `.test-captures/3b39.2-purple-2026-11-06-02-04-player.log`，SHA-256：
  `DDBE4E944A2C3088E5B25CE71711EB041B95AFF583F975174498D60CEE586F7B`。
- 日志没有 Shader 查找失败或材质加载异常；`Particles/Additive` 存在。
- 根因是开启粒子拖尾后只设置了主粒子材质，没有设置独立的
  `ParticleSystemRenderer.trailMaterial`，拖尾回退为紫色错误材质。
- 主粒子与拖尾现在共用同一个血红 `Particles/Additive` 材质，并输出
  Shader、主材质、拖尾材质诊断日志。
- 拖尾材质修复版 Release 构建通过，插件与 patcher 均
  `0 warnings / 0 errors`；插件 SHA-256：
  `F20E7FE27574A4293CAE4A66721CAECD2C4B74BC3741D3173B6381C15665D649`。
- 未启动游戏；等待策划复测紫色是否消失。

## 2026-11-06 01:39 记录日志噪声规则

- 策划明确要求以后查日志直接忽略
  `SkeletonAnimationLODGlobalManager.Update()` 空引用。
- 该异常不再重复报告，也不计入任务相关异常数量；规则已写入
  `DECISIONS.md` 和 `HANDOFF.md`。

## 2026-11-06 02:10 确认 3B39.2 紫色拖尾修复

- 策划确认粒子紫色异常贴图的修复方案通过。
- 最新实机日志记录的 SHA-256 为
  `D913897A93AC5C908DBBE175FB97EB955442433B25A8F2824A6D4DD90D4A7EEE`。
- 三条粒子系统均记录主材质和拖尾材质为非空的
  `3B39.2 Laser Spark`，运行时 Shader 为 `Sprites/Default`；日志无
  `Pink` 或 `magenta` 迹象。
- 同一轮记录移速 `2.5`、灰化 `2.0s`、`11` 次真实墙体反弹、
  `6` 次实际命中灰化和 `6` 次恢复。
- 任务尚未完全关闭；下一步覆盖 `spawn dvd 2` 的组间隔离、单只死亡后的
  剩余激光、2 秒后立即二次受伤，以及退出和重新进入测试房后的清理。

## 2026-11-06 02:18 核对 DVD 屏障眼实时难度切换

- `TestRoomSpawnConsole` 只在血战启用时允许执行 `spawn dvd`，但
  `DvdBarrierEyeGroup.FixedUpdate/Update` 和 `DvdBarrierLaserDamagePatch`
  都没有再次检查 `BloodyBattleDifficulty.IsEnabled`。
- 因此已经生成的 DVD 组在测试房按 `B` 切到超级困难后仍会继续DVD移动、
  血红激光、实际伤害和灰化，当前实现不能保证原版与 MOD 版按难度切换。
- 不建议原地恢复：初始化时已停止 `EnemyBat` 协程并改写速度、攻击范围、
  身体伤害、Rigidbody、原生 Renderer 和伤害组件，无法可靠恢复迭代器状态。
- 推荐在 `BloodyBattleDifficulty.RefreshState` 增加只在真实状态变化时触发的
  模式事件；测试房保存 DVD 生成请求，收到事件后先关闭伤害和视觉、销毁整组，
  再从原始 Prefab 按目标模式重建。难度门控只作为过渡期防御，不作为主切换。

## 2026-11-06 02:19 登记 3B39.3 生成时难度快照

- 策划否决实时难度转换方案，确认采用“生成时冻结模式”：关闭或开启血战不影响
  当前房间内已经生成的屏障眼，只影响下一次生成选择原版还是 DVD 变体。
- 新增 `TASKS/3B39.3.md`，状态为可开始实现。测试房将通过
  `spawn eye [数量]` 在生成请求开始时捕获血战状态；血战开启生成 1 大 2 小
  DVD 组，关闭时生成 1 大 2 小原版组，两者均不含 Scamp。
- `spawn barrier` 的完整原生组和 `spawn dvd` 的强制 DVD 语义保持不变。
- `spawn eye` 是测试房对比入口的例外，关闭血战时仍可使用；其他 3BMod 测试
  命令继续受血战门控。
- 实时整组销毁重建方案不再采用，只保留为上一节的已否决历史记录。

## 2026-11-06 12:03 实现 3B39.3 生成时难度冻结

- `spawn eye [数量]` 在命令执行时读取一次血战状态并冻结为
  `BarrierEyeVariant.Dvd` 或 `BarrierEyeVariant.Native`；Addressables 异步加载
  完成后只使用该冻结值，不会混合同一组三只眼的模式。
- 原版变体加载原生 `Group_EnemyScampBarrierTrio` 后只移除 3 个 Scamp，不挂
  任何 DVD 控制器；DVD 变体沿用现有移除和 `DvdBarrierEyeGroup` 初始化路径。
- 血战关闭时生成控制台可以打开，但除 `spawn eye` 外的 `barrier`、`dvd` 和
  图鉴序号命令会被拒绝。`spawn barrier` 与 `spawn dvd` 在血战开启时语义不变。
- 难度切换没有新增旧组遍历、销毁或转换逻辑；已有组仍只由自身控制器运行。
- Release 构建通过；插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `2067CDE9F267ECE8A179E662F893B999FAB46072688504CBC97F5C1C0B2D8CB3`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装插件和 patcher 分别与 `obj/Release` 构建产物哈希一致。Mono.Cecil
  确认成品包含自适应生成方法、变体和对应日志。
- 当前工程没有 Unity 外可驱动 Addressables、难度和原生 `EnemyBat` 生命周期的
  正确测试 seam；没有新增实现耦合的伪单元测试，等待策划按旧组不变、新组切换
  矩阵实机验证。

## 2026-11-06 12:29 静态评估全地牢配置与动态导演系统

- 策划要求评估修改每个地牢房间的小怪配置、地形修改，以及类似《求生之路》
  导演系统的动态刷怪和资源生成难度。
- Addressables Catalog 统计到 `265` 个 `_Rooms` Prefab、`1,643` 个岛块
  Prefab；其中 Dungeon 1-6 的遭遇目录合计 `1,507` 个，按文件名粗分约
  `1,141` 个战斗／遭遇文件和 `366` 个装饰、No Combat 或 NG+ 文件。
- `BiomeGenerator` 先随机生成房间图，再由 `GenerateRoom` 按房间种子拼接
  `IslandPiece`、生成路径、合成碰撞体、放置装饰与遭遇并更新 A*。房间并非
  固定列表，人工覆盖全部内容会非常昂贵。
- `EnemyRoundsRandom` 已具有敌人 `Score`、目标分数、数量上下限和难度偏移，
  可直接复用为导演系统的基础；但其出生点组按准确人数匹配，动态任意波次仍需
  新的可达出生点分配器。
- 资源选择已有 `EncounterWillBeEnemyOrResource`、`RandomResource` 权重和
  `Interaction_Chest` 奖励池；结构地形修改则必须同步处理 PolygonCollider、
  SpriteShape、CompositeCollider 和 A*。
- 评估报告写入 `docs/specs/dungeon-director-feasibility.md`。整体为高难度
  跨系统工程，推荐按配置层、导演 MVP、地形规则和全地牢覆盖分阶段推进；未按
  项目规则自行占用任务编号。

## 2026-11-06 14:24 关闭 3B39.3

- 策划完成 `3B39.3` 实机测试并明确验收。
- 已验证现有屏障眼不会因后续难度切换改变模式；下一次 `spawn eye` 按请求时
  血战状态生成原版或 DVD 变体，双向切换与旧组保持符合规格。
- `TASKS/3B39.3.md`、`VERIFICATION.md` 和 `HANDOFF.md` 已同步为验收通过；
  本次仅更新记录，没有修改代码或重新构建。

## 2026-11-06 14:27 关闭 3B39.0 与 3B39.1

- 策划明确确认 `3B39.0`、`3B39.1` 已完成实机验收。
- `3B39.0` 的原生屏障眼整组生成，以及 `3B39.1` 的测试房地砖覆盖和特效可见性
  均按任务要求通过。
- 两个任务文档、`VERIFICATION.md` 和 `HANDOFF.md` 已同步为验收通过并关闭；
  当前 `3B39` 系列仅剩 `3B39.2` 的边界场景验收。
- 本次仅更新验收记录，没有修改代码或重新构建。

## 2026-11-06 14:32 关闭 3B39.2

- 策划完成 `3B39.2` 剩余边界测试并明确验收。
- 多组独立灰化、单只死亡后剩余眼睛与激光继续工作、连续两次灰化以及退出清理
  均确认通过。
- `3B39.0` 至 `3B39.3` 现已全部验收关闭；`3B39` 系列没有待处理功能项。
- 同时修正 `VERIFICATION.md` 中 `3B39.2`、`3B39.3` 的最终状态标题。
- 本次仅更新验收记录，没有修改代码或重新构建。

## 2026-11-06 14:43 修复 3B39.4 弓手箭尾投射物异常

- 策划报告测试房序号 3 `Enemy Forest Archer` 的箭矢尾部火焰特效异常。
- 最新日志没有箭尾 Shader 或材质错误，但出现 `9` 次
  `Projectile.OnRayEnter2D -> Explosion.SpawnExplosion` 空引用。
- 根因是测试房投掷匕首/飞斧补丁创建的临时 `BiomeGenerator` 在销毁时执行
  全局清理，清空 `Explosion` 和 `LightningRingExplosion` 资源池。被击回箭矢
  在爆炸调用处抛异常，未能执行后续 `DestroyProjectile`，火尾因此可能残留。
- 已增加临时生成器实例注册表；`BiomeGenerator.OnDestroy` 只跳过这些临时
  实例，正式地牢清理保持不变。两种投掷武器补丁都会注册临时生成器。
- 测试房进入时预加载两类投射物 VFX 池；增加测试房专用爆炸缺资源保护，避免
  异常中断投射物销毁。
- Release 构建通过，插件与 patcher 均 `0 warnings / 0 errors`。插件 SHA-256：
  `7C099D40D08F68024B2E2AA8862FF1EDD2D007A9BE60D23918B67025E417A13F`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 安装 DLL 与 `obj/Release` 构建产物哈希一致；尚未启动游戏，等待策划重启后
  复测箭尾和日志。

## 2026-11-06 18:07 复核 3B39.4 修复后日志

- 策划复测确认序号 3 弓手箭尾视觉异常仍存在。
- 最新日志 SHA-256：
  `6608D449C6403E2BF1F9F4420876EADEC02ED9F2CE7057412D60004DDDE79892`。
- `Explosion.SpawnExplosion=0`、`Projectile.OnRayEnter2D=0`；排除
  `SkeletonAnimationLODGlobalManager` 后其余空引用也为 `0`。
- 因此临时生成器清空爆炸池是已修复的真实缺陷，但不是当前箭尾视觉异常的唯一
  原因。当前没有 Shader、材质、Trail 或 AraTrail 日志可供进一步区分症状。
- 任务转为“待策划补充视觉证据”，需要截图或短视频说明异常是颜色、位置、
  方向、长度、残留时间、闪烁还是重复拖尾，以及发生于飞行、命中、击回还是
  消散阶段。

## 2026-11-06 18:32 分析 3B39.4 异常箭尾截图

- 策划提供异常截图；保存为
  `.test-captures/3b39.4-arrow-trail-abnormal-2026-11-06.png`，SHA-256
  `DFD46130A60A2E740F4673C5ECB277B0B7468F34D3D81B59EB2FCB05AA61ACA3`。
- 截图表现为箭体方向正确，尾部沿飞行反方向铺开长串橙红锯齿/菱形宽 Trail；
  没有紫色、材质丢失或视觉路径错位。
- 源码和成品程序集均未发现 MOD 写入 `EnemyArcher.Arrow`、`AraTrail`、
  `LQ_Trail`、`TrailRenderer`、`Bullet_Tail` 或箭尾材质；预测瞄准只读取
  `Projectile.Speed` 和 `LifeTime`。
- 原生 `Arrow_Hitback` Prefab 本身含 `Ara.AraTrail` 与
  `Bullet_Tail_A`，当前截图形态与该原生宽尾迹一致，但需关闭血战后的同场景
  对照才能完全确认。
- 任务等待策划决定保留原版尾迹，或缩短/改细/替换/关闭该视觉。

## 2026-11-06 18:49 确认 3B39.4 箭尾来自原版资源

- 策划关闭血战后在同场景复测，序号 3 弓手箭尾仍完全呈现相同宽锯齿形态。
- 此时预测瞄准、闪避、房间协同和测试房 VFX 池修复均不参与该尾迹生成；
  A/B 结论是问题来自原生 `Arrow_Hitback` 的 `Ara.AraTrail` 与
  `Bullet_Tail_A` 视觉，不是 3BMod 弓手改动造成的回归。
- 前一轮 VFX 池修复仍然有效：最新日志中爆炸和投射物空引用均为 0。
- `3B39.4` 转为“待策划决定是否重做原生视觉”，若接受原版可按非 MOD 回归结案。

## 2026-11-06 18:58 暂缓 3B39.4 并压缩交接

- 策划要求记录当前问题但暂不修改，将前往其他电脑继续测试并反馈结果。
- `3B39.4` 转为暂缓状态；已完成并安装的测试房 VFX 资源池修复继续保留，
  不再追加原生 `Arrow_Hitback` 尾迹修改。
- `HANDOFF.md` 压缩为当前任务、3B39.4 证据、构建基线、风险和下一步，移除
  已关闭任务的详细行为描述；详细历史继续保留在任务、验证记录和本日志中。

## 2026-11-06 20:21 构建 3B40.0 锤重击释放爆发移速

- `3B40.0` 已有实现将原来的固定 `50%` 移速替换为释放瞬间 `2.0×` 总速度，
  并在 `0.30s` 内线性衰减到原生 `1.0×` 正常移速。
- 状态按每名 `PlayerController` 独立保存；蓄力阶段不满足
  `Attacking + DoingHeavyAttack + Hammer` 的释放识别，因此继续交还原版禁止
  移动行为。
- 无方向输入时持续清零 `speed` 与玩家 `UnitObject.vx/vy`；有输入时按当前
  `xDir/yDir` 更新 `forceDir` 和实体速度，不产生固定世界方向或自动冲刺。
- 执行 `.\build.ps1 -Configuration Release`；插件与 patcher 均
  `0 warnings / 0 errors`，安装 DLL 与构建产物哈希一致。
- 插件 SHA-256：
  `0EA03B82958B1FB9DCDC138E9B4C96ECC7FD745F5961F9DBEE334665F1506908`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 反编译安装 DLL 确认两个常量、衰减公式、输入同步、逐玩家状态和离战清理
  均进入成品。没有启动或操作游戏；等待策划验证蓄力隔离、释放体感、中断
  恢复和离战回退。

## 2026-11-06 21:32 将 3B40.0 改为指定二次函数

- 策划分別确认普通锤重击释放动作总时长为 `1.000s`，解锁
  `PUpgrade_HA_Hammer` 后为 `1.266667s`；两套动画从 `Hammer Heavy` 到
  `Attack Has Finished` 均为 `0.900s`。
- 按策划指定，把此前的 `2.0× → 1.0×` 线性衰减替换为总移速倍率
  `y=-2x²+2`，其中 `x=clamp01(释放后时间/1s)` 且 `0≤x≤1`、`0≤y≤2`。
- 普通重击在 `1s` 归零；升级重击 `1s` 后保持 `0×` 约 `0.2667s`，直到
  原生攻击结束并恢复移动。
- 21:32 执行 `.\build.ps1 -Configuration Release`；插件和 patcher 均
  `0 warnings / 0 errors`，安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `4D19CA28B4159A097A9721B5E412FF8F07090BDB6D06232C796995D4C4631C5C`。
- 反编译成品确认 `ReleaseCurveDurationSeconds=1f` 和
  `-2x²+2` 的 IL；旧 `0.30s` 线性衰减常量已不存在。没有启动或操作游戏；
  曲线手感与归零后的急停等待策划实机验收。
- 直接调用成品 `EvaluateSpeedMultiplier` 采样：`0/0.25/0.5/0.7071/1/
  1.2667s` 分别为 `2.000/1.875/1.500/1.000/0/0×`，与指定函数一致。

## 2026-11-06 21:38 二次项系数调整为 10

- 按策划更新的公式，把释放期总移速倍率从 `y=-2x²+2` 改为
  `y=-10x²+2`；横轴仍为释放后 `1s` 归一化，倍率限制 `[0,2]`。
- 直接调用成品方法采样：`0/0.25/0.4/0.4472/0.5/1.2667s` 分别为
  `2.000/1.375/0.400/0/0/0×`。约 `0.4472s` 起倍率为零并保持到攻击结束。
- 21:38 Release 构建成功，插件和 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `CEE404A11ADEE4C2763F22412D05D9EC1F04368ADF7A560D7E8FA5F16B21B51A`。
- 没有启动或操作游戏；等待策划验证快速爆发、约 `0.4472s` 急停和攻击结束
  恢复移动的体感。

## 2026-11-06 21:50 验收 3B40.0 并实现 3B40.1

- 策划确认 `y=-10x²+2` 的锤重击爆发移速效果满意，`3B40.0` 验收通过并关闭。
- 新任务 `3B40.1`：删除枪械因空弹未成功释放时产生的后坐力位移。
- 原生 IL 确认后坐力在 `DoBlunderbussAttack` 的 `UseAmmo()` 之前无条件执行；
  因此通过转译只包装 `DoBlunderHeavyAttack` 内部这一处 `DoKnockBack`。
- 包装在血战关闭时直接交还原生；血战开启时仅 `blunderAmmo > 0` 执行后坐力，
  空弹时记录 `suppressed empty blunderbuss-heavy recoil`。
- 21:49 Release 构建成功，插件和 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `59F1BE2F23522B61E40696300C7FF4143BFDA6A9646598566EC1E4EF42947A59`。
- 没有启动或操作游戏；等待策划验证空弹重击不位移、成功重击仍有后坐力，
  并回归卡壳、恢复和多个重击转译器协同。

## 2026-11-06 22:50 验收 3B40.1 并实现 3B40.2

- 策划反馈 `3B40.1` “验收完毕”，枪械空弹重击后坐力位移删除已通过并关闭。
- 新任务 `3B40.2` 处理图鉴序号 `68/73/91/92/93`；五个 Prefab 的根 AI 均为
  `EnemyBat`，地址资源键与名称已从图鉴和 Addressables 交叉确认。
- 反编译发现原生 `EnemyBat.ShouldAttack()` 读取从未赋值的 `DistanceCheck`，
  默认值 `0` 导致冷却结束后无视距离冲撞。现为五个精确名称增加
  `ShouldAttack` 前缀，只有玩家进入 Prefab 自带 `attackPlayerDistance` 时
  才允许原生冲撞。
- 五个目标的范围依次为 `3/3/2/3/2`。冷却期间在 `ActiveRoutine.MoveNext`
  后置把目标点限制到玩家外圈 `attackPlayerDistance + 1`；冷却结束后把目标点
  更新为玩家当前实时位置，继续使用原生飞行转向、预警和冲撞施力。
- 22:44 首次构建因受保护方法不能用 `nameof` 绑定而失败；改为字符串绑定后
  继续核对测试房命名，补充 `#序号 PrefabName` 前缀识别，确保测试房内白名单
  实际命中。
- 22:46 最终 Release 构建成功，插件和 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `BC65D421B412779440E32A1800A66ED3CCDDE0BDF16967B5561E3F4B703EFB50`。
- 直接调用成品名称规范化方法确认 `(Clone)`、测试房 `#序号` 与批量
  `(实例/数量)` 后缀均可还原到五个白名单 Prefab 名。
- 没有启动或操作游戏；等待策划验证冷却安全距离、就绪追击、范围门控以及
  其他 `EnemyBat` 和非血战隔离。

## 2026-11-06 23:00 新开 3B40.3 实验强化层

- 按策划要求保留 `3B40.2` 基线脚本不动，新建
  `EnemyBatChargeExperimentalMechanic.cs` 承载进一步强化。
- 实验层提供 `ExperimentalEnabled` 总开关；关闭并重建后只保留 `3B40.2`。
- 首版加入：冷却切向绕行 `25°`、同房间最多两只并发、冲撞起始错峰 `0.2s`、
  `68` 前导 `0.12s`、`73` 二连冲、`92` 施力 `1.15×`。
- `91` 保留短射程近身定位，`93` 保留原生三次攻击，二者统一受并发限制。
- 23:01 Release 构建成功，插件和 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `5C02880A894FFF192D32A06A09DA8426D60C74E91EDB157E8C53A88ED2E8B47A`。
- 没有启动或操作游戏；等待策划判断整层或单项效果，再决定保留、调参或关闭。

## 2026-11-06 23:20 分析 3B40.3 首轮实机日志

- 策划反馈当前强化不明显、难度没有明显上升。
- 最新日志 SHA-256：
  `B76E53B606B1A3A7F5073A67873D5CD5F679D085D0F48D06845F9AFE380FFE8C`。
- Harmony 方法列表包含 `EnemyBat.ShouldAttack`、两个迭代器 `MoveNext` 和
  `EnemyBat.OnHit`，3B40.3 初始化日志为 `enabled=True`，排除补丁未加载。
- 冲撞起始预约统计：`68=8`、`73=18`、`91=4`、`92=3`、`93=5`。并发峰值仅
  `73=2/2` 三次、`93=2/2` 两次，`68/91/92` 从未两只并发。
- 四只 68 仍呈单只轮流冲撞；`73` 18 次二连冲准备中仅 9 次正常完成，
  12 次因受击或禁用重置。92 的 `15%` 施力实际准备 3 次。
- 根因判断：原生追击速度低，安全冷却、`1s` 预警和 `1-3s` 冷却使攻击空窗
  过长；两只并发上限进一步压低密度。68 的 `0.12s` 前导和 92 的 `15%` 施力
  过于细微，91/93 没有足以感知的新机制。

## 2026-11-06 23:27 构建 3B40.3 第二版高密度强化

- 按首轮日志提高威胁密度：并发 `2→3`、起始错峰 `0.2→0.1s`、安全圈
  `+1.0→+0.6`、就绪追击速度 `1.45×`、冷却系数 `0.65-0.8×`。
- 68 前导由 `0.12` 提高到 `0.2s`；73 继续二连冲；92 施力由 `1.15×`
  提高到 `1.3×`；93 明确保持三次攻击。
- 91 新增贴身尖刺脉冲：冷却期玩家进入 `1.5` 格时激活原生伤害碰撞体
  `0.2s`，显示 warning 动画，间隔 `1.8s`，冲撞开始时取消脉冲。
- 23:27 Release 构建成功，插件和 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `0A2A94F8D16826380BAD63CE0623D58D9CAE0F0669A62A3A55738D4D8B3F6CF4`。
- 没有启动或操作游戏；等待策划测试第二版是否达到难度目标，以及 91 尖刺
  是否过强或缺乏可读性。

## 2026-11-06 23:57 修复飞行怪聚集与 91 尖刺表现

- 策划反馈实验怪会聚集后被一起击杀，且 91 尖刺只有伤害碰撞、没有对应动画。
- 冷却站位改为按同一目标周围 `9` 格内的实例 ID 排序，将目标均匀分配到
  `360°` 角度槽，并整体以 `22°/s` 绕行。
- 91 尖刺脉冲现在播放 Prefab 原生 `AttackAnimation="attack"`，动画
  `TimeScale` 调整为与 `0.2s` 伤害窗口匹配，结束后接回
  `IdleAnimation="animation"`；warning 动画继续保留。
- 23:57 Release 构建成功，插件和 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `C2007D40DF42542350709E5F68D78913825533F317BAC74BA0B86B37B903E950`。
- 没有启动或操作游戏；等待策划确认分散站位与尖刺表现。

## 2026-11-07 00:08 调整 73 首段冲刺与 91 尖刺预警

- 策划反馈 73 第一段冲刺仍过长、91 近身伤害出现太快且缺乏动画反馈。
- 73 首段冲撞临时使用原生 `AttackForce` 的 `20%`；第一段结束后、第二段
  起手前恢复原生施力，第二段仍完整预警和重新瞄准。
- 91 触发距离从 `1.5` 缩到 `1.2`；触发后先播放 warning 和压缩到 `0.4s`
  的 `anticipate-spiker`，玩家仍在 `1.9` 格内才播压缩到 `0.2s` 的 `attack`
  并启用伤害碰撞体。预警期离开 `1.9` 格会取消。
- 00:08 Release 构建成功，插件和 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `0A7AB61B6D99B748BAB4E627FD57D3D216A43285D4332F9154DD772B41BCAC85`。
- 没有启动或操作游戏；等待策划确认首段距离、尖刺预警可读性与反制窗口。

## 2026-11-07 00:17 调整 73 随机分支与 91 近战触发圈

- 策划要求 73 改为 50% 单段直接冲撞、50% 二段冲；91 需要覆盖近战武器的
  外缘攻击距离，不能再依赖贴脸。
- 73 每次攻击开始时独立掷一次 `Random.value < 0.5`：单段保留原生满力；
  二段首段使用原生 `20%` 施力，第二段前恢复原值。
- 91 以玩家当前连击 `RangeRadius × RangeMultiplier + 0.6` 计算触发圈，
  限制 `2.2-3.2` 格；预警 `0.4s`，离开触发圈外 `0.7` 格取消，随后伤害
  `0.2s`。
- 00:17 Release 构建成功，插件和 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `3D359A39F2E965BB3B3C625EBF32B917372155751D38B1CBA4448809C1095A77`。
- 没有启动或操作游戏；等待策划确认 73 两分支体感与 91 在近战外缘的
  预警、触发频率。

## 2026-11-07 00:33 将 3B40.3 全部并入正式 3B40.2

- 策划确认结束实验阶段，要求把当前有效强化全部并入 `3B40.2` 并重新开始
  正式实机验收。
- 将 `EnemyBatChargeExperimentalMechanic.cs` 的逻辑迁入
  `EnemyBatChargeDistanceMechanic.cs`，统一日志标签为 `[3B40.2]`。
- 删除独立实验类、`ExperimentalEnabled` 总开关、实验源码编译入口、插件初始
  化入口和难度清理入口。
- 正式单一类保留：范围门控、三只并发、均匀分散、就绪追击、冷却缩短、
  `68` 前导、`73` 50/50 单/二段、`91` 动态近战预警尖刺、`92` 重冲撞、
  `93` 三连冲及全部生命周期恢复。
- 00:33 Release 构建成功，插件和 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `E2FA727830A18B72A27CC177F59AE33FC7ABF98F7577D4B1CCF830C1EE002C69`。
- 成品程序集只存在 `EnemyBatChargeDistanceMechanic`；没有实验类型或旧
  `[3B40.3]` 运行日志。没有启动或操作游戏，等待策划对合并版正式验收。

## 2026-11-07 00:39 调整正式 3B40.2 并发与前导

- 按策划正式修改要求，删除 68 `Flying Worm` 的移动前导逻辑，包括
  `FlyingWormLeadSeconds` 常量和 `ApplyFlyingWormLead` 方法，恢复原生实时瞄准。
- 房间级同时冲撞上限由三只改为两只；`0.1s` 起始错峰及其他机制保持不变。
- 00:39 Release 构建成功，插件和 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物哈希一致。插件 SHA-256：
  `9ED2B1EBDDB99A236C60B86E4EC3A2E944E088FB4B460B28BCE69E2CA7A08071`。
- 成品确认 `MaximumConcurrentCharges=2`，且不存在 68 前导方法或常量；没有
  启动或操作游戏，等待正式版本重新实机验收。

## 2026-11-07 00:50 正式验收并关闭 3B40.2

- 策划确认正式 `3B40.2` 验收完成；五只怪的范围门控、两只并发、分散绕行、
  冷却与追击节奏、73 随机单/二段、91 动态预警尖刺、92 重冲撞和 93 三连冲
  均通过当前验收。
- 最新安装构建保持 2026-11-07 00:39 Release；插件和 patcher 均
  `0 warnings / 0 errors`。插件 SHA-256：
  `9ED2B1EBDDB99A236C60B86E4EC3A2E944E088FB4B460B28BCE69E2CA7A08071`。
- `3B40.2` 关闭；正式地牢、合作、对象池和手柄物理设备回归保留到发布前。

## 2026-11-07 13:50 实现 3B41.0 随机跳跃距离与落点

- 按策划方案处理五个精确 Hopper：74 普通、76 大型、77 大型目标、
  78 喷吐和 80 迫击。
- 原生没有独立跳跃距离字段；以
  `hopSpeedCurve × hopMoveSpeed × 60 × hoppingDur` 估算固定距离。
- 每次进入 Moving 抽取 `0.75-1.50` 距离倍率，形成距离基准点，再在玩家
  碰撞体宽度半径的圆周上随机选最终落点；偏移角会复检最终距离倍率。
- 运行时临时缩放 `hopMoveSpeed` 与 `maxSpeed`，状态离开 Moving、受击、
  禁用、死亡、对象池复用和离开血战时恢复。
- 13:50 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `4A456E8699C1577C66C7B6D03B2B2453B59ECBA09A94D8A28F3D31D3FADCDF7D`。
- 静态核对发现测试房实例使用 `#序号 PrefabName`，已补齐该前缀归一化，
  同时保留 `(Clone)`、批量后缀和旧式 `[]` 支持。
- 没有启动或操作游戏，等待策划实机验证圆周落点、长短跳与群组表现。

## 2026-11-07 13:59 修复测试房生成物跳到右侧边缘

- 策划反馈部分数字 `spawn` 生成物会在退出控制台后瞬间移动到测试房间右侧
  边缘。
- 最近日志中测试房边界约为 `x=987.73-1011.98`，而 `#77` 首次跳跃已位于
  `x≈1064-1074`。
- 原生成路径只设置 `Transform.position`，没有同步根 `Rigidbody2D.position`
  或覆盖控制台解除暂停后的初始物理帧。
- 新增 `TestRoomSpawnPlacementGuard`，在统一生成出口同步刚体位置，并在暂停
  期间和恢复后的 `0.15s` 内守住请求生成点；位置被纠正时输出
  `[TESTROOM-SPAWN]` 日志。保护结束后完全交还原生 AI。
- 13:59 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`，安装
  DLL 与构建产物一致。插件 SHA-256：
  `E7AB742517874258CCCCF9CDA947D7CA9DF0184B49C65CEFF643DB54195A81B1`。
- 没有启动或操作游戏，等待策划复测原先异常序号并补充任务编号。

## 2026-11-07 14:05 定位零距离分离导致整组向右侧滑

- 策划复测确认首版刚体同步没有解决；最新日志中守卫先将 `#77` 从
  `(78,78)` 拉回玩家附近，但四只怪继续每帧向右移动，解除保护后累积到
  `x≈1062`。
- 对照日志、`UnitObject.Seperate()` 与 `Utils.GetAngle()` 确认：完全相同
  坐标下的分离角为 `0°`，整组叠加同类单位后统一向正 X 推；`#77` 的 Trigger
  根碰撞体无法通过物理碰撞先分散。
- 数量大于 1 的测试房生成改为围绕玩家半径 `0.3` 的均匀圆环；单只仍精确生成
  在玩家位置。位置守卫容差由 `0.05` 调整为 `0.25`，避免正常分离刷日志。
- 14:05 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`，安装
  DLL 与构建产物一致。插件 SHA-256：
  `B8A91A1D09BEE09F573C0BBB83F0F5B9E578689C96DE2D30A6AE26DDC0DA3E3D`。
- 没有启动或操作游戏；等待策划按原数量复测。

## 2026-11-07 14:16 归档并关闭 3B41.1

- 策划指定测试房生成物跳到右侧边缘的问题归档为 `3B41.1`，并确认修复可以
  验收。
- `3B41.1` 正式关闭；当前安装 Release 仍为 14:05 构建，插件 SHA-256：
  `B8A91A1D09BEE09F573C0BBB83F0F5B9E578689C96DE2D30A6AE26DDC0DA3E3D`。

## 2026-11-07 14:18 确认 Hopper 单独强化 v1

- 策划确认 74 不再增加单独强化，仅保留 `3B41.0` 通用随机跳跃。
- 76 按重型落地、77 按有限前导反风筝方向继续。
- 78 先采用可控五发火力扇；其子弹 Prefab 与弹丸属性留到下一版本修改。
- 80 迫击炮落地时间缩短为原生 50%，即 `1.5s -> 0.75s`，其他按战场炮击
  方向处理。
- 详细规格已写入
  `docs/specs/enemy-hopper-individual-strengthening-v1.md`；具体任务编号等待
  策划分配。

## 2026-11-07 14:34 验收关闭 3B41.0 并顺延任务编号

- 策划确认 `3B41.0` 全部验收完毕。
- 策划授权按 `3B41.n` 继续顺延；`3B41.1` 已用于测试房生成位置修复。
- 后续建立 `3B41.2` 序号 76、`3B41.3` 序号 77、`3B41.4` 序号 78、
  `3B41.5` 序号 80，四项分别实现和验收。

## 2026-11-07 14:35 实现 3B41.2 76 重型落地

- `EnemyHopperJumpMechanic` 现在保存本次计划落点和预计落地时间，供专属机制
  读取。
- 新增 `EnemyHopperBigLandingMechanic`：落地前 `0.35s` 显示半径 `1.1` 的
  程序化地面圈，落地时把原生 Damage Collider 临时放大到 `1.1`，`0.13s`
  后恢复；待机恢复时间为 `0.75s`。
- 14:35 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `92B7031B474AE7EA93B7FE35CA4C9FFF46CAC90EC3FBB89C9442AD2868581E3D`。
- 没有启动或操作游戏，等待策划验证 76 的预警、震地和恢复。

## 2026-11-07 14:38 完成 3B41.2-3B41.5 实现与组合构建

- `3B41.2`：76 增加计划落点预警、1.1 格一次性震地和 0.75 秒恢复。
- `3B41.3`：77 增加基于玩家速度的 0.18 秒前导、1 格上限和 0.75 秒恢复。
- `3B41.4`：78 改为 `-44/-22/0/22/44°` 五发火力扇，冷却 4.75 秒；
  未修改当前子弹 Prefab 或投射参数资源。
- `3B41.5`：80 迫击炮落地缩短为 0.75 秒；近身后跳并把爆炸放在玩家位置；
  中距离当前位置加有限预测第二发；全局最多两枚待爆弹，原 2 秒攻击间隔不变。
- 14:38 Release 组合构建成功，插件与 patcher 均 `0 warnings / 0 errors`，
  安装 DLL 与构建产物一致。插件 SHA-256：
  `7890411F92CB3E8F41B9ACB755D0D6B2268EFAC5D824F29063A8AC6221934148`。
- 没有启动或操作游戏；四个任务均等待策划分别实机验收。

## 2026-11-07 14:40 完成 Hopper 单怪强化最终组合构建

- 修正 80 的待爆弹预留：若实际生成 MortarBomb 失败，会立即释放预留名额。
- 14:40 最终组合 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`，安装产物与构建产物哈希一致。插件 SHA-256：
  `4EEFBEF8ACD784A02DE11C7C87CCD653B4379BE58131695BBD1CE1ADB5670DD8`。
- `3B41.2-3B41.5` 均等待策划实机验收。

## 2026-11-07 14:56 按策划反馈调整 76/78/80

- 日志比对 174 次 76 计划落点与真实震地中心：偏差 `0-2.7541`，平均
  `0.4431`，超过 `0.5` 的有 51 次。确认预警不能继续固定使用初始计划点。
- 76 预警改为实时跟随跳跃中的真实地面位置，并对齐 Damage Collider 的
  `x=0.2` 偏移；线中心缩进半线宽，使外缘对应 1.1 伤害半径。
- 78 改为 1 发追踪玩家当前位置、4 发分别追踪玩家上下左右各两个身位的位置；
  目标点实时跟随玩家，保持原子弹 Prefab 与基础投射参数。
- 80 迫击炮落地时间从 0.75 秒调整为 1.0 秒。
- 14:56 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`，安装
  DLL 与构建产物一致。插件 SHA-256：
  `2F2BF63AAABC1C3060D5A884486C6387C5CB8542DF70C078E29B0E316E82F9EA`。
- 新增日志可验证：`[3B41.2] Big Hopper warning aligned`、
  `[3B41.4] Burp target formation`、`[3B41.5] Mortar shell launched`。
- 14:58 构建补充 76 实际命中几何日志
  `[3B41.2] Big Hopper shockwave contact`，插件 SHA-256：
  `3184053E4E18579DC43E5028E7A3863CCEECEFFFB39CC24DBEE39B34FB522DF0`。
- 14:59 最终 Release 再补充时间戳和 80 待爆弹拒绝日志，插件 SHA-256：
  `D5CDFAAC680BEA9F7ACC5A1C45E4768FC048D458BB3A720C69505A2F622FD126`。

## 2026-11-07 15:55 验证 15:08 测试日志并调整 76/80

- 最新日志 SHA-256：
  `2BDF3B271A762316B72B83410B3EA67974C15C92A285390338D69B92710C052A`；
  插件启动日志确认 3B41.2-3B41.5 补丁均已安装。
- 76：8 次实际震地命中中，玩家中心到伤害中心距离为 `0.381-1.376`。旧预警
  外缘只有 `1.1`，确认差异来自玩家碰撞半径 `0.3`；现外缘改为
  `1.1 + 玩家半径`。
- 78：日志确认 18 次目标编组，玩家体宽 `0.60`、间距 `1.20`，五个目标点
  均符合中心/上下左右设计。
- 77：日志只有初始化，没有实际前导记录，本轮未验证。
- 80：日志确认 `1.00s` 落地；58 次发射，另有 78 次因两枚待爆上限被拒绝。
- 按策划要求删除待爆数量上限，增加 9 格远距停火，并以黄金角螺旋保证每两枚
  待爆弹落点至少错开 `1.25` 格。
- 15:54 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `C65BB04B4CF8730F585DA0DFB206C6E5C3EAB8045520BE2BD6E6DDA67E5721DD`。
- 16:00 最终 Release 将 76 预警外缘修正为 `1.1 + 玩家碰撞半径`，并补充
  80 远距停火日志；插件 SHA-256：
  `85002EC68025F3D3A8E7A8764FC94A8E4A37DFB36506E4955B9611850CDF7260`。

## 2026-11-07 16:20 验证新版日志并固定 76 落点预警

- 最新日志 SHA-256：
  `3DF1621577F64F2DEDBA49BACE4453597EC130E54B09B05AE8EDF777D6EF1E59`。
- 76 累计记录 `16` 次震地命中，玩家中心距伤害中心 `0.773-1.312`，
  全部位于新的约 `1.4` 预警外缘内。
- 77 实际触发 `38` 次有限前导，前导距离 `0-0.9617`，没有超过 1 格上限；
  78 继续生成正确的五目标编组。
- 80 使用新版规则记录 `59` 次发射，`pending cap` 为 `0`；同时待爆窗口中
  共检查 `137` 组落点配对，最小中心距 `1.2596`，无低于 `1.25` 的重叠。
- 本轮没有远距停火日志，因此 80 的 9 格距离门控仍无实机样本。
- 按策划要求将 76 预警圈改为固定显示在本次计划落点，不再跟随敌人；每次
  新跳跃重新记录预警坐标。
- 16:19 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`，安装
  DLL 与构建产物一致。插件 SHA-256：
  `766A152AC180D14FF59084DB9FC156A6664043EBB90DDFCFC0DFD3C53EBED6BC`。

## 2026-11-07 16:48 76 改用原版预警与重型落地美术

- 策划要求 76 的预警圈优先使用游戏原版美术，并让落地表现与基础怪 74 产生
  明确差异。
- Addressables Catalog 定位到原版地面预警精灵
  `Assets/Art/Sprite/Gameplay Overlays/SplashDamageWarning.png`
  （key `8db14f55e53ea463ea52e4b5665935da`）和原版重型落地特效
  `Assets/Resources_moved/FX/GroundSmash/GroundSmash_Heavy.prefab`
  （key `8ccbabe29fe4e48c29cf742eceec1afb`）。
- `EnemyHopperBigLandingMechanic` 删除程序化 `LineRenderer` 和临时材质，改用
  `SpriteRenderer` 显示原版预警精灵；精灵继续锁定本次计划落点，并按当前约
  `1.4` 的伤害外缘等比缩放。
- 落地时在真实 Damage Collider 中心实例化 `GroundSmash_Heavy`，播放全部子
  粒子系统，3 秒后销毁；实例同时纳入死亡、禁用、新落地和离战清理。
- 预警精灵与落地预制体在插件初始化时异步预载；失败只输出明确警告，落地
  伤害逻辑不受影响；插件关闭时释放两个 Addressables handle。
- 16:48 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`，安装
  DLL 与构建产物一致。插件 SHA-256：
  `2D5965EA135E3FD95DE71453F1FF3B136A6669A985DBA2296EF09D45240C66C3`；
  patcher SHA-256：
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- Mono.Cecil 确认成品保留精确目标、`1.1` 震地半径、`0.35s` 预警、`0.75s`
  恢复、两个 Addressables key、`SpriteRenderer`、粒子播放和资源释放路径；
  本机制不再包含 `LineRenderer` 警告实现。
- 当前工程没有 Unity 外驱动 Addressables 和敌人对象池生命周期的正确测试
  seam；本轮没有新增实现耦合的伪单元测试，实机观感与资源加载待策划复验。

## 2026-11-07 17:05 完成全量小怪通用与单体强化分析

- 重新读取 `3B30_全小怪图鉴.xlsx` 的 111 行数据，覆盖 61 个行为类；逐行补齐
  “单体强化效果”和“通用强化效果”，不再保留空白项。
- 通用层拆为全局 G0 与 65 个可复用规则组：全局层统一血战门控、房间攻击
  令牌、预警、落点错开、恢复窗口和生命周期清理；行为层负责共享节奏与站位，
  单怪列负责 exact Prefab 的专属差异。
- 状态明确拆分为 `【已实现】`、`【已实现·待验收】`、`【保持】`、
  `【建议】` 和 `【测试房原型】`，避免把设计提案写成验收通过。
- 修正一个分类边界：毒跳蛙 `#79` 不属于 `3B41.0` 的五个随机跳跃目标；
  屏障眼 `#1/#2` 也不套用普通飞行冲撞 Profile。
- 图鉴版已用 Artifact Tool 读写并检查：111 行单体与通用列均非空，公式错误
  扫描为 0，111 张外观图片全部保留；预览检查通过。
- 提案在原 5 页内容后新增：
  G0 全局规则、P0-P3 实施批次、65 个通用规则组和 111 个单怪强化索引。
- 增补版 DOCX 经 Word 导出 PDF 并逐页检查 19 页；表格重复表头、文字换行和
  页面边界均正常，没有裁切、重叠或缺失字形。
- 原 Excel 与 Word 当前正被 Office 进程占用，无法原地覆盖。暂存交付：
  `3B30_全小怪图鉴_全量强化方案.xlsx`、
  `3B33_行为类小怪强化方向提案_全量增补版.docx`；关闭原文件后可覆盖回原名。

## 2026-11-07 17:59 检测小怪是否会在正式游玩中出现

- 从 111 个图鉴 Prefab 的 Addressable Key 和资源地址出发，解码当前地址目录并
  定位到 `10` 个实际承载全部敌人的 prefab bundle。
- 对全部 `3,421` 个 Addressables bundle 的序列化文件进行 GUID、Prefab 名称和
  PPtr pathId 扫描；另检查 `globalgamemanagers`、`resources.assets`、
  `sharedassets0.assets` 等基础资源，以及全部 Managed DLL 的 UTF-8/UTF-16
  候选字符串。
- 保守判定规则：只有同一变体在正式资源中没有外层 GUID、Prefab 名称或 PPtr
  引用，且程序集没有硬编码资源路径、Addressable Key 或 Prefab 名时，才标记
  为“确定未使用”。测试房 `spawn` 和图鉴目录不算正式游玩入口。
- 得到 `10` 个确定未使用变体：`15/21/23/38/45/52/72/75/79/109`。其余
  `101` 个变体至少发现一条正式资源引用，但不据此宣称本轮已经逐只实机确认。
- 已直接把结果写回 `3B30_全小怪图鉴.xlsx`：新增
  “正式游玩使用状态”列，未使用行使用浅红强调；`数据说明` 同步记录扫描范围、
  判定规则和完整序号清单。
- 图鉴最终 SHA-256：
  `B3B2583459307F8779FBDF1C2CE9BC7411661200F05F97F2D8477F73698B1D06`；
  预览检查通过，111 张外观图片保留。

## 2026-11-07 18:40 调整 76 动态预警与落地特效

- 策划截图显示旧版 `SplashDamageWarning` 为静态厚环，`GroundSmash_Heavy`
  的高亮和长拖尾在落地后形成大块泛白区域并遮挡角色。截图 SHA-256：
  `2A6FA1E96B986E582E234F1E8703AC4CE70314DB47A13EB4564554D0BDF2095A`。
- 预警改用原版 `ChainAttackIndicator`（key
  `716a984ef17afae4aa3772295bd4ba93`），放在 `Ground` 排序层，避免绘制在
  怪物和玩家前面。
- 预警由两层原版图标组成：外环旋转并脉冲，内环以三次节奏向外扩散并淡出；
  末端约 `0.084s` 升温闪亮。总预警仍为 `0.35s`，落点和约 `1.4` 的外缘不变。
- 落地中心增加原版 `DamageIndicatorLarge`（key
  `a957c911da33eb04998bcef328acd7ee`）高分辨率标记，`0.24s` 内扩张淡出，
  替代原先模糊的亮斑中心。
- `GroundSmash_Heavy` 缩放改为 `0.78`，存留从 `3s` 降为 `1.4s`；关闭
  `Flare2D`、`glow`、`GroundSmashVFX`、`Sphere`、`Spin`，并将剩余粒子起始
  颜色透明度降为 `68%`。保留地面圆环、锥形刺片和火花。
- 18:43 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `4076DC650EEFAAA880BCA2918A3E03F1FF7159AB5F996154DB70EE90B7D95974`。
- Mono.Cecil 确认成品包含三层 Addressables 资源、动态双环、旋转/脉冲/回声/
  末端闪亮、落地标记、粒子过滤和完整清理路径；Catalog 确认两个图标均为
  `Sprite`，震地资源为 `GameObject`。
- 用导出的原版图标制作 4 帧动画预览，确认环体旋转、回声扩散和末端暖色变化
  清晰可辨。当前工程没有 Unity 外驱动 Addressables、粒子渲染和敌人生命
  周期的公共测试 seam；未新增实现耦合伪测试，实机亮度与遮挡待策划确认。

## 2026-11-07 19:05 删除 76 预警圈并移除旋转脉冲环

- 策划复测截图（SHA-256
  `7D473452F99B3AA5BA39CDCE81DAF69E357B563E7202BBF2E654E9CCEC70F5DB`）
  显示落地后仍有错误旋转的脉冲环，并要求直接删除整个预警圈。
- 删除 `ChainAttackIndicator` 加载、双层预警精灵、旋转/脉冲/回声/末端闪亮
  动画、`MovingWarningPatch`，以及跳跃机制中仅供预警使用的计划落点缓存。
- 落地时仍只在 Damage Collider 的真实中心触发一次震地，伤害半径 `1.1`
  和待机恢复 `0.75s` 不变；初始化日志明确输出 `warning=none`。
- 震地粒子过滤再移除 `circle`，连同已关闭的 `Flare2D`、`glow`、
  `GroundSmashVFX`、`Sphere` 和 `Spin` 共移除六层；保留清晰的刺片、火花和
  `DamageIndicatorLarge` 落地标记。
- 19:05 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `1A91B6DE2818D8EC9EC2048272BBF5FEC1A28C7FB8EB6ED3A8F21C58C69FD813`。
- Mono.Cecil 确认成品没有预警方法、预警资源引用或 `MovingWarningPatch`；
  `circle` 与 `Spin` 过滤、原版落地标记和资源清理路径均已编译。

## 2026-11-07 19:12 回退 76 单独强化

- 策划决定 76 只保留 `3B41.0` 通用随机跳跃，移除全部单独强化。
- 删除 `EnemyHopperBigLandingMechanic.cs`，并从项目编译项、插件初始化、
  插件关闭和血战难度切换列表中移除入口。
- 同步移除跳跃机制中仅供落地预警使用的计划落点与时间缓存。
- `3B41.2` 任务按回退关闭；76 不再加载或创建预警、震地、落地 VFX、
  落地标记或相关 Addressables 资源。
- 19:12 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `55A4F88F73ECCBA3828641B24B5BE5846D9359846D6557A9A9DD68FB5C97FA8B`。
- Mono.Cecil 确认成品不存在 `EnemyHopperBigLandingMechanic`、
  `LandingMarkFade` 或任何 `3B41.2` / 落地特效引用。

## 2026-11-07 19:23 重开 3B41.2：76 追击起跳普通弹

- 策划撤销“76 不做单独强化”的旧决定；旧重型落地方案仍保持回退，不恢复预警、
  震地、落地 VFX 或落地标记。
- 新增 `EnemyHopperBigJumpShotMechanic`：只在 76 从 Idle 进入 Moving 且原生
  本次目标为可见玩家、非逃跑时，向出弹瞬间的玩家位置发射一发普通直线弹。
- 目标通过原生 `targetObject` 选择，因此合作模式沿用怪物当时的最近有效玩家；
  子弹不追踪、不爆炸，不使用 78 的追踪或 80 的迫击炮资源。
- 普通弹使用原生 `Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab`；
  基础速度 `4`、原生伤害与寿命、Team/Owner 及受击流程保持不变。
- 资源在初始化时异步预载，关闭时释放；每发日志记录目标、位置、角度、速度、
  寿命和 `homing=false`，便于静态核验。
- 19:22 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `F8A5D45612BE885E4092FDA75198C0166D66AC94484D9D0F89A931BA787C69B4`。
- Mono.Cecil 确认精确目标、`Idle -> Moving`、`TargetIsVisible`、普通弹资源、
  非追踪/非爆炸参数、初始化与关闭路径均已编译。
- 本机未启动或操作游戏；正常追击、随机游荡/逃跑抑制和多只同屏待策划实机验收。

## 2026-11-07 19:33 关闭 3B41 系列

- 策划明确确认 `3B41.0-3B41.5` 全部实机验收完毕，并要求关闭整个系列。
- `3B41.2` 的 76 追击起跳普通弹通过验收；旧重型落地与预警方案继续保持回退。
- `3B41.3-3B41.5` 分别关闭：77 有限前导、78 五目标追踪弹、80 近身补盲
  与无上限错开落点均进入已验收状态。
- 已更新对应任务、验证页、决策摘要和交接页；下一阶段不再重复实现或验收
  `3B41` 系列。

## 2026-11-07 20:08 新增 3B42.0 冲刺蜘蛛第一版

- 策划指定新任务 `3B42.0`，范围为全量强化方案表序号 `97/98/99`。
- 表项确认三个目标分别为 `Enemy Dash Spider Big`、`Enemy Dash Spider Medium`
  和 `Enemy Dash Spider Small`；共同方案为锁定直线、地面尘迹、落空侧跳、
  同场最多两只同时冲刺，并按体型区分攻击结构。
- 反编译确认原生 `EnemySpider.AttackRoutine` 已包含预警、刚体冲刺、伤害碰撞体、
  0.5 秒收招和多次攻击循环；本版复用该枚举器，不另写伤害或动画流程。
- Prefab 默认力系数为 97 `0.9`、98 `0.7`、99 `0.5`；预警依次为
  `0.8/1.0/1.2s`，冲刺动作依次为 `0.4/0.3/0.25s`。
- 新增 `EnemySpiderDashMechanic`：
  - 97 单次重冲，力系数 `1.00`、预警 `0.78s`、冲刺 `0.38s`，未命中侧跳，
    结束后至少 `0.6s` 恢复。
  - 98 两段短冲，力系数 `0.72`、预警 `0.55s/0.30s`、每段 `0.22s`，第二段
    最多修正 `20°`，双空后至少 `0.8s` 停顿。
  - 99 单次高速短冲，力系数 `1.12`、预警 `0.68s`、冲刺 `0.18s`，冲刺结束
    无论命中都执行侧跳。
- 共同机制使用锁定方向的双层程序化地面尘迹；冲刺名额在预警结束前取得，
  同场最多两只进入实际冲刺，其余停在预警末端等待。
- 侧跳调用原生 `UnitObject.DoKnockBack(float,...)`，方向通过原生
  `layerToCheck` 圆形投射选择更空的一侧，距离 `0.6-1.0`、持续 `0.18s`。
- 所有临时覆盖在完成、受击中断、禁用、死亡、对象池复用、离战和插件关闭时
  恢复；尘迹实例和材质同步销毁。
- 20:08 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `2DE8C79E1905243716F12A01AF7B2B959888989EC0C983C962F39E79AE9B9576`。
- Mono.Cecil 与 dnSpy 静态确认三个精确目标名、枚举器替换、伤害命中记录、
  参数覆盖、并发协调、侧跳和所有清理入口已编译。
- 本机未启动或操作游戏；尘迹美术、两段节奏、并发等待和窄房间侧跳待策划实机
  反馈，任务保持进行中。

## 2026-11-07 20:41 诊断三档冲刺蜘蛛只移动不攻击

- 策划实机反馈 97/98/99 均只会移动，不进行冲刺。
- 最新 `Player.log` SHA-256：
  `8DB42EEABA3937B036B6505D467B7742FEF7EA336479D893772B3F002948E7B0`。
- 日志确认三个 `EnemySpider` 补丁及 `EnemySpider.AttackRoutine` 均由 Harmony
  安装；生成后没有异常栈，也没有任何 `[3B42.0] Dash attack prepared` 日志。
  因此失败发生在 `AttackRoutine` 启动之前，排除尘迹、侧跳、并发名额和两段
  冲刺参数。
- Prefab 参数复核：97/98/99 为 `wander=1`、`ChanceToPathTowardsPlayer=0.9`，
  原生 `VisionRange` 分别为 `6/3/4`；原生随机移动只选择相对当前位置的
  `4-6/3-5/4` 距离目标，容易长期停在攻击圈外。
- 新增按各自 `VisionRange` 的追击覆盖：攻击圈外每 `0.2s` 把路径重设到玩家
  前方约 `72%` 攻击距离处，进入攻击圈后停止覆盖，交给原生 `ShouldAttack`。
- 增加两秒节流的 `[DEBUG-3b420] Dash spider pursuit` 与
  `[DEBUG-3b420] Attack gate false` 日志，分别证明追击已执行，以及仍未攻击
  时的目标、距离、索敌范围、冷却和初始延迟状态。
- 20:44 修复版 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。插件 SHA-256：
  `5E01E34CA79C78C1A6818126E9197CF446D5B0112D82C1C497812D688A91DA4E`。
- 成品反编译确认 `EnemySpider.Update` Postfix、`ShouldAttack` Postfix、
  追击重设和两条 `[DEBUG-3b420]` 日志均已编译；等待策划复测。

## 2026-11-07 20:48 定位原生攻击距离边界

- 策划第二次实机反馈 97/98/99 仍然没有移动/冲刺。
- 最新 `Player.log` SHA-256：
  `1650B9874B46C906D05FA4DD6F162D313D152B263503084AEEFD27DBC09272D6`。
- 日志确认 `EnemySpider.Update` 和 `EnemySpider.ShouldAttack` 补丁已安装，
  没有与本功能相关的托管异常。
- 97 的门控记录为距离 `6.03`、原生 `VisionRange=6`；98 的记录为
  `3.00-3.06`、原生 `VisionRange=3`。两次记录中目标都是
  `PlayerPrefab(Clone)`，`targetTeam=PlayerTeam`、`attackDelay<0`、
  `attacking=False`，初始延迟也已结束。
- 根因确认：原生 `ShouldAttack` 使用严格 `< VisionRange`；追击和单位分离让
  三只稳定停在攻击圈外数百分之一的位置，所以攻击协程从未启动。
- 修复为仅对 97/98/99 加 `0.6` 格攻击距离容差；其余原生条件继续保留，
  不直接跳过 `ShouldAttack`。追击仅在超过攻击圈加容差时重设路径。
- 20:50 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `1D2CDAC9F26E92ACC5E6E809EA40800C3BC6E0E99F805B684314D42146008091`。
- 成品反编译确认 `ShouldAttack` Postfix 的 `ref bool __result`、0.6 容差和
  命中日志均已编译；等待策划第三次实机复测。

## 2026-11-07 20:53 定位攻击返回值接管失效

- 策划第三次实机反馈 97/98/99 仍然不冲刺。
- 最新 `Player.log` SHA-256：
  `549D50B57ABB12EA3513250C7FF4182B0745BDD9CC42F66111ED1A16D903ECD9`。
- 日志中 97/98 的 `Attack distance tolerance used` 连续每帧出现，证明目标、
  距离、冷却、初始延迟和攻击状态全部满足；但仍然没有
  `[3B42.0] Dash attack prepared`，也没有 `AttackRoutine` 进入记录。
- 根因缩小到 `ShouldAttack` 后置修改返回值没有使原生 `ActiveRoutine` 启动
  攻击，或后续替换枚举器未被调用。当前改为 Prefix 短路：
  `TryClaimExpandedAttack` 成立时直接设置 `__result=true` 并返回 false。
- 在 `AttackRoutine` Prefix 增加两条分流日志，下一次测试可直接确认是
  `StartCoroutine` 没被调用，还是进入后 `ShouldApply=false`/枚举器替换失败。
- 20:54 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `58CB615462C5975FCCF5E385AFBFC9516A3D8D23651292F564F2824DD491BCAA`。

## 2026-11-07 20:57 定位 Prefix 阶段原枚举器为空

- 策划第四次复测仍不冲刺。最新 `Player.log` SHA-256：
  `67ECE30E618FC2C2EEFBBB684601507FDF82531C4CC6F6B5A150FB77D0417CF8`。
- 日志中 `AttackRoutine prefix invoked` 持续出现，均为 `eligible=True`；
  `Dash attack prepared` 仍为 `0`。
- 根因确认：`AttackRoutine` 的 Harmony Prefix 执行时，
  `ref IEnumerator __result` 还没有原生返回枚举器，因此传入
  `RunAttack` 的 `original` 为 null；替身枚举器判断后立即 `yield break`。
  这解释了为什么方法入口日志存在，但任何攻击阶段日志都没有。
- 已将 `AttackRoutinePatch` 从 Prefix 改为 Postfix：先让原生方法返回真实
  枚举器，再把该对象交给 `RunAttack` 包装。原 Prefix 的每帧日志相应取消。
- 20:58 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `FA4683F613FA3D8E609B5F8D38FEAE0C103B56CEF52BEB5A79C06DCB116A1253`。
- 成品反编译确认 `AttackRoutine` 为 Postfix、传入 `original`、
  `RunAttack(__instance, original)` 均已编译；等待第五次实机复测。

## 2026-11-07 21:06 增强 97/98/99 冲刺预警美术

- 策划实机确认 `AttackRoutine` Postfix 修复后，97/98/99 均可正常冲刺；
  核心攻击流程不再是阻塞项。
- 策划反馈原预警只有低透明棕线，不够明显。保持冲刺方向、时长、物理和伤害
  不变，只重做地面危险带。
- 外层由 `0.2→0.08` 增为 `0.62→0.16`，颜色改为高对比暗红；核心由
  `0.045→0.018` 增为 `0.14→0.045`，颜色改为亮橙黄并提高至接近不透明。
- 新增左右两条橙色导向轨、三道按时间依次脉冲的前进箭头、起点脉冲尘圈和
  落点脉冲圈。97/98/99 分别使用更宽、标准和更紧凑的尺寸。
- 所有新增线层仍使用 `Ground` 排序层，排序顺序为外沿 7、轨道/起点 8、
  核心/箭头/落点 9，位于地砖上方且低于攻击 VFX 与单位。
- 21:06 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `8FC2B69CA3F00375616B91DF1B8242AA59C305D3D8E5951ECA59419A940BF1B5`。
- 成品反编译确认两侧轨、三箭头、起终点圈、颜色/缩放动画和完整销毁路径均已
  编译；新美术待策划实机查看。

## 2026-11-07 21:19 关闭 3B42.0 并新增 3B42.1

- 策划明确验收 `3B42.0`；97/98/99 的冲刺、追击、并发限制和增强预警美术
  均通过实机验收，任务关闭。
- 移除前序排障用的 `[DEBUG-3b420]` 日志、攻击门控诊断和后置返回追踪代码；
  保留正常冲刺方向、发射、完成和恢复日志。
- 新任务 `3B42.1` 只处理 97：实际冲刺开始至结束期间发射反向子弹，间隔 `0`。
- 新增 `EnemySpiderBigDashBulletMechanic`，预载
  `Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab`；每次 `TryFire`
  使用本次冲刺角度 `+180°`，从尾部偏移 `0.4` 格生成普通敌方弹。
- 弹体基础速度 `4`，继续乘全局 `ProjectileMoveSpeedMultiplier`；Team、
  Owner、伤害沿用 97 和原生 `Projectile`，追踪与爆炸关闭。
- 在 `EnemySpiderDashMechanic` 的 `DashActive && Kind=Big` 分支逐帧调用，
  无额外计时器或冷却，即 `interval=0`；完成日志记录 `bigBullets` 数量。
- 98/99 不会进入调用分支；非血战不加载、不发射。
- 21:18 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `C76C789A56647B8FBFD067A4515278D0CEB340CECC8EAAA1676B1B1AD14447AC`。
- 本机未启动或操作游戏；反向方向、连续密度、结束停火和 98/99 隔离待策划
  实机验收。

## 2026-11-07 21:27 调整为碰撞体相切与冲刺同速

- 策划要求 97 的反向弹不再按每帧固定发射，而是两个相邻子弹碰撞盒相切；
  子弹速度改为与 97 冲刺速度相同。
- 查询 `ArrowTurrets` Prefab：根节点及可视命中体均为半径 `0.3` 的
  `CircleCollider2D`，方向投影直径为 `0.6`。
- 新弹生成逻辑以碰撞体直径为空间步长：只有 97 尾部与上一发的距离达到一个
  直径时才补发；若单帧空间足够，最多补 `8` 发，保持相邻碰撞盒相切。
- 首弹仍从 97 尾部反向偏移 `0.4` 格生成；后续弹放在上一发沿冲刺方向偏移
  一个碰撞体直径的位置。
- 每发子弹速度直接读取生成时 97 `Rigidbody2D.velocity.magnitude`，不再使用
  固定的 `4` 基础速度，也不乘 `ProjectileMoveSpeedMultiplier`。
- 冲刺状态机在 `BeginDash`/`EndDash` 重置相切弹流；完成日志继续输出
  `bigBullets`。
- 几何模拟：速度 `18`、直径 `0.6`、40 帧，共生成 `40` 发，全部相邻中心距
  最小值/最大值均为 `0.600000`。
- 21:27 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `BF3ECC8212F0CC29E4D0B17857338B70EC53A1C18786BB7903B82F8FADD6513B`。
- 成品反编译确认实际碰撞体直径测量、`0.6` 回退、相切补发、冲刺同速及无全局
  弹速倍率路径均已编译；等待策划实机确认视觉贴合密度。

## 2026-11-07 21:37 修复弹体形变并改为原弹速两倍

- 策划截图显示 97 反向弹变成红色长条和不规则大块。日志 SHA-256：
  `A4440E94A00AF1D09BFECA8FA103BC565252CF0A976C1DFF3BBE72EF25589413`。
- `ArrowTurrets` 自带 `Projectile.Trail`、`LQ_Trail` 和多个子节点
  `TrailRenderer`；其中主拖尾时长 `0.5s`、最小顶点距离 `0.5`，在高速下被
  拉出数十单位长的红色条带。
- 修复为每发子弹生成后立即清空并关闭全部相关拖尾，保留弹核、体积光、伤害、
  Team、Owner 和相切生成位置。
- 策划进一步澄清弹速不跟随 97 冲刺速度，只需将弹体自身默认速度翻倍。
  现已移除 `Rigidbody2D.velocity.magnitude` 采样，改为
  `projectile.Speed *= 2f`。
- 21:37 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `49C298E568276BACF3A70E6F26566E869477FB0F4D4B32102EBD306C8865555E`。
- 成品反编译确认无冲刺速度采样，两倍弹速和全部拖尾关闭路径均已编译；等待
  策划实机确认弹速和弹体外形。

## 2026-11-07 21:42 修复对象池速度残留与体积光叠团

- 策划复测截图显示红色长条消失，但仍残留黄色大亮团，且弹速体感没有翻倍。
- 最新 `Player.log` SHA-256：
  `B01E1635124FD2848FA0BDBAA65C7E8AF5490719DD3F86DD55CF779F086C6A67`。
- 实机日志显示对象池实例生成前 `Speed` 残留为 `0.5/1/2`，旧版
  `Speed *= 2` 因而得到 `1/2/4`，不是稳定的原弹速两倍。
- Prefab 检查确认基准 `Speed=0.5`、`SpeedMultiplier=0.5`，原生有效速度
  `0.25`。现改为从 Prefab 缓存基准值，逐发恢复 `Speed=0.5` 并把
  `SpeedMultiplier=1.0`，有效速度固定为 `0.5`。
- 截图中的黄色亮团来自 `Image/StencilLighting_Volumetric` 子节点；现逐发
  关闭该子节点，保留实际 `Bullet_Core`、碰撞体和伤害。
- 首发日志改为输出 `speed`、`speedMultiplier`、`effectiveSpeed` 和碰撞直径，
  可直接核对有效速度。
- 21:42 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `EE9C2FED5CFB7628F738DA6C8D2099271A1CBDC48FDA298AF63706C201E306DA`。
- 成品反编译确认基准速度恢复、multiplier 固定 `1.0`、体积光关闭和弹核保留
  路径均已编译；等待策划复测。

## 2026-11-07 21:51 强制清零 projectile 旋转状态

- 策划反馈子弹疑似发生旋转。最新 `Player.log` SHA-256：
  `FBE1FD4A1FDACABDBF8A5F293C5155610FEE25BE95C12A4909562E1F123C515E`。
- 新日志确认基准恢复已生效，所有记录均为
  `speed=0.50, speedMultiplier=1.00, effectiveSpeed=0.50`。
- Prefab 默认 `AngleIncrement=0`、`angleNoiseAmplitude=0`、
  `angleNoiseFrequency=0`、`followDirection=false`；但对象池实例可能继承
  其他用途运行时写入的转向状态。
- 修复为每发子弹显式设置 `AngleIncrement=0`、两种角度噪声 `=0`、
  `followDirection=false`、`turningSpeedMultiplier=0`，并在生成时只写入一次
  固定反向角。
- 首发日志新增 `dashAngle` 和 `bulletAngle`，便于核对两者相差 `180°`。
- 21:51 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `093A59A4CADE50D777FD55CBD728DBD4116323212C4218DE6205B67A8AF0B96E`。
- 成品反编译确认全部旋转状态清零和角度日志均已编译；等待实机复测。

## 2026-11-07 21:57 取消弹体父节点 Z 轴旋转

- 策划继续反馈子弹贴图发生问题，不像单纯轨迹。最新日志 SHA-256：
  `877DCDD3C215F9C1C3A8FD50484A3B8983B542A927A3DB6715FECD9FBC6FE2AE`。
- 日志中 `dashAngle` 和 `bulletAngle` 全部严格相差 `180°`，说明飞行角度正确，
  已排除对象池角度增量或方向计算。
- Prefab 层级检查确认 `ArrowTurrets/Image` 本地旋转为约 `-60°` X 轴相机倾向。
  旧版同时写入父节点 Z 轴出弹角，会把该倾斜精灵平面斜投影到相机中，导致
  贴图看起来被压扁、拉斜或旋转。
- 修复为弹体父节点始终使用 `Quaternion.identity`；方向只写入
  `Projectile.Angle` 用于移动，不再旋转视觉层级。
- 21:57 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `D518DAB7778F6C4A4ED2ADC88D15FD1A7650DBEB6D89D7D96E4BC4D184D6AEE5`。
- 成品反编译确认 `Quaternion.identity` 与方向角分离、旋转状态清零路径均已
  编译；等待策划实机截图复测。

## 2026-11-07 22:01 恢复红色拖尾并将弹速提高到 300%

- 策划确认子弹旋转/斜投影问题已解决，但指出红色拖尾特效消失。
- 前序为了排除形变同时关闭了 `Projectile.Trail`、`LQ_Trail` 和所有子
  `TrailRenderer`；现恢复 `Bullet_Tail` 红色拖尾，继续关闭
  `StencilLighting_Volumetric` 体积光。
- 策划要求弹速提高到 `300%`。Prefab 基准有效速度为 `0.25`；当前逐发恢复
  `Speed=0.5`，把 `SpeedMultiplier` 设为 `1.5`，有效速度固定为 `0.75`。
- 弹体父节点继续保持 `Quaternion.identity`，只通过 `Projectile.Angle` 控制
  飞行方向，避免再次出现贴图斜投影。
- 22:01 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `A32801269BAF76F34F66453B7614F349F765085BAC8F83A6AC5502B4423A0A38`。
- 成品反编译确认红色拖尾重新启用、体积光保持关闭、multiplier 使用 `×3`；
  等待策划实机确认拖尾与速度。

## 2026-11-07 22:17 修复双拖尾导致的短折线

- 策划反馈红色拖尾出现异常，日志已排除旋转：`bulletAngle` 始终比
  `dashAngle` 多 `180°`，有效速度稳定为 `0.75`。
- 反编译确认 `Projectile.Trail` 是高质量 `AraTrail`，默认
  `minDistance=0.025`、`timeInterval=0.025`；`LQ_Trail` 是低质量
  TrailRenderer，Prefab 最小顶点距离为 `0.5`。
- 上一版同时强制启用两套拖尾，低质量轨迹在速度 `0.75` 下更新稀疏，造成
  短折线和断裂。
- 当前版只启用 AraTrail，并把采样上限收紧为 `minDistance<=0.025`、
  `timeInterval<=0.02`；LQ_Trail 仅在 AraTrail 不存在时启用。
- 22:17 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`；安装 DLL 与构建产物一致。插件 SHA-256：
  `A25AD1CC43AC3F946DF563E6E59960991988595BC906F4E29E153E4677CC1040`。
- 成品反编译确认高质量拖尾采样限制与低质量拖尾互斥路径均已编译；等待实机。

## 2026-11-07 22:21 将 97 反向弹提高到标准敌弹速度 4

- 策划反馈有效速度 `0.75` 仍然太慢，子弹会长时间滞留并影响难度。
- 参考项目已验证的 76 普通敌方弹流程，将 `ArrowTurrets` 固定为
  `Speed=4`、`SpeedMultiplier=1`，有效速度从 `0.75` 提升到 `4`，约 `5.33×`。
- 相切密度、反向方向、300% 之后确定的红色高质量 AraTrail、父节点单位旋转、
  两倍体积光关闭和生命周期逻辑保持不变。
- 首发日志会输出 `speed=4.00`、`speedMultiplier=1.00`、`effectiveSpeed=4.00`。
- 22:21 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `A103176371C63CCE5973BE36177CD645EE1E54F76A17407E82608BA8558D30FA`。
- 成品反编译确认速度固定为 `4`、乘数固定为 `1`；等待策划实机确认滞留和难度。

## 2026-11-07 22:27 弹速改为 97 当前速度一半

- 策划要求利用 97 冲刺过程中的速度变化，让弹幕产生快慢层次。
- 移除固定 `Speed=4`，每发子弹生成时读取 97 当前
  `Rigidbody2D.velocity.magnitude`，设置 `Speed=dashSpeed*0.5`、
  `SpeedMultiplier=1`。
- 相切空间密度、反向角、高质量 AraTrail、父节点单位旋转和体积光关闭保持。
- 首发日志新增 `dashSpeed`，并继续输出实际 `speed`、`speedMultiplier` 和
  `effectiveSpeed`。
- 22:27 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `923A1B6F03C5CC1DFED728E35577D03F827B39D65B2EE2A6E270E779CE6F9DEF`。
- 成品反编译确认逐发冲刺速度采样和 `×0.5` 路径均已编译；等待实机验收。

## 2026-11-07 22:31 回退动态弹速到固定 Speed=4

- 策划明确否决动态弹速，要求回退到上一版固定速度方案。
- 移除 `Rigidbody2D.velocity.magnitude` 读取和 `×0.5` 计算，恢复
  `projectile.Speed=4`、`projectile.SpeedMultiplier=1`。
- 相切密度、反向角、高质量 AraTrail、父节点单位旋转、体积光关闭等其余修正
  保持不变。
- 22:31 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `A103176371C63CCE5973BE36177CD645EE1E54F76A17407E82608BA8558D30FA`。
- 成品反编译确认不存在冲刺速度采样，固定 `Speed=4`、multiplier `1` 已恢复。

## 2026-11-07 22:39 新增 3B42.2 调整 98 机动性与双空恢复

- 策划反馈 98 中型冲刺蜘蛛机动性过高，且第二段空撞后的停顿窗口太短。
- 98 在攻击圈外由 MOD 追击时，将 `UnitObject.maxSpeed` 临时乘以 `0.82`；
  进入攻击圈或开始攻击时恢复原值，`SpeedMultiplier` 保持原生状态。
- 98 第一段冲刺力从 `0.72` 降为 `0.60`；第一段完成后，第二段攻击力降为
  `0.50`，继续保留第二段最多 `20°` 的有限修正。
- 98 两段都未命中后的恢复从 `0.8s` 提升到 `1.2s`。
- 新增追击速度覆盖状态，并在攻击开始、完成、受击中断、禁用、死亡、对象池
  复用、离战和插件关闭时恢复。
- 22:39 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `ADCDC5C4904319D7D82245E9FAABCD0FC59CE9C6977313BD950ECDCA04D4045E`。
- 成品反编译确认 `0.82/0.60/0.50/1.2s` 和全部恢复入口均已编译；等待实机。

## 2026-11-07 22:48 对齐 98 第二段冲锋与预警长度

- 策划反馈 98 第二段冲锋长度与地面预警不一致。
- 根因是第二段冲刺力已从 `0.72` 降到 `0.50`，但预警长度仍按玩家距离计算，
  没有随攻击力变化。
- 每段冲刺现在记录起点和实际结束位置；第二段预警长度使用第一段实际位移乘
  `MediumSecondDashForce / MediumDashForce = 0.50 / 0.60 = 0.833333`。
- 第二段预警最小长度由通用 `1.8` 放宽到 `0.75`，允许正确显示较短冲锋。
- 新增 `[3B42.2] Medium second telegraph matched` 日志，记录第一段位移、力系数
  比和最终预警长度。
- 22:48 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `23B38F96FA4CE5B9E905415EDF2B4A346038A17010BFBB31DB2ED851C328F7D1`。
- 成品反编译确认实际位移记录、`0.833333` 缩放和第二段预警日志均已编译；
  等待策划实机确认长度。

## 2026-11-07 23:01 新增 3B42.3 98 每段冲刺单发反向弹

- 策划要求 98 新增与 97 相同的子弹，但每次冲刺只发射一颗。
- 在共享弹体机制中新增 `TryFireSingle`；它与 97 使用相同的 `ArrowTurrets`、
  `Speed=4`、反向角、Team/Owner、高质量红色 AraTrail、单位父节点旋转和
  体积光关闭。
- 98 在每个 `BeginDash` 调用一次 `TryFireSingle`；第一段和第二段各一发，
  完整两段攻击最多两颗。
- 97 仍使用逐帧 `TryFire` 相切连射路径；99 不发射。
- `MechanicState` 新增 `MediumDashBulletCount`，冲刺完成日志新增
  `mediumBullets`。
- 23:01 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `BC562008D0B376585E22AFDF84C6388786F33A9DC86B4D1CB60D0FD265FFE4B4`。
- 成品反编译确认 98 单发调用入口和记录路径已编译；等待实机验收。

## 2026-11-07 23:05 删除 99 冲刺结束侧跳

- 策划认为 99 冲刺后的侧跳不明显且效果不好，要求删除。
- 将 `FinishDash` 侧跳条件从 `!wasHit || Kind==Small` 改为
  `!wasHit && Kind!=Small`。
- 99 现在命中或未命中都不执行侧跳；97/98 未命中后的侧跳保持不变。
- 99 的冲刺力、预警、时长、伤害和冷却未修改。
- 23:05 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `D39B4866DED3EE789F1F8E5A107FBE335157AC0CE4F8DCF5BE27B33ED021A7D6`。
- 成品反编译确认 `!wasHit && Kind != Small` 条件已编译；等待实机确认。

## 2026-11-07 23:07 扩展为删除全部冲刺蜘蛛侧跳

- 策划确认侧跳视觉上没有效果，要求全部删除，不再只限 99。
- 删除侧跳距离、时长常量，`ApplySideHop`、`GetClearance` 和 `FinishDash`
  中的侧跳调用；完成日志移除 `sideHop` 字段。
- 97/98/99 冲刺命中或未命中均不再产生侧向位移；命中和空撞结果仍用于恢复、
  连续空撞计数和攻击节奏。
- 三种蜘蛛的冲锋力、预警、持续时间、伤害和冷却不变。
- 23:07 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `321368DA5C5F3DA31C16E07957EAC6A6849AC6C9B3A30900C951574C5B761335`。
- 成品反编译确认侧跳实现和相关符号已完全移除；等待实机确认冲刺终点。

## 2026-11-07 23:14 新增 3B42.5 预警与实际冲锋距离对齐

- 策划反馈 97/98/99 的预警线落点和实际落点都不符合，其他功能正常。
- 最新日志 SHA-256：
  `198A048506625CBB1D1773A276025BC66E542A4223EE21189E57D251C8C64EC7`。
- 旧预警按玩家距离 `+0.8` 计算，与固定冲量冲刺没有对应关系。日志中 98
  第一段实测位移约 `2.97`；旧第二段预警约为 `2.48`。
- Prefab 刚体确认三者均为 `mass=1`、`linearDrag=10`、`gravityScale=0`。
- 新 `PredictDashDistance` 使用 `2500 × AttackForceModifier / mass ×
  fixedDelta` 作为初速，按 `1-linearDrag×fixedDelta` 衰减，累计实际物理位移，
  并乘 `0.93` 校准系数。
- 98 第一段攻击力改为真正写入 `0.60`；第二段继续 `0.50`，预警用第一段实测
  位移乘 `0.833333`。99 最大预警长度从 `3.2` 提高到 `5`，避免截短。
- `Dash completed` 日志新增 `distance=` 实际中心位移，便于实机对照。
- 23:14 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `7C56CC50AF20049EA1DDCD4CC7AF11F0FA079B747E6062C4F70D115EDC743F9E`。
- 成品反编译确认预测公式、`0.93` 校准、三种长度上限和实际距离日志均已编译；
  等待实机验收。

## 2026-11-07 23:16 关闭 3B42 系列并压缩交接

- 策划确认当前表现可以，要求收尾整个 `3B42` 系列并压缩交接文档。
- `3B42.0-3B42.5` 全部改为策划实机验收关闭：
  - 3B42.0：97/98/99 冲刺、追击、并发、预警美术。
  - 3B42.1：97 反向相切连射、固定速度 4、高质量红色拖尾。
  - 3B42.2：98 追击与两段冲刺机动性、双空恢复。
  - 3B42.3：98 每段冲击一颗反向弹。
  - 3B42.4：97/98/99 全部删除侧跳。
  - 3B42.5：三种冲刺预警按物理位移预测。
- 更新任务状态、验证页、长期决策和 HANDOFF；`HANDOFF` 压缩为系列结论、
  当前构建、剩余风险与发布前回归入口。
- 不重新构建：最终组合 Release 仍为 2026-11-07 23:14，插件 SHA-256
  `7C56CC50AF20049EA1DDCD4CC7AF11F0FA079B747E6062C4F70D115EDC743F9E`。

## 2026-11-08 00:05 实现 3B43.0 跳跃蜘蛛落地节奏

- 策划新增 `3B43.0`：101/102/103 的落地冷却动画时间分别缩短
  `10%/20%/30%`，落地预警时间分别缩短 `10%/25%/40%`。
- 映射确认 101/102/103 分别为 `Enemy Jump Spider Big/Medium/Small`。
- Prefab 与原生 IL 检查确认三者当前均为 `AttackDuration=1.00`、
  `SignPostAttackDuration=0.50`；前者控制攻击/落地动画阶段，后者控制预警。
  原版后续还有共享 `0.5s` 收尾，本次没有修改。
- 新增 `EnemySpiderJumpTimingMechanic`，精确匹配三个 Prefab 并应用：
  - 落地动画：`0.90/0.80/0.70`。
  - 预警：`0.90/0.75/0.60`。
- 实现使用实例级会话编号，防止对象池复用或受击中断后，旧协程延迟结束覆盖
  新一次攻击的临时时长；攻击完成、受击、禁用、死亡、离战和插件关闭均恢复。
- 00:04 Release 构建成功，插件与 patcher 均 `0 warnings / 0 errors`；安装
  DLL 与构建产物一致。插件 SHA-256：
  `29F2D76D5DCFA090470BB3F8D7A8F3EBA4BFC879031EE1E831FE0C9191DA5E25`。
- 成品反编译确认精确名称、两组倍率和全部生命周期补丁均已编译；等待策划
  使用 `spawn 101/102/103` 做实机验收。
- 策划反馈零点几秒的差异无法靠感官可靠判断，要求增加日志证据。
- 新增 `[3B43.0-TEST]` 三段日志：
  - `attack begin`：序号名称、配置预警、配置落地动画和共享恢复值。
  - `warning ended`：配置预警、实际预警耗时和差值。
  - `attack ended`：实际预警、落地加共享恢复、整套攻击耗时及对应预期值。
- 00:08 Release 重新构建成功，插件与 patcher 均 `0 warnings / 0 errors`；
  安装 DLL 与构建产物一致。插件 SHA-256：
  `D976C715D64C80DC022E7E6B148FD4030750C0433A6E9C875924B59A7CAE21F5`。
- 成品反编译确认三类测试日志均存在；等待策划提供实机日志。

## 2026-11-08 00:14 首次检查 3B43.0 实机日志

- 最新 `Player.log` SHA-256：
  `F5803304271F41262A579406069E33DA28314A3791C4864138D16BA6C89DD69E`。
- 日志确认插件初始化正常，101/102/103 均成功生成，且
  `EnemySpider.AttackRoutine` 补丁已由 Harmony 安装。
- 101 在 `52.552s` 被锤重击秒杀；102 先受一次普通伤害，随后在 `67.558s`
  被锤重击秒杀。两者都没有先执行完整跳跃攻击。
- 103 已生成，但日志中没有进入 `EnemySpider.AttackRoutine` 的测试记录。
- 本次没有任何 `[3B43.0-TEST]` 实测行，只有 3B43.0 初始化日志，因此测试
  无效；需要停止攻击目标并等待其完整出手后复测。

## 2026-11-08 00:19 第二次 3B43.0 实机仍未进入攻击

- 第二次 `Player.log` SHA-256：
  `2A4EB4053ECB5623A6B2E84AC21643357D3A7913DC7FF57A9D6C587FCD031BFB`。
- 101/102/103 均已生成；101 位于 `(993.33,999.79)`，后续三只持续输出
  `No need pathfinding` 游走记录，但没有 `[3B43.0-TEST]`。
- 反编译确认原生 `EnemySpider.ActiveRoutine` 只有在 `GameManager.RoomActive`
  时循环，当前帧再经 `ShouldAttack()` 决定是否启动 `AttackRoutine()`；
  现有日志没有记录这些门控字段。
- 新增实例级节流 `[3B43.0-TRACE] attack gate`，每秒记录房间激活、血战门控、
  目标及阵营、距离、视野、攻击延迟、攻击/眩晕状态和状态机。
- 00:19 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `87716004B17DB1841845FF325AC2B6A74EE964BD255D030EBAFE75C23AD72812`。
- 成品反编译确认 TRACE 字符串与 `EnemySpider.Update` Postfix 均已编译；
  等待策划重启游戏后单独生成 101 收集门控日志。

## 2026-11-08 00:26 定位并修正 EnemySpiderJump 拦截错误

- 第三次 `Player.log` SHA-256：
  `B93CFF79B30AB5FFB7F5DD3E1465A8E30BBCE19C73C25CC0630869D62EDC35F9`。
- TRACE 显示 101 的 `roomActive=True`、目标为玩家、距离进入视野、攻击延迟
  为零，并连续三轮进入 `Attacking`；但没有任何 `[3B43.0-TEST]`。
- 反编译确认三个目标使用派生类型 `EnemySpiderJump`，并重写
  `AttackRoutine`。首次实现只补丁基类 `EnemySpider.AttackRoutine`，因此
  没有进入缩放包装器。
- `EnemySpiderJump.AttackRoutine` 实际字段为：
  - `slamCooldown=2.70s`：冲击后的落地冷却；
  - `slamInAirDuration=2.00s`：其中 `(时长-1)/2=0.50s` 是指示器等待段；
  - `slamLandDuration=0.50s`：落地动画。
- 修正版改为补丁 `EnemySpiderJump.AttackRoutine`，通过私有字段引用读取并
  临时设置上述字段：
  - 落地冷却 `2.43/2.16/1.89s`；
  - 可见预警 `0.90/0.75/0.60s`；
  - 落地动画保持 `0.50s`。
- 预警实现保留第一段 `0.50s` 空中前摇，只在指示器出现后重设
  `slamInAirDuration`，使可见预警总时长符合目标，并在攻击结束恢复。
- 00:26 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。安装
  DLL 与构建产物一致。插件 SHA-256：
  `B1D8E1E6D373B0BD466BD776639C0FFCF3EF8DBFD91342605365776CD190D16F`。
- 成品反编译确认 `HarmonyPatch(EnemySpiderJump,AttackRoutine)`、三档数值和
  测试日志均已编译；等待策划实机收集耗时。

## 2026-11-08 00:29 3B43.0 修正版实机数值通过

- 最新 `Player.log` SHA-256：
  `6EC36775C32E69D08F1C7D705187F07C136CDC30025DF0796F3049EEA375768E`。
- 101/102/103 均命中 `EnemySpiderJump.AttackRoutine`，配置值正确应用并输出
  完整 TEST 日志。
- 首轮完整攻击结果：
  - 101：可见预警 `0.896s`（预期 `0.900s`），总时长 `4.915s`
    （预期 `4.930s`）。
  - 102：可见预警 `0.746s`（预期 `0.750s`），总时长 `4.494s`
    （预期 `4.510s`）。
  - 103：可见预警 `0.589s`（预期 `0.600s`），总时长 `4.076s`
    （预期 `4.090s`）。
- 第二轮连续攻击继续得到 102 `0.745s`、103 `0.597s`、101 `0.896s`，
  证明倍率没有累计缩短；每次攻击结束均恢复 `slamInAirDuration=2.0`、
  `slamCooldown=2.7`。
- 测试退出时正在攻击的 102 记录 `reason=disabled` 并恢复，生命周期清理生效。
- 日志异常总数为 `116`，全部属于已知
  `SkeletonAnimationLODGlobalManager.Update()` 噪声，3B43.0 业务异常为 `0`。
- 数值和生命周期验证通过；等待策划确认实际预警与落地手感后决定验收。

## 2026-11-08 00:45 验收 3B43.0 并实现 3B43.1

- 策划明确验收 `3B43.0`，任务关闭；101/102/103 的落地冷却、可见预警、
  连续攻击和离战恢复全部通过。
- 移除 `EnemySpiderJumpTimingMechanic` 内全部 TEST/TRACE 诊断日志和 Update
  门控补丁，保留已验收的时长缩放与生命周期恢复。
- 新任务 `3B43.1` 只处理 101：
  - 离地时在起跳位置留下原生 `Bomb.prefab`，清零随机移动速度；
  - 落地伤害碰撞开启时发射 `12` 发原生 `ArrowTurrets`，每 `30°` 一发，
    固定速度 `4`，不追踪、不爆炸；
  - 每次攻击最多一颗炸弹和一轮弹幕。
- 新增 `EnemySpiderJumpBombRingMechanic`，使用原生 Bomb/Projectile 私有字段
  引用，记录本机制炸弹和弹幕，并在离战/插件关闭时清理。
- 00:45 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。安装
  DLL 与构建产物一致。插件 SHA-256：
  `2634F49710D366E4E11995F307FAA473711F65893C60DE39C21FBB76BB0199CA`。
- 成品反编译确认新机制、两个资源地址和清理补丁均已编译；3B43.0 临时日志
  字符串数量为 `0`。3B43.1 尚未实机。

## 2026-11-08 00:51 验收 3B43.1 并实现 3B43.2

- 策划明确验收 `3B43.1`，任务关闭；101 的起跳炸弹、落地 12 发环形弹幕、
  单次触发与离战清理满足要求。
- 新任务 `3B43.2` 只处理 102：
  - 落地伤害碰撞开启的同一帧读取 `TargetEnemy.transform.position`；
  - 向该当前位置发射一发原生 `ArrowTurrets`，固定速度 `4`；
  - 关闭追踪、转向和爆炸，每次攻击最多一发。
- 新增 `EnemySpiderJumpLandingShotMechanic`，拥有独立逐攻击状态、子弹跟踪
  `Projectile.OnDisable` 清理及离战/插件关闭清理。
- 3B43.2 已挂入真实 `EnemySpiderJump.AttackRoutine` 的逐帧观察路径，不影响
  101/103。
- 00:51 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。安装
  DLL 与构建产物一致。插件 SHA-256：
  `E84A53ADA72C97AB9A9AB724AFC0E95FF4FF876BD50591688ABD240293E2DBB7`。
- 成品反编译确认 102 机制与清理补丁；等待策划实机。

## 2026-11-08 00:58 验收 3B43.2 并修复 3B43.3 冷却动画强切

- 策划明确验收 `3B43.2`，任务关闭；102 落地单发当前位置瞄准弹满足要求。
- 策划反馈 3B43.0 缩短冷却后，冷却动画会被强行中断并提前切回 Idle。
- 反编译确认原生冷却计时使用 `Time.deltaTime * Spine.timeScale`：
  - 仅加速 Spine 会再次缩短实际冷却；
  - 必须同时临时恢复原生 `slamCooldown` 抵消计时倍率。
- `EnemySpiderJumpTimingMechanic` 在落地 0.1 秒伤害窗口关闭后开始冷却动画
  加速，Spine 倍率分别为 101 `1.111111x`、102 `1.25x`、
  103 `1.428571x`。
- 加速期间 `slamCooldown` 使用原生 `2.7s`，所以实际冷却仍为
  `2.43/2.16/1.89s`，不产生二次缩短。
- 攻击完成、受击、禁用、死亡、池复用、离战和关闭时恢复原 `Spine.timeScale`
  与冷却字段。
- 00:58 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。安装
  DLL 与构建产物一致。插件 SHA-256：
  `BAD9B5CDCCE4B506E3CCFC72C6D1D9E99055DD8E0A7B2E1BDB096588D776C74A`。
- 成品反编译确认 `ApplyCooldownAnimationSpeed` 和 3B43.3 日志已编译；等待
  策划实机确认动画完整性与节奏。

## 2026-11-08 01:11 验收 3B43.3 并修复 3B44.0 Shooter 首次射击崩溃

- 策划明确验收 `3B43.3`，任务关闭。
- 新问题：104/105/106 在测试房生成后播放一次射击动画，随后永久待机。
- 现有日志 SHA-256：
  `F6117CD99DC9CCD7D3B3AEC0B1E5C2069D4F9DF40EC4847BF17F6901C0FED3EB`。
- 三者各出现一次
  `EnemySpiderShooter+<ShootIE>d__14.MoveNext [0x00177]` 空引用。
- IL 确认 `0x00177` 为
  `BiomeGenerator.Instance.CurrentRoom.generateRoom.transform`。测试房链为空，
  异常发生在 `ProjectilePattern.Shoot` 前；后续冷却、清目标、回 Idle、恢复
  方向和设置下次射击均未执行。
- 新增 `EnemySpiderShooterSafeParentMechanic`，只对 104/105/106：
  - 正式地牢对象链有效时返回原房间 Transform；
  - 测试房链缺失时回退到射击者父节点/自身。
- Transpiler 只把原生父节点构造的四条 IL 改为
  `ldloc.1 + ResolveProjectileParent + 3×nop`，保持 `ProjectilePattern.Shoot`
  参数栈不变。
- 增加临时 `[DEBUG-3b440]` 父节点解析日志，验收后清理。
- 01:11 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。安装
  DLL 与构建产物一致。插件 SHA-256：
  `8EC6F255B4EE65EC8D4C4B18F5D68D8232C3387930F3381CF5C679B83FE1FE4C`。
- 成品反编译确认 Transpiler 入口与辅助方法；等待策划验证连续射击和移动。

## 2026-11-08 01:16 3B44.0 修复后日志通过

- 最新日志 SHA-256：
  `6602563C3D7548260A486BD434DDC17A2B9874D95AE02DB0048DD2FAC1F97CC2`。
- 104/105/106 安全父节点解析分别为 `49/35/14` 次，均从测试房缺失状态
  回退到 `3BMod Spawned Enemies`，证明三只 Shooter 持续进入射击循环。
- `EnemySpiderShooter+<ShootIE>` 栈帧为 `0`。
- 日志异常总数为 `164`，全部来自既有
  `SkeletonAnimationLODGlobalManager.Update()` 噪声；其他异常块为 `0`。
- 修复后的连续射击和无业务异常已确认；等待策划确认移动观感并决定验收。

## 2026-11-08 01:25 验收 3B44.0 并实现 3B45.0 安全距离

- 策划明确验收 `3B44.0`，任务关闭；临时 `[DEBUG-3b440]` 日志已移除。
- Prefab 核对确认 104/105/106 均为 `VisionRange=6`、
  `minDistanceToShoot=1`；104 原生 flee，105/106 原生 wander。
- 新任务 `3B45.0` 使用共同安全区 `2.75-5.25` 格：
  - 过近或过远时通过原生 `givePath` 移动到距玩家约 `4.0` 格；
  - 每 `0.2s` 最多刷新一次路径；
  - 进入安全区清除本机制额外路径/速度；
  - 仅在血战、战斗房、玩家目标、非攻击和 `Idle/Moving` 时启用。
- 新增 `EnemySpiderShooterDistanceMechanic`，精确覆盖 104/105/106，
  并纳入禁用、死亡、池复用、离战和插件关闭清理。
- 加入临时 `[DEBUG-3b450]` 距离/模式日志，验收后移除。
- 01:25 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。安装
  DLL 与构建产物一致。插件 SHA-256：
  `B748B15FB36729D5C4E51BD313DA9E82EB543EE0A6F51F5EED4DD57F37DE4AAA`。
- 成品反编译确认距离协调器和生命周期补丁；等待策划实机。
- 为避免原生 `ActiveRoutine` 在 Update 后覆盖路径，协调补丁改挂在
  `EnemySpider.LateUpdate`；01:27 重新构建并更新为 `B748B15F...`。

### 2026-11-08 01:32 修复 3B45.0 边界抖动和持续移动

- 首次实机日志 SHA-256：
  `0F8561AAFD831CD3E5D1F592439B9E79B16B9D39D9B3105E347A6F9C8DF34B97`。
- 日志显示三只 Shooter 在 `2.74-2.76` 或 `5.24-5.26` 间每帧切换
  `Reposition/Hold`；原生 wander/flee 又持续把状态改回 `Moving`，无法射击。
- 修正：
  - `Reposition` 进入安全区改为 `3.25-4.75` 才退出，增加滞回；
  - Hold 时每帧清路径/速度并把状态保持 Idle；
  - Hold 时 Prefix 抑制原生 `EnemySpider.GetNewTargetPosition` 和 `Flee`。
- 01:32 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `6412E232284D0CC703406FAF931A5876F81A534FA766E83AFF448DF22CF5C775`。
- 成品反编译确认 `LateUpdate`、`GetNewTargetPosition`、`Flee` 补丁；等待
  策划复测。

### 2026-11-08 01:52 按审批方案重写 3B45.0 自然游荡

- 第二次实机反馈：墙角持续逃跑卡住、精准停在安全阈值、缺少安全区游荡。
- 距离逻辑重写为五状态机：`Reposition`、`WanderMove`、`WanderHold`、
  `WanderMove` 循环和 `Pinned`。
- 安全区游荡目标改为玩家周围 `3.0-4.8` 格随机点，每次到点停留
  `0.6-1.2s`；原生射击可在此期间启动。
- 后撤/接近候选点使用 12 个角度扇区及墙体 CircleCast；全失败进入
  Pinned，每 `0.8s` 重试，不在墙角逐帧撞墙。
- 路径只在换点、玩家移动超过 `0.75` 格或连续 `0.4s` 无进度时重算。
- 01:52 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `DEB7DD0B5F11F93A5953629EDBB0424E62877F37F69D383DCF0730B2973720A9`。
- 成品反编译确认新状态机、`LateUpdate`、`GetNewTargetPosition`、`Flee`
  和生命周期补丁；等待策划体验。

### 2026-11-08 01:59 3B45.0 验收关闭并整理复用模块

- 策划确认自然安全区游荡、墙角脱困和安全距离射击方案通过，任务关闭。
- 移除全部 `[DEBUG-3b450]` 日志；01:59 Release 构建成功，插件与 patcher
  均 `0 warnings / 0 errors`。插件 SHA-256：
  `7239913705C5AA335D6BE3110A3A64A13545D66B6E6766D185FBB22C4D6BD75D`。
- 新增 `docs/specs/enemy-safe-distance-controller.md`，记录五状态机、
  距离/游荡/墙角参数、LateUpdate 与原生 wander/flee 抑制的接入要求、
  生命周期清理及新远程敌人复用步骤。

## 2026-11-08 02:28 实现 3B46.0 蜘蛛死亡孵化链

- 策划新增需求：97 死亡留下蛋并孵出 98，98 继续孵出 99；同一规则应用于
  101/102/103 与 104/105。
- 蛋血量取下一阶段敌人当前初始化最大生命值的 `50%`，孵化时间为 `3.0s`
  游戏缩放时间；孵化前破坏蛋则取消。
- 核对 Addressables catalog：游戏包含原生
  `BreakableSpiderEgg_SkeletonData.asset`，并确认五个下一阶段 Prefab 键。
- 反编译确认 `Health.OnDieAny` 在真正死亡流程中、对象销毁前触发，可作为
  统一死亡入口。
- 新增 `EnemySpiderEggDeathChainMechanic`：
  - 精确映射 97->98、98->99、101->102、102->103、104->105；
  - `ConditionalWeakTable` 保证每只受害 `Health` 只生成一个蛋；
  - 预载并缓存原生蛋 Spine 与五个目标 Prefab；
  - 死亡时隐藏实例化目标 Prefab，读取初始化后的 `totalHP`，蛋血量取其一半；
  - 使用原生 `Health`、`CircleCollider2D`、`Rigidbody2D` 和 `ShowHPBar`；
  - 3 秒后激活同一隐藏目标；破蛋、离战、插件关闭和销毁时清理隐藏目标；
  - 蛋与隐藏敌人的排序层/顺序沿用死亡敌人。
- 将模块接入 `Plugin` 初始化/关闭和 `BloodyBattleDifficulty` 离战清理。
- 02:28 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。安装
  插件与构建产物 SHA-256 一致：
  `0ED3CBC3745F0776C002D7A319BD354DFB49994B38216101B1EF4998A7E241C5`。
- patcher SHA-256 保持
  `FA0807A8AA476B5A044837FAA58B75DDAA6BD1E1BBFA11D9CE888EBEECBCA072`。
- 成品反编译确认五条映射、原生蛋资源、3 秒常量、半血、孵化、破蛋和清理
  入口均已编译。
- 当前未启动游戏；等待策划实机验证蛋外观、血量、3 秒计时、五条链和清理。

## 2026-11-08 02:53 修复 3B46.0 蜘蛛蛋空白视觉并增加血量日志

- 策划首次实机确认蛋可以正常孵化；97->98->99、101->102->103、
  104->105 日志均出现。
- 首次实机问题：蜘蛛蛋没有贴图、没有动画，画面空白，只剩血条。
- 首次实机日志 SHA-256：
  `CC77C50D8C67CB004CA15584FA63276E2A2DED361D34FEC574ECE479C7968461`。
- 日志中五条链的 `eggHP/nextHP` 分别为 `5/10`、`5/10`、`5/10`、`5/10`、
  `12/24`；孵化耗时均为 `3.001-3.003s`。
- 根因修正路线：原实现只加载 `SkeletonDataAsset` 后手工组装 Spine 对象，
  未复用原生 Prefab 已绑定的完整材质/动画实例。
- 改为加载原生房间 Prefab 键
  `7754119c0e64245479fc392c678c3a94`，在隐藏 staging 层级中提取
  `Spine GameObject (BreakableSpiderEgg)`，保留其原生变换、材质和动画，
  再设置死亡敌人所在排序层。
- 增加 `[3B46.0-HP]` 日志，记录蛋血量、下一阶段最大血量、50% 比例和
  当前 `DataManager.EnemyHealthMultiplier`。
- 增加临时 `[DEBUG-3b460]` 日志，记录原生蛋的材质、Shader、网格顶点、
  相机层掩码、排序层、动画和局部变换；复测通过后移除。
- 02:53 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `91C2E445479C4C65AAFFECDDCB5701E38C80D7B179CCE69EE633E674AD737031`。
- 未启动游戏；等待策划复测贴图、动画、破蛋、五链和清理。

## 2026-11-08 03:05 修复 3B46.0 锤击后蛋立即消失并补充动画

- 策划最新实机确认：切换难度时蛋消失；这符合既有“离开血战立即清理”规则，
  其他主要功能正常。
- 最新日志 SHA-256：
  `10EE34358B56ACF9CA39A1B4AE9EB4BD7CF114DA9F7DC03AE506E676139B942C`。
- 日志确认锤击击杀后确实执行了 spawned/ready，但蛋在 `0.020-0.027s` 即被
  同一锤击的残余碰撞再次命中并 destroyed，因此视觉上像没有生成蛋。
- 修复：
  - 蛋出生后获得 `0.15s` 原生 invincible 免伤窗口；
  - `EnemySpider.OnEnable` 清除对象池复用实例的死亡声明；
  - 破坏和孵化不再依赖 `Health.DestroyOnDeath` 的同帧销毁；
  - 优先使用原版 hatch/emerge/spawn/birth 动画，缺失时使用原版 `break`；
  - 孵化时先激活下一阶段敌人，播放破壳动画后再销毁蛋视觉，不延迟出怪时刻。
- 增加 `[DEBUG-3b460]` 日志记录出生免伤结束、动画名、动画时长和全部动画名。
- 03:05 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `13C74E2952614E4F126A249366F2B7E62912F241B1A768B4FAC6621C40A155FD`。
- 未启动游戏；等待策划重启游戏后复测锤击、孵化和破蛋动画。

## 2026-11-08 11:57 修复 3B46.0 蛋动画未生效

- 策划复测确认锤击后蛋不再被同一次攻击立即打碎，出生免伤修复有效。
- 新问题：蛋没有可见破壳/死亡动画，仍以待机动画等待后消失。
- 动画失败日志 SHA-256：
  `5A860C44FB6848082AC74CDF46F6315EB4A618F0A0FFCC131886A74AA2D1D25A`。
- 日志显示动画查找和时长计算正常：`name=break, duration=1.111s`；因此根因
  是动画轨没有强制重新应用，而不是动画不存在。
- 修复：
  - 启动动画前 `ClearTracks`；
  - `Skeleton.SetToSetupPose()`；
  - 重新设置非循环动画；
  - 立即 `SkeletonAnimation.Update(0f, true)` 应用首帧。
- 孵化动画改在 `3.0s - 1.111s` 左右启动，3 秒时激活下一阶段敌人并结束
  破壳；破坏动画仍从破蛋时刻完整播放后再销毁。
- 11:57 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `B801526DBB3AB0EDB97002E685F79FA5354A5DD6454DB044DFB5AB93F4D34BD8`。
- 未启动游戏；等待策划复测可见动画。

## 2026-11-08 12:07 复用原生蜘蛛巢 spawn/破蛋表现

- 策划复测 11:57 版本后仍无破壳/死亡动画，排除了单纯 Spine 轨重播问题。
- 反编译 `BreakableSpiderNest` 确认原生表现：
  - 孵化字段 `spawnAnimation='spawn'`；
  - 在巢位置实例化 `spawnParticle`；
  - 孵化敌人 Spine 播放 `spawn` 后接 `idle`；
  - 破蛋碎片由 `SpawnParticlesOnDeath.OnDie` 生成。
- 修复从原生房间 Prefab 提取完整 `BreakableSpiderNest` 视觉组，禁用自动
  刷怪、原生 Health、collider、HP bar 和 Update，但保留原生序列化引用。
- 孵化时实例化原生 spawn 粒子并播放敌人 spawn 动画；破坏时反射调用原版
  破蛋粒子流程。蛋自身的 break 轨仍保留，但不是唯一表现来源。
- 12:07 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `9E99C3422296104B4A542421F745E25EA50562B9C605A3C1A2E0F172EDF9882F`。
- 未启动游戏；等待策划复测原生 spawn 粒子、敌人 spawn 动画和破蛋碎片。

## 2026-11-08 12:12 缩短 3B46.0 破蛋视觉生命周期

- 策划实机验收破壳出生动画，五条链均正常。
- 破坏蛋后仍会残留：日志显示原生碎片粒子已成功触发，但随后仍播放
  `break` 并等待完整 `1.111s` 才销毁蛋根对象。
- 破蛋残留日志 SHA-256：
  `EFD171D745BAD619BE01AE17B0F768DB6C21D5642FC5D394110288369363DE74`。
- 修复：原生 `SpawnParticlesOnDeath.OnDie` 成功后立即隐藏蛋体全部 Renderer
  并销毁蛋根对象；粒子是独立实例，继续正常播放。只有粒子调用失败时才使用
  最多 `0.20s` 的动画后备。
- 孵化破壳流程保持不变，不重新打开已验收部分。
- 12:12 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `5F07DDA8BBD9764A0E96171DC15A222BCBC354A3EFD0A2BA298FD5B07176E0BF`。
- 未启动游戏；等待策划复测破坏瞬间蛋体消失和连续清理。

## 2026-11-08 12:17 恢复 3B46.0 孵化期持续循环颤抖

- 策划验收破壳出生动画和破坏碎片效果；新反馈为孵化期只颤抖一次。
- 核对原版：蛋 Prefab 序列化为 `_animationName='break'`、`loop=1`；
  `BreakableSpiderNest.Update` 只处理冻结时的 `timeScale`，孵化前不改写蛋
  动画。因此原版在整个等待期持续循环颤抖。
- 问题来自当前实现曾在孵化前把 `break` 设置为非循环，导致动画只播放一次。
- 修复：
  - 蛋准备完成后立即循环 `break`；
  - 使用 `ClearTracks + SetToSetupPose + loop=true`；
  - 蛋 Spine `timeScale` 固定为 `1`；
  - 3 秒时仍由已验收的 spawn 粒子和敌人 spawn 动画完成出怪。
- 12:17 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `198E8B31DD373AE0DE707F3DF4C578BE7B8E324B535AF5682BD3DE7EEF532187`。
- 未启动游戏；等待策划复测持续颤抖与 3 秒出怪时序。

## 2026-11-08 12:22 验收并关闭 3B46.0

- 策划实机确认孵化期持续循环颤抖正常，明确验收 `3B46.0`。
- 已验收范围：死亡留蛋、下一阶段 50% 当前血量、3 秒游戏时间孵化、
  五条链式关系、锤击后保留、破壳出生动画、持续循环颤抖、破蛋瞬间消失、
  原生碎片粒子和离战清理。
- 移除全部 `[DEBUG-3b460]` 和 `[3B46.0-HP]` 临时诊断日志，保留正式
  spawned/ready/hatched/destroyed/cancelled 事件日志。
- 12:22 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。最终
  插件 SHA-256：
  `3AF4358E8CC3C467BBC734C69EAAB7C09637D3CC614EA3B9AA6F0C7CB3C8EB67`。
- 成品反编译确认临时诊断标记数量为 `0`，安装 DLL 与构建产物一致。
- `3B46.0` 正式关闭；正式地牢、合作模式和极端窄房间作为发布前回归项保留。

## 2026-11-08 12:32 实现 3B46.1 动态孵化时间

- 策划确认公式和上下限：最短 `3s`、最长 `7s`，区间 `HP=8-32`。
- 公式：
  `T = Lerp(3, 7, sqrt(Clamp01((HP - 8) / 24)))`。
- `HP` 使用蛋准备完成时下一阶段敌人已初始化的当前最大血量；蛋受伤不重算。
- 新增 `CalculateHatchDuration`；蛋实体在准备阶段保存一次 `hatchDuration`。
- 循环颤抖从生成持续到动态时间结束；spawn 粒子、敌人 `spawn -> idle`、
  蛋体移除和敌人激活均在同一 `hatchDuration` 时刻发生。
- ready/hatched 日志新增 `hatchIn` / `planned`，供策划核对报告时长与实际
  出怪时刻。
- 12:32 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `6C2A746E1C4F9E5DD0D9B12CFA4295CDACE8063BF62A2A4E9336885CC9276F2C`。
- 未启动游戏；等待策划验证不同血量的 3-7 秒孵化区间和动画同步。

## 2026-11-08 12:36 3B46.1 10 HP 基准日志通过

- 最新实机日志 SHA-256：
  `6DE270BEB19FE2358A713B7B4784A66CAECAD91183B2DFE51BF32A8ACD6DFFB0`。
- 日志包含 2 条 ready、2 条 hatched：
  - 97->98：`nextHP=10.00`，`hatchIn=4.155s`，实际 `4.158s`；
  - 98->99：`nextHP=10.00`，`hatchIn=4.155s`，实际 `4.156s`。
- 实测误差仅 `1-3ms`，动态时长和到点出怪同步正常。
- 当前只覆盖 10 HP 档；尚未验证 `HP<=8 -> 3s` 与高血量向 `7s` 延伸。

## 2026-11-08 12:40 3B46.1 动态全档日志通过

- 完整动态孵化日志 SHA-256：
  `5836CA0BD58FEDCA9436A8013885AACC360FACAD28A38E9F4CE6B94E5F51EFB9`。
- 日志覆盖全部五条链和 `HP=8/10/24`：
  - 104->105：`HP=24`，计划 `6.266s`，实测 `6.269s`；
  - 104->105：`HP=8`，计划 `3.000s`，实测 `3.001s`；
  - 97->98：`HP=10`，计划 `4.155s`，实测 `4.157s`；
  - 98->99：`HP=10`，计划 `4.155s`，实测 `4.155s`；
  - 101->102：`HP=10`，计划 `4.155s`，实测 `4.158s`；
  - 102->103：`HP=10`，计划 `4.155s`，实测 `4.156s`。
- 实测偏差 `0-3ms`，动画和出怪均在 planned 时间同步发生。
- 当前等待策划最终确认验收，不提前关闭任务。

## 2026-11-08 12:43 验收并关闭 3B46.1

- 策划明确验收 `3B46.1`。
- 最终验证覆盖五条孵化链及 `HP=8/10/24` 三档；计划与实际孵化时间偏差
  `0-3ms`，循环颤抖、spawn 粒子和敌人出生均在动态时间点同步发生。
- 动态孵化公式保持：
  `T = Lerp(3, 7, sqrt(Clamp01((HP - 8) / 24)))`。
- `3B46.1` 正式关闭，不再修改当前公式。

## 2026-11-08 12:49 实现 3B46.2 孵化倒计时条

- 盘点原生素材：`Radial Progress` 为 Canvas UI，`WarningProgressBar` 缺少
  稳定资源路径；`HPBar - Team 2` 是原生 `ShowHPBar` 使用的世界空间资源。
- 新增 `EnemySpiderEggHatchCountdownDisplay`，复用
  `Resources/Prefabs/HPBar - Team 2`，无需自制美术。
- 隐藏护盾和编组图标；填充色从琥珀色过渡到橙红色，放在蛋 HP 条上方。
- 倒计时直接读取蛋当前 `elapsed/hatchDuration`，从满到空线性变化。
- 孵化、破蛋、离战、场景卸载和组件销毁均清理倒计时条。
- 12:49 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `730E4C7E2A26110E4B99A52862E462F90C18C0772042DBA23C64DA722B6C8EE4`。
- 未启动游戏；等待策划确认位置、颜色、缩放、进度和清理。

## 2026-11-08 12:54 撤回不可见 HPBar 并改用原生材质进度环

- 首版 `HPBar - Team 2` 日志确认预制体加载成功、HPBar 引用完整，但策划
  实机完全看不到倒计时条。
- 对照原生 `ObjectPool.SpawnUI` 后确认其本质仍为 Instantiate，并非遗漏初始化；
  问题在世界画面可见性，而非资源路径。
- 改用已由 3B42 实机验证可见的 `Sprites/Default` LineRenderer 方案：
  - 深色完整背景环；
  - 32 段琥珀色到橙红色动态进度弧；
  - 位置、排序层和 order 继承蛋敌人；
  - 不新增贴图、输入或 UI 操作。
- 进度仍直接读取 `elapsed/hatchDuration`，与 3B46.1 动态时长和循环颤抖同步。
- 12:54 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `2CE8230FC7626134812B5363FE624BE58910AA84E2786E22397C45215DD726B3`。
- 未启动游戏；等待策划确认进度环能否稳定显示。

## 2026-11-08 13:00 优化 3B46.2 为高对比度水平进度条

- 策划实机确认进度环已显示，但蛋贴图遮挡部分弧线，实际场景对比度不足。
- 改为蛋体上方的世界空间水平进度条：
  - 深色外描边宽 `0.16`；
  - 暗色轨道宽 `0.11`；
  - 亮色进度宽 `0.075-0.095`；
  - 总宽 `1.04`，中心高度约 `0.94`，避免蛋贴图遮挡。
- 亮色进度从满条向左缩短，颜色从琥珀色过渡到橙红色，并有轻微脉动。
- 仍使用 `Sprites/Default` LineRenderer，不新增贴图、输入或 UI 操作。
- 13:00 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `1A171857BA155D365A91F8B039565E1E346E4750A25216C8F83E08E2487B658C`。
- 未启动游戏；等待策划确认显示位置、厚度和场景可读性。

## 2026-11-08 13:04 初版增强 3B46.2 环形进度表现

- 策划反馈水平进度条仍会被遮挡，要求回退上一版环形效果并增强美术可发现性。
- 根因处理：环整体前移到局部 `z=-1`，避免蛋贴图参与深度遮挡。
- 环形美术增强：
  - 半径从 `0.58` 扩大到 `0.74`，高度 `0.18`，40 段；
  - 深色完整底环宽 `0.055`；
  - 半透明外发光宽 `0.20`；
  - 亮环宽 `0.10-0.14`，金色到橙红脉动；
  - 移动菱形端点突出当前进度。
- 13:04 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `B31B5CBFFFE03141B291C580640A1A81A9CCA0A90C74015D93532C4ABBC1FD9F`。
- 未启动游戏；等待策划确认遮挡、场景可见性和进度同步。

## 2026-11-08 13:12 将 3B46.2 光环深度调整为 -0.5

- 策划实机确认当前光环表现形式可验收，要求将整体位置调整为局部 `z=-0.5`。
- 仅修改光环深度和对应日志文本；半径、颜色、发光、端点、进度逻辑均不变。
- 13:12 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `36F679C256805216A3D0D913345C218FDE72F63538DCC4076B8A77CF12C208EC`。

## 2026-11-08 验收并关闭整个 3B46 系列

- 策划确认 `3B46.2` 最终环形孵化进度表现可验收，3B46.0、3B46.1、
  3B46.2 至此全部关闭。
- 最终孵化链为 97->98->99、101->102->103、104->105；蛋血量为下一阶段
  当前最大血量的 50%。
- 孵化时间固定为
  `Lerp(3, 7, sqrt(Clamp01((HP - 8) / 24)))`，范围为 `3-7s`。
- 进度环最终参数为半径 `0.74`、局部深度 `z=-0.5`，进度与动态孵化时间
  同步，孵化、破蛋和离战时均清理。
- 同步压缩 `HANDOFF.md`，把三个子任务合并为已验收基线，并整理小怪图鉴的
  已实现强化描述与绿色标记。
- 图鉴共更新 41 个已强化敌人的 58 个内容单元格；公式错误为 0，最终
  SHA-256：
  `72A81F4451E7043E18D788FE8D77E18A0588FC8F74906A75D9A1B8AFF269CB60`。

## 2026-11-08 14:16 实现 3B47.0 毒迫击炮三发落点

- 策划新增 `3B47.0`：序号 107 每次射出的子弹数量改为 3，落点分别位于
  玩家当前位置、面向位置和背对位置，毒圈判定相切。
- 反编译确认 107 使用 `EnemySpiderMortar.ShootIE`，原生攻击帧只实例化
  一枚 `Spider Bomb`；`Spider Bomb` 落地后从 `Trap Poison` 生成 5 片毒。
- 从 Addressables Prefab 读取到毒片散布半径 `0.25`、毒片圆形碰撞体半径
  `0.6`、碰撞体偏移约 `(-0.020224, 0)`；实际毒片组最外半径约
  `0.870224`，三枚炸弹中心间距定为约 `1.740448`。
- 新增 107 专用 `ShootIE` 前缀替换：原版前摇、动画、音效、冷却、飞行时长、
  落地毒片和出怪流程保持不变，只把单枚炸弹替换为玩家前、中、后三枚。
- 玩家朝向只取射击瞬间的 `PlayerFarming.state.facingAngle`，落点不在飞行
  途中追踪玩家。
- 新增炸弹生命周期标记；血战关闭、场景卸载或插件关闭时回收仍在飞行的
  本机制炸弹，避免离战后继续生成毒圈。
- 14:16 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `25DCAB0E1C9ABA669FEF5192480AF6AAA643E008F731936F4EB90ED3A583F6DA`。
- 成品程序集确认机制类型、三发代码、动态半径字段、补丁、标记和清理入口
  均已编译。
- 未启动游戏；等待策划实机确认数量、前中后落点、毒圈相切和离战清理。

## 2026-11-08 14:25 修订 3B47.0 为五发并提升 25% 飞行速度

- 策划反馈首版三发功能实机无误，在此基础上要求：
  - 毒液迫击炸弹飞行速度提升 `25%`；
  - 额外增加左、右两个落点，总数为五发；
  - 左右两组毒圈继续与中间毒圈相切。
- 原版 `Spider Bomb` 的 `shootDuration=1.0s` 表示从敌人到落点的飞行插值
  时间；本修订将该时长除以 `1.25`，当前对应 `0.8s`。
- 五枚炸弹落点为玩家射击瞬间当前位置、前方、后方、左方、右方；所有方向
  与中心的距离仍为毒片组最外半径的两倍，即约 `1.740448`。
- 未改变攻击前摇、攻击动画、音效、落地冷却、每枚炸弹的 5 片随机毒片和
  原生出怪流程。
- 14:25 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `A1CE32305B5693BEC2561D5F9FE8E657504152B6083CA8D5215036D1078EDBF3`。
- 成品程序集确认 `BombCount=5`、`1.25×` 速度常量、五发方向位置和
  `ShootFiveBombVolleyIE` 均已编译。
- 未启动游戏；五发数量、方向、相切和提速手感等待策划实机复测。

## 2026-11-08 14:28 验收并关闭 3B47.0

- 策划明确确认 `3B47.0` 验收完成。
- 最终关闭基线为序号 107 五发毒迫击：前、后、左、右及玩家当前位置五个
  落点，炸弹飞行速度提升 `25%`，左右毒圈与中间毒圈相切。
- 当前实现保留原版攻击前摇、动画、音效、落地冷却、每枚 5 片随机毒片、
  原生出怪及在途炸弹生命周期清理。
- `3B47.0` 正式关闭，不再修改当前行为；后续调整另立任务。

## 2026-11-08 15:25 实现 3B48.0 医疗召唤师灵魂锁链第一版

- 策划确定 `3B48.0`：保留序号7原有一次性治疗，额外增加类似魔兽争霸
  灵魂锁链的三目标等额分伤。
- 确认序号7 Prefab 当前只开启 `HealOthers`；因此第一版不开启原版召唤、
  火球或迫击炮，保持医疗辅助身份。
- 新实现将精确序号7的原版 `ChasePlayer` 替换为带灵魂链决策的同序循环：
  保留传送和原版 `DoHealOthers` 协程，在原治疗前尝试独立灵魂链技能。
- 灵魂链连接医疗召唤师与最多两名普通小怪；施法 `0.8s`、持续 `6s`、
  冷却 `10s`、范围 `7` 格，施法期间任意受击打断。
- 链接成员受到玩家直接伤害时按存活成员数等额分摊；3 名各 `1/3`，2 名
  各 `1/2`，无总减伤。次生伤害不触发额外受击事件、命中特效、血粒子、
  屏幕抖动、控制、遗物充能或匕首流血。
- 已实现距离、视线、成员死亡、医疗召唤师死亡、离战和插件关闭清理。
- 已实现三成员之间的双层血红色 `LineRenderer` 三角连线。
- 15:25 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `39DEC1555676391A43A4B76C0BD521A6B4D05685055A2175F6A47833EBEAEB02`。
- 未启动游戏；等待策划实机测试。

## 2026-11-08 15:39 修正 3B48.0 假人目标、距离、图标和日志

- 第一轮实机反馈：
  - 测试房假人被序号7错误链接；
  - 灵魂链需要取消释放距离上限；
  - 连线与 DVD 屏障眼表现重复，需要改为静态 BUFF 图标；
  - 分伤和治疗数值需要更多日志。
- 近战假人和远程假人根节点均挂有 `TestTrainingDummy`；候选目标现在通过
  该组件精确排除，不影响正常 `Enemy Simple Guardian`。
- 删除灵魂链的释放与维持距离上限；目标只需存活、属于普通敌方单位且有
  视线。失去视线、医疗召唤师死亡和成员不足仍会断链。
- 完全移除灵魂链 LineRenderer。三个连接单位头顶分别显示原生
  `FriendlyHealing_Coop` 遗物 UI 图标及描边；图标高度 `2.45`、缩放 `0.58`，
  静态跟随单位移动。
- 新增日志：
  - 施法开始时间、医疗召唤师、候选目标生命与位置、冷却截止时间；
  - 链路成员及形成/结束时的生命和位置；
  - 每次分伤的目标、总伤害、单份伤害、存活成员数、分伤前后生命；
  - 原版治疗计划目标与原治疗观测到的生命恢复量；
  - 施法打断、施法失败和断链原因。
- 15:39 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `4A7D3DE19F95788C3B88269744C5731866D7212F872DEB8BB1168E614EB2A42B`。
- 未启动游戏；等待策划复测修正版。

## 2026-11-08 15:43 将 3B48.0 BUFF 图标替换为原生 Bomb 图标

- 策划截图确认第一版把 `FriendlyHealing_Coop` 遗物图标显示到了灵魂链单位
  头顶，图标语义不正确。
- 已取消遗物图标和遗物描边加载。
- 临时改用原生 `Data/Enemy Modifiers/ModifierIcons` 图标集中的 `Bomb`
  图标，即释放炸弹的特殊怪物使用过的静态 Modifier 图标。
- 图标仍为每名连接单位头顶单独显示、静态跟随，不恢复任何连线效果。
- 15:43 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `1BDAD0697F4B413ED3FE29E6C6DF0F278960A8833EBE5E4C3FDBC2D5E5898190`。
- 未启动游戏；等待策划确认临时炸弹图标的尺寸与辨识度。

## 2026-11-08 15:50 修复 3B48.0 Bomb 图标不显示

- 实机反馈替换为 `Bomb` 后没有任何图标。
- 代码原先用 `Resources.LoadAll<Sprite>("Data/Enemy Modifiers/ModifierIcons")`
  枚举图集子资源，但运行时未取得 Sprite。
- 改为 `Resources.Load<SpriteAtlas>("Data/Enemy Modifiers/ModifierIcons")`
  后直接调用 `GetSprite("Bomb")`；保留 `LoadAll<Sprite>` 作为回退。
- 图标来源日志增加图集名称，后续日志应出现：
  `[3B48.0] Spirit Link icon source: atlas=ModifierIcons, sprite=Bomb`。
- 15:50 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `51B9B11C91823F06D365DB227F700B9DBBF4F303E875DA31EA32E6BCED684EAF`。
- 未启动游戏；等待策划再次确认图标显示。

## 2026-11-08 15:54 确认 3B48.0 临时 Bomb 图标

- 策划实机确认 `SpriteAtlas.GetSprite("Bomb")` 修复后图标已正常显示。
- 当前原生 `Bomb` Modifier 图标作为临时表现通过，不阻塞其他功能验收。
- 策划后续会提供正式灵魂链图标资源；到位后只替换图标来源，保留现有
  三成员静态挂载、高度、缩放和生命周期逻辑。

## 2026-11-08 15:58 优化 3B48.0 灵魂链释放频率

- 策划确认当前功能无问题，要求灵魂链释放冷却缩短 `75%`，目标为基本常态
  释放；其余数值由助手调整。
- 冷却从 `10s` 调整为 `2.5s`，直接按 `10 × (1 - 0.75)` 计算。
- 为避免冷却缩短后仍有明显等待，同时调整：
  - 施法前摇 `0.8s -> 0.65s`；
  - 候选目标扫描 `0.5s -> 0.25s`；
  - 首次释放延迟 `3-5s -> 1.5-2.5s`。
- 链接持续 `6s`、最大三成员、等额分伤、原版治疗和临时 `Bomb` 图标保持
  不变。
- 正常流程约为链接 `6s` 后立即重新选目标并施法 `0.65s`，实际空窗很短；
  `2.5s` 冷却主要覆盖施法打断或链路提前断开后的快速恢复。
- 15:58 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `A65DD8FF2F4D151091A57571DB55607C2EE517F8FA8BD74A49410D716CABD0DF`。
- 未启动游戏；等待策划实机评估常态链接下的压力。

## 2026-11-08 16:13 调整为 40%/20%/20% 固定分伤

- 策划要求修改灵魂链分伤：直击目标承受原伤害 `40%`，第二目标与第三目标
  各承受 `20%`。
- 完整三人链实际承受原伤害 `80%`；若只剩两人，第三人份额不转移，两人
  合计承受 `60%`。
- 分伤日志改为分别输出 `direct=40%`、`transferEach=20%` 和
  `teamTotal=80%/60%`，并继续记录每名成员分伤前后生命值。
- 冷却 `2.5s`、施法 `0.65s`、持续 `6s`、无距离上限和临时 `Bomb` 图标
  均保持不变。
- 16:13 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `615FE96B8AB386833E6B6F4F56D5478F4359DF0FB1D17A04380267004EA1AA8D`。
- 未启动游戏；等待策划实机验证固定比例分伤及常态链接压力。

## 2026-11-08 16:20 为灵魂链单位加入序号1黑色火焰

- 读取最新 `Player.log`（SHA-256
  `5455B0D6F2780B133506188DAA4846A2A98A01659D35DF45A0C2253EEB9ABCB6`）：
  - `2.400` 总伤害对应直击 `0.960`、转移各 `0.480`、团队合计 `1.920`；
  - 分伤前后生命值与日志一致；
  - 原版治疗实际恢复 `1.92` 和 `6.72`；
  - 常态链接在结束后约同帧开始下一轮施法。
- 解析序号1 `Enemy Barrier Eye` Prefab，确认其黑色效果为 Spine 根节点下
  原版 `Trail Renderer`：黑色透明渐变、`0.30s` 存活、宽度约 `0.296`。
- 黑色火焰版通过 Addressables 加载序号1 Prefab，提取原版 TrailRenderer，
  实例化到每名灵魂链单位的 Spine 根节点，保留原材质、颜色、拖尾生命周期、
  宽度曲线和顶点间距。
- 断链、场景卸载、离战和插件关闭时销毁所有火焰实例并释放 Addressables
  句柄。
- 16:20 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `A200AF82DEF845738E02A1C31DBBA2061A7D3B29D622F8245E73CB227017F424`。
- 未启动游戏；等待策划确认黑色火焰表现。

## 2026-11-08 16:29 修正 3B48.0 黑色火焰粒子来源

- 实机反馈没有黑色火焰；日志显示
  `Spirit Link black flames attached: count=3`，说明旧版挂载流程成功，
  但所使用的黑色 TrailRenderer 没有可见火焰效果。
- 资源解析确认序号1真正的黑色火焰位于
  `Group_EnemyScampBarrierTrio.prefab`：眼睛 `HEAD` 骨骼下名为 `Particles`
  的 ParticleSystem，Renderer 材质为 `Black Particle Material`。
- Addressables 地址改为 `f37b0ceb131ea4654ace86d74016df08`，按对象名
  `Particles` 和材质名 `Black Particle Material` 精确选取。
- 每名连接单位优先挂到自身 HEAD 骨骼；找不到时使用 Spine 根节点上方
  `1.05`，局部旋转和尺寸沿用原粒子对象。
- 16:29 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `9FD2F74788FADD4382F020BACA98593AF5619DC7C8611849A87C1FFE5C5C8502`。
- 未启动游戏；等待策划确认黑色粒子火焰实际可见。

## 2026-11-08 16:34 改用原生黑色粒子材质重建火焰

- 第二次实机仍无火焰；日志明确显示
  `Enemy Barrier Eye prefab has no black ParticleSystem`。
- 根因：黑色 `Particles` 是场景对象，存在于三眼组场景层级中，但不在
  `Group_EnemyScampBarrierTrio` 可加载 Prefab 内，因此模板查找失败。
- 已改为 Addressables 直接加载原生 `Black Particle Material`
  (`a63d308be022b43868f01b9e4cddb459`)。
- 按场景粒子参数重新建立 ParticleSystem：`5s` 循环、`1.5-5s` 寿命、
  `5` 初速、`10-30/s` 发射率、圆形发射器、尺寸曲线和原材质。
- 16:34 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `09E50261822DF41C8D5275798258B71D8A3F80C8921603A2856343BF3E708013`。
- 未启动游戏；等待确认黑色粒子是否实际可见。

## 2026-11-08 16:39 修正黑色粒子向下像雪花的问题

- 实机截图确认粒子已可见，但整体向下散落，和序号1眼睛的向上黑烟差异很大。
- 根因：原场景 `Particles` 挂在眼睛 HEAD 骨骼下，本地形状旋转
  `-91.92°`；HEAD 骨骼世界旋转约 `103.84°`，实际世界发射方向约为
  `+11.92°`。目标没有 HEAD 时直接使用本地角度，便变成向下。
- 无 HEAD 分支现改为 `+11.92°`，保留原粒子材质、发射率、寿命、速度和
  尺寸曲线。
- 16:39 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `49458B99E6C254A7DC60062814C3DB2D805EAB151EDF3883784948C40516E9B5`。
- 未启动游戏；等待确认黑烟改为向上并接近序号1观感。

## 2026-11-08 16:44 将黑点粒子改为眼部卷曲 TrailRenderer

- 实机截图确认重建粒子已向上，但仍是大块圆形黑点，和序号1眼睛的卷曲
  黑焰差异过大。
- 已否决黑色粒子系统路线。
- 当前恢复序号1 Prefab 自带的黑色 TrailRenderer，并新增发射点绕头部
  小幅运动：水平 `0.13`、垂直 `0.07`，使静止单位也能持续画出卷曲尾迹。
- TrailRenderer 使用 `0.38s` 生命周期、`0.035` 最小顶点距离和原生 `1`
  宽度倍率，保留原黑色材质与透明度渐变。
- 16:45 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `EA29A0456F7A617B656939719512611666C16DB3C836CC7ABD2807EF5CCD067A`。
- 未启动游戏；等待确认卷曲黑焰是否接近序号1表现。

## 2026-11-08 16:52 修复卷曲黑焰变成黑色片状物

- 实机反馈原版 TrailRenderer 使用默认无贴图实色材质，绕头部运动后变成
  不连续黑色片状物。
- 保留原 TrailRenderer 路径和透明度，但改用原生 `Black Particle Material`
  的黑烟纹理，使尾迹从实色几何块变成柔和黑烟。
- 缩小发射点运动幅度和速度：水平 `0.075`、垂直 `0.045`；尾迹设置为
  `0.52s`、最小顶点距离 `0.018`、宽度倍率 `0.46`。
- 16:52 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。插件
  SHA-256：
  `38D45BD91536ECAD162D091477214F6C497DEEB69322FF24C1310C2FA93F097F`。
- 未启动游戏；等待确认黑色片状物是否消除。

## 2026-11-08 17:03 停止灵魂链光环方案

- 实机确认序号1、2的关键表现是眼睛外围旋转的金红环，不是黑色粒子。
- 克隆 Barrier Eye Spine 后只保留 GoldRing/RedRing 槽位的路线能够显示，
  但策划决定停止当前特效改动，重新考虑方案。
- 环状实现和资源释放未继续作为最终方案。

## 2026-11-08 17:21 实现灵魂链白色描边

- 新建 `3B48.1`，撤下 GoldRing/RedRing 旋转光环，改为游戏原生
  `Spine/Outline/Skeleton` Shader。
- 每个链接成员复制当前 Spine 网格，以 `2px` 白色描边显示；复制层每帧同步
  网格、排序层和排序值，不改原 Renderer、材质和动画。
- 描边材质按原渲染器全部子材质页创建，兼容多图集 Spine 敌人；链路结束、
  离战、关闭和组件销毁时清理对象及动态材质。
- 17:21 首轮构建发现一个未使用字段警告，移除后 17:24 构建为零警告。
- 实机日志确认 Shader 成功加载，三人链 `white outlines attached: count=3`，
  `width=2.00`；测试房画面可清楚看到两名和三名成员白色轮廓。
- 增加多材质页兼容后于 17:30 Release 构建成功，插件与 patcher 均
  `0 warnings / 0 errors`。插件 SHA-256：
  `47ADDB94F0450C0DF75DF5DF9E5853AD9EEC785CB40A414398FBC552DEFFB967`。
- 最终构建实机复查：三人链正常、游戏保持响应；关闭血战后菜单显示
  “血战难度 关闭”，白色描边和临时 BUFF 图标消失。
- 有效画面：
  `.test-captures/3b48.1-final-active-clear.png`。
- 离战画面：
  `.test-captures/3b48.1-final-bloody-off.png`。
- 完整日志：
  `.test-captures/3b48.1-final-cleanup-player.log`，SHA-256
  `10E95C1DEBACD41F17B2BC122F2DE188DC01BCAA589A7CFCA44A75FFAEE2F7D3`。
- 助手自测通过，最终视觉仍待策划验收。

## 2026-11-08 17:58 扩大白色描边便于实机辨认

- 策划反馈实机中难以看见描边；`2px` 在当前游戏缩放和复杂角色轮廓上过细。
- 保持原生 `Spine/Outline/Skeleton`、纯白色和八邻域采样，只把
  `_OutlineWidth` 从 `2` 扩大到 `5`。
- 17:55 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。
  插件 SHA-256：
  `8AD95A1A059BEB44C91E8FB10773833D6872EB81F5F0FA6367CEF827443F8021`。
- 实机日志确认 `white outlines attached`、宽度 `5.00`；两人链画面中白色
  轮廓清晰可见并随 Spine 动画贴合。
- 有效画面：
  `.test-captures/3b48.1-outline-5px-clear.png`，SHA-256
  `F0C73469B39BEAB6D99D4AE104C7B123C4AE7A9A5EC7B7BF2BB17AE590829268`。
- 放大对照：
  `.test-captures/3b48.1-outline-5px-zoom.png`。
- 完整日志：
  `.test-captures/3b48.1-outline-5px-player.log`，SHA-256
  `DB012EDFED5A01183B4E4CD0944CD1E74D5ED8D5891A410A16A02BC930AF0378`。

## 2026-11-08 18:02 将白色描边扩大到 20px

- 策划要求继续扩大到 `20px`，验证更明显的视觉上限。
- 仅调整原生 Spine Outline 的 `_OutlineWidth`：`5 -> 20`，其他渲染、
  跟随和清理逻辑不变。
- 18:00 Release 构建成功；插件与 patcher 均 `0 warnings / 0 errors`。
  插件 SHA-256：
  `19F1349B62652FA40324F19C8D6353722B4D472AA54EF250D1EF78246E3B9620`。
- 实机日志确认三人链 `white outlines attached: count=3, width=20.00`；
  三人均出现明显的粗白色轮廓，游戏保持响应。
- 有效画面：
  `.test-captures/3b48.1-outline-20px-active.png`，SHA-256
  `66B69684313C37344B16FF0A088A33A6DF1F5A5B5CCEE5B41CDB573C3B892468`。
- 无遮挡画面：
  `.test-captures/3b48.1-outline-20px-clear.png`，SHA-256
  `E80CE7FE839DDCE2EDB5F8477AC13ED166CE3115E84F077D632EA6B4ECBAED8F`。
- 完整日志：
  `.test-captures/3b48.1-outline-20px-player.log`，SHA-256
  `F696E5E2EB483064CAB65F28028D82D41B5D3299FE1F8FD92587146EDB656D78`。

## 2026-11-08 18:12 暂停 3B48 系列

- 策划决定暂时终止整个 `3B48` 系列，后续重新研究序号7的强化方向与美术
  表现。
- `3B48.0` 与 `3B48.1` 均改为“暂缓、未验收”；不把当前功能参数、
  `Bomb` 临时图标或 `20px` 白色描边实验视为最终方案。
- 当前安装版保持最后构建不变，便于恢复时复现和比较；没有删除代码、证据
  或工作区中的未提交改动。
- 恢复工作的前置条件：策划重新确定强化方向、保留范围、美术方案和验收标准。
