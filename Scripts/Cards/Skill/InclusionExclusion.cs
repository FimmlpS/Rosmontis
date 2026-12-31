using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Rosmontisa.Scripts.Pools;
using Rosmontisa.Scripts.Powers;

namespace Rosmontisa.Scripts.Cards.Skill;

[Pool(typeof(RosmontisCardPool))]
public class InclusionExclusion : AbstractRosmontisCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<DiscretePower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<DiscretePower>("DiscretePower", 5),
        new DynamicVar("InclusionExclusionPower", 1)
    ];

    public InclusionExclusion() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await PowerCmd.Apply<DiscretePower>(choiceContext, cardPlay.Target, DynamicVars["DiscretePower"].BaseValue, Owner.Creature, this);
        await PowerCmd.Apply<InclusionExclusionPower>(choiceContext, Owner.Creature, DynamicVars["InclusionExclusionPower"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["DiscretePower"].UpgradeValueBy(3);
        DynamicVars["InclusionExclusionPower"].UpgradeValueBy(1);
    }
}
