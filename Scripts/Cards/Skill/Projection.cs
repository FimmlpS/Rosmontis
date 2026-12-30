using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using Rosmontisa.Scripts.Cards.Attack;
using Rosmontisa.Scripts.Pools;

namespace Rosmontisa.Scripts.Cards.Skill;

[Pool(typeof(RosmontisCardPool))]
public class Projection : AbstractRosmontisCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<Aftershock>()
    ];

    public Projection() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.None)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        CardModel? chosen = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1),
            c => c.IsTransformable,
            this)).FirstOrDefault();
        if (chosen == null)
        {
            return;
        }
        CardModel? copy = null;
        if (chosen.Type == CardType.Attack)
        {
            copy = chosen.CreateClone();
            copy.ExhaustOnNextPlay = true;
        }
        CardModel replacement = CombatState!.CreateCard<Aftershock>(Owner);
        if (IsUpgraded)
        {
            CardCmd.Upgrade(replacement);
        }
        await CardCmd.Transform(chosen, replacement);
        if (copy != null)
        {
            await CardCmd.AutoPlay(choiceContext, copy, null);
        }
    }
}
