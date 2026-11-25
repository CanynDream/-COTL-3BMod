# 3BMod 验证记录

最后更新：2026-11-24 21:24（Asia/Shanghai）

本文件保留当前构建、近期验收、未完成项和风险。完整压缩前记录：
`docs/archive/2026-11-22-context-compression/VERIFICATION.pre-compression.md`。

## 2026-11-24 21:15-21:24 Tarot1.0全塔罗牌牌面导出

- 当前`TarotCards.Card`共104项；正式`DataManager.AllTrinkets`为85项。
  85项正式塔罗均有非空`TarotCards.Skin`映射，并解析到真实
  `WeaponCard` `Card Front`图集帧。
- 从`resources.assets` PathID `626`读取8192×2048 `WeaponCard`纹理；
  图集PathID `1413`、Spine骨架PathID `1412`。
- 已输出`ModDev/Tarot/`下85张RGBA PNG，全部以当前简体中文译名命名；
  文件名、牌面映射和逐文件哈希见
  `ModDev/outputs/Tarot1.0/Tarot1.0.manifest.json`。
- 回读结果：`officialCards=85`、`pngFiles=85`、`uniqueFilenames=85`、
  `transparentImages=85`、非PNG文件0。
- 85张均通过透明像素、RGBA模式、原始尺寸和PNG流校验。尺寸集合：
  `309×494 / 311×499 / 311×501 / 312×497 / 312×498 / 312×499 / 314×501`。
- PNG均为零压缩存储：zlib头`78 01`，全部Deflate块为stored类型；
  总大小52,834,426字节。
- 85图总览：
  `ModDev/outputs/Tarot1.0/Tarot1.0.contact-sheet.png`，
  SHA-256
  `C21807A54A9E98137BB0DB7DF7DA01447F0414B32E5F9EE54E9CA64713B53F13`。
- PNG内容聚合哈希：
  `3E0E40E91C93CDC9FD63230DD934B495D853E464114BDB0974B83E755D950CE9`。
- 清单SHA-256：
  `E4E131A1F584EDCAA71375806E8EA1BB5849A0D1FCA3A99E94CA5CAB46CDB7BA`；
  回读校验报告SHA-256：
  `A92C311109C114E9ED1F070AFC543DDECC878F4CEF0C920FB13CC86D0C882EE9`。
- 输入`Assembly-CSharp.dll` SHA-256：
  `CD4652D07F6603480BA51E097E91D5EC368BED5D5635174B2F881078D77672C0`；
  `resources.assets` SHA-256：
  `06EC3B51629339C967540D3DDD6ADC2AD14B19EF7B9125919FEDB7E9E0090700`。
- 本任务无需构建或实机测试；技术验证完成，待策划验收，不写为正式验收。

## 2026-11-24 00:15-00:31 BOSS3.9 08–49全量原生刷新

- 策划明确授权助手启动、控制和测试游戏。
- 7个零引用条目从图鉴与命令剔除，连续重排为
  `B69-001..B69-049`、`boss 01..49`；保留49张对应图片。
- 工作簿：4个工作表、`BossCatalogTable=A6:Y55`、49行、49图、公式错误0。
- 工作簿SHA-256：
  `D4041D5C5243D77A2C843F92342AEE8D3C45E8DBC3CC094A39E286ADE22DD825`；
  修改前备份`outputs/BOSS3.9/3B69_BOSS3.9.pre-edit-backup.xlsx`，
  SHA-256`FD356C4777ED2A2E9D39965E782C075BE5511F3F679EB74E7766C997CAF3C506`。
- 全量游戏内结果：42条命令全部提交并接受，
  `Refreshed=True=42`、`NativeRoutePending=0`、失败0。
- `boss 16`修正为`EnemyHole`；`boss 18`为原生LeaderRoom
  `EnemyBruteBoss`；`boss 29`为原生Gusion Easy房
  `EnemyHopperAOE`；`boss 32`为Heket原生召唤
  `EnemyHopperMortarMiniboss`。
- runtime SHA-256：
  `D305454EED700635EDF86213CEE36553A704063A7D3DF28BD94405BA55BE3DF7`；
  BepInEx SHA-256：
  `FF55C358FD7E495C8C4208CEA4ED5F6BD1689B345F2BAC54062494B15E36E58D`；
  截图SHA-256：
  `22FC462F442988CD758367073E6A34A8612739B4B61836C0740CEBE92B7346C6`。
- 00:35 Release构建通过，插件/patcher均`0 warnings / 0 errors`，Harmony目标361。
  插件SHA-256：
  `CA59A0D8D56E2F76F95C3245B6FDBCC87461A8740143704213CAEC83B50FFA53`；
  patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- `test-boss-lab-routes.ps1`验证49个唯一索引/Key及移除项不可路由；
  `test-boss-native-routes.ps1`验证49条原生路线。
- 这是助手技术验证，不等于策划验收；死亡、奖励、退出、重开、
  `restart`和手柄回归仍未闭环。

## 2026-11-23 12:55-13:00 BOSS3.8 08–56刷新审计

- 策划明确授权助手启动和控制游戏，测试`boss 08..56`的指令刷新状态。
- 真实游戏测试房内共提交49条Boss命令；每条均经过正式
  `TestRoomSpawnConsole`命令解析。
- 结果：
  - `Submitted=True`：49
  - `Accepted=True`：49
  - `NativeRoutePending=True`：49
  - `Refreshed=True`：0
  - 原生Boss解析或普通Boss房回退：0
- `boss 57`、`boss 58`均在提交后被拒绝。
- 逐项CSV：
  `.test-captures/boss3.8-refresh-20261123-1255.summary.csv`，
  SHA-256
  `0EBC4A6A5771F491376596FA5B8A99140BC5CD026F5DC2E22766C51D0273A42C`。
- BepInEx日志：
  `.test-captures/boss3.8-refresh-20261123-1255.bepinex.log`，
  SHA-256
  `2237839B4BB463DD5CB71D976A773A3A73B58FA1EE24A402FB4FDBAD8E86B9E0`。
- runtime日志：
  `.test-captures/boss3.8-refresh-20261123-1255.runtime.log`，
  SHA-256
  `0C7DA7D7C7302A9BA6AC10111A82F580F5B54E2E0EABE4832B148D396639963D`。
- 测试房截图：
  `.test-captures/boss3.8-refresh-sweep-complete.png`，
  SHA-256
  `46F893807A04C3427374DB58A7015B81C8083736B0B039EAD79650B7FEFCA45D`。
- 2026-11-23 12:57 Release通过：插件与patcher均`0 warnings / 0 errors`；
  Harmony显式目标361。
- 插件SHA-256：
  `25E9A281B50822C7FD21FB94AFC6B318257CABE4EAEED2F4C2034A8E5D28277F`；
  安装产物与`obj/Release`一致。patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 结论：当前命令与pending门控正常；08–56尚未实现原生刷新路线，
  因此测试中没有任何Boss实际出现。

## 2026-11-23 12:17-12:20 BOSS3.7 56条编号

- 从3B69主表剔除`B69-026` NonSpawner与`B69-049` Baalzebub Easy，
  剩余条目连续重排为`B69-001..B69-056`、`boss 01..56`。
- 原27/28改为巴巴妥司/Barbatos；原31/32改为安度西亚/Amdusias。
- 名称依据`resources.assets`的I2条目：
  `NAMES/MiniBoss/Dungeon1/MiniBoss1=Amdusias/安度西亚`，
  其Prefab为`Enemy Forest Miniboss Mama Chaser Worm`；
  同组`MiniBoss3=Barbatos/巴巴妥司`，Prefab为
  `Enemy Forest Burrowing Worm Miniboss`。
- 工作簿回读：4个工作表、4个表格、56个Boss行、56张图片；
  `BossCatalogTable=A6:Y62`；编号与命令连续且唯一；公式错误0。
- 与修改前备份逐单元格比较：除删除行、连续编号/命令、4处名称、
  顶部汇总、审计两条排除记录和数据说明两条口径外，意外差异0。
- 用户可见聚焦渲染检查通过：B69-026/027为巴巴妥司，B69-030/031为
  安度西亚，图片随行移动；底部B69-056图片和命令完整。
- 工作簿SHA-256：
  `FD356C4777ED2A2E9D39965E782C075BE5511F3F679EB74E7766C997CAF3C506`。
- 修改前备份：
  `outputs/BOSS3.7/3B69_BOSS3.7.pre-edit-backup.xlsx`，SHA-256
  `02E90A923A9392DA68C3427554B8B8027C99D2B4C36DDAB5E7E0B673FCE316F5`。
- 2026-11-23 12:17 Release：插件与patcher均`0 warnings / 0 errors`；
  Harmony显式目标361；原生路线检查56条、01–07精确场景、08–56 pending。
- 插件SHA-256：
  `65D3857EB145C2F1CD691034A9311B41935C70B6A00854017EEE288AF79E5642`；
  patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与各自`obj/Release`逐字节一致。
- `test-boss-lab-routes.ps1`通过：56个唯一索引、56个唯一Key，
  `boss 26/27`绑定Barbatos，`boss 30/31`绑定Amdusias，
  两个已剔除Key不再可路由。
- 未启动游戏；新编号和帮助文本仍需策划实机查看，不得写为已验收。

## 2026-11-23 01:31 BOSS3.0–3.6策划验收

- 策划明确回复“验收3.0~3.6”。
- `BOSS3.0`原生遭遇启动器关闭。
- `BOSS3.1–3.5`对应`boss 02..06`原生场景及Boss战斗关闭。
- `BOSS3.6`的`boss 07 1`第一阶段原生Guardian战关闭；
  `boss 07 2`最终形态快捷入口保留。
- 任务索引、BOSS交接和六个任务文档均已标记验收通过。

## 2026-11-23 01:26-01:27 BOSS3.6 `boss 07 1`第一阶段

- 测试命令扩展为`boss 07 1`和`boss 07 2`；单独`boss 07`默认第一阶段。
- `boss 07 1`：
  - 日志记录`load requested: index=07, catalogKind=Scene`和
    `deathCatPhase=1`；
  - 进入`Dungeon Boss 5 / Boss Room Dungeon 1_6(Clone)`；
  - 触发原生`Interaction_FinalBossAltar`，随后调用
    `RefuseCallback`；
  - 日志记录`deathcat phase one refuse callback invoked`；
  - `native boss resolved: type=EnemyGuardian1, active=True, healths=1`；
  - 探针持续`healths=1, living=1`，玩家恢复`Idle/Moving`并出现
    `HitThrown/HitRecover`。
- `boss 07 2`保留`DeathCatController.Play()+StartPhase2()`快捷入口，
  用于直达此前已验证的`EnemyDeathCatBoss`最终形态。
- 会话保持`allowSaving=False, disableSaving=True`。
- 快照：
  `.test-captures/boss3.6-boss07-phase1-20261123-0127.runtime.log`，
  SHA-256
  `D85125EF00918E451B0D6350721C7EE7A0F9634CEB4F3E638B37F37044331FCB`；
  BepInEx SHA-256
  `3EDC61FFCDE8C8DE12CCD7293AC843936BD64E262A118B16F297DF0ED3B9312D`。
- 01:25 Release构建通过，插件与patcher均`0 warnings / 0 errors`，
  Harmony目标361；插件SHA-256
  `5698D4870A7B968C1C76D06DDB96BFDE0CED748C2F7C6D96BB67A965A3514026`。
- 这是助手技术验证，不等于策划验收；第二阶段新命令参数沿用原行为，
  本次只对第一阶段做了运行时复测。

## 2026-11-23 01:03-01:13 BOSS3.1–3.6 `boss 02..07`

- 用户在重启电脑后从测试房手工输入`boss 02..07`，助手读取游戏直接写入的
  运行日志进行验证；未修改正式游戏资产或正式存档。
- 每个原生场景加载前均记录
  `allowSaving=False, disableSaving=True`。
- 02 Heket：`Dungeon Boss 2`、`(0,1) Boss Room Dungeon 1_2`，
  `FrogBossIntroRitual`、`EnemyFrogBoss`，玩家`HitThrown/HitRecover`。
- 03 Kallamar：`Dungeon Boss 3`、`(0,1) Boss Room Dungeon 1_3`，
  `EnemyTentacleMonster`为`healths=1, living=1`。
- 04 Shamura：`Dungeon Boss 4`、`(0,1) Boss Room Dungeon 1_4`，
  `EnemySpiderMonster`为`healths=1, living=1`，后续`HitThrown`。
- 05 Marchosias：`Dungeon Boss Wolf`、`(0,1) Boss Room Wolf`，
  原生重资产与`Wolf Intro Convo`，`EnemyWolfBoss`为
  `healths=84, living=84`，HUD阈值85%/40%/20%。
- 06 Yngya：`Dungeon Boss Yngya`、`(0,0) Boss Room Yngya`，
  原生`Intro`与`EnemyYngyaBoss`，玩家由`InActive/CustomAnimation`
  恢复为`Idle`并出现`HitRecover`；本次未触发自动兜底。
- 07 The One Who Waits：`Dungeon Boss 5`、
  `(0,0) Boss Room Dungeon 1_6`，原生`Interaction_FinalBossAltar`，
  然后`DeathCatController.Play()`、等待、`StartPhase2()`；
  `EnemyDeathCatBoss`为`healths=1, living=1`，玩家持续受击。
- 02在当前使用的30秒旧诊断窗口下先报过一次`native boss missing`，
  但实际Boss随后生成并形成正式战斗。最终代码将测试等待窗口延长到90秒，
  并把旧路线元数据标签改为`catalogKind`，新增真实
  `native route resolved`日志。
- 原始快照：
  `.test-captures/boss3.1-3.6-native-20261123-0113.runtime.log`，
  SHA-256
  `589255A75309287AFEE490392F90C9250E1A6E95EEC0CD40341B6C9F32E40321`；
  `.test-captures/boss3.1-3.6-native-20261123-0113.bepinex.log`，
  SHA-256
  `ADFE66FC0EC464F525245253694A71B29470ADABBD2C500CA62E26E28B4B9681`。
- 2026-11-23 01:13 Release：插件与patcher均`0 warnings / 0 errors`；
  Harmony显式目标361；Boss HUD、阶段规则、飞斧、DVD与58条原生路线检查通过。
- 插件SHA-256：
  `5C59080FC59D354D3F7FCE982B8D89475BE4E46B616766E41EB1A34793625FAD`；
  patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与各自`obj/Release`逐字节一致。
- 这是助手技术验证，不等于策划验收；最终01:13诊断修正尚未在重启后的游戏中复测。

## 2026-11-22 22:50-22:52 BOSS3.0 `boss 01`原生莱蟋战斗

- 用户报告`boss 01`进入武器/法术准备房。首次复现确认加载
  `Dungeon Boss 1`后激活
  `Assets/_Rooms/Entrance Room Dungeon 1.prefab`；旧判定将准备房两个
  Team2 Health误报为Boss。
- 修复前玩家地点仍为`Base`；场景`(0,1)`在已安装版本中序列化为
  `Executioner Mini Boss Room.prefab`，且场景生成时已缓存该实例。
- 测试路线现在：
  - 场景加载前设置`PlayerFarming.Location=Boss_1`；
  - 恢复原生`Boss Room Dungeon 1_1.prefab`并替换错误缓存实例；
  - 调用原生`BiomeGenerator.ChangeRoom(0,1)`；
  - 等原生落位结束后进入`WormBossIntroRitual`触发区；
  - 仅在激活的精确`EnemyWormBoss`存在时成功。
- 原生场景加载前强制`AllowSaving=false`、`DisableSaving=true`。
- 最终日志在22:50:48明确记录
  `allowSaving=False, disableSaving=True`。
- `BBB_AUTO_TEST_BOSS=1`自动入口完成测试房构建、Boss加载和原生对白推进；
  正式启动不设置该变量时行为不变。
- 2026-11-22 22:51:09日志：
  `native boss resolved: type=EnemyWormBoss, active=True, healths=1`。
- 22:51:10起探针持续为`healths=1, living=1`；玩家位置约
  `(-0.24,-3.20)`，随后进入`Idle/HitThrown/HitRecover`，证明位于竞技场并
  参与正式战斗。
- 截图：
  `boss3.0-agent-boss01-r9-boss-01-225134s.png`、
  `boss3.0-agent-boss01-r9-boss-01-225144s.png`、
  `boss3.0-agent-boss01-r9-boss-01-225159s.png`。
- 日志：
  `boss3.0-boss01-native-r9-20261122-2252.runtime.log`，
  SHA-256 `79F33D9EDED2C1FBA3E9BA1C5BF4DF05C10E40BF20E3AD39062F6458B6F6A7D3`；
  BepInEx SHA-256
  `848AD764DF411B77FDC07869B274AAEE34CC067F4BB027301F82E03493F93118`；
  room trace SHA-256
  `3B8D6D5ADECA99A7A736A5B2A699AD897535F00849C957F6C9330E1245CF0CDC`。
- 2026-11-22 22:49 Release：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标360；原生路线、HUD、飞斧和DVD检查通过。
- 插件SHA-256：
  `8CDE533B7CECAC568B88F875E8D9205DB329B264FC01DDC9D6620CB1AE1C6DE4`；
  patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 这是助手实机技术验证，不等于策划验收；退出、死亡、奖励和restart尚未回归。

## 2026-11-22 BOSS3.0原生遭遇启动器第一切片（历史）

- 新增`BossNativeRouteCatalog`，58个编号全部有原生路线记录。
- `01-07`使用各自原生场景：
  `Dungeon Boss 1..4`、`Dungeon Boss Wolf`、`Dungeon Boss Yngya`、
  `Dungeon Boss 5`。
- `08-58`为`Pending/Unresolved`，带明确pending原因；未知路线不会静默回退。
- `LoadRouteRoutine`只查询`BossNativeRouteCatalog.TryGet`；场景路线进入
  `LoadNativeSceneRoute`并使用`MMTransition.Play`。
- `LoadPrefabRoute`与`LoadNormalDungeonBossRoom`已标记DEPRECATED，成品检查
  确认调度路径不调用两个通用房入口。
- `build.ps1`已切换到`Tools/test-boss-native-routes.ps1`。
- 2026-11-22 21:58 Release：插件与patcher均`0 warnings / 0 errors`；
  Harmony显式目标360；飞斧、DVD、Boss HUD、阶段规则和原生路线检查通过。
- 插件SHA-256：
  `3F82793BF9EEEFE9AAB821A6BA554777A063C7661D3E1B70AE4F1D4BBD1E559C`；
  安装产物与`obj/Release`逐字节一致。patcher保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 未启动游戏。尚待策划确认01–07场景加载及pending编号无通用房回退。
- 风险：01–04可能需要剧情状态；08–58仍不可测；临时状态夹具、退出恢复、
  死亡流程和控制入口尚未完成。

## 2026-11-22 BOSS2.3 3B69状态列触发条件（待策划查看）

- `Boss图鉴!H6`由`形态/变体`更新为`状态/触发条件`。
- 12个Juiced条目统一标记
  `Juiced·二周目限定 / 击败待终冠主后 Layer2 / _P2房`。
- 5个NG+条目统一标记
  `NG+·DLC二周目限定 / New Game+ 专属强化Prefab`。
- B69-037标记`Easy·剧情简化变体 / D2 Story Room Leader 4`；该剧情房
  `Enemy Rounds`直接引用`a524f9dd2ff2b354db51123d7e309e6b`。
- B69-049标记`Easy·简化变体 / 当前未定位正常房触发`；其30基础生命、
  `isBoss=0`，但当前Bundle的`m_AssetGUID`扫描未定位正常房引用。
- 修改前后逐单元格比较：仅20个变化，全部位于H列；非目标差异0。
- 4个工作表、4个原生表和主表`A1:Y64`保留；修改前后图片均为58张。
- 公式错误扫描0；顶部与Dungeon 3区段渲染通过，换行文字未截断。
- 修改后SHA-256：
  `02E90A923A9392DA68C3427554B8B8027C99D2B4C36DDAB5E7E0B673FCE316F5`。
- 修改前备份：
  `outputs/BOSS2.2/3B69_status-trigger.pre-edit-backup.xlsx`，SHA-256
  `0B208CE92864523A34E3A74367C91AB42C43BF1AEBED09E570986E455E32B2B2`。
- 未启动游戏；尚未由策划人工查看工作簿。

## 2026-11-22 BOSS2.2测试Boss房完全隔离（待实机）

- `boss 01`身份链：
  `B69-001 -> 6b783899cfde47f43b6964ab677504c6 ->
  Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Worm Boss.prefab ->
  m_Script -1827447087715259629 -> EnemyWormBoss / Assembly-CSharp`。
- Boss 01 Prefab根`Enemy Forest Worm Boss`的根PathID为
  `-9206984697890806764`；战斗组件PathID为`-6640516311496915061`。
- 同根短入场为`WormBossIntro`，MonoScript PathID
  `8386465956796608028`，程序集`Assembly-CSharp`。
- Dungeon 1 Boss房资产
  `Assets/_Rooms/BossRoomAssets/Boss Room Dungeon 1_1 Assets.prefab`
  中的`INTRO RITUAL` GameObject PathID为`4022222992469949848`，
  组件PathID`-5146080404361494354`，精确类型`WormBossIntroRitual /
  Assembly-CSharp`，MonoScript PathID`1755539676345665949`。
- 该层级包含人类莱蟋`Leader`、`Ritual Enemies`5个、`Surrounding
  Enemies`15个、血祭对象、粒子、符阵、治疗特效和环境陷阱。实现按精确类型
  销毁整个层级，不按`Enemy (n)`显示名逐个匹配。
- 原生战斗Boss层级为`Boss -> Enemy Forest Worm Boss`：
  `Boss`根带`MiniBossController`与`PlayerHealthTracker`，
  `Enemy Forest Worm Boss`带`EnemyWormBoss`、`WormBossIntro`、`Health`和
  其他战斗组件。实现用`EnemyWormBoss`精确类型找到对象，并删除其
  `MiniBossController`父根，确保原生莱蟋本体和容器一起移除。
- `boss 01`不再启动自身`BossIntro.PlayRoutine`；销毁其`BossIntro`组件，
  调用原生`EnemyWormBoss.Preload()`，等待`loadedP1SpawnablesList`至少一项
  后调用`EnemyWormBoss.BeginPhase1()`。
- 所选测试Boss绑定后，在对应`sessionRoot`挂载`BossLabEnemyIsolation`。
  该组件复制所选Boss的初始Health白名单，每帧扫描Boss房内`Health.team2`，
  将不在白名单内的实体立即禁用并销毁；双生Boss的两个初始Health均允许。
- 隔离组件只由`BossLabController.BindLoadedBosses`在测试会话中挂载；没有
  新增Harmony目标，不接管正式游戏原生Boss房或敌人生成。
- 2026-11-22 19:47策划实测`boss 27`：Boss房清理记录
  `nativeLeshyRoots=1, leshyRitualRoots=1`，隔离组件
  `allowed=1`。玩家到达房间时位置为`(-7.88, 0.13)`，Boss中心为
  `(-0.07, 2.00)`；用户反馈中间存在空气墙，无法进入中央。
- 新增测试专用玩家落位：房间与原生敌人清理后等待一帧，中止玩家寻路，
  优先传送到Boss中心下方4单位；若原生
  `RoomLockController.IsPositionOutOfRoom`判定为房外，则依次尝试上方、左方、
  右方和更近的下方。双人左右错开1.5单位，并执行`Physics2D.SyncTransforms()`。
- 首次落位后等待`0.5s`再执行一次，避免原生首次入房延迟寻路覆盖测试落点。
- 第二段落位完成后，对每个活动玩家调用
  `PlayerWeapon.SetWeapon(EquipmentType.Sword, 1)`，设置
  `ForceWeapons=true`和`currentWeaponLevel=1`；双人玩家分别装备。
- 不删除`RoomLockController`、`EnemyBlocker`或房间边界；解决方式为玩家进入
  竞技场，而不是移除空气墙。
- 2026-11-22 21:21 Release：插件与patcher均`0 warnings / 0 errors`；
  Harmony显式目标360；飞斧、DVD、Boss HUD、阶段规则和Boss Lab路线检查通过。
- 成品检查确认Release程序集存在`WormBossIntroRitual`精确泛型查找、
  `EnemyWormBoss`精确泛型查找、`EnemyWormBoss.Preload`与
  `EnemyWormBoss.BeginPhase1`调用，以及仅由`BindLoadedBosses`挂载的
  `BossLabEnemyIsolation`、玩家竞技场落位、原生房内位置判定、
  `Physics2D.SyncTransforms`、`ForceWeapons`和`SetWeapon(Sword, 1)`。
- 插件SHA-256：
  `90F4ED6B393DFCBF6F870F4D98CF85B1B52A76B1BDBD3F73474428603795305E`；
  安装产物与`obj/Release`逐字节一致。patcher SHA-256保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`，
  安装产物与`obj/Release`逐字节一致。
- 未启动游戏。尚待策划确认：玩家实际落在中央竞技场内且仍然不能越出边界、
  自动持有1级默认剑并可正常轻重击、
  房间无原生莱蟋/仪式层级/额外Team2、`boss 01`无镜头入场、移动/攻击/
  受伤、顶栏，以及`boss 27`只剩Amdusias。
- 风险：仪式`Awake`在房间加载时会修改部分材质与环境对象，销毁层级后是否
  完全恢复尚无实机证据。测试隔离会删除Boss主动召唤单位，因此召唤类Boss的
  攻击压力与正式游戏不同；若某Boss依赖动态独立Team2阶段部件，需要按Boss增加
  明确白名单。

## 2026-11-22 BOSS2.1正常Boss房助手实机通过（待策划验收）

- 用户明确将本轮Boss实测交给助手；测试从主菜单3BMod测试房发起，使用测试房
  临时数据。
- `boss 27`在19:01成功接受，选择`MiniBossFloor`，把
  `Assets/_Rooms/Boss Room Dungeon 1_1.prefab`覆盖为正常Boss房。
- 日志出现`native mini-boss removed before selected boss spawn`、
  `Boss Lab 27 Amdusias`、Health扫描1和`boss lab ready`。
- 玩家状态从`Idle`进入`Moving`，坐标从`(5.10,4.67)`变为
  `(7.37,5.21)`；镜头、移动和命令台输入未永久锁死。
- 正常Boss房内命令台可打开；`restart`在19:05重新生成Boss房与Boss 27。
- `phase next`对27提示无生命阶段阈值。27的精确类为
  `EnemyWormTurret / Assembly-CSharp`，没有登记自身生命阶段，因此该提示
  符合设计；不能用于BOSS1.0视觉验收。
- 插件与patcher为2026-11-22 18:54 Release，均0 warnings / 0 errors；
  Harmony 360；安装产物与`obj/Release`一致。
- 插件SHA-256：
  `21C6EF5774750D9A44478C91DDA4C7290DDF619FC28B8C4019003446518AEEDE`；
  patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 证据截图：
  `.test-captures/boss2.1-agent3-boss-27-190157s.png`、
  `.test-captures/boss2.1-agent3-boss-27-190205s.png`、
  `.test-captures/boss2.1-agent3-boss-27-190213s.png`、
  `.test-captures/boss2.1-agent3-console.png`、
  `.test-captures/boss2.1-agent3-phase-result.png`。
- 原始日志：`.test-captures/boss2.1-agent-20261122-1907.runtime.log`
  SHA-256`0222B682A5F025FDCF87B828A5B11D3338FCDCCEBD44DFB3A4C1FD0AD1D3A77B`；
  `.test-captures/boss2.1-agent-20261122-1907.room-trace.log`
  SHA-256`9FFA1407053C8F8072BFCA1B49B3CA41D8C433CB545ACBCAAC19DFABDAC1CD05`；
  BepInEx日志SHA-256
  `8AD45D0A416FA693EA7CD0B17C474C23CAC662C5F82A6A403CBA43F047F68156`；
  Unity日志SHA-256
  `C0E9ABA721CF08C7FDFB1F19F2EB8FC50039FABF05FD4EC795C19BAF1E65E275`。
- 未验证：Esc退出后的原`DataManager`恢复、双生/场景/执行者路线、
  有实际阶段阈值Boss的BOSS1.0视觉。不得标记最终验收。
- 详细交接：`TASKS/BOSS-HANDOFF.md`。

## 2026-11-22 BOSS2.1正常地牢Boss房直达（实现历史）

- 测试房命令改为只负责发起测试：普通Boss通过原生地牢门
  `GetFloor`创建临时跑局，再用当前地图`GetBossNode()`和
  `MapManager.EnterNode`进入Mini Boss房。
- 房间就绪后停止并禁用原生`MiniBossManager`，移除原生Mini Boss及房间内
  Team2敌人，再在`GenerateRoom.RoomTransform`中心实例化所选Boss。
- Boss路径不再添加`TestRoomSpawnPlacementGuard`；所选Boss死亡后调用
  `RoomLockController.OpenAll()`并完成当前房间。
- `05/06/07`继续走各自原生Boss场景；`25`从执行者房间资产提取
  `EnemyBruteBoss`；14-17保留双生绑定。
- 测试临时数据在教程变量初始化后重新强制`AllowSaving=false`、
  `DisableSaving=true`，退出会话恢复原`DataManager`。
- 2026-11-22 17:55 Release：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标360。路线检查确认58个唯一序号/Key、原生BossRoom调用、
  无测试放置Guard、存在正常房间出口完成。
- 插件SHA-256：
  `D0F0286D84212892B1D9F9DB62697BC47E860A4A1927069EE212D521BD9F6077`；
  安装产物与`obj/Release`一致。
- 首测`boss 27`运行日志确认命令和`CheatConsole.BossRoom`均已进入，但测试场景
  没有`CheatConsole`，`CheatChainRunner`一直等待，所以没有加载事件。
- 原始BOSS2.1日志：
  `ModDev/.test-captures/boss2.1-runtime.log`，SHA-256
  `007ACB0172857D21C16C51F6EB1690A7860CB798AED33409CCED7EC90E28093E`。
- Unity原始日志留档：
  `ModDev/.test-captures/boss2.1-player-cheat-chain.log`，SHA-256
  `F7FCC5E4045E9AE0689B775E9C2AB760B512D0C7792122DF467C8D1B1E578254`。
- 已移除`CheatConsole`依赖，改为调用
  `Inteaction_DoorRoomDoor.GetFloor(Dungeon1_1,false)`创建原生临时跑局，
  经`MMTransition`加载`Dungeon1`，再调用
  `MapManager.EnterNode(CurrentMap.GetBossNode())`生成并进入Boss房。
- 修复版2026-11-22 18:03 Release：插件和patcher均`0 warnings / 0 errors`；
  Harmony 360。成品检查确认存在原生地牢门初始化、Boss房坐标切换和无测试
  放置Guard。插件SHA-256
  `1E810ED41AF29AC7A5DB08EDC0B7BA679607BDC9939F88F324C3212139FD6947`，
  安装产物与`obj/Release`一致。
- 第二次实测确认`GetFloor`和位置设置成功，但误用`Base Biome 1`导致基地重载，
  `Dungeon1_1`位置随后被重置为Base，Boss房等待超时。
- 第二次运行日志：
  `ModDev/.test-captures/boss2.1-runtime.log`，SHA-256
  `1BD79D7C46228575FDB12DA671E837BC52B5CA4BA8B7D27BEA76A20BFE517B4A`。
- 第二次Unity日志留档：
  `ModDev/.test-captures/boss2.1-player-base-reload.log`，SHA-256
  `2DA52409BE2C1F0CA594FB78AC2FEEF34B74B37A2BD018DA7272BD376D2C4F88`。
- 正常跑局历史日志确认Dungeon 1真实场景名为`Dungeon1`。已修正目标场景，并在
  `test-boss-lab-routes.ps1`中强制要求`Dungeon1`、禁止`Base Biome 1`。
- 修复版2026-11-22 18:11 Release：插件和patcher均`0 warnings / 0 errors`；
  Harmony 360。插件SHA-256
  `60B1ADACA1E1E5E8AAFBB65D720644506825E992E17DABF56698F3CEFDA26270`，
  安装产物与`obj/Release`一致。
- 第三次实测已进入`Dungeon1`普通暗林，但没有进入Boss房。日志确认场景名已
  正确，问题是`GetBossRoom()`在普通节点地图中没有返回`IsBoss`房。
- 第三次运行日志SHA-256
  `08A2A8DFC0468DFF640ECC3FDBBFE4E641464B75BB31BB475C5CDB988A2C1451`。
- 第三次Unity日志留档：
  `ModDev/.test-captures/boss2.1-player-normal-dungeon.log`，SHA-256
  `7E822BD8AA3B52CF6DE28511F28A902FA0B742A01EB7033315B15517C018C908`。
- 最新一次普通节点运行日志：
  `ModDev/.test-captures/boss2.1-runtime.log`，SHA-256
  `DD1C111A33AD93FBC2F71CB27C6CBF23D4E3004E627E92378C4DF6EA3F38232D`。
- 最新一次普通节点Unity日志：
  `ModDev/.test-captures/boss2.1-player-node-missing.log`，SHA-256
  `C2E1DADE2D0B0F4F68261220384AA0FA59124C5E48BACB3A08F2702F2E05FA99`。
- 已改为读取`CurrentMap.GetBossNode()`并调用原生`MapManager.EnterNode`；该路径
  使用Mini Boss节点覆盖房间生成，不依赖普通地图中预先存在的Boss房。
- 修复版2026-11-22 18:20 Release：插件和patcher均`0 warnings / 0 errors`；
  Harmony 360。插件SHA-256
  `1F4B65CE30472A93FE16573D7BC15995A6BAD75E18E9B60603DD865734B23F31`，
  安装产物与`obj/Release`一致。
- 后续检查发现临时跑局可能只有`MapManager`而没有`CurrentMap`。已增加原生
  `GenerateNewMap()`初始化回退，并每5秒记录地图/节点等待状态。
- 若`CurrentMap`存在但仍无Boss节点，也会用`GenerateNewMap()`重建一次节点图。
- 修复版2026-11-22 18:26 Release：插件和patcher均`0 warnings / 0 errors`；
  Harmony 360。插件SHA-256
  `A47D245158E42D0473FF64FB95FD45DDBA0C9F19A00E897ED3142A2340EBA6C6`，
  安装产物与`obj/Release`一致。
- 实机：当前修复版尚未复测，等待策划再次执行`boss 27`。

## 2026-11-22 BOSS2.0首测无事件与分层诊断（待复测）

- 策划输入`boss 27`两次；`BepInEx/LogOutput.log`记录命令台打开、两次命令提交
  和命令台关闭，但没有Boss事件、Addressables失败或插件异常。
- Unity用户目录下的当次`Player.log`受ACL拒绝，当前无法直接读取隐藏协程异常栈。
- 新增`ModDev/.test-captures/boss2.0-runtime.log`及BepInEx `[BOSS2.0]`日志，
  分层记录命令接受、协程启动、清理、路线、Addressables状态、Prefab实例化、
  Health扫描和异常栈。
- 2026-11-22 17:31诊断版Release：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标360。插件SHA-256
  `9FC4D9B79172781B1D4326E85252CC5F69C0B08597A74C46788F6C951B05CCE9`，
  安装产物与`obj/Release`一致。
- 原始运行日志已复制到`ModDev/.test-captures/boss2.0-player.log`，SHA-256
  `D6AEA8B47C8301820F668DE73F3B134058FAAEC9141BC081F3DB94F6257F0DE1`。
- 异常栈定位到`BossLabController.BindLoadedBosses -> RoomLockController.CloseAll`。
  反编译确认`CloseAll`无条件访问`BiomeGenerator.Instance.CurrentRoom`和
  `HUD_Manager.Instance`；隔离测试房没有完整原生房间宿主。
- 已移除测试台调用，并在`test-boss-lab-routes.ps1`加入Cecil回归检查：成品中
  `BindLoadedBosses`再次调用`RoomLockController.CloseAll`时构建失败。
- 回归先按预期变红，修复后2026-11-22 17:33 Release通过；插件和patcher均
  `0 warnings / 0 errors`，Harmony 360。插件SHA-256
  `78B869F823642ED1FAD00AAD52CE478A7E962B4423089E48BE39BD8A086AF1B0`，
  安装产物与`obj/Release`一致。
- 实机：修复版尚未复测，不得标记验收通过。

## 2026-11-22 3B96.0 飞斧破弹原生撞墙表现（已验收关闭）

- 原生身份：敌弹精确类型`Projectile / Assembly-CSharp`；实际墙体位置在
  `OnRayEnter2D` 分支播放`event:/player/Curses/arrow_hitwall`并调用非虚
  `DestroyProjectile(bool)`。
- 原生固定表现顺序为`EmitParticle(0.2f)`、按`ArrowImage`生成`hitPrefab`、
  `SpawnChunks`、`shakeCamera(0.2f * ScreenShakeMultiplier)`，再回收弹体。
  `CollideOnlyTargets && PerformanceMode`时原版跳过前三项，仍轻震、播音和回收。
- 飞斧销毁器新增纯表现辅助路径，并从注册弹体扫掠与物理兜底两条路径调用；
  强制回收仍在表现之后执行，表现异常不会留下危险弹体。
- 没有虚调用`EndOfLife`，不进入`ProjectileSplit`、`OnRayEnter2D`、
  `CreateExplosion`或伤害分支，因此不会触发二次分裂、爆炸或对玩家造成伤害。
- 新增`verify-thrown-axe-wall-hit-feedback.ps1`并接入`build.ps1`；检查原生成员、
  两端销毁调用、全部必需表现调用和禁止分支。
- 首轮策划实机确认基础撞墙音效和动画已生效，但连续子弹撞墙时的视觉增大尚未
  出现在飞斧破弹上。
- 反编译确认`Projectile.EmitParticle`只有`HitFxScaleMultiplier`静态读取，整个
  游戏程序集没有运行期写入；原生视觉增大来自同一撞墙点多个独立特效重叠。
- 飞斧现增加`0.45s`连续窗口，命中粒子和原生`hitPrefab`每次放大`0.2×`，
  上限`2.6×`；超过窗口或离战/重投飞斧时重置。
- 静态检查新增连续状态字段、`NextWallHitScaleMultiplier`调用、
  `Vector3.op_Multiply`和`Transform.set_localScale`成品引用。
- 2026-11-22 16:27-16:30 Release：插件与patcher均`0 warnings / 0 errors`；
  Harmony显式目标360；飞斧撞墙表现、DVD、Boss HUD规则和Boss Lab路线检查通过。
- 2026-11-22 16:38连续放大版增量Release：插件和patcher仍`0 warnings /
  0 errors`，Harmony目标360，更新后的任务静态检查通过。
- 插件SHA-256
  `EC1C82622D00002574FC6732FEE5652860434F4C4E8A38ABADDD803108516507`，
  安装产物与`obj/Release`逐字节一致；patcher哈希保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 实机：首轮确认基础音效和动画；连续放大版复测后，策划于16:55明确回复
  “3B96.0验收”。原生粒子/命中图、连续放大、上限和重置行为按任务验收关闭。
- 本任务无专属运行日志或画面捕获；验收证据为策划明确实机反馈。助手未启动游戏。

## 2026-11-20 地牢切房黑屏诊断（未定位）

- 策划报告地牢内切换房间后黑屏；进程PID 664仍存活，Windows标记为响应。
- 安装插件与`obj/Release`SHA-256一致：
  `5902F702A1238B6AB4EF56B5E225E530D57C2FDD4A05A5060DBE932E327526AA`。
- `BepInEx/LogOutput.log`最后写入23:37:01，1898行，无Error或异常堆栈；
  黑屏前有熔岩蜗牛命中与清理日志。
- `BiomeGenerator.OnBiomeLeftRoom`于23:37:04触发；49/50与74.2均记录
  `roomChangeClear: cleared=0`。此后没有新房间激活或下一阶段日志。
- 约6秒进程采样消耗22.55秒CPU；主线程39452与渲染线程41004接近单核满载，
  工作集约2.53 GiB。GPU 3D占用约46%，排除零渲染死锁。
- Windows Application/System近40分钟无Application Hang、Unity崩溃、
  display driver TDR或WHEA错误。
- 已排除插件未加载、旧房离开事件未进入、进程完全无响应和显卡崩溃；
  `MMTransition`未恢复、新房间激活停点、镜头全黑仍是候选，根因未证实。
- 新增`RoomTransitionDiagnostics`，覆盖切换开始、房间激活、碰撞/寻路、玩家
  落位、房间激活回调和画面恢复，并为未结束的切换写2秒心跳。
- 2026-11-20 23:48 Release构建：插件和patcher均`0 warnings / 0 errors`；
  Harmony显式目标360；Boss HUD、DVD自然接入和Boss Lab路由检查均通过。
- 插件SHA-256
  `8B4923445E234CDA30DE1C13F775689346969EEA87967482C577D595C04A36FD`，
  安装产物与`obj/Release`一致；patcher SHA-256保持
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 新诊断版实机未执行；助手未启动游戏、未读写正式存档。

## 2026-11-21 最新实机与敌人覆盖审计

- 2026-11-21 00:18-00:51策划完成一轮血战跑图，经过多个普通房、Boss房和
  MiniBoss房；黑屏问题未复现。
- BepInEx日志共3256行，Error=0、Exception=0、Warning=4；房间切换诊断
  没有`heartbeat`超时记录。
- 新增`Tools/analyze-enemy-coverage.ps1`，读取运行日志与3B30工作簿并输出
  可重复覆盖表；当前日志存在未实现项时按设计返回非零状态。
- 111条普通小怪中77条在表格中为已实现/保持，34条仍未标记最终实现；
  后者需与源码/任务对账，不能全部当成代码缺失。
- 本轮实际识别33类普通敌人：23类匹配已实现/保持，31、66、67只有建议，
  `Enemy Forest Patrol`没有唯一矩阵映射。
- 本轮另外出现5类MiniBoss；它们不属于111普通小怪矩阵，Boss Lab不提供
  战斗行为强化。
- 本轮未新增玩法代码，无需重新构建。完整结论：
  `outputs/ENEMY-COVERAGE/2026-11-21-current-run.md`。
- 测试仍由策划执行；助手未启动游戏、未读写正式存档。

## 当前构建

- Release：2026-11-22 22:49，包含`boss 01`正确原生莱蟋战场修复；
  旧通用房已停用。
- 插件和patcher均`0 warnings / 0 errors`。
- Harmony显式目标360项。
- 插件SHA-256：
  `8CDE533B7CECAC568B88F875E8D9205DB329B264FC01DDC9D6620CB1AE1C6DE4`。
- patcher SHA-256：
  `86A9B793AA551981D22647F94B61F57CF09DF9D50891E99093EFBEFDD96695DD`。
- 安装产物与各自`obj/Release`逐字节一致。

## 2026-11-21 武器重击改动中英表同步（文档）

- 以当前`Weapons/**/*.cs`为事实源，重新整理剑、匕首、斧头、枪、锁链、
  拳套、锤子7行的“重击改动”和锤子“简化描述”，并保留原“其他平衡改动”。
- “设计理念”逐字保留策划原文，仅按该原文补充官方本地化和宣传片风格英译。
- 在B列“重击改动”后新增C/D、E列“其他平衡改动”后新增F/G、H列“简化描述”
  后新增I/J、K列“设计理念”后新增L/M官方本地化与宣传片风格英译；正式表
  范围为`A1:M8`。
- 锤重击已更新为：原生半径的360°跟随伤害、速度加成约`0.4472s`归零时结束，
  以及33%概率将高于本次伤害的普通小怪压至`0.01`生命；Boss/小Boss排除。
- 保存后重新导入源文件与交付副本，逐项核对表头、7行武器、原跟随列保留、
  四组八列英文非空、枪的4条其他平衡英译、锤子关键行为、公式错误0和视觉
  渲染；两份文件逐字节一致。
- 更新文件SHA-256
  `F9DDD98E8EE0E5EDAC6088F939877FC7AFD17A6AA99FCE08DCAAC528C222F23B`；
  更新前备份SHA-256
  `68E4B489FA79CADAB115D4274BA4C8F420F949409EFCB3CEF0665EFDEE7E5DC5`。
- 本次未改玩法代码、未重新构建、未启动游戏；不构成实机验收。

## BOSS2.0 Boss Lab与58条测试指令（待实机）

- 测试房仅暴露并接受键鼠命令`boss 01..58`、`phase next`、`restart`；
  旧`spawn`输入被明确拒绝，测试环境手柄内容按策划决定延后。
- `BossRouteCatalog`登记58个唯一序号和58个唯一Addressable Key。
- `05/06/07`分别使用`Dungeon Boss Wolf`、`Dungeon Boss Yngya`、
  `Dungeon Boss 5`原生场景；`25`实例化执行者原生房间Prefab。
- 其余Boss加载3B69表中的精确Prefab，在测试房隔离战斗台设置双重击屏和
  房间锁定；该保真度记为`HARNESS`，不宣称等于完整原生房间。
- Dorry/Brogy 14-17自动成对加载，并在激活前通过
  `EnemyDual.partner`绑定伙伴。
- `phase next`复用BOSS1.0健康阶段阈值，通过原生`Health.DealDamage`
  跨过下一条阈值；无健康阶段Boss会明确拒绝。
- Release构建0警告/0错误，Harmony 350；
  `test-boss-lab-routes.ps1`通过58序号、58 Key和05/06/07场景检查。
- 插件SHA-256
  `5902F702A1238B6AB4EF56B5E225E530D57C2FDD4A05A5060DBE932E327526AA`，
  与`obj/Release`一致。
- 3B69原文件已备份并新增`测试指令序号`、`Boss指令`、`测试路线`；
  58行、58图片、4工作表和0公式错误检查通过。
- 工作簿正式表格已扩为`A6:Y64`，新增三列纳入筛选；SHA-256
  `0B208CE92864523A34E3A74367C91AB42C43BF1AEBED09E570986E455E32B2B2`；
  备份SHA-256
  `B5834DE6DC5EE9254B6016D15186CBE757C32C1C3A2EFA9AE9CD8AD3F4438CC4`。
- 实机：策划首测`boss 27`无事件，已定位并修复测试房`CloseAll`空引用；场景
  切换、阶段跳转、双生绑定和修复后的Prefab测试台仍需策划实测。助手未启动游戏。

## BOSS1.0 Boss血条阶段提示（待实机）

- 原生身份：单栏`UIBossHUD.Play(Health,string)`，资源
  `Resources/Prefabs/UI/UI Boss HUD`；双栏`DoubleUIBossHUD.Play`，
  `Resources/Prefabs/UI/Double UI Boss HUD`。
- `MiniBossController`以`EnemiesToTrack[0]`驱动单栏；阶段类型从实际
  `Health`组件层级精确识别，不按显示名推断。
- 覆盖固定阈值与动态字段Boss共21个登记类型；固定来源包括66/33、60/30、
  50、1/3、85/40/20、80/60/40，动态来源包括Frog、Worm、Tentacle、
  Jelly Beholder和Warrior Trio。
- 阶段竖线为深红描边、暖白内芯，旁侧显示实例真实阈值的整数百分比。
- 满血时显示完整固定色带；左侧低血阶段为深红，右侧高血阶段为原生亮红。
  色带由`RectMask2D`按当前可见`healthBar.fillAmount`裁切，缩血/治疗时跟随条体。
- 原生`Bar`无遮罩且完整铺满`HP Bar`矩形；该结构证据来自`resources.assets`。
- 阶段色为原生红及红色亮度`0.78/0.58/0.40`；中毒/冰冻隐藏色带并保留原生
  绿/青，异常结束后恢复。
- `verify-boss-health-phase-hud.ps1`通过21个Boss/HUD类型、2个Harmony
  `Play`目标和动态字段名检查。
- `test-boss-health-phase-rules.ps1`通过阈值规范化、0.66/0.33三阶段区间、
  `85/40/20%`连续色段和四档纯红颜色；测试曾发现首道阈值后未累计阶段索引，
  修复后复跑通过。
- BOSS1.0已随当前BOSS2.0 Release重新构建；安装插件哈希
  `5902F702A1238B6AB4EF56B5E225E530D57C2FDD4A05A5060DBE932E327526AA`，
  与`obj/Release`一致。
- 实机：未执行；助手未启动游戏。需策划验证单/双栏、不同阈值、异常状态覆盖
  和退出清理后，才能写验收通过。

## CR2 小怪强化与武器强化静态修复（待实机）

- 审查基线：`HEAD e668701 / v0.2.1`；启动全源码指纹
  `25C9AD5EDEECEC2A372E8EA141C3EB9C6216EB1A290C5FAEADEC4CCB38C0B67A`。
- 修复后全源码指纹：
  `FA4D03C0452943849425CA8AD366B340CCE998580C99EF7C1F6F73BC49FEAFA0`。
- 已审查小怪83个`.cs`、武器16个`.cs`，并回看CR1中与两类直接相关的保留项。
- 已修复拳套/锁链把匕首流血Tick误计为原生重击；承伤入口只接受
  `Heavy`和`Melee`。
- 已修复飞斧对象池`Projectile`复用后旧`InstanceID`永久排除新弹体。
- 已修复39熔岩点火者和33分段蠕虫在血战关闭再开启后不重新接管。
- 已修复3B66.3恢复函数`reason`作用域编译错误，并保留正常、异常、离战恢复。
- 已反编译当前枪械迭代器：`HeavyBlunderbussDamage`为静态getter，
  插入`ldarg.0`栈正确；`0.55`等待替换所用的`ldloc.1`当前确为
  `PlayerWeapon`局部。
- 成品IL确认拳套和锁链入口分别检查`Heavy(1)`与`Melee(0)`；飞斧成品类型
  已无`destroyedProjectiles`跨帧集合。
- Release构建0警告/0错误；Harmony 348；DVD自然房接线检查通过。
- 安装插件和patcher与各自`obj/Release`哈希一致。
- 名称归一化脚本通过；目标源码`git diff --check`无空白错误。
- CR2策划表：
  `ModDev/outputs/CR2/CR2_小怪强化_武器强化_代码审查策划表.xlsx`。
- CR2策划表SHA-256：
  `284B8E58B6A6A97118910C432C0CA9CED8E4A136C59034983A3CB02D97AB1077`。
- 策划确认35不同攻击切换的2秒按Spine动画缩放后的时间计算；当前实现与决策
  一致，无需改代码或重建。
- 工作簿主风险表32条、修复总结6条；公式错误0；未超过500行。
- Excel后台PDF渲染因COM打开失败，未取得视觉导图；已程序化核对标题、冻结、
  筛选、表格、合并范围、列宽、行高、公式和错误值。
- 实机：未执行；测试责任属于策划。

## 3B65.1 正式房间DVD屏障眼接入（待实机）

- 静态证明原DVD控制器只在测试房和正式调试菜单显式刷怪的
  `ConfigureBarrierEyeGroup`路径中添加，自然房间链路没有入口。
- `verify-dvd-natural-integration.ps1`在修复前按预期失败；修复后检查成品存在
  `BarrierEnemy.Start -> DvdBarrierEyeGroup.Initialize`并转为通过。
- 新增`BarrierEnemy.Start`后置：找出最低的完整3眼闭合组，移除原生Scamp，
  以当前`GenerateRoom.RoomTransform.bounds`和房间根初始化DVD控制器。
- 测试房、`3BMod Formal Spawned Enemies`显式刷怪及生成时非血战均被排除。
- Release构建0警告/0错误；Harmony 348；DVD接入检查通过。
- 安装插件与`obj/Release`哈希一致：
  `AB3D4113446AFED0F0D5D0346615FB197F18BCACD7413BFA23BA56C437B423D6`。
- 新会话`purgatory-bloody-20261120-122923`已建立，等待自然屏障眼房间实测。
- 实机：未验收；尚无`dvd-natural-runtime.log`。

## 3B66.3 63/65反复钻地修复（待实机）

- 正式流程`Player.log`在`Dungeon1_1`记录
  `[3B66.1] Sequence 63 armed`；没有3B83.0追踪，排除34低血回钻。
- 63/65 Prefab均`Shoots=0`、`canSpikeCircle=0`，唯一原生攻击为钻地轨迹。
- 原生`EnemyWormTurret.OnHit`在`repositionOnHit=true`时重选落点并重启
  `MoveRoutine`；多段弹体和连续攻击会反复打断刚结束的出土周期。
- 新增精确63/65实例保护：出土后`1.5s`内及两次受击回钻不足`2.5s`时，
  `OnHit`调用期间临时关闭`repositionOnHit`，返回后恢复原值。
- Release构建和Harmony 347目标预检通过；成品Cecil检查确认
  `HitBurrowGuardPatch -> EnemyWormTurret.OnHit`的`Prefix/Postfix`、反射字段名、
  状态字符串和`3b66.3-runtime.log`路径均在安装插件中。
- 新会话`purgatory-bloody-20261120-010800`已建立，等待策划实机。
- 实机：未验收；尚无修复后的`3b66.3-runtime.log`。

## 2026-11-19 测试改动回退

- 按策划要求删除`DUNGEON-LIVE-TEST`任务、会话脚本、炼狱门控和强制全开配置。
- Release回退构建与patcher安装产物的哈希已恢复到测试前值。
- 失败测试的原始功能运行日志保留在`.test-captures`，会话标记和分析汇总已移除。

## 炼狱取消重入冷却（待实机）

- 四个原生交互入口在调用期间临时把`EndlessModeOnCooldown`视为`false`，
  调用结束后恢复原值，不永久修改存档。
- 构建和安装产物一致；反编译确认目标类`Interaction_EnterEndlessMode`和方法
  精确匹配。
- 实机尚待策划返回炼狱后立即再次进入验证。

## 血战难度炼狱Alpha1.0测试

- 会话`purgatory-bloody-20261120-000600`完成一轮测试。
- 配置：`EnableTestRoom=true`、`EnableRuntimeTraces=true`、
  `EnableVerboseRuntimeLogs=true`、`EnablePausedEnemyPrototypes=true`。
- 玩法总门控保持为`DifficultyManager.PrimaryDifficulty == 102`；不以炼狱位置
  或普通难度代替血战判定。
- 日志证明血战`selected=102`激活、炼狱场景进入，`3B60`存在两个不同实例ID。
- 确认12个敌人模块未处理`(1/N)`批量后缀，后续同名实例无法通过目标判定。
- 血墙弹体预热80个时触发70次`Projectile.OnEnable`空引用。
- 弹体更新遇到已销毁Collider时触发26次`Projectile.OnRayEnter2D`空引用。
- 新会话`purgatory-bloody-20261120-005546`已建立，待修复版复测。

## 2026-11-19 追加关闭

- `3B78.0`：83尖刺对象池回收，由策划明确验收通过并关闭；本次未附额外截图
  或日志。
- `3B74.0`：48双侧轴对称镜像弹道，由策划明确验收通过并关闭；本次未附额外
  截图或日志。
- `3B63.0`：63/64/65/83测试房土堆与渲染诊断按策划决定不再继续并取消关闭；
  任务未通过验收，先前失败结论保留。本次未移除相关实验代码或捕获文件。
- `3B83.0`：策划再次明确确认已验收关闭，状态无变化。

## 3B90.0-3B95.0（已验收关闭）

- 42 `Enemy Necromancer`：`MoveForce=3000`；冲锋后一次原生近战；存活召唤物
  少于2只时保留现有个体并补到4只；强制近战后交还原生投掷/召唤周期。
- 35 `Enemy Jailer`：六攻击前摇/Spine动画同步拉长50%；不同攻击方式切换增加
  2秒Idle缓冲。
- 62 `Enemy Woodman Big`：死亡生成61由原生3个增加到4个。
- 61 `Enemy Woodman`：首次复活原生HP；之后每次为上次实际复活HP的50%，
  最低0.1。
- 49/50：同类型死亡触发原生狼嚎。49移动+20%、出土恢复-15%；
  50攻击频率+20%、移动+10%。
- 110 `Enemy Forest Jellyfish Exploder Big Variant`：死亡爆炸生成89改为
  上下左右各1个，共4个。
- 32 `Enemy Fire Flesh Swarmer Breeder`：每0.5秒恢复最大生命1%；血条和
  `Big_0..Big_4`繁殖外观同步。最终日志记录134次有效治疗。

## 较近验收

- `3B88.0`：30直线跟踪闪电10个，圆形保持3。
- `3B89.0-3B89.1`：61重生数量攻击压力；持久大血池；运行日志198行，
  SHA-256`0ECE0DA4D38759792C5A830133AAE71769B01F233605F46652F3804DF84500CC`。
- `3B87.0-3B87.2`：39飞行300%、半径5玩家环绕、0.1秒/速度2.5射击；
  地面1秒/速度3。
- `3B86.0-3B86.1`：33体节接替死亡与10→1节冲刺加速。
- `3B85.0-3B85.4`：26血墙、五连弹、环墙轮换和敌伤边界。
- 更早验收按任务文件或压缩归档检索。

## 待实机/未完成

- `3B64.0`：难度重载快照，暂缓。
- `CR1`：修复后待实机；`CR2`未启动。
- `ENEMY-ENHANCEMENT-MATRIX`：待策划确认。
- `3BAI2.3`：远程避弹第七版未复测；AI暂停。

## 当前风险

- `EnableTestRoom=true`、`EnableRuntimeTraces=true`、
  `EnablePausedEnemyPrototypes=true`；发布前必须关闭。
- 手柄导航、提示、焦点、字形和物理设备回归尚未完成。
- CR1仍有待测修复；3B64仍暂缓待实机。
- 3B63实验代码、诊断补丁或捕获文件是否仍保留在当前构建尚未确认；本次仅关闭
  任务，发布前应由独立清理任务处理。
- AI近战、迫击炮落区、毒区、火区和AOE仍未接入。
- 工作树长期含用户未提交源码、任务、策划资料和归档；禁止清理或批量提交。

## 证据入口

- 当前压缩：`docs/archive/2026-11-19-context-compression/README.md`。
- 上一份压缩：`docs/archive/2026-11-18-context-compression/`。
- 运行日志与截图：`.test-captures/`。
- 详细历史：当前压缩归档的`WORKLOG.pre-compression.md`。
