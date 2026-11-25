# PURGATORY-NO-COOLDOWN：炼狱取消重入冷却

状态：已实现，已并入血战炼狱测试

最后更新：2026-11-19 23:50（Asia/Shanghai）

## 目标

移除炼狱入口的重入冷却限制，使玩家完成一次炼狱后可以随时再次进入；不永久改写
存档中的原生冷却字段，关闭插件或停用补丁后恢复原生流程。

## 验收标准

- 首次进入炼狱的原生流程保持不变。
- `EndlessModeOnCooldown=true`时，炼狱入口仍显示正常“进入炼狱”，不再显示
  “充能中”或祈祷消费提示。
- 玩家交互入口始终可操作；点击后跳过付费解除冷却的祈祷流程，直接进入原生
  炼狱场景选择与战斗流程。
- 补丁只在四个原生交互入口调用期间临时忽略冷却，调用结束后恢复字段原值；
  不永久把`EndlessModeOnCooldown`或`EndlessModeSinOncooldown`写入存档。
- 实际存在原冷却时，交互日志写入
  `ModDev/.test-captures/purgatory-no-cooldown-runtime.log`。
- 插件关闭、Harmony卸载和主菜单不受影响。

## 运行时身份

| 项目 | 证据 |
|---|---|
| 游戏程序集 | `Assembly-CSharp.dll` |
| 程序集SHA-256 | `88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA` |
| 炼狱交互类 | `Interaction_EnterEndlessMode` |
| 玩家界面名称 | `ScriptLocalization.Interactions.EnterPurgatory` |
| 炼狱场景 | `Dungeon Sandbox` |
| 原生冷却字段 | `DataManager.EndlessModeOnCooldown: bool` |
| 付费解除冷却标记 | `DataManager.EndlessModeSinOncooldown: bool` |
| 需要绕过的原生方法 | `CheckState`、`OnBecomeCurrent`、`GetLabel`、`OnInteract` |

## 实现口径

- 每个Prefix保存`EndlessModeOnCooldown`原值并临时设为`false`。
- 对应原生方法先按无冷却状态执行，Postfix再恢复原值。
- `OnInteract`在原值为`true`的点击中写一次诊断日志。
- 不解锁炼狱、不修改场景、不改变奖励、不绕过未完成炼狱引导。

## 阻塞依赖

- 无。

## 非目标

- 不把炼狱机制扩展到普通地牢。
- 不永久删除玩家存档中的冷却记录。
- 不改变进入炼狱的资源经济或炼狱奖励。

## 约束

- 双输入长期基线；炼狱入口继续使用原生交互系统。
- 不直接读写正式存档；只在运行期临时修改原生布尔字段并原样恢复。
- 测试由策划执行；助手不启动游戏。

## 修改文件

- `BloodyBattleBalance/GameModes/PurgatoryNoCooldownMechanic.cs`：四个入口的
  临时冷却绕过和日志。
- `BloodyBattleBalance/BloodyBattleBalance.csproj`：登记新增源码。

## 验证

- 构建：2026-11-19 23:50执行`.\build.ps1 -Configuration Release`；插件和
  patcher均`0 warnings / 0 errors`；Harmony显式目标341→345。
- 插件SHA-256：
  `C6786F3140B5A015DA4B1B067690D4503027279DA85FEFC47DA6323D7E0944A1`；
  安装产物与`obj/Release`一致。
- 反编译确认四个Patch精确指向`Interaction_EnterEndlessMode`的
  `CheckState`、`OnBecomeCurrent`、`GetLabel`和`OnInteract`。
- 实机：待策划完成一次炼狱并立即再次进入。
- 存档：运行期字段临时修改并恢复，不做持久化写入测试。

## 已知问题与风险

- 原生入口同时负责视觉充能状态；补丁通过逐方法临时绕过保持入口常亮。
- 若教学/引导尚未完成，炼狱仍可能保持原生未解锁状态；本任务只取消冷却。

## 下一步

1. 构建并确认Harmony目标精确指向四个炼狱交互方法。
2. 策划完成一次炼狱，返回后立即尝试再次进入。
3. 确认入口文案、交互、场景选择及日志。

