using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Rosmontis.Scripts.Cards.Attack;

namespace Rosmontis.Scripts.Powers;

public class ThoughtTurbulencePower : AbstractRosmontisVectorPower
{
    protected override int AttacksPerTrigger => 9;

    protected override async Task OnAttackCounted(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        await PowerCmd.Apply<DiscretePower>(choiceContext, Owner, 1m, Applier ?? Owner, null);
    }

    protected override async Task OnTriggered(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        Player? player = Applier?.Player ?? Owner.Player;
        if (player?.Creature?.CombatState is not { } combat)
        {
            return;
        }
        CardModel card = combat.CreateCard<Aftershock>(player);
        CardCmd.Upgrade(card);
        await CardPileCmd.AddGeneratedCardsToCombat([card], PileType.Hand, player);
    }
}
