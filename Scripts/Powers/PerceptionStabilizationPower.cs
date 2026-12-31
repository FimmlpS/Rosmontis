using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using Rosmontisa.Scripts.Effects;
using Rosmontisa.Scripts.Modifiers;

namespace Rosmontisa.Scripts.Powers;

public class PerceptionStabilizationPower : AbstractRosmontisPower
{
    private bool _endingTurn;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (ReferenceEquals(power, this) && !_endingTurn)
        {
            SyncDesignations();
        }
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
        {
            return Task.CompletedTask;
        }
        ClearAllDesignations();
        FillDesignations();
        return Task.CompletedTask;
    }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (card.Owner != Owner.Player)
        {
            return Task.CompletedTask;
        }
        bool wasInHand = oldPileType == PileType.Hand;
        bool isInHand = card.Pile?.Type == PileType.Hand;
        if (wasInHand && !isInHand)
        {
            PerceptionStabilizationHoloFrame.Detach(card);
            if (_endingTurn && card.GetModifier<PerceptionStabilizationModifier>() is { IsReplaying: true })
            {
                return Task.CompletedTask;
            }
            ClearCard(card);
            if (!_endingTurn && Owner.Player?.PlayerCombatState?.Phase != PlayerTurnPhase.End)
            {
                FillDesignations();
            }
        }
        else if (!wasInHand && isInHand && !_endingTurn && Owner.Player?.PlayerCombatState?.Phase != PlayerTurnPhase.End)
        {
            FillDesignations();
        }
        return Task.CompletedTask;
    }

    public override async Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || player.PlayerCombatState is not { } state)
        {
            return;
        }
        List<CardModel> designated = state.Hand.Cards
            .Where(c => c.GetModifier<PerceptionStabilizationModifier>() != null)
            .ToList();
        if (designated.Count == 0)
        {
            return;
        }
        _endingTurn = true;
        try
        {
            foreach (CardModel card in designated)
            {
                PerceptionStabilizationModifier? modifier = card.GetModifier<PerceptionStabilizationModifier>();
                if (modifier == null || card.Pile?.Type != PileType.Hand)
                {
                    ClearCard(card);
                    continue;
                }
                PerceptionStabilizationHoloFrame.Detach(card);
                modifier.BeginReplay();
                try
                {
                    await CardCmd.AutoPlay(choiceContext, card, null);
                }
                finally
                {
                    modifier.EndReplay();
                    ClearCard(card);
                }
            }
        }
        finally
        {
            _endingTurn = false;
            ClearAllDesignations();
        }
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.Player?.PlayerCombatState is not { } state)
        {
            return Task.CompletedTask;
        }
        foreach (CardModel card in state.AllCards.ToList())
        {
            ClearCard(card);
        }
        return Task.CompletedTask;
    }

    private void SyncDesignations()
    {
        if (Owner.Player is not { } player || player.PlayerCombatState is not { } state)
        {
            return;
        }
        if (Amount <= 0)
        {
            ClearAllDesignations();
            return;
        }
        foreach (CardModel card in state.AllCards.ToList())
        {
            if (card.Pile?.Type != PileType.Hand)
            {
                ClearCard(card);
            }
        }
        List<CardModel> designated = state.Hand.Cards
            .Where(c => c.GetModifier<PerceptionStabilizationModifier>() != null)
            .ToList();
        for (int i = Amount; i < designated.Count; i++)
        {
            ClearCard(designated[i]);
        }
        FillDesignations();
    }

    private void FillDesignations()
    {
        if (_endingTurn || Amount <= 0)
        {
            return;
        }
        if (Owner.Player is not { } player || player.PlayerCombatState is not { } state)
        {
            return;
        }
        if (state.Phase == PlayerTurnPhase.End)
        {
            return;
        }
        int designatedCount = 0;
        List<CardModel> preferred = [];
        List<CardModel> fallback = [];
        foreach (CardModel card in state.Hand.Cards)
        {
            if (card.Owner != player)
            {
                continue;
            }
            if (card.GetModifier<PerceptionStabilizationModifier>() != null)
            {
                designatedCount++;
                continue;
            }
            if (card.Keywords.Contains(CardKeyword.Unplayable))
            {
                continue;
            }
            if (HasNormalEnergyCost(card))
            {
                preferred.Add(card);
            }
            else
            {
                fallback.Add(card);
            }
        }
        int missing = Amount - designatedCount;
        while (missing > 0 && (preferred.Count > 0 || fallback.Count > 0))
        {
            List<CardModel> pool = preferred.Count > 0 ? preferred : fallback;
            CardModel? pick = player.RunState.Rng.CombatCardSelection.NextItem(pool);
            if (pick == null)
            {
                break;
            }
            pool.Remove(pick);
            ApplyDesignation(pick);
            missing--;
        }
    }

    private static bool HasNormalEnergyCost(CardModel card)
    {
        return card.EnergyCost.CostsX || card.EnergyCost.Canonical >= 0;
    }

    private static void ApplyDesignation(CardModel card)
    {
        if (card.GetModifier<PerceptionStabilizationModifier>() != null)
        {
            return;
        }
        CardModifier.AddModifier<PerceptionStabilizationModifier>(card);
        RefreshVisual(card);
        PerceptionStabilizationHoloFrame.Attach(card);
    }

    private static void ClearCard(CardModel card)
    {
        if (card.GetModifier<PerceptionStabilizationModifier>() is { } modifier)
        {
            modifier.EndReplay();
            CardModifier.RemoveModifier(card, modifier);
            RefreshVisual(card);
        }
        PerceptionStabilizationHoloFrame.Detach(card);
    }

    private void ClearAllDesignations()
    {
        if (Owner.Player?.PlayerCombatState is not { } state)
        {
            return;
        }
        foreach (CardModel card in state.AllCards.ToList())
        {
            ClearCard(card);
        }
    }

    private static void RefreshVisual(CardModel card)
    {
        if (card.Pile?.Type == PileType.Hand)
        {
            NCard.FindOnTable(card)?.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
        }
    }
}
