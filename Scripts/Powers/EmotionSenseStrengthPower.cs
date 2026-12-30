using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Rosmontisa.Scripts.Powers;

/// <summary>
/// 情绪感知的临时力量：立即获得 +Amount 力量，己方回合结束时返还。
/// </summary>
public class EmotionSenseStrengthPower : AbstractRosmontisTemporaryPower
{
    public override AbstractModel OriginModel => ModelDb.Power<EmotionSensePower>();

    public override PowerModel InternallyAppliedPower => ModelDb.Power<StrengthPower>();

    protected override Func<PlayerChoiceContext, Creature, decimal, Creature?, CardModel?, bool, Task> ApplyPowerFunc => PowerCmd.Apply<StrengthPower>;
}
