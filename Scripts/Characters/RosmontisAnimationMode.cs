using System.Runtime.CompilerServices;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using Rosmontisa.Scripts.Effects;
using Rosmontisa.Scripts.Monsters;
using Rosmontisa.Scripts.Powers;

namespace Rosmontisa.Scripts.Characters;

internal static class RosmontisAnimationMode
{
    internal const string EnterTrigger = "RosmontisSkill3Enter";
    internal const string ExitTrigger = "Skill_3_End";

    private static readonly ConditionalWeakTable<Creature, RosmontisAnimMode> Modes = new();
    private static readonly SpireField<Creature, bool> PendingSpecial = new(() => false);

    public static void RefreshForPlayer(Player? player)
    {
        if (player is null || player.Character is not Rosmontis || player.Creature is not { } creature)
        {
            return;
        }
        bool hasGear = HasActiveGear(player);
        if (Modes.TryGetValue(creature, out RosmontisAnimMode? mode))
        {
            mode.SetSpecial(hasGear);
        }
        else
        {
            PendingSpecial[creature] = hasGear;
        }
    }

    public static void RefreshFromCombat(ICombatState? combat)
    {
        if (combat is null)
        {
            return;
        }
        foreach (Player player in combat.Players)
        {
            if (player.Character is Rosmontis)
            {
                RefreshForPlayer(player);
            }
        }
    }

    internal static bool IsSpecial(Creature? creature)
    {
        if (creature == null)
        {
            return false;
        }
        return Modes.TryGetValue(creature, out RosmontisAnimMode? mode) && mode.Special;
    }

    private static bool HasActiveGear(Player player)
    {
        if (player.Creature.CombatState is not { } combat)
        {
            return false;
        }
        foreach (Creature creature in combat.Enemies)
        {
            if (!creature.IsAlive || creature.Monster is not RosmontisTacticalGear)
            {
                continue;
            }
            if (creature.GetPower<TacticalGearPower>() is { IsRetreated: false } power && ReferenceEquals(power.Summoner, player))
            {
                return true;
            }
        }
        return false;
    }

    public static CreatureAnimator Build(MegaSprite controller, Creature creature)
    {
        AnimState idle = new("Idle", isLooping: true);
        AnimState die = new("Die");
        AnimState cast = new("Skill_2") { NextState = idle };
        AnimState attackA = new("Attack_A") { NextState = idle };
        AnimState attackB = new("Attack_B") { NextState = idle };
        AnimState specialLoop = new("Skill_3_Loop", isLooping: true);
        AnimState specialBegin = new("Skill_3_Begin") { NextState = specialLoop };
        AnimState specialEnd = new("Skill_3_End") { NextState = idle };

        bool nextAttackA = true;
        bool TakeAttackA()
        {
            if (!nextAttackA)
            {
                return false;
            }
            nextAttackA = false;
            return true;
        }
        bool TakeAttackB()
        {
            if (nextAttackA)
            {
                return false;
            }
            nextAttackA = true;
            return true;
        }

        RosmontisAnimMode mode = new(creature);
        CreatureAnimator animator = new(idle, controller);
        mode.Animator = animator;

        Func<bool> normal = () => !mode.Special;
        animator.AddAnyState("Idle", idle, normal);
        animator.AddAnyState("Relaxed", idle, normal);
        animator.AddAnyState("Dead", die);
        animator.AddAnyState("Die", die);
        animator.AddAnyState("Cast", cast, normal);
        animator.AddAnyState("PowerUp", cast, normal);
        animator.AddAnyState("Attack", attackA, () => normal() && TakeAttackA());
        animator.AddAnyState("Attack", attackB, () => normal() && TakeAttackB());
        animator.AddAnyState(EnterTrigger, specialBegin, () => mode.Special);
        animator.AddAnyState(ExitTrigger, specialEnd);

        Modes.Remove(creature);
        Modes.Add(creature, mode);

        bool hasGear = PendingSpecial[creature] || (creature.Player is not null && HasActiveGear(creature.Player));
        PendingSpecial[creature] = false;
        if (hasGear)
        {
            mode.SetSpecial(true);
        }
        return animator;
    }
}

internal sealed class RosmontisAnimMode
{
    public RosmontisAnimMode(Creature owner)
    {
        Owner = owner;
    }

    public Creature Owner { get; }

    public CreatureAnimator Animator = null!;

    public bool Special { get; private set; }

    public void SetSpecial(bool active)
    {
        if (Special == active)
        {
            return;
        }
        Special = active;
        if (active)
        {
            Animator.SetTrigger(RosmontisAnimationMode.EnterTrigger);
            RosmontisS3Vfx.OnRosmontisSpecial(Owner, true);
        }
        else
        {
            Animator.SetTrigger(RosmontisAnimationMode.ExitTrigger);
            RosmontisS3Vfx.OnRosmontisSpecial(Owner, false);
        }
    }
}
