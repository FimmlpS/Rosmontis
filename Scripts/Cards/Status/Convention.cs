using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace Rosmontisa.Scripts.Cards.Status;

[Pool(typeof(StatusCardPool))]
public class Convention : AbstractRosmontisCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CardsVar(1)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [
        CardKeyword.Ethereal,
        CardKeyword.Unplayable
    ];

    public Convention() : base(-1, CardType.Status, CardRarity.Status, TargetType.None){}

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
    }

    public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (card == this)
        {
            if(card.Pile?.Type == PileType.Hand && oldPileType != PileType.Hand)
            {
                HookPlayerChoiceContext choiceContext = new(this, LocalContext.NetId!.Value, CombatState, GameActionType.Combat);
                bool endingTurn = Owner.PlayerCombatState?.Phase == PlayerTurnPhase.End;
                Task<IEnumerable<CardModel>> drawTask = CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
                await choiceContext.AssignTaskAndWaitForPauseOrCompletion(drawTask);
                if (endingTurn)
                {
                    foreach (CardModel drawn in await drawTask)
                    {
                        CardCmd.ApplySingleTurnRetain(drawn);
                    }
                }
            }
        }
    }
}
