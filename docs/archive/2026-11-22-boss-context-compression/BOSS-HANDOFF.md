# BOSS系列任务交接

最后更新：2026-11-22 19:10（Asia/Shanghai）

## 目标与当前状态

BOSS系列由三个连续任务组成：

| 任务 | 状态 | 结论 |
|---|---|---|
| `BOSS1.0` | 已实现、静态通过，待实机 | 原生单/双Boss血条阶段线、百分比、固定红色阶段带已接入 |
| `BOSS2.0` | 已实现，路线由2.1取代 | 58个两位序号和三条键盘命令保留；spawn路线不再承载Boss完整测试 |
| `BOSS2.1` | 助手实机功能通过，待策划验收 | `boss 27`可从测试房进入Dungeon 1正常Mini Boss房并生成指定Boss |

本轮没有获得策划验收，因此不能把任何一项写成“验收通过”。

## 玩家与设计师已确认的要求

- 测试命令只保留`boss 01..58`、`phase next`、`restart`。
- 测试环境只做键鼠开发验证；正式玩法的键鼠/手柄双输入基线不变。
- `boss XX`必须离开自制测试台，经加载界面进入正常地牢Boss房。
- 测试使用临时数据，不写正式存档。
- 血条在满血时就应显示全部阶段色带和切换血量；低血阶段逐级加深红色。

## 序号与路线

- 序号来自`3B69_全小BOSS与大BOSS图鉴_推荐强化方案.xlsx`，保留
  `B69-001..B69-058`的后两位，即`01..58`。
- 完整序号表、中文名、英文名、路线和资源映射见`TASKS/BOSS2.0.md`。
- 工作簿新增列为`测试指令序号`、`Boss指令`、`测试路线`，正式表范围
  `A6:Y64`。
- `05/06/07`仍走各自原生Boss场景；`25`从执行者原生房间资产提取
  `EnemyBruteBoss`；其余普通Boss进入Dungeon 1原生Boss房后替换房间内
  原生Mini Boss。

## 本轮实机证据

2026-11-22 19:01-19:07，助手按用户明确授权启动并操作游戏测试。

- `boss 27`命令被接受；加载`Dungeon1`并选中`MiniBossFloor`节点。
- 正常房间资源确认为
  `Assets/_Rooms/Boss Room Dungeon 1_1.prefab`。
- 原生Mini Boss清理后，在房间中心生成
  `Boss Lab 27 Amdusias`，Health扫描数1。
- Boss顶栏显示`Amdusias / Amdusias`。
- 玩家状态从`Idle`进入`Moving`，坐标由`(5.10, 4.67)`移动到
  `(7.37, 5.21)`，证明镜头和角色操作没有永久锁死。
- 命令台在正常Boss房内可重新打开。
- `restart`在19:05重新加载Boss房并再次生成Boss 27。
- `phase next`对Boss 27提示
  `No health-driven phase threshold was found for boss 27`。
  这不是路线故障：Boss 27的精确类为`EnemyWormTurret / Assembly-CSharp`，
  不在BOSS1.0登记的生命阶段类型表中。

截图：

- `ModDev/.test-captures/boss2.1-agent3-boss-27-190157s.png`
- `ModDev/.test-captures/boss2.1-agent3-boss-27-190205s.png`
- `ModDev/.test-captures/boss2.1-agent3-boss-27-190213s.png`
- `ModDev/.test-captures/boss2.1-agent3-console.png`
- `ModDev/.test-captures/boss2.1-agent3-phase-result.png`

日志：

- `ModDev/.test-captures/boss2.1-agent-20261122-1907.runtime.log`
- `ModDev/.test-captures/boss2.1-agent-20261122-1907.room-trace.log`
- `ModDev/.test-captures/boss2.1-agent-20261122-1907.bepinex.log`
- `ModDev/.test-captures/boss2.1-agent-20261122-1907.player.log`

日志SHA-256：

- runtime：`0222B682A5F025FDCF87B828A5B11D3338FCDCCEBD44DFB3A4C1FD0AD1D3A77B`
- room trace：`9FFA1407053C8F8072BFCA1B49B3CA41D8C433CB545ACBCAAC19DFABDAC1CD05`
- BepInEx：`8AD45D0A416FA693EA7CD0B17C474C23CAC662C5F82A6A403CBA43F047F68156`
- Unity Player：`C0E9ABA721CF08C7FDFB1F19F2EB8FC50039FABF05FD4EC795C19BAF1E65E275`

## 当前构建

- Release：2026-11-22 18:54。
- 插件与patcher均`0 warnings / 0 errors`；Harmony显式目标360。
- 插件SHA-256：
  `21C6EF5774750D9A44478C91DDA4C7290DDF619FC28B8C4019003446518AEEDE`。
- patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与各自`obj/Release`逐字节一致。
- 当前版本在`BossLabController`中保留正常房间和活动Boss的2秒诊断探针；
  它帮助确认状态与坐标且只用于开发测试，发布清理时应移除或大幅降频。

## 未完成与风险

- `BOSS1.0`尚无用“确实存在生命阶段”的Boss做实机视觉验收。
  Boss 27没有阶段阈值，不能用来验证竖线或红色分段。
- 应优先测试`boss 25`（`EnemyBruteBoss`，66%/33%）以及一个单栏、
  一个双栏、一个动态字段Boss。
- `boss 14..17`双生、`boss 05/06/07`场景路线、`boss 25`执行者路线尚未实机。
- `Esc`退出正常Boss测试跑局并恢复原`DataManager`尚未完整实机核对。
- 当前快照存在短时窗口“未响应”和启动期
  `SkeletonAnimationLODGlobalManager`/`TrapPoison`空引用日志；19:01实机
  连续运行6分钟并恢复操作，没有证明为本路线的永久卡死，但不能当作已修复。
- 正式发布前必须关闭测试入口、原型和运行追踪，并完成手柄回归。

## 下一会话的精确下一步

1. 只读读取本文件、`HANDOFF.md`、`DECISIONS.md`、
   `VERIFICATION.md`、`TASKS/BOSS2.1.md`和`TASKS/BOSS1.0.md`。
2. 若继续测试，先执行`boss 25`，验证66%/33%分界、百分比、红色分层和
   `phase next`；再测`boss 14`双生与`boss 05`原生场景。
3. 若继续实现，先移除高频诊断探针，再验证Esc退出后的正式存档数据恢复。

## 禁止重复

- 不把Boss生成到旧3BMod自制测试台。
- 不把`spawn`重新作为Boss完整测试入口。
- 不从显示名猜测Boss阶段；阈值必须来自当前实际Health实例的原生阶段来源。
- 不以Boss 27没有阶段线为BUG；该类型没有登记自身生命阶段。
- 不把本轮助手实机通过写成策划验收。
