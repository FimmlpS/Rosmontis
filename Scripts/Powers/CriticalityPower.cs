using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Rosmontisa.Scripts.Cards.Attack;

namespace Rosmontisa.Scripts.Powers;

public class CriticalityPower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player)
        {
            return;
        }
        int count = Amount;
        Flash();
        List<CardModel> cards = [];
        for (int i = 0; i < count; i++)
        {
            cards.Add(combatState.CreateCard<Aftershock>(player));
        }
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, player);
        await PowerCmd.Remove(this);
    }
}
