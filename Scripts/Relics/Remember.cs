using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using Rosmontisa.Scripts.Cards.Status;
using Rosmontisa.Scripts.Pools;
using Rosmontisa.Scripts.Powers;

namespace Rosmontisa.Scripts.Relics;

[Pool(typeof(RosmontisRelicPool))]
public class Remember : AbstractRosmontisRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<Convention>(),
        HoverTipFactory.FromPower<TouchPower>(),
        HoverTipFactory.FromKeyword(CardKeyword.Ethereal)
    ];

    public override async Task BeforeCombatStart()
    {
        if (Owner.Creature?.CombatState == null)
        {
            return;
        }
        await PowerCmd.Apply<TouchPower>(new BlockingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature, null);
        await CardPileCmd.AddToCombatAndPreview<Convention>(Owner.Creature, PileType.Draw, 1, Owner, CardPilePosition.Bottom);
    }
}
