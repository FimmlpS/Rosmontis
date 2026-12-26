using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Rosmontis.Scripts.Powers;

public class InorganicPower : AbstractRosmontisVectorPower
{
    protected override int AttacksPerTrigger => 3;

    protected override async Task OnTriggered(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        await PowerCmd.Apply<InorganicMarkPower>(choiceContext, Owner, 1m, Applier ?? Owner, null);
        VectorData data = Data;
        data.Triggers++;
        if (data.Triggers >= 3)
        {
            data.Triggers = 0;
            VulnerablePower? vulnerable = await PowerCmd.Apply<VulnerablePower>(choiceContext, Owner, 1m, Applier ?? Owner, null);
            KeepUntilNextPlayerTurn(vulnerable);
        }
    }
}
