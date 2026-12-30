using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Rosmontisa.Scripts.Powers;

/// <summary>
/// 巫术之夜的临时力量流失：立即施加 -Amount 力量，己方回合结束时返还。
/// </summary>
public class WitchcraftNightStrengthPower : AbstractRosmontisTemporaryPower
{
    public override AbstractModel OriginModel => ModelDb.Power<WitchcraftNightPower>();

    public override PowerModel InternallyAppliedPower => ModelDb.Power<StrengthPower>();

    protected override bool InvertInternalPowerAmount => true;

    protected override Func<PlayerChoiceContext, Creature, decimal, Creature?, CardModel?, bool, Task> ApplyPowerFunc => PowerCmd.Apply<StrengthPower>;
}
