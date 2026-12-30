using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Rosmontisa.Scripts.Cards.Attack;
using Rosmontisa.Scripts.Pools;
using Rosmontisa.Scripts.Powers;

namespace Rosmontisa.Scripts.Cards.Skill;

[Pool(typeof(RosmontisCardPool))]
public class Criticality : AbstractRosmontisCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<Aftershock>(),
        HoverTipFactory.FromPower<VigorPower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<VigorPower>("VigorPower", 3),
        new DynamicVar("Aftershock", 2)
    ];

    public Criticality() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue, Owner.Creature, this);
        await PowerCmd.Apply<CriticalityPower>(choiceContext, Owner.Creature, DynamicVars["Aftershock"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["VigorPower"].UpgradeValueBy(3);
    }
}
