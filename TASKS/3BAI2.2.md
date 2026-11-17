# 3BAI2.2：AIGoat移动专用干净基线

状态：已验收关闭

最后更新：2026-11-14 23:01（Asia/Shanghai）

## 目标

停用AIGoat现有全部战斗、索敌、武器、自动闪避、危险扫描和伤害拦截代码，
只保留生成/关闭、生命、移动输入、朝向和基础诊断，作为后续避弹算法的干净
测试基座。

## 验收标准

- 测试房按`I`仍可生成和关闭AIGoat。
- AIGoat生成日志明确显示`movementOnly=true, combat=false, dodge=false`。
- AIGoat不再自动索敌、接近、攻击、重击、翻滚、使用道具或施法。
- AIGoat不再维护斧头或其他武器，也不再扫描弹体、AOE、毒区、火区、
  近战碰撞器或敌方攻击状态。
- AIGoat不再从`Health.DealDamage`/`HealthPlayer.DealDamage`入口取消伤害。
- 移动轴的虚拟输入接口保留；非移动按键对AIGoat统一返回未按下。
- AI保持`9999`生命、`GodMode=None`、非永久invincible，并继续记录
  `AI hit event`与`AI HP loss`，以便后续避弹测试判断真实接触和真实掉血。
- 成品只包含新的移动专用AIGoat类型，不包含旧行为树、危险缓存或伤害拦截
  补丁类型。

## 阻塞依赖

- 无；可独立于`3BAI2.1`具体避弹算法实现先验收。

## 非目标

- 本任务不实现避弹、巡逻、追击、攻击或任何自动导航。
- 本轮生成后的AIGoat默认静止；“移动能力”指保留下来的移动输入和朝向接口，
  后续算法通过`SetMovement`驱动它。
- 不改变测试房敌人生成、武器强化或其他玩家功能。
- 不启动或操作游戏测试。

## 约束

- 旧AI代码以编译期禁用块保留，便于对照，但不进入成品IL。
- 移动仍通过原生`PlayerController`/输入轴执行，不复制一套角色物理。
- 未提交工作树必须原样保留。

## 已完成

- 2026-11-14 22:48将旧`TestRoomAiGoatController`整体置于`#if false`，
  新增只保留生成、生命、移动和输入隔离的活动控制器。
- `TestRoomAiGoatBehaviorTree.cs`与`TestRoomAiGoatDangerCache.cs`整体停用。
- 新控制器没有索敌、攻击、翻滚、连段、武器维护、弹道/区域扫描或伤害拦截。
- 移动轴使用`SetMovement`/`StopMovement`；保留`Face`作为朝向接口。
- 除主/副水平、垂直轴外的全部`RewiredGameplayInputSource`按钮接口均对
  AIGoat返回未按下。
- 保留AI生命配置、命中事件和真实HP损失日志；关闭时输出移动专用运行汇总。

## 修改文件

- `BloodyBattleBalance/TestRoom/TestRoomAiGoatController.cs`：旧控制器整体停用，
  新增移动专用活动控制器。
- `BloodyBattleBalance/TestRoom/TestRoomAiGoatBehaviorTree.cs`：整体编译期停用。
- `BloodyBattleBalance/TestRoom/TestRoomAiGoatDangerCache.cs`：整体编译期停用。

## 验证

- 构建：2026-11-14 22:48 Release。
- 插件：`0 warnings / 0 errors`。
- patcher：`0 warnings / 0 errors`。
- Harmony显式目标：263项通过，比上一版278项减少15项。
- 安装插件SHA-256：
  `DD450AACC3D32351A0AAA396B802F08A7B553B03DD033F1CA1F9DEF03C60661A`。
- 安装patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 安装产物与各自`obj/Release`逐字节一致。
- 成品类型检查：`TestRoomAiGoatBehaviorTree`、
  `TestRoomAiGoatDangerCache`、旧伤害拦截补丁和战斗方法均不存在。
- 成品动态输入补丁保留；静态列表共42个非移动按钮接口。
- 实机：2026-11-14策划确认移动专用基线验收通过。
- 存档：未读写正式存档。

## 已知问题与风险

- 当前没有巡逻或避弹驱动器，因此按`I`生成后AIGoat默认原地静止；这是本轮
  刻意保留的干净状态。
- 动态输入补丁在运行时枚举42个按钮方法；若未来游戏版本缺失某个方法，
  会写Warning并跳过，需要重新核对输入隔离覆盖。
- 历史风险已由策划实机冒烟覆盖；后续修改必须保留移动基线约束。

## 下一步

1. 已关闭，不再修改本任务基线。
2. 后续远程弹体避弹转入`3BAI2.3`。
3. 若发现移动基线回归，另立修复任务并引用本任务证据。

## 禁止重复

- 不在本基线上恢复旧索敌、攻击、武器维护或危险行为树。
- 不把输入请求或菜单文字当作实际翻滚/攻击生效。
- 不把静态构建写成实机验收。
