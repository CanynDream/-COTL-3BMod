# BOSS2.3：3B69状态列补充二周目、NG+与Easy触发条件

状态：工作簿修改与静态验证完成，等待策划查看

最后更新：2026-11-22 20:45（Asia/Shanghai）

## 目标

在`3B69_全小BOSS与大BOSS图鉴_推荐强化方案.xlsx`的`H列`中明确区分
`Juiced`、`NG+`和`Easy`，并写明各自的实际触发条件或当前证据状态。

## 术语与触发条件

### Juiced

- 当前58条表内共12项。
- 仅属于基础游戏Dungeon 1/2/3。
- `GameManager.Layer2`要求已击败待终冠主，且不是Dungeon Sandbox或DLC地牢。
- Layer2时`BiomeGenerator`把MiniBoss房路径替换为`_P2.prefab`；`_P2`
  MiniBoss Room Assets只追踪对应的Juiced Prefab。
- 表内状态：`Juiced·二周目限定 / 击败待终冠主后 Layer2 / _P2房`。

### NG+

- 当前58条表内共5项：B69-011、013、015、017、019。
- 指DLC的New Game+专属强化Prefab，不是基础游戏的`Layer2/_P2`机制。
- 相应Prefab带有`IsNG/isNG`强化参数，或使用独立的NG+序列化配置。
- 普通DLC流程与DLC New Game+使用不同资源；不能与Juiced互换。
- 表内状态：`NG+·DLC二周目限定 / New Game+ 专属强化Prefab`。

### Easy

- 当前表内共2项，不等于直接读取`DifficultyManager.PrimaryDifficulty == Easy`。
- 它们是30基础生命、`isBoss=0`的简化遭遇Prefab。
- B69-037 Gusion Easy由
  `Assets/_Rooms/Dungeon 2 Story Room Leader 4.prefab`的
  `Enemy Rounds`直接引用；状态记为剧情房限定。
- B69-049 Baalzebub Easy资源存在且为简化变体，但当前Addressables Bundle的
  `m_AssetGUID`引用扫描没有定位到正常房或剧情房触发点；状态如实记为
  `当前未定位正常房触发`，不能推断为难度自动替换。

## 验收标准

- `H6`表头更新为`状态/触发条件`。
- 12个Juiced条目注明二周目限定与Layer2/`_P2`触发条件。
- 5个NG+条目注明DLC New Game+专属。
- 两个Easy条目分别注明已知剧情房触发和未定位触发。
- 除H6及上述19个目标单元格之外，工作簿值不变。
- 4个工作表、Boss图鉴表`A1:Y64`和58张图片保留。
- 公式错误扫描为0。

## 修改文件

- `3B69_全小BOSS与大BOSS图鉴_推荐强化方案.xlsx`
- `outputs/BOSS2.2/3B69_status-trigger.pre-edit-backup.xlsx`
- BOSS交接、验证、术语、索引和工作日志。

## 验证

- 修改后工作簿SHA-256：
  `02E90A923A9392DA68C3427554B8B8027C99D2B4C36DDAB5E7E0B673FCE316F5`
- 修改前备份SHA-256：
  `0B208CE92864523A34E3A74367C91AB42C43BF1AEBED09E570986E455E32B2B2`
- 逐单元格对比：仅20个变化，全部位于H列；非目标差异0。
- 工作簿：4个工作表、4个原生表；主表仍为`A1:Y64`。
- 图片：修改前和修改后均为58张。
- 公式错误：`#REF!/#DIV/0!/#VALUE!/#NAME?/#N/A/#NUM!/#NULL!/#SPILL!/#CALC!`
  扫描为0。
- 视觉：顶部与Dungeon 3区段渲染通过，换行文字未截断。
- 未启动游戏；本任务不涉及玩法运行。

## 已知问题与风险

- Easy Spiker的当前正常房触发未定位；表中已明确标记，不把它写成难度自动替换。
- DLC New Game+的剧情入口没有逐个展开；本任务只记录资源级专属关系。
- 工作簿更新尚未由策划人工查看。

## 下一步

1. 策划查看H列三组标签及Boss 37/49的Easy说明。
2. 如要求继续追踪Baalzebub Easy的资源引用，另做精确反向引用审计。
3. 若需把DLC NG+入口细化到具体故事节点，再补逐Boss路线证据。

## 禁止重复

- 不把Juiced写成DLC NG+。
- 不把NG+写成基础游戏Layer2。
- 不把Easy直接等同于难度菜单的Easy自动替换。
- 不在没有引用证据时给Baalzebub Easy编造触发条件。
