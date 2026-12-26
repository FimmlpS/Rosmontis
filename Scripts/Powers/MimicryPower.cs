using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Rosmontis.Scripts.Powers;

public class MimicryPower : AbstractRosmontisVectorPower
{
    protected override int AttacksPerTrigger => 9;

    protected override async Task OnTriggered(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        WeakPower? weak = await PowerCmd.Apply<WeakPower>(choiceContext, Owner, 2m, Applier ?? Owner, null);
        KeepUntilNextPlayerTurn(weak);
        await PowerCmd.Apply<WeakResonancePower>(choiceContext, Owner, 1m, Applier ?? Owner, null);
    }
}
