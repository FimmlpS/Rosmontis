using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Powers;

namespace Rosmontisa.Scripts.Modifiers;

/// <summary>
/// 迷失者印记施加在攻击牌上的修饰：描述后缀显示当前印记层数，打出时按层数额外造成一次攻击伤害。
/// </summary>
public class LostMarkModifier : CardModifier
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(0m, ValueProp.Move)
    ];

    public override void UpdateDynamicVarPreview(CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
    {
        decimal amount = Owner?.Owner?.Creature?.GetPower<LostMarkPower>()?.Amount ?? 0m;
        DynamicVars.Damage.BaseValue = amount;
        base.UpdateDynamicVarPreview(previewMode, target, runGlobalHooks);
    }

    public override void ModifyDescriptionPost(Creature? target, ref string description)
    {
        CardModel? card = Owner;
        Player? player = card?.Owner;
        if (player?.Creature?.GetPower<LostMarkPower>() is not { Amount: > 0 } power)
        {
            return;
        }
        // 描述生成时不保证卡牌的 UpdateDynamicVarPreview 已同步到 modifier，这里直接按当前层数重算
        DynamicVars.Damage.BaseValue = power.Amount;
        bool runGlobalHooks = card!.Pile?.Type is PileType.Hand or PileType.Play;
        DynamicVars.Damage.UpdateCardPreview(card, CardPreviewMode.Normal, target, runGlobalHooks);
        LocString loc = new("static_hover_tips", "ROSMONTISA-LOST_MARK_MODIFIER.text");
        DynamicVars.AddTo(loc);
        description += "\n[blue]" + loc.GetFormattedText() + "[/blue]";
    }

    public override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        CardModel? card = Owner;
        Player? player = card?.Owner;
        if (card is null || card.Type != CardType.Attack || cardPlay.Card != card || player?.Creature is not { } creature || creature.CombatState is not { } combat)
        {
            return;
        }
        LostMarkPower? power = creature.GetPower<LostMarkPower>();
        if (power is null || power.Amount <= 0)
        {
            return;
        }

        Creature? target = cardPlay.Target is { IsAlive: true } t && t.Side != creature.Side ? t : null;
        if (target is null)
        {
            IReadOnlyList<Creature> enemies = combat.HittableEnemies;
            if (enemies.Count == 0)
            {
                return;
            }
            target = player.RunState.Rng.CombatTargets.NextItem(enemies);
        }
        if (target is null)
        {
            return;
        }
        await CreatureCmd.Damage(choiceContext, target, DynamicVars.Damage, creature, card, cardPlay);
    }
}
