# 3BMod 当前交接

最后更新：2026-11-15 15:02（Asia/Shanghai）

## 当前目标

当前没有进行中的`3BXX`玩法任务。策划已明确放弃3B81系列；序号53的远程
避战强化代码和全部接入已回退，53恢复完整原生追踪。

AI任务继续暂停。

AI专题完整摘要：`TASKS/3BAI-HANDOFF.md`。

暂停前完整文档快照：
`docs/archive/2026-11-15-context-compression/`。

## 验收状态

- `3BAI2.3`：远程弹体避弹未验收；停在第七修正版已构建、未复测。
- `3BAI2.2`：移动专用AI基线已验收关闭。
- `3B81.1`、`3B81.0`：方案已放弃关闭，运行代码已回退。
- `3B80.0`：56顺序符文与首道扩散闪电已验收关闭。
- `3B79.0`：54十字架闪电已验收关闭。
- `3B78.0`：83尖刺对象池生命周期修复已构建，待实机。
- `3B74.0`：48双侧镜像弹道已构建，待实机。
- `3B77.0`、`3B76.0`及更早已验收任务见`VERIFICATION.md`。
- 当前没有已授权继续开发的AI任务。

## AI暂停点

- 测试房AIGoat只保留移动和远程弹体避弹；不索敌、不攻击、不处理近战/AOE。
- 当前实现为16方向移动候选、连续扫掠、移动优先、安全翻滚兜底和墙体探针。
- 最后一次真实游戏测试针对安装版SHA-256
  `904949C6803F5ED6867DD6E04DDDCA344C39C5BADA7F69A86013C7A25B3D61D2`。
- 当前安装版已回退3B81系列，AI运行代码没有变化；AI仍停在未复测的第七修正版。
- 第七修正版只提高了离墙优先级，尚未验证墙角行为是否通过。
- 人类输入示教训练方案已由策划放弃，不再继续设计。

## 最近AI证据

- 最近日志：`.test-captures/3bai2.3-runtime.pre-fix7.log`。
- 第七轮测试仍出现墙角偏好和5次投射物空间命中。
- `hitEvents`是碰撞/受击回调；该轮`hpDamageEvents=0`，不是真实HP损失。
- 97本体冲刺属于近战，不能计入远程弹体避弹通过率。

## 当前构建

- 分支：`main`；程序版本：`v0.2.0`；未提交本轮改动，未推送。
- 最后Release：2026-11-15 15:02。
- 插件和patcher：`0 warnings / 0 errors`。
- Harmony显式目标271项通过。
- 安装插件SHA-256：
  `9D193B997A1CDA2A4F6B2F575D7AA4082B157D8E764BFBD894EDC21C41C38444`
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`
- 安装产物与各自`obj/Release`逐字节一致。

## 测试配置

`BepInEx/config/local.cultofthelamb.bloodybattlebalance.cfg`：

- `EnableTestRoom=true`
- `EnableRuntimeTraces=true`
- `EnablePausedEnemyPrototypes=true`
- `EnableVerboseRuntimeLogs=false`

## 已知风险

- 当前安装的第七AI修正版未实机验证，不得写成通过。
- AI墙体评分尚可能过度挤压更安全的弹道候选。
- AI只检查测试房矩形边界，不检查房内静态障碍。
- AI只感知普通`Projectile`与`TennisBall`原生注册表。
- 97近战、AOE、毒区、火区和迫击炮落区不在当前AI能力内。
- 高密度弹幕可能出现无完全安全解；不得通过伤害入口取消伪装成功。
- `EnableRuntimeTraces=true`会放大日志量。
- 手柄完整导航、提示、焦点和物理设备回归仍未完成。

## Git与文件状态

- `ModDev`当前`git status --short`有190项，包含长期未提交的暂存删除、
  修改和未跟踪文件。
- 这些属于既有工作，不得清理、覆盖、重置或批量提交。
- `3B81.x`运行代码已回退；任务文档保留为放弃历史。
- `3BAI2.3`、`3B79.0`与`3B80.0`相关源码仍未提交。
- 未修改游戏资源或正式存档。

## 新对话启动

1. 读取本文件、`DECISIONS.md`、`VERIFICATION.md`和`TASKS/INDEX.md`。
2. 按策划给出的`3BXX`编号读取对应任务文档；不要先加载历史AI任务全文。
3. 只有恢复AI时才读`TASKS/3BAI-HANDOFF.md`，再按其中顺序查细节。
4. 玩法测试由策划执行；助手不得自行启动游戏。
5. 编号敌人实现前必须完成
   `序号 -> Addressable Key -> Prefab -> m_Script -> 精确类/程序集`预检。

## 精确下一步

1. 等待策划指定下一项`3BXX`任务。
2. 固定新任务范围和验收标准。
3. 编号敌人实现前重新完成完整身份预检。
