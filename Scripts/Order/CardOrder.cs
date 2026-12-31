using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using Rosmontisa.Scripts.Hand;

namespace Rosmontisa.Scripts.Order;

/// <summary>前置 / 后置：移动到所在牌堆的最上方 / 最下方（手牌的最左侧 / 最右侧）。</summary>
public enum OrderKind
{
    /// <summary>前置：牌堆顶部（手牌最左）。</summary>
    Front,

    /// <summary>后置：牌堆底部（手牌最右）。</summary>
    Back,
}

/// <summary>
/// 前置 / 后置的核心移动操作（与 UI 无关）。卡牌顺序 = 最终在牌堆里从左到右 / 从顶到底的顺序：
/// 传入 [A, B] 前置后，牌堆头部依次是 A、B；后置后，牌堆尾部依次是 A、B（其余牌相对顺序不变）。
/// </summary>
public static class CardOrder
{
    public static void MoveToFront(CardModel card) => MoveToFront([card]);

    public static void MoveToBack(CardModel card) => MoveToBack([card]);

    public static void MoveToFront(IReadOnlyList<CardModel> cards) => MoveOrdered(cards, OrderKind.Front);

    public static void MoveToBack(IReadOnlyList<CardModel> cards) => MoveOrdered(cards, OrderKind.Back);

    /// <summary>按 cards 给出的顺序把这一批牌前置 / 后置（要求都在同一个牌堆里）。</summary>
    public static void MoveOrdered(IReadOnlyList<CardModel> cards, OrderKind kind)
    {
        if (cards.Count == 0)
        {
            return;
        }
        CardPile? pile = cards[0].Pile;
        if (pile == null)
        {
            return;
        }
        MoveWithinPile(pile, cards, kind);
    }

    public static void MoveWithinPile(CardPile pile, IReadOnlyList<CardModel> orderedCards, OrderKind kind)
    {
        List<CardModel> cards = [];
        foreach (CardModel card in orderedCards)
        {
            if (card.Pile == pile && !cards.Contains(card))
            {
                cards.Add(card);
            }
        }
        if (cards.Count == 0)
        {
            return;
        }

        if (kind == OrderKind.Front)
        {
            // 倒序依次搬到顶部：A 最后搬到顶部，最终顺序 A, B, ...
            for (int i = cards.Count - 1; i >= 0; i--)
            {
                pile.MoveToTopInternal(cards[i]);
            }
        }
        else
        {
            // 正序依次搬到末尾：A 先到末尾、B 后到末尾，最终尾部顺序 A, B, ...
            for (int i = 0; i < cards.Count; i++)
            {
                pile.MoveToBottomInternal(cards[i]);
            }
        }

        // MoveToTopInternal / MoveToBottomInternal 不会发事件，这里补上（CombatStateTracker 与牌堆界面靠它刷新）。
        pile.InvokeContentsChanged();
        if (pile.Type == PileType.Hand)
        {
            HandVisualSync.SyncNow(force: true);
        }
    }

    /// <summary>交换两张牌在同一牌堆中的位置，其余牌相对顺序不变。</summary>
    public static void SwapPositions(CardModel first, CardModel second)
    {
        CardPile? pile = first.Pile;
        if (pile == null || !ReferenceEquals(pile, second.Pile))
        {
            return;
        }
        IReadOnlyList<CardModel> cards = pile.Cards;
        int i = -1;
        int j = -1;
        for (int k = 0; k < cards.Count; k++)
        {
            if (ReferenceEquals(cards[k], first))
            {
                i = k;
            }
            else if (ReferenceEquals(cards[k], second))
            {
                j = k;
            }
        }
        if (i < 0 || j < 0 || i == j)
        {
            return;
        }
        if (i > j)
        {
            (i, j) = (j, i);
        }
        CardModel left = cards[i];
        CardModel right = cards[j];
        pile.RemoveInternal(left, silent: true);
        pile.RemoveInternal(right, silent: true);
        pile.AddInternal(right, i, silent: true);
        pile.AddInternal(left, j, silent: true);
        pile.InvokeContentsChanged();
        if (pile.Type == PileType.Hand)
        {
            HandVisualSync.SyncNow(force: true);
        }
    }
}
