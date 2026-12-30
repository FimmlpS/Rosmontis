using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Rosmontisa.Scripts.Pools;
using Rosmontisa.Scripts.Powers;

namespace Rosmontisa.Scripts.Cards.Power;

[Pool(typeof(RosmontisCardPool))]
public class SequenceGap : AbstractRosmontisCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("ExtraDamage", 1)
    ];

    public SequenceGap() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<SequenceGapPower>(choiceContext, Owner.Creature, DynamicVars["ExtraDamage"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
