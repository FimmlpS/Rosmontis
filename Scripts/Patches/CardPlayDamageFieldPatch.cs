using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using Rosmontis.Scripts.Helpers;

namespace Rosmontis.Scripts.Patches;

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
internal static class CardPlayBeforeDamagePatch
{
    [HarmonyPrefix]
    private static void Prefix(CardPlay cardPlay)
    {
        CardPlayField.damageReceivedBeforePlay[cardPlay] = TotalDamageOf(cardPlay.Card);
    }

    private static decimal TotalDamageOf(CardModel card)
    {
        return CombatManager.Instance.History.Entries
            .OfType<DamageReceivedEntry>()
            .Where(e => e.CardSource == card)
            .Sum(e => (decimal)e.Result.TotalDamage);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardPlayed))]
internal static class CardPlayAfterDamagePatch
{
    [HarmonyPrefix]
    private static void Prefix(CardPlay cardPlay)
    {
        CardPlayField.damageReceivedAfterPlay[cardPlay] = TotalDamageOf(cardPlay.Card);
    }

    private static decimal TotalDamageOf(CardModel card)
    {
        return CombatManager.Instance.History.Entries
            .OfType<DamageReceivedEntry>()
            .Where(e => e.CardSource == card)
            .Sum(e => (decimal)e.Result.TotalDamage);
    }
}
