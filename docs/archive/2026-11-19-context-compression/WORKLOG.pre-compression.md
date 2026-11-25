# 3BMod 开发工作日志

最后更新：2026-11-19 21:55（Asia/Shanghai）

本文件只保留最新阶段摘要。压缩前完整历史：
`docs/archive/2026-11-18-context-compression/WORKLOG.pre-compression.md`。
实现细节按任务号、类名或日志名检索，不整篇加载。

## 2026-11-19 21:55 - 验收3B95.0

- 策划验收32每0.5秒恢复1%最大生命，浮动血条与`Big_0..Big_4`繁殖外观同步。
- 3B95.0关闭。

## 2026-11-19 21:41 - 3B95.0回血同步32外观

- 策划指出32血量与外观大小/皮肤关联，治疗时必须同步视觉。
- 原生外观入口为`EnemyFleshSwarmer.UpdateMonsterScale(currentHealthPercent)`，
  根据HP百分比选择`Big_0..Big_4`。
- 每次`Health.Heal`实际增加HP后调用该原生方法，同时保留原生血条刷新。
- 2026-11-19 21:41两次Release构建哈希均为
  `8DB95EF766B7557D141E1E6D7B9F358151C4CAAE9CF5FE1AE8B5CE4A169DC49D`，
  Harmony显式目标341项；本轮未启动游戏。

## 2026-11-19 21:33 - 修复3B95.0治疗血条不刷新

- 策划反馈32“不回血”；`3b95.0-runtime.log`实际记录134次治疗，每跳HP增加
  `0.32/0.36`，证明`Health.Heal`链路运行。
- 根因是浮动血条`ShowHPBar`只监听原生`OnHit/OnDie`，`Health.Heal`没有治疗
  事件，因此内部HP恢复但画面不更新；持续受击又让净生命继续下降。
- 每次成功治疗后在`Health.Heal`后调用原生`ShowHPBar.OnHit`刷新barInstant并
  启动原生血条Tween，不产生伤害或战斗事件。
- 2026-11-19 21:33两次Release构建哈希均为
  `9FB15ABAD2BCABF6835789244C7E2F04CFFC86331B64D787C12D02B0C7D3307B`，
  Harmony显式目标341项；本轮未启动游戏。

## 2026-11-19 21:18 - 实现并构建3B95.0

- 策划要求序号32 `Enemy Fire Flesh Swarmer Breeder`每0.5秒恢复最大生命1%。
- 身份链：Key`f0f2cba5087914becbea355b7a328d28` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Fire Flesh Swarmer Breeder.prefab` ->
  根MonoScript`-5827764952552063090` -> `EnemyFleshSwarmer / Assembly-CSharp`。
- 实现按实例累计Spine缩放时间，每满0.5秒调用
  `Health.Heal(health.totalHP × 0.01)`；满血时清理余量。
- 精确名称隔离31和其它共享类Flesh Swarmer；死亡、禁用、离战和关闭清理计时。
- 2026-11-19 21:18两次Release构建哈希均为
  `6A8DD20EAEAD03180825C1A7F7B82CD99268CF9FC4C9E8394346C16FCC4FF7C8`，
  Harmony显式目标341项；本轮未启动游戏。

## 2026-11-19 21:16 - 验收3B94.0

- 策划验收110死亡爆炸上下左右各生成1个89，3B94.0关闭。

## 2026-11-19 21:07 - 3B94.0补充上下左右四向89

- 策划补充明确：110当前原生2个89生成在左右；目标改为上下左右各1。
- 原生`DropOnExplosion.OnExplode`公式在`NumToSpawn=4`时角度为
  `0/90/180/270°`，对应右/上/左/下。
- 数量覆盖从仅`OnExplode`调用期间扩展为110存活期间持续4，确保Preload创建
  4个池对象；`OnExplode` Prefix继续二次保障。
- OnDisable/离战/插件关闭恢复原生2；重新启用时重新应用4。
- 2026-11-19 21:07两次Release构建哈希均为
  `4C87FFECDAA1DFFE53BBB6813FA58DB9099AF95B6EF48A899597A5B5B9AC46D1`，
  Harmony显式目标337项；本轮未启动游戏。

## 2026-11-19 21:02 - 实现并构建3B94.0

- 策划要求序号110死亡爆炸时，将生成的89由原生2个增加到4个。
- 身份链：Key`83e7c03f75840a442b59bb0af900c55d` ->
  `Assets/Prefabs/Enemies/Dungeon 5/Enemy Forest Jellyfish Exploder Big Variant.prefab`
  -> 根MonoScript`1684764440670839964` -> `EnemyExploder / Assembly-CSharp`。
- Prefab死亡生成组件`DropOnExplosion`的`NumToSpawn=2`，`EnemyList`为89 Key
  `baa8e68fc6e374399a374bd5e4499cec`。
- 精确`DropOnExplosion.OnExplode` Prefix临时把本次值设为4，Finalizer恢复；
  毒液、散布、成长、击退和战斗登记保持原生。
- 2026-11-19 21:02两次Release构建哈希均为
  `EDB70FED936F5A35BA194FFB49906612222A3D7115A418BF81275587E8550240`，
  Harmony显式目标335项；本轮未启动游戏。

## 2026-11-19 21:00 - 验收3B92.1与3B93.0

- 策划验收61连续复活HP逐次减半、最低0.1。
- 策划验收49/50同类型死亡狼嚎与完整群体强化。

## 2026-11-19 20:37 - 实现并构建3B93.0

- 策划要求49/50仿照55：同场同类型死亡时，存活同类狼嚎并累计群体强化。
- 身份链：49 Key`5ef1c38669c5885489173d80dba87e86`、50 Key
  `2a665cdc789f3174e824d6c98197f67a`；两者根MonoScript
  `-1583310184635611600`均精确解析为`EnemyDog / Assembly-CSharp`。
- 49原生Burrow犬：每层通用/跳跃/地下移动×1.2，`BurrowStunnedDuration`×0.85。
- 50原生Charger犬：每层通用/跳跃移动×1.1，`MeleeAttackCooldown/1.2`。
- 同类型死亡通过`EnemyDog.Dogs`筛选存活同类，排队原生`DoHowlRoutine`；
  狼嚎前暂停主动行为，完成后重启`ActiveRoutine`并应用一层强化。
- 2026-11-19 20:37两次Release构建哈希均为
  `6CC95E6A6986872E57AB4BCCE44125E5DEE33C71212B66388FFD3EB0F4A62909`，
  Harmony显式目标334项；本轮未启动游戏。

## 2026-11-19 20:28 - 实现并构建3B92.1

- 策划要求序号61每次复活HP为上次复活HP的一半，最低0.1。
- 身份链沿用并复核：Key`177e9c3993fd77a40ad92e3d9bd1fe73` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Woodman.prefab` -> MonoScript
  `5397164334856654184` -> `EnemyWoodman / Assembly-CSharp`。
- 原生首次复活值为`totalHP * resurrectHealthPrecentage`，唯一写入点为
  `Health.Revive`；实现仅在目标61且HP为0时覆盖。
- 首次复活保留原生值，后续使用该实例上次实际复活HP的50%，最低0.1；
  每个61实例独立，OnEnable/OnDestroy清理复活链。
- 2026-11-19 20:28两次Release构建哈希均为
  `D5DBC449CFB6E2ADD9D3F9E0A8D2E3244472A2A7A04C225C349ABDB18F1B0763`，
  Harmony显式目标331项；本轮未启动游戏。

## 2026-11-19 20:25 - 验收3B92.0

- 策划验收序号62死亡额外分裂1个61，3B92.0关闭。

## 2026-11-19 20:13 - 实现并构建3B92.0

- 策划要求序号62 `Enemy Woodman Big`死亡时在原生3个61基础上额外多分裂1个。
- 完整身份链确认为Key`7dcf45a3ae7c0894c80f313882aae83e` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Woodman Big.prefab` -> 根MonoScript
  `642231470097351331` -> `EnemyWoodmanBig / Assembly-CSharp`。
- 原生`woodmanOnDeathCount=3`，`woodmanSmallPrefab`为序号61
  `Enemy Woodman`；对象池预热不足4个时会自动实例化第4个。
- 精确Prefix`EnemyWoodmanBig.SpawnWoodmen`临时把本次数量改为原生+1；
  HarmonyFinalizer恢复原值，四向分布和战斗登记保持原生。
- 2026-11-19 20:13两次Release构建哈希均为
  `8F084A7B0CBA14158667F38DE1E6021047BF66B2384864750028B0D0C6C37724`，
  Harmony显式目标328项；本轮未启动游戏。

## 2026-11-19 20:11 - 验收3B91.0

- 策划验收序号35六攻击前摇/动画拉长50%与攻击切换2秒缓冲，3B91.0关闭。

## 2026-11-19 19:58 - 实现并构建3B91.0

- 策划要求序号35 `Enemy Jailer`六种攻击前摇增加50%，动画时长同步拉长；
  不同攻击方式切换额外增加2秒缓冲。
- 完整身份链确认为Key`8259cb64261423a42ada2de3c41a2ef5` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Jailer.prefab` -> 根MonoScript
  `-2833967159211596723` -> `EnemyJailer / Assembly-CSharp`。
- 六个原生`attack_N_timeScaleMultiplier`按`1/1.5`覆盖，使Spine动画、
  前摇等待和钩链运动同步延长50%；有效前摇为0.667/1.5/1.5/1.5/0.889/0.8s。
- Harmony拦截精确`EnemyJailer.OnStateChange`；不同攻击状态直切时显示Idle并
  等待缩放游戏时间2秒，再以相同目标状态重新进入原生处理。
- 2026-11-19 19:57/19:58两次Release构建哈希均为
  `0B764367F75031123FAB26847917E8D65F932716A9E592DBA4512429341C2265`，
  Harmony显式目标327项；本轮未启动游戏。

## 2026-11-19 19:54 - 验收3B90.0

- 策划验收序号42冲锋、单次原生近战与召唤物补足修复版，3B90.0关闭。

## 2026-11-19 19:44 - 修复3B90.0冲锋近战死循环

- 策划首轮实机反馈42首次召唤4只后不断“冲锋→一次近战”，不再进入投掷或
  新召唤；要求冲刺位移削弱为`3000`。
- `3b90.0-runtime.log`从19:39:32到19:41:03连续记录42轮冲锋与单次近战，
  中间没有投掷或补足。原生`DoCloseCombatAttack`结束时将`moveDelay=0`并立即
  接回移动，观察器又强制近战，证明是行为循环被截断。
- 修复为强制近战后暂不放行下一次冲锋近战；精确监听
  `EnemyNecromancer.DoThrowMinionsAttack`或`DoSummon`实际开始后再解锁。
- `MoveForce`目标改为精确`3000`。
- 2026-11-19 19:44两次Release构建哈希均为
  `79D3E337F33084654C29DF1DA2CA8E10A38036B3D08AB92AD2D9689C96062E20`，
  Harmony显式目标323项；本轮未启动游戏。

## 2026-11-19 19:35 - 实现并构建3B90.0

- 策划指定序号42 `Enemy Necromancer`：冲锋距离增加100%，冲锋结束立刻执行
  一次原生近战；存活召唤物少于2只时主动补足，最多4只。
- 完整身份链确认为Key`de0e48550b1c9a44b9f67fdffb1bb991` ->
  `Assets/Prefabs/Enemies/DLC/Enemy Necromancer.prefab` -> 根MonoScript
  `-8931781811819122195` -> `EnemyNecromancer / Assembly-CSharp`。
- Prefab字段确认`MoveForce=1750`、`MeleeAttackCount=2`、`NumToSpawn=4`；
  召唤物Prefab为`Enemy Skeleton Lamb Swordsman`。
- 实现`MoveForce=3500`；观察原生`DoMove`带来的`Moving`状态结束，随后临时
  `MeleeAttackCount=1`并启动原生`DoCloseCombatAttack`。
- 实现每42实例调用原生`GetAliveMinions`；少于2只时设置临时`NumToSpawn`为
  `4-alive`，精确跳过本次`KillAllMinions`并启动原生`DoSummon`，从而保留
  现存骷髅并补足至4只。
- 2026-11-19 19:34/19:35两次Release构建均`0 warnings / 0 errors`；
  Harmony显式目标322项；两次插件SHA-256均为
  `F066BC820D55EDE32AAD2B5A6315AFF4CB46685DB1B1E46905A51FC162B0219C`。
- 成品IL确认五个补丁目标为`EnemyNecromancer`的
  `OnEnable/OnDisable/OnDie/DoSummon/KillAllMinions`；本轮未启动游戏。

## 2026-11-18 01:04 - 验收3B88.0

- 策划明确验收序号30 `Enemy Dog Mage`直线远程跟踪闪电10个。
- 圆形`CircleAvalanchesAttack`保持原生3个；30任务关闭。

## 2026-11-18 01:00 - 第三轮上下文压缩

- 归档压缩前`HANDOFF`、`DECISIONS`、`VERIFICATION`、`WORKLOG`、`GLOSSARY`、
  任务索引、3B88/3B89任务、AI交接和强化矩阵。
- 当前文档压缩为“当前目标 + 最近验收 + 待实机风险 + 精确下一步”。
- 当前构建插件SHA-256
  `547674AB15BF2C65B0A0CBAB78593F5DC7B2BAF61DB2F08D0E43F205ADE3879B`，
  Harmony显式目标317。

## 2026-11-18 00:57 - 验收3B89系列

- 最新`3b89.0-runtime.log`共198行，SHA-256
  `0ECE0DA4D38759792C5A830133AAE71769B01F233605F46652F3804DF84500CC`。
- 同一61无重生间隔`4.211/4.852s`，2个重生中`3.027/3.780s`；
  平均`4.532→3.404s`，实际墙钟下降约`24.9%`。
- 攻击日志正确记录`resurrectionCount`和`intervalMultiplier`；墙钟还包含
  攻击动作、移动和随机延迟。
- 血池复活/全灭清理均记录`nativeFade=True`。
- 策划明确“日志生效则关闭”；`3B89.0`、`3B89.1`验收关闭。

## 2026-11-18 00:46 - 修复61重生血池瞬间消失

- 首轮日志确认血池生成正常，移除时直接`Recycle()`，无淡出。
- 改为先禁用碰撞并调用`TrapPoison.DespawnPoison`，按`despawnDuration`
  缩放到0后再对象池回收。
- 复活单池清理、全灭全池清理、禁用和关闭路径统一走原生淡出。

## 2026-11-18 00:37 - 3B89.1攻击日志与重生大血池

- 61完整重生区间改为非永久`OnDie`到`Health.HP>0`复活。
- 每次`FightPlayer`记录`time`、`sincePrevious`、重生数量、有效倍率和两个
  攻击计时字段。
- 每只重生61死亡位置生成独立1.5倍持久`TrapPoison + Goop Blood`血池。
- 复活移除自己的池，全部永久死亡移除全部池。

## 2026-11-18 00:25 - 构建3B89.0序号61攻击压力

- 完成61身份链到`EnemyWoodman / Assembly-CSharp`。
- 每有1个其他重生中普通61，其他普通61攻击间隔线性缩短25%；4个以上按
  0间隔。62 Woodman Big不参与。
- Release和成品IL核验通过；后续由3B89.1补齐实测日志和血池。

## 2026-11-18 00:07 - 构建3B88.0序号30直线闪电10个

- 完成30身份链到`EnemyDogMage / Assembly-CSharp`。
- Prefab原生直线`numAvalanchesLine=7`、圆形`numAvalanchesCircle=3`、
  `LineChasesPlayer=true`。
- 当前精确30直线跟踪闪电设为10，圆形保持3；尚无实机结果。

## 2026-11-17 23:43 - 修复并完成3B87系列

- 39飞行使用独立`smoothedOrbitPosition`，覆盖原生Tween，避免1/4圈后向圆心
  塌缩。
- 飞行每`0.1s`从39当前世界位置发射速度2.5弹体；地面仍`1s/速度3`。
- 批量刷怪`(n/N)`名称归一化，同场全部39生效。
- 23:49前后策划验收3B87.0-3B87.2。

## 2026-11-17 22:57 - 3B87.2大半径与飞行射击

- 所有39飞行分支固定半径5；平滑追向玩家实时圆心。
- 初始0.2秒射击，后续按实测改为0.1秒。
- 弹体在对象池激活前定位到39当前世界坐标，修复出生点错误。

## 2026-11-17 22:46 - 3B87.1撤销点燃触碰

- 删除3B87.0点燃永久触碰、碰撞拦截和立即承伤改造。
- 原生飞行阶段通过Spine timeScale延长到300%，结束后恢复原生落地。

## 2026-11-17 22:42 - 验收3B87.0

- 39点燃贴地触碰、飞行无伤、未点燃每1秒速度3射击通过实机。

## 2026-11-17 20:40 - 3B86系列验收

- 33头节逐段死亡接替，只有最后段生成尸体。
- 33完整冲刺周期从10节100%线性加快到1节50%。

## 2026-11-17 16:00 - 3B85系列验收

- 26血池、环墙五连弹、环墙轮换、敌伤边界和禁止连续环墙全部通过。
- 232面墙/1160发子弹；旧逐帧墙过滤63593次归零。

更早实现、失败路线和诊断过程见归档与任务文件。
