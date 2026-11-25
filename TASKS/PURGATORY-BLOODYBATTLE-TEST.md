# PURGATORY-BLOODYBATTLE-TEST：血战难度炼狱一轮测试

状态：进行中，待策划实机

最后更新：2026-11-20 12:29（Asia/Shanghai）

## 目标

使用已选择血战难度`102`的正式存档，在炼狱中完成一轮测试，统一启用全部3BMod
小怪与武器改动，并采集只属于本轮的运行日志用于战后问题分析。

## 验收标准

- 测试配置为`EnableTestRoom=true`、`EnableRuntimeTraces=true`、
  `EnableVerboseRuntimeLogs=true`、`EnablePausedEnemyPrototypes=true`。
- 日志证明插件0.2.0加载，出现
  `active mode enabled; selected=102`，并记录Harmony显式目标345。
- 本轮测试不把普通难度或主菜单状态误判为血战。
- 一轮结束后生成Markdown、JSON和合并日志，能够区分插件未加载、血战未激活、
  运行错误、警告和功能日志覆盖不足。
- 策划反馈胜负与明显画面/手感问题；日志结论不替代实机验收。

## 阻塞依赖

- 实机部分等待策划执行；助手不启动或操作游戏。

## 非目标

- 不把炼狱位置本身当作3BMod总开关。
- 不在普通难度启用3BMod小怪或武器改动。
- 不把本轮日志无报错直接标记为整体验收通过。

## 约束

- 存档必须正常选择血战难度；进入炼狱不会改变这个总门控。
- 本轮保留炼狱取消重入冷却功能，作为同轮测试内容。
- 不覆盖用户工作树或正式存档。

## 记录模块

- 开始标记：`Tools/start-purgatory-bloody-test.ps1`
- 战后分析：`Tools/analyze-purgatory-bloody-test.ps1`
- 标记文件：`.test-captures/purgatory-bloody-test-session.json`
- 报告：`.test-captures/<sessionId>.analysis.md`
- 合并日志：`.test-captures/<sessionId>.combined.log`

## 实机步骤

1. 完全退出并重启游戏，确认存档难度为血战`102`。
2. 进入炼狱并完成一轮，尽量覆盖武器、普通小怪、精英、炮台、召唤和复活。
3. 返回主基地后立即再次进入炼狱一次，验证取消重入冷却。
4. 退出炼狱并告知助手“一轮测试结束”。
5. 助手分析日志并给出问题判断。

## 验证

- 源码：总开关继续只由`DifficultyManager.PrimaryDifficulty == 102`启用。
- 构建：使用当前已安装炼狱取消重入冷却版。
- Alpha1.0会话`purgatory-bloody-20261120-000600`已完成并用于问题分析。
- 首轮发现：批量同名实例名称后缀、血墙弹体启动空引用、高速弹体无效碰撞器。
- Alpha1.0反馈还发现63连续受击反复回钻；3B66.3已修复并完成Release构建。
- 反馈正式房间屏障眼仍为原版；3B65.1已接入自然生成DVD并完成Release构建。
- 修复版新会话`purgatory-bloody-20261120-122923`已建立，待策划复测。
- 实机：首轮完成，修复版待复测。

## 已知风险

- 某些视觉、碰撞、手感和数值平衡问题不会主动写入异常日志。
- 未更新的功能日志只表示本轮未遇到相关敌人或未触发相关分支。

## 下一步

1. 助手完成会话标记和日志工具空跑检查。
2. 策划完成血战难度炼狱一轮测试。
3. 助手分析本轮日志并定位问题。

