using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Characters;

namespace Rosmontisa.Scripts.Powers;

public class TacticalGearPower : AbstractRosmontisPower
{
    private bool _retreated;
    private bool _interactable = true;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool OwnerIsSecondaryEnemy => true;

    public override bool ShouldPlayVfx => false;

    public override bool ShouldOwnerDeathTriggerFatal() => false;

    public Creature? LockedTarget { get; private set; }

    public Player? Summoner { get; private set; }

    public bool IsRetreated => _retreated;

    public void Initialize(Player summoner, Creature target)
    {
        Summoner = summoner;
        LockedTarget = target;
        RefreshTargetableState(force: true);
    }

    public override bool ShouldAllowHitting(Creature creature)
    {
        if (!ReferenceEquals(creature, Owner))
        {
            return true;
        }
        return !_retreated && Owner is { IsAlive: true } && IsLockedTargetHittable();
    }

    public override bool ShouldAllowTargeting(Creature target)
    {
        if (!ReferenceEquals(target, Owner))
        {
            return true;
        }
        return !_retreated && Owner is { IsAlive: true } && IsLockedTargetHittable();
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (!ReferenceEquals(creature, LockedTarget))
        {
            return;
        }
        if (!wasRemovalPrevented && Owner is { IsAlive: true } gear && gear.CombatState is { } combat && Hook.ShouldCreatureBeRemovedFromCombatAfterDeath(combat, creature))
        {
            await RetreatAsync();
            return;
        }
        RefreshTargetableState();
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (ReferenceEquals(creature, LockedTarget))
        {
            RefreshTargetableState();
            return;
        }
        if (!ReferenceEquals(creature, Owner) || delta >= 0 || _retreated)
        {
            return;
        }
        if (LockedTarget is not { } target || !target.IsHittable)
        {
            return;
        }
        decimal amount = -delta;
        if (amount <= 0)
        {
            return;
        }
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), target, amount, ValueProp.Unblockable | ValueProp.Unpowered, null, null, null);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await SyncFromDeterministicPointAsync();
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        await SyncFromDeterministicPointAsync();
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await SyncFromDeterministicPointAsync();
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        RosmontisAnimationMode.RefreshForPlayer(Summoner);
        return Task.CompletedTask;
    }

    private async Task SyncFromDeterministicPointAsync()
    {
        if (_retreated || Owner is not { IsAlive: true } gear || gear.CombatState == null || LockedTarget == null)
        {
            return;
        }
        if (IsTargetGone(LockedTarget))
        {
            await RetreatAsync();
            return;
        }
        RefreshTargetableState();
    }

    private async Task RetreatAsync()
    {
        if (_retreated)
        {
            return;
        }
        _retreated = true;
        _interactable = false;
        if (!TestMode.IsOn && Owner is { IsAlive: true } gear && gear.CombatState != null)
        {
            NCombatRoom.Instance?.GetCreatureNode(gear)?.SetIsInteractable(false, changeVisibilityImmediately: true);
        }
        RosmontisAnimationMode.RefreshForPlayer(Summoner);
        if (Owner is { IsAlive: true } dyingGear && dyingGear.CombatState != null)
        {
            await CreatureCmd.Kill(dyingGear);
        }
        RosmontisAnimationMode.RefreshForPlayer(Summoner);
    }

    private bool IsLockedTargetHittable()
    {
        if (LockedTarget is not { } target)
        {
            return false;
        }
        if (target.CombatState is not { } combat || !combat.Enemies.Contains(target))
        {
            return false;
        }
        return target.IsHittable;
    }

    private static bool IsTargetGone(Creature target)
    {
        if (target.CombatState is not { } combat || !combat.Enemies.Contains(target))
        {
            return true;
        }
        return false;
    }

    private void RefreshTargetableState(bool force = false)
    {
        if (Owner is not { IsAlive: true } gear || gear.CombatState == null)
        {
            return;
        }
        bool targetable = IsLockedTargetHittable();
        if (!force && targetable == _interactable)
        {
            return;
        }
        _interactable = targetable;
        if (!TestMode.IsOn)
        {
            NCombatRoom.Instance?.GetCreatureNode(gear)?.SetIsInteractable(targetable, changeVisibilityImmediately: true);
        }
    }
}
