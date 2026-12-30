using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace Rosmontisa.Scripts.Characters;

internal static class RosmontisAnimationMode
{
    public static CreatureAnimator Build(MegaSprite controller, Creature creature)
    {
        AnimState idle = new("Idle", isLooping: true);
        AnimState die = new("Die");
        AnimState cast = new("Skill_2") { NextState = idle };
        AnimState attackA = new("Attack_A") { NextState = idle };
        AnimState attackB = new("Attack_B") { NextState = idle };

        bool nextAttackA = true;
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Relaxed", idle);
        animator.AddAnyState("Dead", die);
        animator.AddAnyState("Cast", cast);
        animator.AddAnyState("PowerUp", cast);
        animator.AddAnyState("Attack", attackA, () =>
        {
            if (!nextAttackA)
            {
                return false;
            }
            nextAttackA = false;
            return true;
        });
        animator.AddAnyState("Attack", attackB, () =>
        {
            if (nextAttackA)
            {
                return false;
            }
            nextAttackA = true;
            return true;
        });
        return animator;
    }
}
