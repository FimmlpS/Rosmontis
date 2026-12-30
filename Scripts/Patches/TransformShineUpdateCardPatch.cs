using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;
using Rosmontisa.Scripts.Hand;

namespace Rosmontisa.Scripts.Patches;

/// <summary>卡牌变形（TransformShine）会原地替换模型，手牌顺序可能变化，补一次视觉同步。</summary>
[HarmonyPatch(typeof(NCardTransformShineVfx), "UpdateCard")]
internal static class TransformShineUpdateCardPatch
{
    [HarmonyPostfix]
    private static void Postfix(CardModel endCard)
    {
        if (endCard.Pile?.Type == PileType.Hand)
        {
            HandVisualSync.Queue();
        }
    }
}
