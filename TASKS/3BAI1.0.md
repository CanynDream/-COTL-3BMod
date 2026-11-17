# 3BAI1.0：测试房 AI 山羊跟随原型

状态：已验收（策划确认关闭）

最后更新：2026-11-11 20:33（Asia/Shanghai）

## 目标

在测试房新增“按 `I` 开启 AI Goat”开关，使原生合作模式二号山羊在没有真实二号
玩家输入设备时由 AI 跟随玩家一，并与玩家一保持约两格身位。

## 验收标准

- 测试房菜单显示 `[ I ] AI Goat` 开关及其当前状态。
- 按 `I` 能从单人状态生成原生二号山羊，再按 `I` 可将其关闭。
- AI 山羊不使用鼠标、键盘或手柄的二号玩家操作。
- AI 山羊默认只跟随，不主动攻击、不交互、不拾取物品、不打开菜单。
- “两格身位”按测试房地板尺寸计算为约 `4.0` 个世界单位；稳定跟随时允许
  约 `±0.5` 个世界单位的目标距离容差。
- 反复开启、关闭以及离开测试房后，不残留临时输入拦截、合作状态或隐藏玩家。

## 阻塞依赖

- 无（可立即开始）。

## 非目标

- 不实现目标选择、攻击、闪避、战术指令或升级。
- 不修改正式血战流程；本任务只在测试房提供开关。
- 不实现手柄开关等价键；手柄正式适配留到发布前统一阶段。

## 约束

- 双输入长期基线；当前任务按策划指定先实现键鼠开发入口。
- 不写入正式存档，不覆盖用户未提交改动。
- 助手不启动或操作游戏验收；由策划进入测试房测试。
- `3B63.0` 已终止、`3B64.0` 暂缓，本任务不恢复或修改它们。

## 已证实的运行链路

- 二号玩家仍由 `CoopManager.SpawnCoopPlayer(int slot, bool playEffects, float
  startingHealth)` 生成，token `0x06000171`。
- 生成链设置 `PlayerFarming.isLamb = false`、`playerID = slot` 并调用
  `PlayerFarming.Init()`。
- `PlayerFarming.SetSkin(bool)` token `0x06005478` 在 `playerID != 0` 时启用
  `IsGoat` 和山羊 Skin。
- `PlayerController.Update()` token `0x06005411` 通过
  `RewiredGameplayInputSource.GetHorizontalAxis/GetVerticalAxis` 获取移动。
- 原生 `UnitObject.GetClosestTarget(...)` 已能把二号山羊作为有效玩家目标；本
  原型暂不启用战斗。
- 无真实控制器时，`PlayerFarming.Update()` 可能移除二号玩家；原型必须只在
  AI 山羊存续期间设置 `CoopManager.temporaryDisableRemoval` 并在关闭时恢复。

## 已完成

- 2026-11-11 19:09：建立任务，完成原生二号山羊、输入接口和测试房清理路径
  的静态预检。
- 新增`TestRoomAiGoatController`：使用原生`CoopManager.SpawnCoopPlayer(1)`生成
  山羊，只拦截该实例的移动轴，并以测试房两块地板即`4.0`世界单位作为跟随距离。
- 测试房菜单新增`[ I ] AI Goat`状态行；支持生成中、开启、关闭和关闭过程刷新。
- 关闭或离开测试房时恢复`temporaryDisableRemoval`、`PreventRecycleInCurrentRoom`
  和合作生成抑制状态，并重新加载当前难度。
- 2026-11-11 19:08 Release构建成功，插件与patcher均`0 warnings / 0 errors`；
  Harmony目标预检215项通过，安装DLL与`obj/Release`哈希一致。
- 2026-11-11 20:33：策划明确确认`3BAI1.0`验收通过并关闭。

## 修改文件

- `BloodyBattleBalance/TestRoom/TestRoomAiGoatController.cs`：AI 山羊生成、
  跟随、移动输入与清理。
- `BloodyBattleBalance/TestRoom/TestRoomController.cs`：挂接 AI 控制器、
  每帧更新与退出清理。
- `BloodyBattleBalance/TestRoom/TestRoomCheatMenu.cs`：新增`[ I ] AI Goat`
  开关和状态显示。
- `BloodyBattleBalance/BloodyBattleBalance.csproj`：加入新源文件。
- `TASKS/3BAI1.0.md`、`TASKS/INDEX.md`：本任务范围、状态和索引。

## 验证

- 构建：2026-11-11 19:08 Release成功；插件与patcher均`0 warnings / 0 errors`，
  Harmony目标预检215项通过。
- 成品插件SHA-256：
  `34B4631F8C6E44E66EE557D46FDAFE166E38D4C965B08208909609362FCE9884`。
- 成品反编译确认两个移动补丁分别为
  `RewiredGameplayInputSource.GetHorizontalAxis/GetVerticalAxis`，编译后的
  跟随距离为`4.0`世界单位。
- 实机：2026-11-11 20:33策划确认验收通过；具体行为作为后续 AI 山羊原型基线。
- 存档：测试房使用临时数据，不涉及正式存档。

## 已知问题与风险

- 原生合作生成会把 `CoopManager.CoopActive` 设为 `true` 并触发合作难度；
  测试房原型接受该原生行为。
- 二号山羊没有真实 Rewired 玩家，必须避免原生“无设备自动移除”抢先生效。
- 原型只做直接跟随，不处理复杂绕障；被训练假人挡路属于已知限制。
- 不使用无物理二号玩家的合作 HUD 作为最终发布形态；本条仅用于原型诊断。
- 原型只验证跟随与开关；绕障、战斗、指令和升级不属于本任务验收范围。

## 下一步

1. 保持本验收版本，不继续扩展当前跟随原型。
2. 后续 AI 山羊行为另立任务，并继承本任务的虚拟输入与生命周期基线。
3. 如需修改跟随距离或开关形式，先由策划明确新需求。

## 禁止重复

- 不另造宠物或敌人单位冒充玩家山羊。
- 不通过直接改 Transform 移动来跳过原生 `PlayerController`。
- 不在测试房退出后保留 `temporaryDisableRemoval=true`。
