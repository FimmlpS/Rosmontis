using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using Rosmontisa.Scripts.Modifiers;

namespace Rosmontisa.Scripts.Powers;

public class LostMarkPower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (ReferenceEquals(power, this))
        {
            SyncModifiers();
        }
        return Task.CompletedTask;
    }

    public override Task AfterCardEnteredCombat(CardModel card)
    {
        if (TryAttach(card))
        {
            RefreshVisual(card);
        }
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.Player?.PlayerCombatState is not { } state)
        {
            return Task.CompletedTask;
        }
        foreach (CardModel card in state.AllCards.ToList())
        {
            RemoveFrom(card);
        }
        return Task.CompletedTask;
    }

    private void SyncModifiers()
    {
        if (Owner.Player?.PlayerCombatState is not { } state)
        {
            return;
        }
        foreach (CardModel card in state.AllCards.ToList())
        {
            TryAttach(card);
            if (card.Type == CardType.Attack)
            {
                RefreshVisual(card);
            }
        }
    }

    private bool TryAttach(CardModel card)
    {
        if (card.Type != CardType.Attack || card.Owner != Owner.Player)
        {
            return false;
        }
        if (card.GetModifier<LostMarkModifier>() != null)
        {
            return false;
        }
        CardModifier.AddModifier<LostMarkModifier>(card);
        return true;
    }

    private void RemoveFrom(CardModel card)
    {
        if (card.GetModifier<LostMarkModifier>() is { } modifier)
        {
            CardModifier.RemoveModifier(card, modifier);
            RefreshVisual(card);
        }
    }

    private static void RefreshVisual(CardModel card)
    {
        NCard.FindOnTable(card)?.UpdateVisuals(card.Pile?.Type ?? PileType.None, CardPreviewMode.Normal);
    }
}
