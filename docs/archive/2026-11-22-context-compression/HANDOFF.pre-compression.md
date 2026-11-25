# 3BMod 当前交接

最后更新：2026-11-22 16:38（Asia/Shanghai）

压缩前完整原文：
`docs/archive/2026-11-19-context-compression/`。

## 当前目标

当前优先任务为`3B96.0`：重击飞斧消除敌方普通弹丸时，播放原版撞墙消失的
粒子、命中 Prefab、碎屑、轻震和音效，同时保持无伤害、无爆炸、无分裂。

活动任务还包括：`BOSS1.0`与`BOSS2.0`构建完成待实机；`CR2`静态修复完成待
实机回归；`MULTI-INSTANCE-ALPHA1.0`、`3B66.3`、`3B65.1`和
`PURGATORY-BLOODYBATTLE-TEST`待复测；黑屏诊断保持但当前未复现。

## 3B96.0当前状态

- 飞斧破弹的两条路径，即注册弹体扫掠与物理查询兜底，均改走纯表现辅助方法。
- 表现精确复刻`Projectile.OnRayEnter2D`墙体分支的视觉段：
  `EmitParticle(0.2f)`、`hitPrefab`、`SpawnChunks`、轻震和
  `event:/player/Curses/arrow_hitwall`；性能模式按原版跳过前三项视觉。
- 表现后仍用`Projectile.DestroyProjectile(true)`强制回收。表现反射异常时只
  记录一次警告，不会留下危险弹体。
- 为复刻原版同点连续撞墙的视觉叠加，飞斧在`0.45s`窗口内连续破弹时逐次放大
  粒子和`hitPrefab`，每击`+0.2×`、最高`2.6×`；停顿后重置。
- 不调用虚`EndOfLife`，不进入`ProjectileSplit`、完整`OnRayEnter2D`、
  `CreateExplosion`或伤害分支。
- 新增`Tools/verify-thrown-axe-wall-hit-feedback.ps1`并接入`build.ps1`。
- 基础撞墙表现已获策划首轮实机确认；连续放大版待复测，不得标记验收。

## 最近构建

- 2026-11-22 16:38 Release增量构建；插件与patcher均0 warnings / 0 errors。
- Harmony显式目标360；飞斧撞墙表现、DVD、Boss HUD规则和Boss Lab路线检查通过。
- 插件SHA-256：
  `EC1C82622D00002574FC6732FEE5652860434F4C4E8A38ABADDD803108516507`。
- patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与各自`obj/Release`逐字节一致。
- 最近一次真实游戏验证仍为2026-11-21 00:18-00:51血战跑图；本任务未启动游戏。

## 近期已确认状态

- 黑屏当轮未复现，日志无Error/Exception，房间诊断无超时心跳；不能关闭
  `DIAG-ROOM-BLACKSCREEN`。
- 敌人覆盖审计：111条普通小怪中77条已实现/保持、34条待对账；本轮31/66/67
  只有建议。证据入口`outputs/ENEMY-COVERAGE/2026-11-21-current-run.md`。
- BOSS1.0已接入21个Boss/HUD阶段类型的原生阈值竖线、百分比与四级红色带。
- BOSS2.0提供`boss 01..58`、`phase next`、`restart`；旧`spawn`路径被拒绝。
- CR2已修复跨武器流血污染、飞斧对象池陈旧ID、39/33重启用失效和63/65编译
  错误；所有修复仍待策划实机。
- Alpha1.0已确认批量同名后缀是“只有一只有效”的主要代码原因，12个模块已接
  入`EnemyTargetName.Normalize`。
- 3B66.3已为63/65增加出土保护和受击回钻冷却；3B65.1已接入正式房间DVD三眼组。
- 3B90.0-3B95.0、3B78.0、3B74.0等已由策划验收；详细参数见
  `VERIFICATION.md`与`TASKS/INDEX.md`。

## 最近文档交付

- 武器重击中英表已按当前7把武器源码同步，正式范围`A1:M8`。
- 全小怪图鉴已补充“对外公告”列，69个已实现条目具有玩家向公告；保持和建议项
  未冒充上线。

## 已知风险

- `EnableTestRoom=true`
- `EnableRuntimeTraces=true`
- `EnablePausedEnemyPrototypes=true`
- `EnableVerboseRuntimeLogs=true`
- 3B63.0实验诊断是否仍在当前构建，需发布清理阶段确认。
- 63/65原生只有钻地轨迹；82/83测试房土堆路线不得重新冒充修复成功。
- 手柄导航、提示、焦点、字形和物理设备回归尚未完成；当前按策划安排键鼠优先。
- `3B64.0`暂缓；`CR1`和`CR2`仍有实机风险项。

发布前必须关闭测试房、暂停原型和运行追踪，并完成发布菜单门控。

## Git与文件状态

- 当前目录未检测到可访问的`.git`，无法核对分支、HEAD、暂存区或未提交统计。
- 工作区长期包含策划既有修改与3BMod新增文件；不得清理、覆盖、重置或擅自拆改。
- 提交和推送由策划执行；本任务只修改明确列出的任务、源码、工具和记录文件。

## 新对话启动

1. 读取本文件、`DECISIONS.md`、`VERIFICATION.md`、`TASKS/INDEX.md`。
2. 只按当前任务编号读取`TASKS/<id>.md`。
3. 编号敌人实现前完成
   `序号 -> Addressable Key -> Prefab -> m_Script -> 精确类/程序集`。
4. 游戏测试由策划执行；助手不得自行启动或操作游戏。

## 精确下一步

1. 策划用炮台高速连续发射，验证3B96.0前三至九发逐渐放大、最高`2.6×`，
   停顿`0.45s`后重置，并复测性能模式、回程破弹与无伤害/无分裂。
2. 继续对账34条小怪工作表建议项，优先31/66/67，并由策划决定下一批优先级。
3. 黑屏仅在新一次复现且产生超时心跳时恢复专项排查；MiniBoss另立Boss规格。
