using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Rosmontisa.Scripts.Hand;

/// <summary>
/// 手牌位置判定工具。顺序一律以手牌堆 <c>CardPile.Cards</c> 为准：下标 0 = 最左，末尾 = 最右。
/// 注意：选中的/拖动中的 holder 会暂时离开 <c>CardHolderContainer</c>，但卡仍在手牌堆里，下标不变。
/// </summary>
public static class HandGeometry
{
    /// <summary>取玩家当前手牌；不在战斗中返回 null。</summary>
    public static IReadOnlyList<CardModel>? GetHand(Player? player)
        => player?.PlayerCombatState?.Hand.Cards;

    public static IReadOnlyList<CardModel>? GetHand(CardModel card)
        => GetHand(card.Owner);

    public static int IndexOf(IReadOnlyList<CardModel> hand, CardModel card)
    {
        EqualityComparer<CardModel> comparer = EqualityComparer<CardModel>.Default;
        for (int i = 0; i < hand.Count; i++)
        {
            if (comparer.Equals(hand[i], card))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>下标是否在手牌正中间：奇数张为正中一张，偶数张为中间两张。</summary>
    public static bool IsCenter(int index, int handSize)
    {
        if (index < 0 || index >= handSize)
        {
            return false;
        }
        if (handSize % 2 == 0)
        {
            return index == handSize / 2 - 1 || index == handSize / 2;
        }
        return index == handSize / 2;
    }

    public static bool IsCenter(IReadOnlyList<CardModel> hand, CardModel card)
        => IsCenter(IndexOf(hand, card), hand.Count);

    /// <summary>目标牌在 hand 中是否紧邻满足 predicate 的牌（左或右相邻）。</summary>
    public static bool IsAdjacentTo(IReadOnlyList<CardModel> hand, CardModel card, Func<CardModel, bool> predicate)
    {
        int index = IndexOf(hand, card);
        if (index < 0)
        {
            return false;
        }
        bool left = index > 0 && predicate(hand[index - 1]);
        bool right = index < hand.Count - 1 && predicate(hand[index + 1]);
        return left || right;
    }
}
