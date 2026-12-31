using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Cards.Attack;
using Rosmontisa.Scripts.Effects;

namespace Rosmontisa.Scripts.Powers;

public class ThoughtExpansionPower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || cardSource is not Aftershock || result.TotalDamage <= 0 || Owner.CombatState == null)
        {
            return;
        }
        Flash();
        List<Creature> enemies = Owner.CombatState.HittableEnemies.ToList();
        if (enemies.Count > 0)
        {
            foreach (Creature enemy in enemies)
            {
                RosmontisCombatVfx.PlayRingExpand(enemy);
            }
            await CreatureCmd.Damage(choiceContext, enemies, result.TotalDamage, ValueProp.Unblockable | ValueProp.Unpowered, Owner);
        }
    }
}