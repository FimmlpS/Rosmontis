using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Rosmontisa.Scripts.Powers;

public class MindCollapsePower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || cardSource == null || cardSource.Owner != Owner.Player)
        {
            return 1m;
        }
        if (!Owner.HasPower<VulnerablePower>() && !Owner.HasPower<WeakPower>())
        {
            return 1m;
        }
        return 1.5m;
    }

    public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || !props.IsPoweredCardOrMonsterMoveBlock() || cardSource == null || cardSource.Owner != Owner.Player)
        {
            return 1m;
        }
        if (!Owner.HasPower<VulnerablePower>() && !Owner.HasPower<WeakPower>())
        {
            return 1m;
        }
        return 1.5m;
    }
}