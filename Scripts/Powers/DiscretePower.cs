using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontis.Scripts.Effects;

namespace Rosmontis.Scripts.Powers;

public class DiscretePower : AbstractRosmontisPower
{
    private class Data
    {
        public bool VectorGranted;
    }

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override object InitInternalData() => new Data();

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || !props.IsPoweredAttack())
        {
            return 1m;
        }
        return 1m + 0.01m * Amount;
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (!ReferenceEquals(power, this) || amount <= 0)
        {
            return;
        }
        DiscreteVfxDriver.Ensure(Owner);
        Data data = GetInternalData<Data>();
        if (data.VectorGranted)
        {
            return;
        }
        data.VectorGranted = true;
        Rng? rng = (Applier?.Player ?? Owner.Player)?.RunState.Rng.CombatCardSelection ?? Owner.CombatState?.RunState.Rng.CombatCardSelection;
        if (rng == null)
        {
            return;
        }
        List<int> options = [0, 1, 2, 3];
        options.RemoveAll(i => HasVector(i));
        int pick = options.Count > 0 ? options[rng.NextInt(options.Count)] : rng.NextInt(4);
        Creature source = Applier ?? Owner;
        switch (pick)
        {
            case 0:
                await PowerCmd.Apply<ThoughtTurbulencePower>(choiceContext, Owner, 1m, source, cardSource);
                break;
            case 1:
                await PowerCmd.Apply<InorganicPower>(choiceContext, Owner, 1m, source, cardSource);
                break;
            case 2:
                await PowerCmd.Apply<WitchcraftNightPower>(choiceContext, Owner, 1m, source, cardSource);
                break;
            default:
                await PowerCmd.Apply<MimicryPower>(choiceContext, Owner, 1m, source, cardSource);
                break;
        }
    }

    private bool HasVector(int index)
    {
        return index switch
        {
            0 => Owner.HasPower<ThoughtTurbulencePower>(),
            1 => Owner.HasPower<InorganicPower>(),
            2 => Owner.HasPower<WitchcraftNightPower>(),
            _ => Owner.HasPower<MimicryPower>(),
        };
    }
}
