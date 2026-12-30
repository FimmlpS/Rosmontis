using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using Rosmontisa.Scripts.Hand;

namespace Rosmontisa.Scripts.Patches;

/// <summary>手牌堆增删/内容变化后请求一次视觉顺序同步。</summary>
[HarmonyPatch]
internal static class HandChangedPatches
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(CardPile), "InvokeCardAddFinished")!;
        yield return AccessTools.Method(typeof(CardPile), "InvokeCardRemoveFinished")!;
        yield return AccessTools.Method(typeof(CardPile), "InvokeContentsChanged")!;
    }

    [HarmonyPostfix]
    private static void Postfix(CardPile __instance)
    {
        if (__instance.Type == PileType.Hand)
        {
            HandVisualSync.Queue();
        }
    }
}
