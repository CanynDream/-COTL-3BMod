# 2026-11-23 BOSS3.0–3.6验收上下文压缩

该快照保存`BOSS3.0–3.6`策划验收时的完整项目状态。

## 验收摘要

- 策划明确回复“验收3.0~3.6”。
- `BOSS3.0`原生遭遇启动器关闭。
- `BOSS3.1–3.5`对应`boss 02..06`原生场景和战斗关闭。
- `BOSS3.6`支持：
  - `boss 07 1`：自动选择原生“拒绝下跪”，进入
    `EnemyGuardian1`第一阶段。
  - `boss 07 2`：快捷进入`EnemyDeathCatBoss`最终形态。
  - `boss 07`：默认第一阶段。
- 所有测试路线进入原生场景前保持
  `AllowSaving=false, DisableSaving=true`。

## 实机证据

- 02–06快照：
  `.test-captures/boss3.1-3.6-native-20261123-0113.runtime.log`，
  SHA-256
  `589255A75309287AFEE490392F90C9250E1A6E95EEC0CD40341B6C9F32E40321`。
- `boss 07 1`快照：
  `.test-captures/boss3.6-boss07-phase1-20261123-0127.runtime.log`，
  SHA-256
  `D85125EF00918E451B0D6350721C7EE7A0F9634CEB4F3E638B37F37044331FCB`。
- `boss 07 1`关键日志：
  `deathCatPhase=1`、`deathcat phase one refuse callback invoked`、
  `native boss resolved: type=EnemyGuardian1`，玩家随后可移动并受击。

## 构建

- Release：2026-11-23 01:25 Asia/Shanghai。
- 插件与patcher均`0 warnings / 0 errors`。
- Harmony显式目标：361。
- 插件SHA-256：
  `5698D4870A7B968C1C76D06DDB96BFDE0CED748C2F7C6D96BB67A965A3514026`。
- patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与各自`obj/Release`逐字节一致。

## 关闭边界

- `08–58`仍为原生适配器pending，不允许回退Dungeon 1通用房。
- 01–07退出、死亡、奖励、完整剧情分支和`restart`仍可作为后续回归。
- `boss 07 2`的新命令参数已构建并通过静态检查；其执行路径沿用此前已验证
  的最终形态快捷行为，本次运行时复测只覆盖`boss 07 1`。
- 正式发布仍需关闭测试入口、原型和运行追踪，并完成手柄回归。

## 文件

- `HANDOFF.pre-compression.md`
- `DECISIONS.pre-compression.md`
- `VERIFICATION.pre-compression.md`
- `WORKLOG.pre-compression.md`
- `GLOSSARY.pre-compression.md`
- `TASKS-INDEX.pre-compression.md`
- `BOSS-HANDOFF.pre-compression.md`
- `BOSS3.0.pre-compression.md`至`BOSS3.6.pre-compression.md`

上一份BOSS快照：
`docs/archive/2026-11-22-boss-context-compression/`。
