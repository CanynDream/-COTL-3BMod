# BOSS3.8：08–56测试指令刷新实机审计

状态：实机审计完成；08–56均为显式pending，待策划决定实施顺序

最后更新：2026-11-23 13:00（Asia/Shanghai）

## 目标

由助手在真实游戏内测试房依次提交`boss 08..boss 56`，记录每条命令的
接受、路线解析、刷新结果和控制台反馈，确认当前08–56的实际刷新状态。

## 验收标准

- 真实游戏进程从测试房接受并记录08–56共49次命令。
- 每条命令都有明确结果：Boss刷新成功、明确pending或明确失败。
- 当前pending路线不得刷新Boss、Health、场景或通用Boss房回退。
- `boss 57`及更高编号被拒绝，不出现在可执行范围。
- 保存完整运行日志和至少一张控制台截图；输出逐条汇总。
- 本任务只陈述实测结果，不把pending写成已实现或策划验收。

## 阻塞依赖

- 无；策划已明确授权助手启动和控制游戏进行本任务测试。

## 非目标

- 不在本任务实现08–56的原生场景适配器。
- 不修改正式存档。
- 不把测试房Prefab直接spawn当作原生Boss路线。

## 约束

- 使用测试房临时数据和存档隔离。
- 当前键鼠优先；手柄回归仍延后。
- 不覆盖历史测试日志，新证据使用`boss3.8-*`独立文件名。
- 遇异常时区分：插件未加载、测试房未就绪、命令未接受、路线pending、
  加载异常和Boss未激活。

## 测试方法

1. 通过`BBB_AUTO_TEST_BOSS=8`启动测试房，确认插件与Boss Lab就绪。
2. 由本地测试标记触发游戏内批量调度，但每条仍进入正式
   `TestRoomSpawnConsole`命令解析。
3. 再提交`boss 57`与`boss 58`验证拒绝。
4. 保存runtime、BepInEx和窗口截图，生成逐项结果表。

## 已完成

- 已确认当前`BossNativeRouteCatalog`中08–56全部为
  `Pending/Unresolved`，并有显式pending原因。
- 已确认命令解析范围和控制台上限为`boss 01..56`。
- 新增可重复的`Tools/test-boss-refresh-sweep.ps1`。
- 启动尝试1：直接启动exe时Steamworks未初始化，未进入测试房。
- 启动尝试2：经Steam启动后游戏正常显示启动画面，但窗口标题为空，
  首次窗口定位逻辑未识别；未提交任何Boss命令。
- 启动尝试3：已能识别窗口，但`SendKeys`未越过“按任意键开始”，
  测试房未进入；未提交任何Boss命令。
- 已把窗口识别改为按游戏进程选择最大可见窗口，并改用前台激活、鼠标点击
  和`keybd_event`发送启动/菜单输入。
- 2026-11-23 12:55实机完成49条命令：
  - 08–56全部`Submitted=True`、`Accepted=True`；
  - 08–56全部`Refreshed=False`、`NativeRoutePending=True`；
  - 原生Boss解析0、场景或普通Boss房进入0；
  - `boss 57`、`boss 58`均被拒绝。

## 修改文件

- `BloodyBattleBalance/TestRoom/TestRoomController.cs`：增加仅由本地标记
  触发的自动检查缝、启动场景跳过和批量调度。
- `BloodyBattleBalance/TestRoom/TestRoomSpawnConsole.cs`：提供自动化调用正式
  命令解析的内部入口。
- `Tools/test-boss-refresh-sweep.ps1`：可重复执行08–56刷新审计。
- `Tools/summarize-boss-refresh-sweep.ps1`：生成逐项CSV并核对完整性。
- `outputs/BOSS3.8/refresh-sweep-report.md`、日志、截图和汇总CSV。

## 验证

- 构建：2026-11-23 12:57 Release；插件与patcher均0 warnings / 0 errors；
  Harmony显式目标361。
- 实机：2026-11-23 12:55，49条命令全部走正式控制台命令路径并返回
  显式pending；0个Boss刷新，0个场景切换，0个普通房回退。
- 越界：`boss 57`、`boss 58`均在提交后按`01..56`范围拒绝。
- BepInEx日志SHA-256：
  `2237839B4BB463DD5CB71D976A773A3A73B58FA1EE24A402FB4FDBAD8E86B9E0`。
- runtime日志SHA-256：
  `0C7DA7D7C7302A9BA6AC10111A82F580F5B54E2E0EABE4832B148D396639963D`。
- 汇总CSV SHA-256：
  `0EBC4A6A5771F491376596FA5B8A99140BC5CD026F5DC2E22766C51D0273A42C`。
- 测试房截图SHA-256：
  `46F893807A04C3427374DB58A7015B81C8083736B0B039EAD79650B7FEFCA45D`。
- 最终插件SHA-256：
  `25E9A281B50822C7FD21FB94AFC6B318257CABE4EAEED2F4C2034A8E5D28277F`；
  安装产物与`obj/Release`一致。

## 已知问题与风险

- 08–56在当前构建中全部不会刷新Boss；这是原生适配器未实现，不是命令遗漏。
- 自动检查缝读取`ModDev/.test-captures/boss3.8-auto-sweep.txt`后立即删除；
  正常启动没有该文件时不会改变行为。
- 发布前应复查测试标记入口是否需要移除或继续作为开发工具保留。

## 下一步

1. 策划决定08–56的首批原生适配器优先级。
2. 首批实现后复用本批量审计脚本复测刷新数量。
3. 任何确有Boss刷新的批次，再进入原生战斗与生命周期验收。

## 禁止重复

- 不把静态路线检查当成游戏内刷新证据。
- 不请求策划重复执行本次已获授权的自动测试。
- 不把pending路线回退到Dungeon 1通用房或Prefab直接spawn。
