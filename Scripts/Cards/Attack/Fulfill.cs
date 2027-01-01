using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Cards.Status;
using Rosmontisa.Scripts.Enums;
using Rosmontisa.Scripts.Pools;

namespace Rosmontisa.Scripts.Cards.Attack;

[Pool(typeof(RosmontisCardPool))]
public class Fulfill : AbstractRosmontisCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(8, ValueProp.Move)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(RosmontisKeywords.Front)
    ];

    public Fulfill() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
        int damageCount = 1;
        if(PileType.Hand.GetPile(Owner).Cards.Count(c=>c is Convention) > 0)
        {
            damageCount++;
            foreach(CardModel pick in PileType.Hand.GetPile(Owner).Cards.Where(c=>c is Convention).ToList())
            {
                await CardPileCmd.Add(pick, PileType.Hand, CardPilePosition.Top);
            }
        }
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitCount(damageCount)
            .Execute(choiceContext);
    }

    protected override bool ShouldGlowGoldInternal
    {
        get
        {
            if(CombatState == null || Owner == null)
            {
                return false;
            }
            return PileType.Hand.GetPile(Owner).Cards.Count(c=>c is Convention) > 0;
        }   
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
    }
}
