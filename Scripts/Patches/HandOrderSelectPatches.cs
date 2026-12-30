using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Rosmontisa.Scripts.Order;

namespace Rosmontisa.Scripts.Patches;

/// <summary>选牌会话激活时截获 NPlayerHand.RefreshLayout，改由会话自己排布手牌与空位框。</summary>
[HarmonyPatch(typeof(NPlayerHand), "RefreshLayout")]
internal static class HandOrderRefreshLayoutPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NPlayerHand __instance)
    {
        HandOrderSelectSession? session = HandOrderSelectSession.Active;
        if (session == null || !ReferenceEquals(session.Hand, __instance))
        {
            return true;
        }
        session.ApplyLayout();
        return false;
    }
}

/// <summary>选牌会话激活时截获点击手牌：不再出牌 / 走原版选牌，而是把该牌放入下一个槽位（再次点击已选牌则取消该张）。</summary>
[HarmonyPatch(typeof(NPlayerHand), "OnHolderPressed")]
internal static class HandOrderHolderPressedPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NPlayerHand __instance, NCardHolder holder)
    {
        HandOrderSelectSession? session = HandOrderSelectSession.Active;
        if (session == null || !ReferenceEquals(session.Hand, __instance))
        {
            return true;
        }
        session.HandleCardClicked(holder);
        return false;
    }
}
