using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using Rosmontisa.Scripts.Skins;

namespace Rosmontisa.Scripts.Patches;

/// <summary>角色选择界面建好后挂上皮肤选择器（选择器自己按「当前角色是不是迷迭香」决定显不显示与何时构建预览）。</summary>
[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen._Ready))]
internal static class RosmontisSkinSelectorPatch
{
    [HarmonyPostfix]
    private static void Postfix(NCharacterSelectScreen __instance)
    {
        try
        {
            RosmontisSkinSelector.Attach(__instance);
        }
        catch (Exception e)
        {
            GD.PushWarning($"[RosmontisSkin] 挂载皮肤选择器失败：{e.Message}");
        }
    }
}
