# BloodyBattleBalance (3BMod)

《Cult of the Lamb》玩法强化模组。当前发布版本`v0.2.1`，主要玩法只在
“血战”难度启用。

## 环境

- Unity `2022.3.62f2`，64-bit Mono。
- BepInEx `5.4.23.6`，HarmonyX随BepInEx提供。
- 游戏程序集：`Cult Of The Lamb_Data/Managed`。
- 启动patcher必须保留：`BepInEx/patchers/3BMod.StartupPatcher.dll`。

## 构建

```powershell
.\ModDev\build.ps1 -Configuration Release
```

输出：

- 插件：`BepInEx/plugins/3BMod/BloodyBattleBalance.dll`
- patcher：`BepInEx/patchers/3BMod.StartupPatcher.dll`

## 开发入口

- 当前权威状态：[`HANDOFF.md`](HANDOFF.md)
- 当前约束与决策：[`DECISIONS.md`](DECISIONS.md)
- 构建与验收索引：[`VERIFICATION.md`](VERIFICATION.md)
- 近期开发历史：[`WORKLOG.md`](WORKLOG.md)
- 任务索引：[`TASKS/INDEX.md`](TASKS/INDEX.md)
- 工程工作流：[`docs/agents/engineering-workflow.md`](docs/agents/engineering-workflow.md)

编号敌人改动必须先证明完整运行时身份链；测试由策划执行。功能需保持键鼠与
手柄双输入架构，测试房不得写入正式存档。
