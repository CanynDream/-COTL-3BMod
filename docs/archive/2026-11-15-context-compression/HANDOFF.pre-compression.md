# 3BMod 当前交接

最后更新：2026-11-15 00:34（Asia/Shanghai）

## 当前目标

`3BAI2.3`当前为AIGoat远程弹体移动优先避弹。规划器统一采集敌方
`Projectile`与`TennisBall`，先寻找连续安全移动；只有无安全移动路径时才
请求原生翻滚。索敌、攻击、武器、近战/AOE和伤害拦截继续停用。

AI专题入口：`TASKS/3BAI-HANDOFF.md`。任务细节和历史：
`TASKS/3BAI2.3.md`。算法方案：`TASKS/3BAI2.1.md`。

## 验收状态

- `3BAI2.3`：七轮实机均失败，第七轮算法修正版已构建，**等待复测**。
- `3BAI2.2`：移动专用干净基线已由策划验收关闭。
- `3BAI2.1`：移动优先避弹算法方案已完成，由`3BAI2.3`实现首版。
- `3BAI3.0`：能力型AI与19场景等价类矩阵仍为规格草案，待策划确认。
- `3B78.0`：83尖刺对象池生命周期修复已构建，待实机。
- `3B74.0`：48同轮双侧镜像弹道已构建，待实机。
- `3B77.0`、`3B76.0`及更早已验收任务见`VERIFICATION.md`。

## 最近实机证据

- 首两轮日志确认`LeastDamageRoll`、边界混算、长距离移动和错误山羊身份；
  97命中中6次是近战本体，不应计入远程弹体失败。
- 00:11第五轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix5.log`；
  20次Roll决策、23次实际起滚、12次零伤害命中，命中前仍为
  `moveSafe=0,rollSafe=0`。
- 00:26第六轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix6.log`；
  反复出现`SafeMovement, moveSafe=32`后待机，角色贴墙/墙角无效移动。
- 00:33第七轮日志保存为`.test-captures/3bai2.3-runtime.pre-fix7.log`；
  位置日志确认安全候选仍偏向墙角，5次零伤害命中。

## 当前实现

- 新增独立`TestRoomAiGoatEvasionPlanner`；控制器只提供威胁快照、运动上下文
  并执行规划结果。
- 普通弹预测线性、变速、角度递增、追踪和噪声；`TennisBall`预测转向、
  `volleyBurst`和生命周期。
- 每`0.03s`规划一次，视野至少`0.75s`；先过滤规划视野外的弹体，再评估
  16个移动方向×两档速度，全部失败后才评估16方向翻滚。
- 安全移动会保持到有效威胁清空或该路径失效；不再因“停下也安全”立即取消。
- 翻滚入口延迟包含原生剩余`DodgeDelay`；受击状态不把不可执行的移动当作方案。
- 安全移动承诺现在最多`0.18s`；到期后停止路径安全就重新决策，避免长距离游走。
- 已禁止`LeastDamageRoll`；只有至少一个完全安全翻滚才允许请求翻滚。
- 子弹碰撞与边界越界已拆分；安全翻滚还要求接触已进入翻滚入口窗口。
- Coop玩家晚初始化导致`IsGoat=false`时会强制归一化并刷新皮肤。
- 移动候选按`0.18s + 2物理步`评估，翻滚候选按实际入口+时长评估。
- 普通`Projectile`在原生`Dodging`有效期内不计空间碰撞；网球仍全程检查。
- 已删除`DelayRollMovement`，无安全移动时安全翻滚立即执行。
- 标准`0.3s`翻滚无安全方向时，评估按住到原生最大`0.5s`的延长翻滚。
- 移动候选增加墙体探针和离墙评分；日志输出位置与`wallClearance`。
- 安全移动/Roll先比较离墙裕量，再比较弹道间距；待机也记录真实离墙距离。
- 无索敌、攻击、重击、连段、武器维护、近战/AOE扫描或`Health.DealDamage`
  拦截。
- 翻滚按下/按住接口已重新开放；其余40个按钮接口对AIGoat返回未按下。
- 旧控制器、行为树和危险缓存继续整体停用，保留源码供参考。

## 当前构建

- 分支：`main`；版本：`v0.2.0`；未提交本轮改动，未推送。
- 最后Release：2026-11-15 00:34。
- 插件和patcher均为`0 warnings / 0 errors`。
- Harmony显式目标265项通过；另含动态按钮目标。
- 安装插件SHA-256：
  `1512C87A9243DE98ABC599AFAF1FD7C96DC4F28500341B253F4DA9FEA4D99A3D`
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

- 七轮避弹实机均未通过，第七修正版尚未复测。
- 当前只检查测试房矩形边界，没有检查房内静态障碍。
- 当前只感知`Projectile.Projectiles`与`TennisBall.TennisBalls`，其他特殊
  远程对象尚未接入。
- `0.03s`规划周期、`0.75s`视野、安全裕量和评分仍待复测调参。
- `TennisBall`转向使用角度插值近似原生Quaternion插值；特殊弹体Spine时间
  缩放也可能需要单独适配。
- 高密度弹幕可能不存在完全安全解；此时允许真实受伤，不能偷偷取消伤害。
- 97本体冲刺是近战，不属于远程弹体通过标准。
- `EnableRuntimeTraces=true`会显著增加日志量。
- 手柄导航、提示、焦点和物理设备回归仍是发布前必须完成的适配项。

## Git与文件状态

- `ModDev`当前`git status --short`有184项，包含长期未提交的暂存删除、
  修改和未跟踪文件。
- 这些属于既有工作，不得清理、覆盖、重置或批量提交。
- `3BAI2.3`本轮新增规划器、修改AIGoat控制器/csproj并更新任务文档；
  未改游戏资源或正式存档。
- 截至22:12:26观察到游戏进程运行（PID 39600）；助手未操作游戏，
  也未读取尚未结束的测试结果。

## 新对话启动

1. 读取本文件、`DECISIONS.md`、`VERIFICATION.md`和`TASKS/INDEX.md`。
2. AIGoat任务只读`TASKS/3BAI2.3.md`、`TASKS/3BAI2.1.md`和
   `TASKS/3BAI-HANDOFF.md`。
3. 其他历史按关键词查`WORKLOG.md`，不要整篇加载。
4. 玩法测试由策划执行；助手不得自行启动游戏。
5. 编号敌人实现前必须完成
   `序号 -> Addressable Key -> Prefab -> m_Script -> 精确类/程序集`预检。

## 精确下一步

1. 单敌少量直线弹验证`moveSafe>0`时不Roll。
2. 逼到墙角验证安全候选优先使`wallClearance`上升。
3. 通过后再测两只70交叉弹与标准/延长翻滚。
