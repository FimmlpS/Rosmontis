using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Rosmontis.Scripts.Powers;

public abstract class AbstractRosmontisVectorPower : AbstractRosmontisPower
{
    protected sealed class VectorData
    {
        public int Count;
        public int Triggers;
        public int TempStrengthLoss;
    }

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected abstract int AttacksPerTrigger { get; }

    protected VectorData Data => GetInternalData<VectorData>();

    protected override object InitInternalData() => new VectorData();

    public override int DisplayAmount => Data.Count;

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        int hits = CountOwnerHits(command);
        if (hits <= 0)
        {
            return;
        }
        for (int i = 0; i < hits; i++)
        {
            await OnAttackCounted(choiceContext, command);
            VectorData data = Data;
            data.Count++;
            if (data.Count >= AttacksPerTrigger)
            {
                data.Count = 0;
                await OnTriggered(choiceContext, command);
            }
        }
        InvokeDisplayAmountChanged();
    }

    protected virtual Task OnAttackCounted(PlayerChoiceContext choiceContext, AttackCommand command) => Task.CompletedTask;

    protected abstract Task OnTriggered(PlayerChoiceContext choiceContext, AttackCommand command);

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
