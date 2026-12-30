# Rosmontis 全套皮肤资源（arknights-spine-forge 1.3.0 生成）

> 生成目录：`D:\SlayTheSpireMod2\Rosmontis\Rosmontis\`
> 角色 ID：`char_391_rosmon`（明日方舟 迷迭香）

## 皮肤表

| key（`RosmontisSkins`） | 显示名 | 源皮肤文件夹 | slug | build atlas |
|---|---|---|---|---|
| `Default` | 默认 | `defaultskin` | `rosmon_default` | build（front 缺 8，build 缺 1） |
| `Epoque` | 拥抱新生 | `char_391_rosmon_epoque_17` | `rosmon_epoque_17` | build（front 缺 7，build 缺 1） |
| `Sale` | 轻盈一梦 | `char_391_rosmon_sale_16` | `rosmon_sale_16` | build（front 缺 26 个 build region） |

缺 region 时 spine-godot 可能整份骨架加载失败，工具按「缺失最少」选 atlas：
- `rosmon_default` build atlas 缺 `F_Diary_3`
- `rosmon_epoque_17` build atlas 缺 `F_L_Hand2`
- `rosmon_sale_16` 直接用 build atlas

三套皮肤均已应用工具修复：
- PRTS build 页 PNG 降采样 → atlas region 坐标换算（default 448/672、epoque 416/624、sale 616/920）
- 预乘 Alpha → 反预乘（front/build 贴图）
- 旋转关键帧最短路径展开（default front 332 / build 101；epoque front 117 / build 35；sale build 12）
- build 骨架把 `Sit`/`Relax` 在 t=0 隐藏的槽位烘焙进 setup pose（default 11、epoque 4、sale 55）
- deform 源/输出统计一致（未丢失）
- front 自动补 `Attack`（克隆自 `Default`）与 `relaxed_loop`（`Idle` 副本）
- 转换后 `.tres` 不写 uid（避免导出后出现 invalid UID 警告）

## 资源与场景

```
Rosmontis/images/char/<slug>/front/<slug>_front.tres
Rosmontis/images/char/<slug>/build/<slug>_build.tres
Rosmontis/scenes/<slug>_model.tscn       # 战斗
Rosmontis/scenes/<slug>_rest.tscn        # 篝火
Rosmontis/scenes/<slug>_merchant.tscn    # 商店
Rosmontis/skins.json                     # 机器可读索引（key / 资源路径 / 动画 / processing / warnings）
Rosmontis/spine_pack.json                # spine_forge 原始输出索引
```

## 场景一致性（照 Reed 的 scene_contract）

- `Visuals.scale = 0.6`
- `Bounds = (-124, -266, 126, 20.61087)`
- `IntentPos = (0, -263)`，`CenterPos = (82, -123)`
- 篝火根节点无额外位移/缩放
- 商店根节点是 `SpineSprite`

## 动画契约

- 战斗（front）：`Idle` / `Die` / `Attack` / `Skill_2`；另有 `Attack_A` / `Attack_B` / `Skill_3_*` 等原始动画与 `relaxed_loop`
- 篝火（build）：`overgrowth_loop` / `hive_loop` / `glory_loop`（复制自 `Sit`）
- 商店（build）：`relaxed_loop`（复制自 `Relax`）

`Scripts/Characters/Rosmontis.cs` 的 `SetupCustomAnimationStates`：

```csharp
SetupAnimationState(controller, "Idle", "Die", false, null, false, "Attack", false, "Skill_2", false);
```

## 皮肤系统

- `Scripts/Skins/RosmontisSkins.cs`：皮肤表与当前选择（索引存 `RosmontisModConfig.SkinIndex`，落在 `mod_configs/Rosmontis.cfg`）
- `Scripts/Skins/RosmontisSkinSelector.cs`：角色选择界面右侧的皮肤选择器（照 Reed/Typhon 的交互与布局）
  - **修复了 Reed 的 BUG**：Reed/Typhon 版本在 `_Ready` 里无条件 `Refresh() → BuildPreview()`，选其他职业读档进入角色选择界面时
    会去加载当前保存皮肤的 `.tres`，产生 `invalid UID` / `Asset not cached` 警告与后续报错。
    Rosmontis 版本把预览推迟到 `_Process` 检测到选中迷迭香之后，切走时 `ClearPreview()`；
    预览加载走 `ResourceLoader.Load<PackedScene>`，不刷 `Asset not cached`。
- `Scripts/Patches/RosmontisSkinSelectorPatch.cs`：`NCharacterSelectScreen._Ready` Postfix 挂载选择器

## 预览

在 Godot 4.5.1 mono 里直接打开：

```
res://Rosmontisa/scenes/rosmon_default_model.tscn
res://Rosmontisa/scenes/rosmon_epoque_17_model.tscn
res://Rosmontisa/scenes/rosmon_sale_16_model.tscn
```

篝火/商店对应 `_rest.tscn` / `_merchant.tscn`。

## 重新生成

```bash
cd C:/Users/FimmlpS/.claude/skills/arknights-spine-forge
python scripts/spine_forge.py build char_391_rosmon --kind character \
  --project D:/SlayTheSpireMod2/Rosmontis --mod-id Rosmontis \
  --slug rosmon_default --skin defaultskin --node-name RosmontisDefault \
  --scale 0.6 --bounds "-124,-266,126,20.61087" --center-pos "82,-123" --force
# epoque_17 / sale_16 同理（--skin char_391_rosmon_epoque_17 --slug rosmon_epoque_17 --node-name RosmontisEpoque17 ...）
python scripts/spine_forge.py validate --project D:/SlayTheSpireMod2/Rosmontis --mod-id Rosmontis
```

2026-12-16 验证结果：6 个 `.tres` 全部 `SPINE_FORGE_OK`。

## 基础占位素材（来自 Reed，待手动替换）

`Rosmontis/images/char/default/`、`Rosmontis/images/{bg,icon,orb}/`、`Rosmontis/scenes/Rosmontis{Model,Rest,Merchant,Energy,Icon,SelectBg}.tscn`、
`Rosmontis/images/icon/*_rosmontis.png` 均是从 Reed 复制的占位素材（路径已改为 `res://Rosmontisa/...`，Reed 字样已改名为 rosmontis / char_391_rosmon）。
