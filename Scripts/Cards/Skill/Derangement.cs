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
public class Derangement : AbstractRosmontisCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [
        CardKeyword.Exhaust
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<DiscretePower>(),
        HoverTipFactory.FromPower<ThoughtTurbulencePower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<DiscretePower>("DiscretePower", 5)
    ];

    public Derangement() : base(1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await PowerCmd.Apply<DiscretePower>(choiceContext, cardPlay.Target, DynamicVars["DiscretePower"].BaseValue, Owner.Creature, this);
        await DiscretePower.GrantVector(choiceContext, cardPlay.Target, Owner.Creature, this, preferredIndex: 0);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["DiscretePower"].UpgradeValueBy(10);
    }
}
