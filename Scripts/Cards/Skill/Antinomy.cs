using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Rosmontisa.Scripts.Order;
using Rosmontisa.Scripts.Pools;

namespace Rosmontisa.Scripts.Cards.Skill;

[Pool(typeof(RosmontisCardPool))]
public class Antinomy : AbstractRosmontisCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(CardKeyword.Ethereal)
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CardsVar(3)
    ];

    public Antinomy() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.None)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        if (PileType.Hand.GetPile(Owner).Cards.Count < 2)
        {
            return;
        }
        List<CardModel> selected = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 2),
            null,
            this)).ToList();
        if (selected.Count != 2)
        {
            return;
        }
        CardModel first = selected[0];
        CardModel second = selected[1];
        bool firstEthereal = first.GetKeywordsWithSources(KeywordSources.Local).Contains(CardKeyword.Ethereal);
        bool secondEthereal = second.GetKeywordsWithSources(KeywordSources.Local).Contains(CardKeyword.Ethereal);
        if (firstEthereal != secondEthereal)
        {
            if (firstEthereal)
            {
                CardCmd.RemoveKeyword(first, CardKeyword.Ethereal);
                CardCmd.ApplyKeyword(second, CardKeyword.Ethereal);
            }
            else
            {
                CardCmd.RemoveKeyword(second, CardKeyword.Ethereal);
                CardCmd.ApplyKeyword(first, CardKeyword.Ethereal);
            }
        }
        CardOrder.SwapPositions(first, second);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
