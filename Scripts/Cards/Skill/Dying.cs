using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Enums;
using Rosmontisa.Scripts.Order;
using Rosmontisa.Scripts.Pools;

namespace Rosmontisa.Scripts.Cards.Skill;

[Pool(typeof(RosmontisCardPool))]
public class Dying : AbstractRosmontisCard
{

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("Select", 1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(RosmontisKeywords.Front),
        HoverTipFactory.FromKeyword(CardKeyword.Ethereal)
    ];

    public Dying() : base(0, CardType.Skill, CardRarity.Basic, TargetType.None)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        foreach(CardModel card in await CardOrderCmd.FrontFromHand(choiceContext, Owner, DynamicVars["Select"].IntValue, null, this))
        {
            CardCmd.ApplyKeyword(card, CardKeyword.Ethereal);
        }
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
    }
}
