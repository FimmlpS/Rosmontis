using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Rosmontis.Scripts.Powers;

public class WitchcraftNightPower : AbstractRosmontisVectorPower
{
    protected override int AttacksPerTrigger => 3;

    protected override async Task OnTriggered(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        VectorData data = Data;
        data.TempStrengthLoss += 2;
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, -2m, Applier ?? Owner, null);
        data.Triggers++;
        if (data.Triggers >= 3)
        {
            data.Triggers = 0;
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, -2m, Applier ?? Owner, null);
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        VectorData data = Data;
        if (data.TempStrengthLoss > 0 && participants.Contains(Owner))
        {
            int restore = data.TempStrengthLoss;
            data.TempStrengthLoss = 0;
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, restore, Owner, null);
        }
    }
}
