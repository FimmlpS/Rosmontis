using BaseLib.Hooks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Rosmontisa.Scripts.Powers;

public class TouchPower : AbstractRosmontisPower, IMaxHandSizeModifier
{
    public static readonly SpireField<PlayerCombatState, int> TotalTriggers = new(() => 0);

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    private int _usedThisTurn;

    int IMaxHandSizeModifier.ModifyMaxHandSize(Player player, int currentMaxHandSize)
    {
        return currentMaxHandSize + Math.Min(5, Amount);
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner))
        {
            _usedThisTurn = 0;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (!causedByEthereal || _usedThisTurn >= Amount)
        {
            return;
        }
        if (Owner.Player is not { } player || card.Owner != player || card.Pile?.Type != PileType.Exhaust)
        {
            return;
        }
        _usedThisTurn++;
        if (player.PlayerCombatState is { } combatState)
        {
            TotalTriggers[combatState] += 1;
        }
        Flash();
        if (Owner.GetPower<SensePower>() is { } sense)
        {
            card.EnergyCost.AddUntilPlayed(-sense.Amount);
        }
        await CardPileCmd.Add(card, PileType.Hand.GetPile(player));
        CardCmd.ApplySingleTurnRetain(card);
    }
}
