using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using BaseLib.Utils.NodeFactories;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Rosmontisa.Scripts.Skins;

namespace Rosmontisa.Scripts.Monsters;

[CustomID("token_10012_rosmon_shield")]
public class RosmontisTacticalGear : CustomMonsterModel
{
    public override int MinInitialHp => 200;

    public override int MaxInitialHp => 200;

    public override bool HasDeathSfx => false;

    public override string? CustomVisualPath => RosmontisSkins.Current.TokenPath;

    public override NCreatureVisuals? CreateCustomVisuals()
        => NodeFactory<NCreatureVisuals>.CreateFromScene(RosmontisSkins.Current.TokenPath);

    public override CreatureAnimator? SetupCustomAnimationStates(MegaSprite controller)
    {
        AnimState idle = new("Idle", isLooping: true);
        AnimState start = new("Start") { NextState = idle };
        AnimState die = new("Die");
        CreatureAnimator animator = new(start, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Dead", die);
        animator.AddAnyState("Die", die);
        return animator;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState move = new("NOTHING_MOVE", _ => Task.CompletedTask, Array.Empty<AbstractIntent>());
        move.FollowUpState = move;
        return new MonsterMoveStateMachine(new MonsterState[] { move }, move);
    }
}
