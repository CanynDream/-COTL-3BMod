# 3BMod 开发工作日志

> 本文件是追加式历史档案，用于保留已完成的开发过程和详细证据索引。
> 新对话默认只读取当前的 `HANDOFF.md`、`DECISIONS.md`、
> `VERIFICATION.md` 和对应的 `TASKS/<任务编号>.md`。只有需要追溯历史时，
> 才按关键词查询本文件，不要整篇加载。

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
