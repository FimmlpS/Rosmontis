using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Rosmontisa.Scripts.Powers;

public class InclusionExclusionPower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || !props.IsPoweredAttack() || dealer == null || dealer == Owner || !dealer.IsEnemy)
        {
            return 1m;
        }
        DiscretePower? discrete = dealer.GetPower<DiscretePower>();
        if (discrete == null || discrete.Amount <= 0)
        {
            return 1m;
        }
        return Math.Max(0m, 1m - 0.01m * discrete.Amount);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Enemy && Owner.IsAlive)
        {
            await PowerCmd.Decrement(this);
        }
    }
}
