using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Cards.Status;
using Rosmontisa.Scripts.Pools;

namespace Rosmontisa.Scripts.Cards.Skill;

[Pool(typeof(RosmontisCardPool))]
public class ScreenOut : AbstractRosmontisCard
{
    protected override HashSet<CardTag> CanonicalTags => [
        CardTag.Defend
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(CardKeyword.Exhaust)
    ];


    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new BlockVar(8, ValueProp.Move)
    ];

    public ScreenOut() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        CardModel? left = PileType.Hand.GetPile(Owner).Cards.FirstOrDefault();
        if(left != null)
        {
            await CardCmd.Exhaust(choiceContext, left);
            if(left is Convention)
            {
                await CardPileCmd.Add(left, PileType.Hand.GetPile(Owner), CardPilePosition.Top);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
    }
}
