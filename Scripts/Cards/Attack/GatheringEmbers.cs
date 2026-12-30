using BaseLib.Patches.Hooks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Pools;

namespace Rosmontisa.Scripts.Cards.Attack;

[Pool(typeof(RosmontisCardPool))]
public class GatheringEmbers : AbstractRosmontisCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<Burn>(),
        HoverTipFactory.FromKeyword(CardKeyword.Ethereal)
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(4, ValueProp.Move)
    ];

    public GatheringEmbers() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        int max = MaxHandSizePatch.GetMaxHandSize(Owner, CardPile.MaxCardsInHand);
        while (PileType.Hand.GetPile(Owner).Cards.Count < max && !CombatManager.Instance.IsOverOrEnding)
        {
            Burn burn = CombatState!.CreateCard<Burn>(Owner);
            CardCmd.ApplyKeyword(burn, CardKeyword.Ethereal);
            await CardPileCmd.AddGeneratedCardToCombat(burn, PileType.Hand, Owner);
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
    }
}
