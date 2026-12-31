using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Characters;
using Rosmontisa.Scripts.Effects;
using Rosmontisa.Scripts.Monsters;
using Rosmontisa.Scripts.Pools;
using Rosmontisa.Scripts.Powers;

namespace Rosmontisa.Scripts.Cards.Attack;

[Pool(typeof(RosmontisCardPool))]
public class AsYouWish : AbstractRosmontisCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<TacticalGearPower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(12, ValueProp.Move)
    ];

    public AsYouWish() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat)
        {
            return;
        }
        List<Creature> targets = combat.HittableEnemies
            .Where(c => c.Monster is not RosmontisTacticalGear)
            .OrderByDescending(c => c.CurrentHp)
            .Take(2)
            .ToList();
        for (int i = 0; i < targets.Count; i++)
        {
            Creature target = targets[i];
            Creature? existing = FindGearFor(combat, target);
            if (existing != null)
            {
                await CreatureCmd.Heal(existing, 100m);
            }
            else
            {
                await SummonGear(choiceContext, combat, target, i);
            }
        }
        RosmontisAnimationMode.RefreshForPlayer(Owner);
        await Cmd.Wait(0.3f);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(combat)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
    }

    private static Creature? FindGearFor(ICombatState combat, Creature target)
    {
        foreach (Creature creature in combat.Enemies)
        {
            if (!creature.IsAlive || creature.Monster is not RosmontisTacticalGear)
            {
                continue;
            }
            if (creature.GetPower<TacticalGearPower>() is { IsRetreated: false } power && ReferenceEquals(power.LockedTarget, target))
            {
                return creature;
            }
        }
        return null;
    }

    private async Task SummonGear(PlayerChoiceContext choiceContext, ICombatState combat, Creature target, int index)
    {
        RosmontisTacticalGear model = (RosmontisTacticalGear)ModelDb.Monster<RosmontisTacticalGear>().ToMutable();
        Creature gear = await CreatureCmd.Add(model, combat, CombatSide.Enemy);
        PositionGearNearTarget(gear, target, index);
        RosmontisS3Vfx.OnGearDeployed(gear);
        await CreatureCmd.SetMaxAndCurrentHp(gear, 200m);
        TacticalGearPower? power = await PowerCmd.Apply<TacticalGearPower>(choiceContext, gear, 1m, Owner.Creature, this);
        if (power != null)
        {
            power.Initialize(Owner, target);
        }
        RosmontisAnimationMode.RefreshForPlayer(Owner);
    }

    private static void PositionGearNearTarget(Creature gear, Creature target, int index)
    {
        if (TestMode.IsOn)
        {
            return;
        }
        NCombatRoom? room = NCombatRoom.Instance;
        NCreature? gearNode = room?.GetCreatureNode(gear);
        NCreature? targetNode = room?.GetCreatureNode(target);
        if (gearNode == null || targetNode == null)
        {
            return;
        }
        Vector2 viewport = gearNode.GetViewportRect().Size;
        float minX = 110f;
        float maxX = Mathf.Max(minX, viewport.X - 110f);
        float targetX = targetNode.GlobalPosition.X;
        float targetHalf = Mathf.Max(90f, targetNode.Visuals.Bounds.Size.X * 0.5f);
        float distance = targetHalf + 72f;
        float side;
        if (targetX < viewport.X * 0.5f)
        {
            side = targetX - distance >= minX ? -1f : 1f;
        }
        else
        {
            side = targetX + distance <= maxX ? 1f : -1f;
        }
        if (side < 0f && targetX - distance < minX)
        {
            side = 1f;
        }
        else if (side > 0f && targetX + distance > maxX)
        {
            side = -1f;
        }
        float x = Mathf.Clamp(targetX + side * distance, minX, maxX);
        gearNode.GlobalPosition = new Vector2(x, targetNode.GlobalPosition.Y + 18f);
    }
}
