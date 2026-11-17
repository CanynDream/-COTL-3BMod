# 3B60上下文压缩快照

时间：2026-11-10 20:03（Asia/Shanghai）

## 活动任务

- `3B60.2`：序号100体节生命与持久毒区域。
- 状态：实现和Release构建完成，未验收。
- 当前插件：
  `BED2990F6AF4F015E46A05147080A6F13E6C921BE1654DAF49360D941254AB5B`
- 当前patcher：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`

## 100运行时身份

- 图鉴100：`Enemy Forest Millipede`
- Addressable：`c6e791362774af745a149a8e8ada9ec3`
- 根脚本：`EnemyMillipedeSpiker / Assembly-CSharp`
- 结构：1个头节视觉对象+8个`FollowAsTail`尾节。
- 原生毒区：`Trap Poison.prefab`，脚本`TrapPoison / Assembly-CSharp`。

## 已确认玩法

- 100免疫攻击伤害。
- 玩家武器普通攻击扣1尾节，重击扣2尾节。
- 同一次攻击只扣一次；法术和非武器伤害不扣节。
- 每个死亡尾节在原位置生成1片原生持久毒区。
- 毒区持续到头节死亡，头节死亡时全部清除。
- 只剩头节时执行原生死亡。
- 100追踪时被玩家武器扣节会退出追踪；原生尖刺逻辑不改。

## 实现文件

- `BloodyBattleBalance/Enemies/EnemyMillipedeBodySegmentsMechanic.cs`
- `BloodyBattleBalance/Enemies/EnemyMillipedeTrackingMechanic.cs`
- `Plugin.cs`
- `GameModes/BloodyBattleDifficulty.cs`
- `BloodyBattleBalance.csproj`

## 测试房回归

- CR1删除了StartInput主菜单注入。
- 运行时Update替代路径在实机中错过主菜单时序。
- 当前恢复StartInput单调用注入：
  `MainMenuController.StartInput -> TestRoomController.InjectMainMenuEntry`。
- 这是策划接受的CR1例外，受Assembly-CSharp哈希门禁和`EnableTestRoom`控制。
- 助手已实机确认主菜单按钮存在并能进入测试房。

## 当前配置

- `EnableTestRoom=true`
- `EnableRuntimeTraces=true`
- `EnablePausedEnemyPrototypes=true`
- `EnableVerboseRuntimeLogs=false`

## 关键风险

- 主根血条仍显示12，和尾节生命不匹配。
- 动态缓存、毒区持续/清理、攻击分类和去重尚未验收。
- 尾节减少会改变平均中心和尖刺碰撞范围。
- 对象池复用、多片毒区重叠及合作模式未测试。

## 下一步

1. 新助手自动确认配置、DLL和构建一致，不要求策划准备。
2. 策划启动游戏测试`spawn 100`。
3. 根据普通/重击扣节、持久毒区和头节死亡清毒反馈修复或验收。
