using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Effects;

namespace Rosmontisa.Scripts.Powers;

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
        await GrantVector(choiceContext, Owner, Applier ?? Owner, cardSource);
    }

    public static async Task GrantVector(PlayerChoiceContext choiceContext, Creature target, Creature? applier, CardModel? cardSource, int preferredIndex = -1)
    {
        List<int> options = [0, 1, 2, 3];
        options.RemoveAll(i => HasVector(target, i));
        int pick;
        if (options.Count > 0)
        {
            if (preferredIndex >= 0 && options.Contains(preferredIndex))
            {
                pick = preferredIndex;
            }
            else
            {
                Rng? rng = (applier?.Player ?? target.Player)?.RunState.Rng.CombatCardSelection ?? target.CombatState?.RunState.Rng.CombatCardSelection;
                pick = rng != null ? options[rng.NextInt(options.Count)] : options[0];
            }
        }
        else if (preferredIndex >= 0)
        {
            pick = preferredIndex;
        }
        else
        {
            return;
        }
        Creature source = applier ?? target;
        switch (pick)
        {
            case 0:
                await PowerCmd.Apply<ThoughtTurbulencePower>(choiceContext, target, 1m, source, cardSource);
                break;
            case 1:
                await PowerCmd.Apply<InorganicPower>(choiceContext, target, 1m, source, cardSource);
                break;
            case 2:
                await PowerCmd.Apply<WitchcraftNightPower>(choiceContext, target, 1m, source, cardSource);
                break;
            default:
                await PowerCmd.Apply<MimicryPower>(choiceContext, target, 1m, source, cardSource);
                break;
        }
    }

    private static bool HasVector(Creature target, int index)
    {
        return index switch
        {
            0 => target.HasPower<ThoughtTurbulencePower>(),
            1 => target.HasPower<InorganicPower>(),
            2 => target.HasPower<WitchcraftNightPower>(),
            _ => target.HasPower<MimicryPower>(),
        };
    }
}
