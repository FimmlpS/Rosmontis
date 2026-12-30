using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Rosmontisa.Scripts.Powers;

public abstract class AbstractRosmontisVectorPower : AbstractRosmontisPower
{
    protected sealed class VectorData
    {
        public int Count;
        public int Triggers;
    }

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected abstract int AttacksPerTrigger { get; }

    protected VectorData Data => GetInternalData<VectorData>();

    protected override object InitInternalData() => new VectorData();

    public override int DisplayAmount => Data.Count;

    // true：逐次命中即时结算，多段攻击的第 3、6 次命中之间就会触发。
    protected virtual bool CountHitsImmediately => false;

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (CountHitsImmediately)
        {
            return;
        }
        int hits = CountOwnerHits(command);
        for (int i = 0; i < hits; i++)
        {
            await ProcessAttackHit(choiceContext);
        }
    }

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
    {
        if (!CountHitsImmediately || dealer != Owner || !props.IsPoweredAttack())
        {
            return;
        }
        await ProcessAttackHit(choiceContext);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!CountHitsImmediately || target != Owner || dealer == Owner || !props.IsPoweredAttack())
        {
            return;
        }
        await ProcessAttackHit(choiceContext);
    }

    private async Task ProcessAttackHit(PlayerChoiceContext choiceContext)
    {
        await OnAttackCounted(choiceContext);
        VectorData data = Data;
        data.Count++;
        if (data.Count >= AttacksPerTrigger)
        {
            data.Count = 0;
            await OnTriggered(choiceContext);
        }
        InvokeDisplayAmountChanged();
    }

    protected virtual Task OnAttackCounted(PlayerChoiceContext choiceContext) => Task.CompletedTask;

    protected abstract Task OnTriggered(PlayerChoiceContext choiceContext);

    protected void KeepUntilNextPlayerTurn(PowerModel? power)
    {
        if (power != null && Owner.CombatState?.CurrentSide == CombatSide.Enemy)
        {
            power.SkipNextDurationTick = true;
        }
    }

    private int CountOwnerHits(AttackCommand command)
    {
        bool attackerIsOwner = command.Attacker == Owner;
        int hits = 0;
        foreach (List<DamageResult> hit in command.Results)
        {
            bool hitOwner = attackerIsOwner;
            if (!hitOwner)
            {
                foreach (DamageResult result in hit)
                {
                    if (result.Receiver == Owner)
                    {
                        hitOwner = true;
                        break;
                    }
                }
            }
            if (hitOwner)
            {
                hits++;
            }
        }
        return hits;
    }
}
