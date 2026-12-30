# Rosmontis Mod（《Slay the Spire 2》）

明日方舟角色「迷迭香 Rosmontis」的角色 mod。2026-12-16 以已完工的 `D:\SlayTheSpireMod2\Reed` 为模板初始化，并已用 `arknights-spine-forge` 建好三套皮肤 + 皮肤选择器；卡牌/遗物/能力尚未制作。

## 开工先读

1. **开发指南**：`D:\SlayTheSpireMod2\basic\杀戮尖塔2-Mod开发指南.md`
   - 先读第 1、2、9 节；要做具体功能按第 11 节索引找 Reed 里的参考文件。
2. **查原版行为一律反编译，不要凭记忆**：
   - 游戏本体源码：`D:\SlayTheSpireMod2\_decomp\sts2`
   - BaseLib 源码：`D:\SlayTheSpireMod2\_decomp\baselib`
   - 原版场景/贴图/本地化原件（解包工程）：`D:\SlayTheSpireMod2\basic\STS2`
3. **参考 mod**：`D:\SlayTheSpireMod2\Reed`（最完整，192 个 `.cs`）；同目录及 `D:\SlayTheSpireMod2\typhon` 可对照。
4. **自动记忆**（本机 `memory\` 目录）：Reed 会话留下的踩坑记录（规范卡 Owner 断言、非牌堆卡牌面预览、NCard 池化 pivot、UI 层级、godot-ai 端口等）同样适用于本工程；条目里出现的 Reed 文件名只是范例。
5. 皮肤资产细节见本目录 `SKIN_ASSETS.md`。

## 环境

| 用途 | 路径 |
|---|---|
| 游戏目录 | `C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2` |
| 游戏程序集 / 反编译 | `_decomp\sts2`、`_decomp\baselib` |
| BaseLib（已装，v3.4.9） | `<游戏>\mods\BaseLib\BaseLib.dll` |
| Godot 4.5.1 mono（**mod 必须用**） | `D:\SlayTheSpireMod2\basic\Godot_v4.5.1-stable_mono_win64` |
| Godot 4.7.2 standard（无 C#，仅看纯资源） | `D:\SlayTheSpireMod2\basic\Godot_v4.7.2-stable_win64` |

## 工程现状（2026-12-16）

- **入口/配置**：`Scripts/Entry.cs`（Harmony id `sts2.fimmlps.rosmontis`，注册 `RosmontisModConfig` 与皮肤场景转换）、`Scripts/RosmontisModConfig.cs`
- **角色**：`Scripts/Characters/Rosmontis.cs`（`PlaceholderCharacterModel`；`StartingHp=70`、占位起始卡组 = 4× StrikeIronclad + 4× DefendIronclad、占位遗物 = BurningBlood；`SetupCustomAnimationStates` 用 `Idle/Die/Attack/Skill_2`）
- **池**：`Scripts/Pools/Rosmontis{Card,Relic,Potion}Pool.cs`（空池占位；卡池引用 `images/icon/energy*_rosmontis.png` 与 `images/bg/cardbg_*.png`）
- **卡牌**：`Scripts/Cards/AbstractRosmontisCard.cs`（照 Reed：`PortraitPath = res://Rosmontisa/images/cards/{去掉 rosmontis- 前缀的小写 Id.Entry}.png`）；已实现 `Cards/Attack/Attack.cs`（本地化 key `ROSMONTIS-ATTACK`，1 费 6→9 伤害）与 `Cards/Skill/Defend.cs`（`ROSMONTIS-DEFEND`，1 费 5→8 格挡），均已挂 `[Pool(typeof(RosmontisCardPool))]`，并替换 `Rosmontis.StartingDeck`（4 张 Attack + 4 张 Defend）；`attack.png` 目前是从 Reed `strike.png` 复制的占位图
- **皮肤系统**：`Scripts/Skins/RosmontisSkins.cs`（Default/Epoque/Sale）、`RosmontisSkinSelector.cs`、`Scripts/Patches/RosmontisSkinSelectorPatch.cs`
  - 选择器**只在选中迷迭香后**才构建预览（修复 Reed 在 `_Ready` 无条件 BuildPreview 导致其他职业 SL 时加载皮肤 `.tres` 报 invalid UID / Asset not cached 的 BUG）
- **迷迭香三套皮肤**（`char_391_rosmon`，spine_forge 1.3.0，已全部 `SPINE_FORGE_OK`）：
  - `Rosmontis/images/char/rosmon_default|rosmon_epoque_17|rosmon_sale_16/{front,build}/`
  - `Rosmontis/scenes/rosmon_*_{model,rest,merchant}.tscn`
  - 索引：`Rosmontis/skins.json`、`Rosmontis/spine_pack.json`
- **Reed 基础占位素材（待手动替换成迷迭香美术）**：
  - `Rosmontis/scenes/Rosmontis{Model,Rest,Merchant,Energy,Icon,SelectBg}.tscn`
  - `Rosmontis/images/char/default/`（占位骨架，已改名 `char_391_rosmon.*`）、`Rosmontis/images/{bg,icon,orb}/`
  - 图标已改名：`char_select_rosmontis.png`、`char_select_rosmontis_locked.png`、`character_icon_rosmontis.png`、`energy_icon_rosmontis.png`、`energybg_rosmontis.png`
- **本地化**：`Rosmontis/localization/{zhs,eng}/` 下全部 `characters` / `cards` / `powers` / `relics` / `potions` / `card_keywords` / `enchantments` / `ancients` / `static_hover_tips` / `settings_ui`.json 已建（角色 ID 前缀 `ROSMONTIS-ROSMONTIS.*`，皮肤 key `ROSMONTIS-SKIN.*`；其余文件各留一条 `ROSMONTIS-TODO` 预设条目，`cards.json` 保留 `BASIC-COMMON` / `COMMON-UNCOMMON` / `UNCOMMON-RARE` / `RARE-ANCIENT` / `ANCIENT-SPECIAL` 分割行）
- **手牌顺序基础设施**（照 Hermit 范式）：`Scripts/Hand/HandGeometry.cs`（按 `CardPile.Cards` 判定下标/中心/相邻）、`Scripts/Hand/HandVisualSync.cs`（画面 holder 顺序与模型顺序同步，仅迷迭香本人手牌）、`Scripts/Patches/{HandChangedPatches,HandRefreshLayoutPatch,TransformShineUpdateCardPatch}.cs`
- **前置 / 后置机制**：`Scripts/Order/CardOrder.cs`（`OrderKind.Front/Back`，任何牌堆的 `MoveToFront/MoveToBack/MoveWithinPile`）、`CardOrderCmd.cs`（对外 API：`FrontFromHand/BackFromHand`、`Front/Back` 指定牌堆、直接 `MoveToFront/MoveToBack`；候选经 filter 过滤后夹到 min(count, 候选数)，候选=1 自动执行不弹窗，候选>1 即使全选也手动排序；含多人 choice 同步）、`HandOrderSelectSession.cs` + `HandOrderSlot.cs`（自定义手牌选牌会话：预留虚线槽位、悬停金色弧形箭头、点击或数字键 1-9/0 按选择顺序入槽 1..N，右键/Esc 取消；临时切 `NPlayerHand.CurrentMode=SimpleSelect` 复用原版暗幕/提示条/禁结束回合）、`Scripts/Patches/HandOrderSelectPatches.cs`（截获 `RefreshLayout` 与 `OnHolderPressed`）；提示文案 key `ROSMONTIS-ORDER-FRONT.title` / `ROSMONTIS-ORDER-BACK.title`（static_hover_tips）
- **构建**：`dotnet build -v q -nologo` → 0 error / 0 warning；PostBuild 自动把 `Rosmontis.dll` + `Rosmontis.json` 拷到 `<游戏>\mods\Rosmontis\`
- **pck 尚未导出**：资源就绪后用 Godot 4.5.1 mono 导出（`export_presets.cfg` 已配好），把 `Rosmontis.pck` 放到 `<游戏>\mods\Rosmontis\`
- **资源已用 Godot 4.5.1 mono `--headless --import` 导入过**；改过图片/场景后可重跑导入再 `spine_forge.py validate`

## 约定

- `Scripts/` 放 C# 源码，不进 pck；`Rosmontis/` 是运行期资源根，代码里写 `res://Rosmontisa/...`
- ModId == 工程名 == 清单文件名 == `Rosmontis/` 资源目录名；其余 ID 生成规则见指南 §3.2
- 回复用中文；注释保持精简
- 构建：日常 `dotnet build -v q -nologo`；改引用/加文件后 `dotnet build -t:Rebuild -v q -nologo`
- 未经明确要求不要 commit / push（本目录目前不是 git 仓库；Reed 用 git 管理）
- 不要用 Godot 4.7.2 打开/保存带 `.cs` 的场景，它会抹掉 `project.godot` 里的 `"C#"` feature

## 下一步（待定）

- 替换 Reed 占位美术（图标 / 选择背景 / 能量表盘 / 能量球 / 基础骨架）
- 角色机制 / 卡池 / 遗物设计 → 按指南 §3、§5 写 `Scripts/Cards/`、`Powers/`、`Relics/` 与对应本地化 JSON，替换占位起始卡组/遗物
- 导出 `Rosmontis.pck` 后进游戏验证选人、皮肤切换（含选其他职业 SL 场景）
