using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using Rosmontisa.Scripts.Helpers;

namespace Rosmontisa.Scripts.Patches;

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
internal static class CardPlayBeforeDamagePatch
{
    [HarmonyPrefix]
    private static void Prefix(CardPlay cardPlay)
    {
        CardPlayField.damageReceivedBeforePlay[cardPlay] = TotalDamageOf(cardPlay.Card);
        CardPlayField.handCount[cardPlay] = HandPlaySnapshot.HandCount[cardPlay.Card];
        CardPlayField.handIndex[cardPlay] = HandPlaySnapshot.HandIndex[cardPlay.Card];
        HandPlaySnapshot.LastPlayIndex[cardPlay.Card] = cardPlay.PlayIndex;
        HandPlaySnapshot.SeriesPlayCount[cardPlay.Card] = cardPlay.PlayCount;
    }

    private static decimal TotalDamageOf(CardModel card)
    {
        return CombatManager.Instance.History.Entries
            .OfType<DamageReceivedEntry>()
            .Where(e => e.CardSource == card)
            .Sum(e => (decimal)e.Result.TotalDamage);
    }
}
