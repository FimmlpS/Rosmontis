using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace Rosmontisa.Scripts.Powers;

public class HypersensePower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
    {
        if (card.Owner != Owner.Player)
        {
            return false;
        }
        if (card.Type != CardType.Status && card.Type != CardType.Curse && !card.Pool.IsColorless)
        {
            return false;
        }
        return keywords.Add(CardKeyword.Ethereal);
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (Owner.Player is { } player)
        {
            foreach (CardModel card in (player.PlayerCombatState?.AllCards ?? Array.Empty<CardModel>()).ToList())
            {
                NCard.FindOnTable(card)?.UpdateVisuals(card.Pile?.Type ?? PileType.None, CardPreviewMode.Normal);
            }
        }
        return Task.CompletedTask;
    }
}