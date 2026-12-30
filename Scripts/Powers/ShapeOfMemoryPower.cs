using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using Rosmontisa.Scripts.Enums;

namespace Rosmontisa.Scripts.Powers;

public class ShapeOfMemoryPower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(RosmontisKeywords.Front)
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
        {
            return;
        }
        CardPile draw = PileType.Draw.GetPile(player);
        int start = Math.Max(0, draw.Cards.Count - Amount);
        List<CardModel> bottom = draw.Cards.Skip(start).ToList();
        if (bottom.Count == 0)
        {
            return;
        }
        Flash();
        CardModel? pick = (await CardSelectCmd.FromCombatPile(choiceContext, draw, player, new CardSelectorPrefs(SelectionScreenPrompt, 1), bottom.Contains)).FirstOrDefault();
        if (pick != null)
        {
            await CardPileCmd.Add(pick, PileType.Hand, CardPilePosition.Top);
        }
    }
}