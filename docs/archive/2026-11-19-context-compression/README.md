# 2026-11-19 context compression

该快照保存第五轮上下文压缩前的完整项目状态，时点为：

- `3B90.0`、`3B91.0`、`3B92.0`、`3B92.1`、`3B93.0`、`3B94.0`、
  `3B95.0`均由策划实机验收关闭。
- 当前没有正在开发的新任务。
- 更早待实机与暂缓项以`TASKS-INDEX.pre-compression.md`及对应任务文件为准。

## 本轮验收摘要

- 42：`MoveForce=3000`；冲锋后单次原生近战；存活召唤物少于2只时补到4只；
  已解除冲锋近战阻断投掷的循环。
- 35：六种攻击前摇和动画同步拉长50%；不同攻击方式切换增加2秒Idle缓冲。
- 62：死亡分裂由原生3个61增加到4个。
- 61：首次复活原生HP，后续每次为上次实际复活HP的50%，最低0.1。
- 49/50：同类型死亡触发原生狼嚎；49移动+20%、出土恢复-15%；
  50攻击频率+20%、移动+10%。
- 110：死亡爆炸生成89改为上下左右各1个，共4个。
- 32：每0.5秒恢复最大生命1%；血条与`Big_0..Big_4`繁殖外观同步。

## 构建

- 最终Release：2026-11-19 21:41 Asia/Shanghai。
- 插件与patcher：`0 warnings / 0 errors`。
- Harmony显式目标：341。
- 插件SHA-256：
  `8DB95EF766B7557D141E1E6D7B9F358151C4CAAE9CF5FE1AE8B5CE4A169DC49D`。
- patcher SHA-256：
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`。
- 两次Release构建哈希一致；安装产物与各自`obj/Release`逐字节一致。

## 3B95运行证据

- `3b95.0-runtime.log`记录134次32号治疗。
- 每次`Health.Heal`实际增加当前最大生命的1%：
  max32时每跳`0.32`，max36时每跳`0.36`。
- 首轮画面未显示治疗变化；根因是`ShowHPBar`只监听原生受击，
  修复版在治疗后调用原生`ShowHPBar.OnHit`和`UpdateMonsterScale`。
- 策划已验收治疗、血条刷新和繁殖外观同步。

## Git快照

- HEAD：`e6687010e2981ff1398ae80c0ebf9dfc4e12ffe4`。
- 归档前：暂存区为空；11个已跟踪文件有未暂存修改，37个未跟踪条目，
  总状态条目48。
- 用户已有改动、任务源码、策划资料和归档全部保留，不在压缩中清理或提交。

## 文件

- `HANDOFF.pre-compression.md`
- `DECISIONS.pre-compression.md`
- `VERIFICATION.pre-compression.md`
- `WORKLOG.pre-compression.md`
- `GLOSSARY.pre-compression.md`
- `TASKS-INDEX.pre-compression.md`
- `3BAI-HANDOFF.pre-compression.md`
- `ENEMY-ENHANCEMENT-MATRIX.pre-compression.md`
- `3B88.0.pre-compression.md`
- `3B89.0.pre-compression.md`
- `3B89.1.pre-compression.md`
- `3B90.0.pre-compression.md`
- `3B91.0.pre-compression.md`
- `3B92.0.pre-compression.md`
- `3B92.1.pre-compression.md`
- `3B93.0.pre-compression.md`
- `3B94.0.pre-compression.md`
- `3B95.0.pre-compression.md`

上一份快照：`docs/archive/2026-11-18-context-compression/`。
