# 3BMod 当前交接

最后更新：2026-11-22 19:10（Asia/Shanghai）

BOSS系列详细交接：`TASKS/BOSS-HANDOFF.md`。

本次压缩快照：
`docs/archive/2026-11-22-boss-context-compression/`。

## 当前目标

BOSS系列本轮开发已由用户叫停。`BOSS2.1`正常地牢Boss房路线已由助手完成
实机功能验证，尚未获得策划最终验收。下一会话从`BOSS-HANDOFF.md`恢复，
不要重新开启本轮测试。

## 活动任务

- `BOSS2.1`：`boss 27`已验证可从测试房进入Dungeon 1正常Boss房、生成
  Amdusias、移动、开启命令台并执行`restart`；待策划验收。
- `BOSS1.0`：单/双Boss阶段线、百分比和逐级红色带已实现；尚无带实际阶段
  阈值Boss的实机视觉证据。
- `BOSS2.0`：58个两位序号与三条键鼠命令保留；完整Boss测试宿主由2.1取代。
- `CR2`：小怪/武器静态修复完成，仍有32条风险和8条修复待实机。
- `MULTI-INSTANCE-ALPHA1.0`、`3B66.3`、`3B65.1`和
  `PURGATORY-BLOODYBATTLE-TEST`待复测。
- `DIAG-ROOM-BLACKSCREEN`保持未定位；最近未复现，不能关闭。
- `3BAI2.3`暂停，恢复只读`TASKS/3BAI-HANDOFF.md`。

## BOSS2.1最新实机结论

- 2026-11-22 19:01-19:07由助手按用户明确授权测试。
- `boss 27`选择`MiniBossFloor`，加载
  `Assets/_Rooms/Boss Room Dungeon 1_1.prefab`。
- 原生Mini Boss清理后生成`Boss Lab 27 Amdusias`，Health数量1，顶栏正常。
- 玩家从`Idle`进入`Moving`，坐标由`(5.10,4.67)`到`(7.37,5.21)`；
  镜头和键鼠操作可恢复。
- 正常Boss房内命令台可重新打开；`restart`在19:05成功重建房间和Boss。
- `phase next`对27明确提示无生命阶段阈值。27的精确类为
  `EnemyWormTurret / Assembly-CSharp`，不在21类阶段登记表中，符合设计。
- 未验证退出后原`DataManager`恢复，因此不能宣称存档隔离已完整实机通过。

## 最近构建

- Release：2026-11-22 18:54；插件与patcher均0 warnings / 0 errors。
- Harmony显式目标360；飞斧、DVD、Boss HUD和Boss Lab路线检查通过。
- 插件SHA-256：
  `21C6EF5774750D9A44478C91DDA4C7290DDF619FC28B8C4019003446518AEEDE`。
- patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与各自`obj/Release`逐字节一致。

## 本轮代码变化

- `TestRoom/BossLabController.cs`增加正常房间等待探针、活动Boss每2秒状态探针
  和BossIntro精确类型日志。
- 这些探针没有改变路线判定，但会持续写日志；发布前应移除或大幅降频。
- `Tools/run-boss-agent-smoke.ps1`新增键鼠自动冒烟脚本，供后续授权测试复用。

## 证据入口

- `TASKS/BOSS-HANDOFF.md`：BOSS系列状态、截图、日志哈希与下一步。
- `TASKS/BOSS2.1.md`：正常Boss房路线。
- `TASKS/BOSS2.0.md`：58个序号、命令与路线风险。
- `TASKS/BOSS1.0.md`：21类阶段阈值来源和HUD参数。
- `VERIFICATION.md`：构建与实机摘要。
- `ModDev/.test-captures/boss2.1-agent-20261122-1907.*`：本轮原始证据。

## 近期已确认状态

- 2026-11-21血战跑图覆盖111条矩阵中的33类普通敌人；23类已实现/保持，
  31/66/67只有建议。
- 该轮经过普通房、Boss房和MiniBoss房，未复现黑屏；日志无Error/Exception，
  房间切换诊断无超时心跳。
- CR2已修复跨武器流血污染、飞斧对象池陈旧ID、39/33重启用失效和
  63/65编译错误；均不得写入验收通过。
- Alpha1.0已确认批量同名后缀是“只有一只有效”的主要原因，12个模块已接入
  `EnemyTargetName.Normalize`。
- `3B90.0`至`3B96.0`、`3B78.0`、`3B74.0`等任务已验收；详情查
  `VERIFICATION.md`与`TASKS/INDEX.md`。

## 已知风险

- `EnableTestRoom=true`
- `EnableRuntimeTraces=true`
- `EnablePausedEnemyPrototypes=true`
- `EnableVerboseRuntimeLogs=true`
- 当前已安装版本保留Boss Lab诊断探针。
- 启动期存在`SkeletonAnimationLODGlobalManager.Update`和`TrapPoison.OnEnable`
  空引用日志；未证明与Boss路线根因相关。
- 曾观察到短时窗口“未响应”；最新一轮连续运行6分钟，Boss房更新、移动和
  `restart`正常。风险保留，不能宣称已彻底修复。
- 手柄导航、提示、焦点、字形和物理设备回归尚未完成。

## Git与文件状态

- 当前目录未检测到可访问`.git`，无法核对分支、HEAD、暂存区或提交状态。
- 工作区长期包含策划既有修改与3BMod新增文件；不得清理、覆盖、重置或提交。

## 精确下一步

1. 先读`TASKS/BOSS-HANDOFF.md`，不要重新探索已证实的`boss 27`路线。
2. BOSS1.0实机优先测试`boss 25`的66%/33%阶段，再测双生和原生场景。
3. 测试Esc退出后的原`DataManager`恢复；发布前移除诊断探针并关闭测试配置。

## 新对话启动

1. 读取本文件、`DECISIONS.md`、`VERIFICATION.md`、`TASKS/INDEX.md`。
2. 只按当前任务编号读取`TASKS/<id>.md`。
3. 编号敌人实现前完成
   `序号 -> Addressable Key -> Prefab -> m_Script -> 精确类/程序集`。
4. 按用户当前授权决定是否由助手启动游戏；不得默认扩大授权。
