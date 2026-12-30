using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Rosmontisa.Scripts.Cards.Status;
using Rosmontisa.Scripts.Enums;
using Rosmontisa.Scripts.Order;
using Rosmontisa.Scripts.Pools;

namespace Rosmontisa.Scripts.Cards.Skill;

[Pool(typeof(RosmontisCardPool))]
public class Reclaim : AbstractRosmontisCard
{
    protected override HashSet<CardTag> CanonicalTags => [
        CardTag.Defend
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(RosmontisKeywords.Front)
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DynamicVar("Select", 1)
    ];

    public Reclaim() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.None)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        IEnumerable<Convention> cards = Owner.PlayerCombatState.AllCards.OfType<Convention>().Where((Convention c) =>
        {
            CardPile? pile = c.Pile;
            return pile == null || pile.Type != PileType.Hand;
        });
        await CardPileCmd.Add(cards, PileType.Hand);
        if (IsUpgraded)
        {
            await CardOrderCmd.FrontFromHand(choiceContext, Owner, DynamicVars["Select"].IntValue, null, this);
        }
    }

    protected override void OnUpgrade()
    {
        
    }
}
