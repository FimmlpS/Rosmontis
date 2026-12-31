using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Rosmontisa.Scripts.Enums;
using Rosmontisa.Scripts.Effects;
using Rosmontisa.Scripts.Hand;
using Rosmontisa.Scripts.Helpers;
using Rosmontisa.Scripts.Pools;

namespace Rosmontisa.Scripts.Cards.Skill;

[Pool(typeof(RosmontisCardPool))]
public class FadedMemory : AbstractRosmontisCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CardsVar(1)
    ];

    public FadedMemory() : base(1, CardType.Skill, CardRarity.Rare, TargetType.None)
    {
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(RosmontisKeywords.Left)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        EnergyCost.SetThisCombat(1);
        await Cmd.Wait(0.25f);
    }

    protected override CardLocation GetResultLocationForCardPlay()
    {
        CardLocation resultLocationForCardPlay = base.GetResultLocationForCardPlay();
        if (resultLocationForCardPlay.pileType == PileType.Discard)
        {
            resultLocationForCardPlay.pileType = PileType.Hand;
        }

        return resultLocationForCardPlay;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner is not { } owner || cardPlay.Card == this || cardPlay.Card.Owner != owner || !cardPlay.IsLastInSeries)
        {
            return;
        }
        if (Pile?.Type != PileType.Hand)
        {
            return;
        }
        // 打出瞬间被出的牌位于此牌左侧（只要在左手边即可，不要求相邻）
        if (!HandPlaySnapshot.WasPlayedLeftOf(cardPlay.Card, this))
        {
            return;
        }
        if (!IsRightmostFadedMemory(owner))
        {
            return;
        }
        await CardPileCmd.Draw(choiceContext, 1, owner);
    }

    private bool IsRightmostFadedMemory(Player owner)
    {
        IReadOnlyList<CardModel>? hand = HandGeometry.GetHand(owner);
        if (hand == null)
        {
            return false;
        }
        int index = HandGeometry.IndexOf(hand, this);
        if (index < 0)
        {
            return false;
        }
        for (int i = index + 1; i < hand.Count; i++)
        {
            if (hand[i] is FadedMemory)
            {
                return false;
            }
        }
        return true;
    }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (Pile?.Type == PileType.Hand && Owner is { } owner)
        {
            FadedMemoryLinkVfx.Ensure(owner);
        }
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && Pile?.Type == PileType.Hand)
        {
            FadedMemoryLinkVfx.Ensure(player);
        }
        return Task.CompletedTask;
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
