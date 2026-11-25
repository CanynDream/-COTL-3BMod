# DIAG-ROOM-BLACKSCREEN：地牢切换房间黑屏

状态：诊断版已运行一轮，暂未复现

最后更新：2026-11-21 01:00（Asia/Shanghai）

## 目标

确认 2026-11-20 23:37 的地牢房间切换黑屏发生在插件状态、原生房间切换还是
渲染/相机层，并给出可证伪的最小复现步骤。

## 验收标准

- 明确插件 DLL 是否加载、房间切换事件是否触发、离开房间清理是否完成。
- 明确黑屏时游戏是死锁、持续渲染、崩溃还是仅加载帘未恢复。
- 通过插件关闭/启用对照，证明问题是否由当前 3BMod 构建引入。
- 在根因未证实前，不写修复或验收通过。

## 阻塞依赖

- 复现和对照测试必须由策划执行；助手不启动或控制游戏。

## 非目标

- 不在本轮改动玩法参数、敌人强化或 Boss Lab 路由。
- 不读取或写入正式存档。
- 不把“某条日志触发过”直接当成根因。

## 约束

- 当前阶段按策划要求以键鼠复现；输入中立架构不改变。
- 不覆盖用户未提交改动，不结束仍可能提供证据的游戏进程。

## 已完成

- 安装插件 SHA-256 为
  `5902F702A1238B6AB4EF56B5E225E530D57C2FDD4A05A5060DBE932E327526AA`，
  与 `obj/Release` 一致；进程 PID 664 于 23:23:04 启动后加载该版本。
- `BepInEx/LogOutput.log` 共 1898 行，最后写入 23:37:01；本次运行没有
  BepInEx Error/Warning 堆栈，唯一 Warning 是主菜单测试房按钮未找到父节点。
- 黑屏前最后处于血战地牢战斗；23:37:00 仍有熔岩蜗牛相关清理日志。
- `BiomeGenerator.OnBiomeLeftRoom` 已在 23:37:04 触发；49/50 和 74.2
  同时记录 `roomChangeClear: cleared=0`，说明离开旧房间的后置清理已走完。
- 23:37:04 后没有新房间激活、下一次房间清理或敌人组件日志。
- 黑屏进程仍存活且 Windows 标记为响应；约 6 秒采样消耗 22.55 秒 CPU，
  主线程和渲染线程均接近单核满载，工作集约 2.53 GiB。
- GPU 3D 占用连续采样约 46%，不是零渲染的进程死锁。
- Windows Application/System 近 40 分钟没有游戏崩溃、Application Hang、
  display driver TDR 或 WHEA 错误。
- 当前证据已排除：插件未加载、显存/显示驱动崩溃、进程完全无响应、旧房间
  `OnBiomeLeftRoom` 清理尚未进入。
- 新增`Diagnostics/RoomTransitionDiagnostics.cs`，记录`MMTransition.Show`、
  `ChangeRoom`、`ChangeRoomRoutine`、`BiomeRoom.Activate`、碰撞/寻路更新、
  玩家落位、`RoomBecameActive`和`ResumePlay`；切换超过2秒后每2秒写一次
  `isPlaying/canResume/stage/scene/frame`心跳。
- Release构建通过：插件和patcher均`0 warnings / 0 errors`；Harmony显式目标
  360；Boss HUD、DVD自然接入和Boss Lab路由检查继续通过。
- 新插件SHA-256
  `8B4923445E234CDA30DE1C13F775689346969EEA87967482C577D595C04A36FD`，
  安装产物与`obj/Release`一致；patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 2026-11-21 00:18-00:51实机跑图连续通过多个小怪房、Boss房与MiniBoss房，
  策划未再看到黑屏；诊断文件没有`heartbeat`超时记录。
- 本轮BepInEx共3256行，Error=0、Exception=0；仅保留4条主菜单按钮父节点
  Warning。

## 假设排序

1. 房间切换加载帘处于 `MMTransition.IsPlaying`，新房间激活后未调用恢复流程。
2. 新房间 `Activate/PlacePlayer/SetColliderAndUpdatePathfinding` 在某个原生或
   插件回调中持续占用主线程，导致房间可见化阶段不结束。
3. 新房间其实已激活，但镜头/遮罩停留在全黑画面；游戏逻辑和渲染仍在运行。
4. 原生反射或 Addressables 加载自身卡住，与 3BMod 无直接关系。

## 修改文件

- `TASKS/DIAG-ROOM-BLACKSCREEN.md`：记录当前诊断证据与假设。
- `BloodyBattleBalance/Diagnostics/RoomTransitionDiagnostics.cs`：新增房间切换
  分阶段日志和卡住心跳，不改变玩法。
- `BloodyBattleBalance/Plugin.cs`：每帧更新诊断心跳，关闭时重置状态。
- `BloodyBattleBalance/BloodyBattleBalance.csproj`：接入诊断源码。
- `HANDOFF.md`、`VERIFICATION.md`、`WORKLOG.md`：同步当前故障状态。

## 验证

- 构建：2026-11-20 23:48 Release；插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标360；项目现有静态检查全部通过。
- 实机：策划报告地牢内切房黑屏；游戏由策划启动，助手仅读取进程和日志。
- 新诊断版实机：2026-11-21完成一轮；未复现，不能据此关闭。
- 存档：未读取或写入。

## 已知问题与风险

- 尚不能证明是 3BMod 还是原生加载路径导致。
- BepInEx 日志没有原生场景/房间阶段时间线，单靠现有日志无法区分假设 1-3。
- 黑屏时主线程满载，仅根据 Windows 响应状态会误判为正常。

## 下一步

1. 保持当前分阶段诊断，不做黑屏修复。
2. 后续跑图若再次黑屏，停留至少10秒后结束游戏并保留日志。
3. 只有出现`heartbeat`且阶段停住时才转入根因定位。

## 禁止重复

- 不把缺日志当成“插件未运行”；本运行已证明插件初始化成功。
- 不把持续 GPU 占用解释为显卡崩溃；当前无 TDR，画面仍在持续绘制。
- 不通过多次盲测替代分阶段诊断。
