# 3BAI 专题交接

状态：暂停

最后更新：2026-11-15 13:04（Asia/Shanghai）

## 新对话读取顺序

1. `HANDOFF.md`：全项目当前状态。
2. `DECISIONS.md`：长期设计约束。
3. `VERIFICATION.md`：构建和近期实机证据。
4. 本文件：AI任务恢复摘要。
5. 恢复具体实现时再读`TASKS/3BAI2.3.md`。
6. 算法设计背景见`TASKS/3BAI2.1.md`。

完整暂停前快照：
`docs/archive/2026-11-15-context-compression/`。

## 暂停结论

- 策划已暂停AI任务，转回`3BXX`系列。
- 本轮不再改AI代码，不启动游戏。
- `3BAI2.2`移动专用基线已验收关闭。
- `3BAI2.3`远程弹体避弹未通过验收，停在**第七修正版已构建、未复测**。
- 最后一次真实游戏测试针对上一安装版SHA-256
  `904949C6803F5ED6867DD6E04DDDCA344C39C5BADA7F69A86013C7A25B3D61D2`。
- 当前工作区安装的是未测试的第七修正版SHA-256
  `1512C87A9243DE98ABC599AFAF1FD7C96DC4F28500341B253F4DA9FEA4D99A3D`。

## 当前范围

当前AIGoat只做测试房远程弹体避弹：

- 感知`Projectile.Projectiles`和`TennisBall.TennisBalls`。
- 支持直线、变速、角度递增、追踪、噪声和网球转向。
- 优先连续移动；仅无安全移动时使用原生翻滚。
- 不索敌、不攻击、不维护武器、不处理近战/AOE。
- 不从`Health.DealDamage`/`HealthPlayer.DealDamage`取消伤害。
- 只开放移动和翻滚输入，其他40个按钮接口对AI屏蔽。

## 当前模块

- `TestRoomAiGoatEvasionPlanner`：纯规划模块。
- `TestRoomAiGoatController`：威胁采集、运动参数、原生执行和诊断。
- 旧行为树和危险缓存整体`#if false`，不进入成品。
- AI最大生命仍为`9999`，但无GodMode、永久invincible或清弹能力。

## 当前核心算法

1. 每`0.03s`规划一次，停止风险观察至少`0.75s`。
2. 移动候选为16方向×`100%/65%`速度，只模拟实际
   `0.18s + 2物理步`执行窗口。
3. 单次安全移动承诺最多`0.18s`；到期后若停止路径安全就重新决策。
4. 移动候选使用相对线段连续碰撞、安全裕量和房间边界。
5. 移动候选包含墙体探针，长度为
   `max(2×角色半径, 最大移速×0.18s)`。
6. 多个移动/Roll都安全时，先比较离墙裕量；差距超过`0.12`时优先更靠内部。
7. 只有安全移动数为0时才评估翻滚。
8. 普通`Projectile`在原生`Dodging`有效期间忽略空间碰撞；仅检查起滚前和
   翻滚结束后的暴露窗口。
9. `TennisBall`仍全程做空间检查，因为它的立即结算路径不受`Dodging`免伤。
10. 标准翻滚无安全方向时，再评估按住到原生`DodgeMaxDuration=0.5s`。
11. 不存在完全安全翻滚时不请求“少受伤翻滚”，允许回退移动或正常受伤。
12. 不使用人类输入示教或训练方案。

## 七轮实机结论

- 已修复：`LeastDamageRoll`、边界与子弹碰撞混算、错误Coop山羊对象、
  30ms移动/待机抖动、标准翻滚被过度空间判定禁止、较长移动游走。
- 已确认普通弹翻滚在原生`Dodging`期间应忽略碰撞；网球不可使用同一假设。
- 第七轮测试前的问题：AI仍偏好向墙角移动，并在墙角被投射物碰撞。
- 第七轮测试日志：`.test-captures/3bai2.3-runtime.pre-fix7.log`。
- 第七轮汇总：`plans=1832`、`rollDecisions=20`、`dodgeStarts=18`、
  `noSafeDecisions=35`、`hitEvents=5`、`hpDamageEvents=0`、
  `maxAiTickMs=16.9936`。
- 所有命中仍为空间碰撞回调；测试房原始伤害为0，不能写成真实HP损失。

## 第七修正版未验证改动

- 安全候选先比较离墙裕量，再比较弹道间距。
- 离墙评分权重从`0.20`提高到`1.00`。
- 待机和无安全解分支补写真实`WallClearance`。
- 决策日志输出AI位置、`wallClearance`和实际选方向。

这些改动只完成Release构建，没有实机结果。

## 当前构建

- 最后Release：2026-11-15 00:34。
- 插件和patcher：`0 warnings / 0 errors`。
- Harmony显式目标265项通过。
- 插件SHA-256：
  `1512C87A9243DE98ABC599AFAF1FD7C96DC4F28500341B253F4DA9FEA4D99A3D`。
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致。

## 已知风险

- 第七修正版完全未在游戏中复测。
- 强离墙优先级可能挤压更安全的弹道方向，恢复测试时必须同时检查
  `wallClearance`和`hitEvents`。
- 只检查测试房矩形边界，不检查房内静态障碍。
- 只感知`Projectile.Projectiles`和`TennisBall.TennisBalls`。
- 网球转向用角度插值近似原生Quaternion插值。
- 特殊弹体父Spine时间缩放可能需要单独适配。
- 高密度弹幕可能不存在完全安全解；不得用伤害拦截伪造成功。
- 97本体冲刺属于近战，不纳入远程弹体通过标准。
- `EnableRuntimeTraces=true`会显著增加日志量。

## 恢复AI任务时的最小步骤

1. 先确认当前安装DLL哈希为`1512C87...99A3D`，并完整重启游戏。
2. 单敌少量直线弹：安全移动期间`dodgeStarts`不得增加。
3. 墙角场景：`wallClearance`应持续上升，不能反复选择更近墙方向。
4. 两只70交叉弹：检查标准/0.5s按住翻滚、`maxDodgeEntryMs`和命中来源。
5. 关闭AI后读取`[3BAI2.3] Runtime summary`，区分命中回调与真实HP损失。

## 禁止重复

- 不使用`LeastDamageRoll`。
- 不把边界越界计入子弹碰撞数。
- 不用完整长窗口否定可完成的短移动。
- 不把普通Projectile的Dodging门槛套给TennisBall。
- 不恢复旧索敌、攻击、武器或伤害拦截行为树。
- 不采集人类输入训练AI。
- 不把静态构建写成实机验收。
