using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Rosmontisa.Scripts.Cards.Status;

namespace Rosmontisa.Scripts.Powers;

public class ConventionWeightPower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (card is not Convention || Owner.Player is not { } player || card.Owner != player)
        {
            return;
        }
        if (oldPileType == PileType.Hand || card.Pile?.Type != PileType.Hand)
        {
            return;
        }
        if (Owner.CombatState?.CurrentSide == CombatSide.Player && player.PlayerCombatState?.Phase != PlayerTurnPhase.End)
        {
            Flash();
            await PlayerCmd.GainEnergy(Amount, player);
        }
        else
        {
            Flash();
            await PowerCmd.Apply<EnergyNextTurnPower>(new BlockingPlayerChoiceContext(), Owner, Amount, Owner, null);
        }
    }
}