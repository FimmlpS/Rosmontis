using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Rosmontisa.Scripts.Powers;

public class MindFieldPower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack())
        {
            return 1m;
        }
        WeakPower? weak = Owner.GetPower<WeakPower>();
        if (weak == null)
        {
            return 1m;
        }
        decimal mult = weak.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
        return mult > 0m && mult != 1m ? 1m / mult + 0.0000000000000000000000000001m : 1m;
    }

    public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || !props.IsPoweredCardOrMonsterMoveBlock())
        {
            return 1m;
        }
        FrailPower? frail = Owner.GetPower<FrailPower>();
        if (frail == null)
        {
            return 1m;
        }
        decimal mult = frail.ModifyBlockMultiplicative(target, block, props, cardSource, cardPlay);
        return mult > 0m && mult != 1m ? 1m / mult + 0.0000000000000000000000000001m : 1m;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.Decrement(this);
        }
    }
}