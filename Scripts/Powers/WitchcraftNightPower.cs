using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Rosmontisa.Scripts.Powers;

public class WitchcraftNightPower : AbstractRosmontisVectorPower
{
    protected override int AttacksPerTrigger => 3;

    protected override bool CountHitsImmediately => true;

    protected override async Task OnTriggered(PlayerChoiceContext choiceContext)
    {
        await PowerCmd.Apply<WitchcraftNightStrengthPower>(choiceContext, Owner, 2m, Applier ?? Owner, null);
        VectorData data = Data;
        data.Triggers++;
        if (data.Triggers >= 3)
        {
            data.Triggers = 0;
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, -2m, Applier ?? Owner, null);
        }
    }
}
