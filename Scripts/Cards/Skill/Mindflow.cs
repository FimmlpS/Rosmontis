using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Rosmontisa.Scripts.Pools;
using Rosmontisa.Scripts.Powers;

namespace Rosmontisa.Scripts.Cards.Skill;

[Pool(typeof(RosmontisCardPool))]
public class Mindflow : AbstractRosmontisCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<TouchPower>(),
        HoverTipFactory.FromKeyword(CardKeyword.Ethereal)
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CardsVar(6),
        new DynamicVar("Touch", 1)
    ];

    public Mindflow() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int drawCount = DynamicVars.Cards.IntValue;
        for (int i = 0; i < drawCount; i++)
        {
            CardModel? drawn = (await CardPileCmd.Draw(choiceContext, 1, Owner)).FirstOrDefault();
            if (drawn == null)
            {
                break;
            }
            if (drawn.Keywords.Contains(CardKeyword.Ethereal))
            {
                await PowerCmd.Apply<TemporaryTouchPower>(choiceContext, Owner.Creature, DynamicVars["Touch"].BaseValue, Owner.Creature, this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(2);
    }
}
