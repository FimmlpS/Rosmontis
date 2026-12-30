using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Effects;
using Rosmontisa.Scripts.Helpers;

namespace Rosmontisa.Scripts.Cards.Attack;

[Pool(typeof(TokenCardPool))]
public class Aftershock : AbstractRosmontisCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(0, ValueProp.Move)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [
        CardKeyword.Exhaust
    ];

    public Aftershock() : base(0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
        RosmontisCombatVfx.PlayRingExpand(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if(cardPlay.Card.Owner == Owner && cardPlay.Card.Type == CardType.Attack)
        {
            DynamicVars.Damage.BaseValue = Math.Round(CardPlayField.DamageDuringCardPlay(cardPlay) * (IsUpgraded?0.75m:0.5m));
        }

        return base.AfterCardPlayed(choiceContext, cardPlay);
    }

    //暂不在创建时设置初始化伤害值
    // public override Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
    // {
    //     if (card == this)
    //     {
    //         CombatHistory history = CombatManager.Instance.History;
    //         CardPlay? lastAttack = history.CardPlaysStarted
    //             .Select(e => e.CardPlay)
    //             .LastOrDefault(p => p.Card.Owner == Owner && p.Card.Type == CardType.Attack);
    //         if (lastAttack != null)
    //         {
    //             bool finished = history.CardPlaysFinished.Any(e => ReferenceEquals(e.CardPlay, lastAttack));
    //             decimal damage = finished
    //                 ? CardPlayField.DamageDuringCardPlay(lastAttack)
    //                 : CardPlayField.DamageDealtSoFar(lastAttack);
    //             DynamicVars.Damage.BaseValue = Math.Round(damage * (IsUpgraded ? 0.75m : 0.5m));
    //             NCard.FindOnTable(this)?.UpdateVisuals(Pile?.Type ?? PileType.None, CardPreviewMode.Normal);
    //         }
    //     }
    //     return base.AfterCardGeneratedForCombat(card, creator);
    // }

    protected override void OnUpgrade()
    {
        
    }
}
