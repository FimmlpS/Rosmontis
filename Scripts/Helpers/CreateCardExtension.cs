using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Rosmontis.Scripts.Helpers;

public static class CardPlayField
{
    public static SpireField<CardPlay, decimal> damageReceivedBeforePlay = new SpireField<CardPlay, decimal>(()=>0);
    public static SpireField<CardPlay, decimal> damageReceivedAfterPlay = new SpireField<CardPlay, decimal>(()=>0);

    public static decimal DamageDuringCardPlay(CardPlay cardPlay)
    {
        return Math.Max(0,damageReceivedAfterPlay[cardPlay] - damageReceivedBeforePlay[cardPlay]);
    }

    public static decimal DamageDealtSoFar(CardPlay cardPlay)
    {
        decimal total = CombatManager.Instance.History.Entries
            .OfType<DamageReceivedEntry>()
            .Where(e => e.CardSource == cardPlay.Card)
            .Sum(e => (decimal)e.Result.TotalDamage);
        return Math.Max(0, total - damageReceivedBeforePlay[cardPlay]);
    }
}

public static class CreateCardExtension
{
    public static async Task<IEnumerable<CardModel>> CreateInHand<T>(this CardModel card, int count, Player? creator = null, CardPilePosition position = CardPilePosition.Bottom) where T : CardModel
    {
        if (count == 0)
        {
            return Array.Empty<CardModel>();
        }

        if (CombatManager.Instance.IsOverOrEnding)
        {
            return Array.Empty<CardModel>();
        }

        Player? owner = creator ?? card.Owner;
        ICombatState? combat = card.CombatState ?? owner?.Creature.CombatState;
        if (owner == null || combat == null)
        {
            return Array.Empty<CardModel>();
        }

        List<CardModel> shivs = new List<CardModel>();
        for (int i = 0; i < count; i++)
        {
            shivs.Add(combat.CreateCard<T>(owner));
        }

        await CardPileCmd.AddGeneratedCardsToCombat(shivs, PileType.Hand, owner, position);
        return shivs;
    }

    public static async Task<IEnumerable<CardModel>> CreateInHand<T>(this RelicModel relic, int count, Player? creator = null, CardPilePosition position = CardPilePosition.Bottom) where T : CardModel
    {
        if (count == 0)
        {
            return Array.Empty<CardModel>();
        }

        if (CombatManager.Instance.IsOverOrEnding)
        {
            return Array.Empty<CardModel>();
        }

        Player? owner = creator ?? relic.Owner;
        ICombatState? combat = owner?.Creature.CombatState;
        if (owner == null || combat == null)
        {
            return Array.Empty<CardModel>();
        }

        List<CardModel> shivs = new List<CardModel>();
        for (int i = 0; i < count; i++)
        {
            shivs.Add(combat.CreateCard<T>(owner));
        }

        await CardPileCmd.AddGeneratedCardsToCombat(shivs, PileType.Hand, owner, position);
        return shivs;
    }
}