# 3BMod 当前交接

最后更新：2026-11-24 21:24（Asia/Shanghai）

当前详细记录：`TASKS/Tarot1.0.md`、`TASKS/BOSS3.9.md`。

## 当前目标

`Tarot1.0`已完成当前安装版全量正式塔罗牌面导出：85张透明底PNG写入
`ModDev/Tarot/`，均按简体中文译名命名，保持原始尺寸且PNG数据零压缩。
技术校验完成，等待策划查看并验收。`BOSS3.9`状态不变，等待生命周期回归与
策划验收。

## 当前结果

- `Tarot1.0`：104项`TarotCards.Card`中，正式
  `DataManager.AllTrinkets`共85项；85/85均有真实`Card Front`牌面。
- 输出验证：85个唯一中文文件名、85张RGBA透明图、非PNG文件0；
  尺寸与图集原始矩形一致，Deflate全部为stored无压缩块。
- 逐牌映射及哈希：
  `outputs/Tarot1.0/Tarot1.0.manifest.json`；
  回读报告：
  `outputs/Tarot1.0/Tarot1.0.verify.json`；
  总览图：
  `outputs/Tarot1.0/Tarot1.0.contact-sheet.png`。
- 3B69剔除7个零引用条目后为49项：
  `B69-001..B69-049`、`boss 01..49`。
- 剔除：King of Lambs NG+、King Jailer NG+、Dorry/NG+、Brogy/NG+、Thoas NG+。
- 依据：Addressable Key与Prefab路径在全部3421个bundle中均0引用；
  游戏源码无精确类或`Enemy`枚举触发入口。
- 全量测试：`CommandsTested=42`、`Refreshed=42`、
  `PendingNoRefresh=0`、`Incomplete=0`。
- 工作簿：49行、49图、`BossCatalogTable=A6:Y55`、公式错误0。

## 原生路线

- `01–07`：各自正式Boss场景。
- D1–D4：普通MiniBoss房和对应`_P2` Juiced房。
- D5/D6：原生DLC MiniBoss Manager及正确根索引。
- `18`：Dungeon6 Executioner LeaderRoom，`EnemyBruteBoss`。
- `29`：Dungeon2 Story Room Leader 4，`EnemyHopperAOE`。
- `32`：Dungeon Boss 2，Heket原生召唤
  `EnemyHopperMortarMiniboss`。
- 所有路线进入前设置`AllowSaving=false`、`DisableSaving=true`。

## 最近构建

- Release：2026-11-24 00:35。
- 插件和patcher均`0 warnings / 0 errors`；Harmony显式目标361。
- 插件SHA-256：
  `CA59A0D8D56E2F76F95C3245B6FDBCC87461A8740143704213CAEC83B50FFA53`。
- patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与各自`obj/Release`一致。

## 最近实机验证

- `Tarot1.0`为静态资源导出，不需要启动游戏，也未读取或写入存档。
- 证据前缀：
  `.test-captures/boss3.9-refresh-20261124-002408`。
- runtime SHA-256：
  `D305454EED700635EDF86213CEE36553A704063A7D3DF28BD94405BA55BE3DF7`。
- BepInEx SHA-256：
  `FF55C358FD7E495C8C4208CEA4ED5F6BD1689B345F2BAC54062494B15E36E58D`。
- 截图SHA-256：
  `22FC462F442988CD758367073E6A34A8612739B4B61836C0740CEBE92B7346C6`。
- `test-boss-lab-routes.ps1`：49个唯一索引/Key，移除项不可路由。
- `test-boss-native-routes.ps1`：49条原生路线通过。

## 工作簿

- `Tarot1.0`交付目录：`ModDev/Tarot/`（85张PNG，52,834,426字节）。
- `Tarot1.0`清单SHA-256：
  `E4E131A1F584EDCAA71375806E8EA1BB5849A0D1FCA3A99E94CA5CAB46CDB7BA`。
- 主文件：
  `outputs/BOSS3.7/3B69_全小BOSS与大BOSS图鉴_推荐强化方案.xlsx`。
- SHA-256：
  `D4041D5C5243D77A2C843F92342AEE8D3C45E8DBC3CC094A39E286ADE22DD825`。
- 修改前备份：
  `outputs/BOSS3.9/3B69_BOSS3.9.pre-edit-backup.xlsx`，
  SHA-256
  `FD356C4777ED2A2E9D39965E782C075BE5511F3F679EB74E7766C997CAF3C506`。
- 按策划要求，同内容已复制到桌面：
  `C:\Users\lenovo\Desktop\3B69_BOSS原表.xlsx`；哈希一致。

## 未完成与风险

- `Tarot1.0`尚未由策划进行命名和牌面视觉验收；如命名口径变化需重跑导出。
- 104个枚举含武器、咒术和遗留定义，交付只包含85项正式塔罗，不能混用两个数量。
- 尚未由策划验收；助手技术测试不能写成正式验收。
- 08–49尚未回归死亡、奖励、退出、重开和`restart`生命周期。
- 01–07的同类生命周期仍需回归。
- 当前键鼠优先；手柄导航、提示、字形和物理设备回归尚未完成。
- 已安装版本仍开启测试入口、运行追踪、原型和详细日志。
- 启动期`SkeletonAnimationLODGlobalManager`/`TrapPoison`空引用仍需观察。
- 根目录没有可用Git元数据，无法提供未提交清单；不得清理用户改动。
- 本轮改动涉及Boss路线、自动测试队列、工作簿、审计工具和交接文档；
  未执行提交，均由策划自行管理。

## 精确下一步

1. 策划查看`ModDev/Tarot/`与85图总览，确认命名和牌面后给出`Tarot1.0`
   验收结果。
2. 策划查看49项图鉴、连续编号和移除审计，并给出`BOSS3.9`验收结果。
3. 在真实游戏中回归`boss 08..49`和`restart`；刷新已通过，本步只确认生命周期。

## 新对话启动

1. 读取本文件、`DECISIONS.md`、`VERIFICATION.md`，以及当前
   `TASKS/Tarot1.0.md`或`TASKS/BOSS3.9.md`。
2. 编号敌人实现前完成
   `序号 -> Addressable Key -> Prefab -> m_Script -> 精确类/程序集`。
3. 只有策划明确授权时才启动和操作游戏测试。
