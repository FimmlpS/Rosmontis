using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using Rosmontisa.Scripts.Cards.Status;

namespace Rosmontisa.Scripts.Powers;

public class ForgetMeNotPower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (Owner.Player is { } player)
        {
            foreach (Convention convention in (player.PlayerCombatState?.AllCards ?? Array.Empty<CardModel>()).OfType<Convention>().ToList())
            {
                Upgrade(convention);
            }
        }
        return Task.CompletedTask;
    }

    public override Task AfterCardEnteredCombat(CardModel card)
    {
        UpgradeIfConvention(card);
        return Task.CompletedTask;
    }

    public override Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
    {
        UpgradeIfConvention(card);
        return Task.CompletedTask;
    }

    private void UpgradeIfConvention(CardModel card)
    {
        if (card is Convention convention && convention.Owner == Owner.Player)
        {
            Upgrade(convention);
        }
    }

    private static void Upgrade(Convention convention)
    {
        if (convention.IsUpgraded || !convention.IsUpgradable)
        {
            return;
        }
        CardCmd.Upgrade(convention, CardPreviewStyle.None);
        NCard.FindOnTable(convention)?.UpdateVisuals(convention.Pile?.Type ?? PileType.None, CardPreviewMode.Normal);
    }
}