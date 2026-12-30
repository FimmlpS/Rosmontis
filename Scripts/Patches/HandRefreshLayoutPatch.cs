using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Rosmontisa.Scripts.Hand;

namespace Rosmontisa.Scripts.Patches;

/// <summary>
/// NPlayerHand.RefreshLayout 之后若不在同步流程中，就再排一次同步：
/// 防止其他路径（选中/取消、取消打出放回手牌、变形等）移动 holder 后顺序与手牌堆不一致。
/// </summary>
[HarmonyPatch(typeof(NPlayerHand), "RefreshLayout")]
internal static class HandRefreshLayoutPatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        if (!HandVisualSync.IsSyncing)
        {
            HandVisualSync.Queue();
        }
    }
}
