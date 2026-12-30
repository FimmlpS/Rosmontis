using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Rosmontisa.Scripts.Order;
using RosmontisCharacter = Rosmontisa.Scripts.Characters.Rosmontis;

namespace Rosmontisa.Scripts.Hand;

/// <summary>
/// 让手牌的<b>画面顺序</b>（<c>NPlayerHand.CardHolderContainer</c> 的子节点顺序）与
/// <b>后端模型顺序</b>（<c>PileType.Hand.GetPile(owner).Cards</c>）保持一致。
///
/// <para>原版在把牌加入手牌时（<c>CardPileCmd</c> → <c>handNode.Add(cardNode)</c>）默认追加到容器末尾；
/// 另外选中 / 拖动 / 排队中的 holder 会暂时离开容器、变形会原地换模型，都可能让画面顺序与
/// <c>CardPile.Cards</c> 错位。依赖手牌位置的机制（中心、相邻、第 N 张……）需要两者一致。</para>
///
/// <para>参照 Hermit 的 HandVisualSync：用 deferred 合并多次请求；只同步本地玩家的手牌，
/// 且只在该手牌属于迷迭香时执行（以后有其他角色也用这套机制时在 <see cref="NeedsOrderSync"/> 扩展）。</para>
/// </summary>
public static class HandVisualSync
{
    private static bool _queued;

    /// <summary>正在同步中（防止 RefreshLayout Patch 递归请求）。</summary>
    public static bool IsSyncing { get; private set; }

    /// <summary>请求在下一帧空闲时同步一次；同一帧内多次请求会合并。</summary>
    public static void Queue()
    {
        if (_queued)
        {
            return;
        }
        _queued = true;
        Callable.From(RunDeferred).CallDeferred();
    }

    /// <summary>立刻同步一次（用于程序改动手牌顺序后马上刷新画面，不等下一帧）。</summary>
    /// <param name="force">true = 跳过「只同步迷迭香手牌」的判断。</param>
    public static void SyncNow(bool force = false)
    {
        _queued = false;
        Run(force);
    }

    private static void RunDeferred() => Run(false);

    private static void Run(bool force)
    {
        _queued = false;
        if (IsSyncing)
        {
            return;
        }
        // 前置/后置选牌界面激活期间由会话自己排布手牌，不抢布局。
        if (!force && HandOrderSelectSession.Active != null)
        {
            return;
        }
        NPlayerHand? hand = NPlayerHand.Instance;
        if (hand == null || !GodotObject.IsInstanceValid(hand))
        {
            return;
        }
        CardPile? pile = FindHandPile(hand);
        if (pile == null)
        {
            return;
        }
        IReadOnlyList<CardModel> cards = pile.Cards;
        if (cards.Count == 0 || (!force && !NeedsOrderSync(cards)))
        {
            return;
        }

        IsSyncing = true;
        try
        {
            Control container = hand.CardHolderContainer;
            int index = 0;
            foreach (CardModel card in cards)
            {
                // 选中/拖动/排队中的 holder 不在容器里，跳过且不占用容器下标。
                if (hand.GetCardHolder(card) is not NHandCardHolder holder)
                {
                    continue;
                }
                if (holder.GetParent() != container)
                {
                    continue;
                }
                if (holder.GetIndex(false) != index)
                {
                    MoveChildSafely(container, holder, index);
                }
                index++;
            }
            // RefreshLayout 是 private；公开的 ForceRefreshCardIndices 就是调用它。
            // 它触发的 RefreshLayout Postfix 会看到 IsSyncing=true 而不会再次排同步。
            hand.ForceRefreshCardIndices();
        }
        finally
        {
            IsSyncing = false;
        }
    }

    private static bool NeedsOrderSync(IReadOnlyList<CardModel> cards)
    {
        // 目前只同步迷迭香本人的手牌；以后若有其他角色/关键词也依赖手牌顺序，在这里加条件。
        return cards[0].Owner.Character is RosmontisCharacter;
    }

    private static CardPile? FindHandPile(NPlayerHand hand)
    {
        foreach (NHandCardHolder activeHolder in hand.ActiveHolders)
        {
            CardModel? card = activeHolder.CardModel;
            CardPile? pile = card?.Pile;
            if (pile != null && pile.Type == PileType.Hand)
            {
                return pile;
            }
        }
        return null;
    }

    private static void MoveChildSafely(Node container, Node holder, int index)
    {
        if (!GodotObject.IsInstanceValid(container) || !GodotObject.IsInstanceValid(holder))
        {
            return;
        }
        if (holder.GetParent() != container)
        {
            return;
        }
        int childCount = container.GetChildCount();
        if (childCount > 0)
        {
            container.MoveChild(holder, Mathf.Clamp(index, 0, childCount - 1));
        }
    }
}
