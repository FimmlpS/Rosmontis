using BaseLib.Config;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace Rosmontisa.Scripts.Skins;

/// <summary>一套皮肤：key、本地化键，以及战斗 / 篝火 / 商店 / 战术装备场景。</summary>
public sealed record RosmontisSkin(int Index, string Key, string NameKey, string ModelPath, string RestPath, string MerchantPath, string TokenPath);

/// <summary>
/// 皮肤表 + 当前选择。顺序：默认、拥抱新生、轻盈一梦。
/// 选择结果存在 <see cref="RosmontisModConfig.SkinIndex"/>（mod_configs/Rosmontisa.cfg），
/// 因此重开游戏、SL 读档都不会丢。
/// </summary>
public static class RosmontisSkins
{
    public static readonly IReadOnlyList<RosmontisSkin> All = [
        new(0, "Default", "ROSMONTISA-SKIN.name.0",
            "res://Rosmontisa/scenes/rosmon_default_model.tscn",
            "res://Rosmontisa/scenes/rosmon_default_rest.tscn",
            "res://Rosmontisa/scenes/rosmon_default_merchant.tscn",
            "res://Rosmontisa/scenes/rosmon_shield_default_enemy.tscn"),
        new(1, "Epoque", "ROSMONTISA-SKIN.name.1",
            "res://Rosmontisa/scenes/rosmon_epoque_17_model.tscn",
            "res://Rosmontisa/scenes/rosmon_epoque_17_rest.tscn",
            "res://Rosmontisa/scenes/rosmon_epoque_17_merchant.tscn",
            "res://Rosmontisa/scenes/rosmon_shield_epoque_17_enemy.tscn"),
        new(2, "Sale", "ROSMONTISA-SKIN.name.2",
            "res://Rosmontisa/scenes/rosmon_sale_16_model.tscn",
            "res://Rosmontisa/scenes/rosmon_sale_16_rest.tscn",
            "res://Rosmontisa/scenes/rosmon_sale_16_merchant.tscn",
            "res://Rosmontisa/scenes/rosmon_shield_sale_16_enemy.tscn"),
    ];

    /// <summary>当前皮肤索引（越界一律退回默认；写入会顺手落盘）。</summary>
    public static int Index
    {
        get
        {
            int index = RosmontisModConfig.SkinIndex;
            return index < 0 || index >= All.Count ? 0 : index;
        }
        set
        {
            RosmontisModConfig.SkinIndex = Math.Clamp(value, 0, All.Count - 1);
            ModConfigRegistry.Get<RosmontisModConfig>()?.Save();
        }
    }

    public static RosmontisSkin Current => All[Index];

    public static RosmontisSkin At(int index)
        => All[Math.Clamp(index, 0, All.Count - 1)];

    /// <summary>皮肤显示名（表：static_hover_tips；缺键时退回索引文本，绝不让选择器崩掉）。</summary>
    public static string NameOf(int index)
    {
        RosmontisSkin skin = At(index);
        try
        {
            return new LocString("static_hover_tips", skin.NameKey).GetFormattedText();
        }
        catch (Exception)
        {
            return $"Skin {skin.Index}";
        }
    }

    /// <summary>
    /// 把所有皮肤的战斗/篝火/商店场景都注册成对应节点类型：BaseLib 的场景自动转换只在注册时按
    /// <c>CustomVisualPath</c> 的<b>当时</b>取值登记一次，不逐个登记的话换肤后实例化会拿不到类型转换。
    /// </summary>
    public static void RegisterSceneConversions()
    {
        foreach (RosmontisSkin skin in All)
        {
            skin.ModelPath.RegisterSceneForConversion<NCreatureVisuals>(null);
            skin.RestPath.RegisterSceneForConversion<NRestSiteCharacter>(null);
            skin.MerchantPath.RegisterSceneForConversion<NMerchantCharacter>(null);
            skin.TokenPath.RegisterSceneForConversion<NCreatureVisuals>(null);
        }
    }
}
