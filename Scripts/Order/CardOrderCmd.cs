using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Runs;
using Rosmontisa.Scripts.Hand;
using MegaCrit.Sts2.Core.TestSupport;

namespace Rosmontisa.Scripts.Order;

/// <summary>
/// 「前置 / 后置」机制的对外入口：
/// <list type="bullet">
///   <item>直接移动：<see cref="MoveToFront(CardModel)"/> / <see cref="MoveToBack(CardModel)"/> 及多张版本，
///     对任何牌堆（抽牌堆 / 弃牌堆 / 消耗堆 / 手牌……）都适用，牌堆顶 = 下标 0；</item>
///   <item>让玩家从手牌选 N 张前置/后置：<see cref="FrontFromHand"/> / <see cref="BackFromHand"/>，
///     使用本 mod 的自定义手牌选牌界面（预留空位框 + 悬停箭头 + 点击/数字键一选即定，按选择顺序排列）；</item>
///   <item>其它战斗牌堆的选择交给原版选牌网格：<see cref="Front"/> / <see cref="Back"/>（牌堆为 Hand 时走自定义 UI）。</item>
/// </list>
/// 规则：候选牌（经 filter 过滤后）数量 &lt;= count 时，count 夹到实际候选数；候选恰好 1 张时直接移动不弹界面；
/// 候选 &gt; 1 张时即使全部都要移动也仍由玩家手动排序（例如 2 张选成 1→2 或 2→1）。
/// </summary>
public static class CardOrderCmd
{
    public const string FrontPromptKey = "ROSMONTISA-ORDER-FRONT.title";
    public const string BackPromptKey = "ROSMONTISA-ORDER-BACK.title";
    public const string RepeatBackPromptKey = "ROSMONTISA-ORDER-BACK-REPEAT.title";

    // ============ 直接移动（任何牌堆） ============

    public static void MoveToFront(CardModel card) => CardOrder.MoveToFront(card);

    public static void MoveToBack(CardModel card) => CardOrder.MoveToBack(card);

    public static void MoveToFront(IReadOnlyList<CardModel> cards) => CardOrder.MoveToFront(cards);

    public static void MoveToBack(IReadOnlyList<CardModel> cards) => CardOrder.MoveToBack(cards);

    // ============ 手牌：自定义选牌 UI ============

    /// <summary>前置 N 张手牌（最左侧）。返回被移动的牌，按最终从左到右（槽位 1..N）排序；取消返回空。</summary>
    public static Task<IReadOnlyList<CardModel>> FrontFromHand(
        PlayerChoiceContext? context, Player player, int count,
        Func<CardModel, bool>? filter = null, AbstractModel? source = null, LocString? prompt = null)
        => SelectAndOrder(context, player, PileType.Hand, count, OrderKind.Front, filter, source, prompt);

    /// <summary>后置 N 张手牌（最右侧）。返回被移动的牌，按最终从左到右（槽位 1..N）排序；取消返回空。</summary>
    public static Task<IReadOnlyList<CardModel>> BackFromHand(
        PlayerChoiceContext? context, Player player, int count,
        Func<CardModel, bool>? filter = null, AbstractModel? source = null, LocString? prompt = null)
        => SelectAndOrder(context, player, PileType.Hand, count, OrderKind.Back, filter, source, prompt);

    /// <summary>
    /// 连续后置 1 张手牌，直至再次选到与上一次相同的牌（记忆深处）。
    /// 本地单人用同一个选牌界面连续选择，中间不反复关闭/重开界面；其它情况回退为逐次调用 <see cref="BackFromHand"/>。
    /// </summary>
    public static Task<IReadOnlyList<CardModel>> BackFromHandUntilRepeat(
        PlayerChoiceContext? context, Player player,
        Func<CardModel, bool>? filter = null, AbstractModel? source = null, LocString? prompt = null)
        => RepeatFromHandUntilSame(context, player, OrderKind.Back, filter, source, prompt);

    private static async Task<IReadOnlyList<CardModel>> RepeatFromHandUntilSame(
        PlayerChoiceContext? context, Player player, OrderKind kind,
        Func<CardModel, bool>? filter, AbstractModel? source, LocString? prompt)
    {
        if (player.PlayerCombatState is not { } combatState || CombatManager.Instance.IsOverOrEnding)
        {
            return Array.Empty<CardModel>();
        }
        CardPile pile = combatState.Hand;
        List<CardModel> eligible = filter == null ? pile.Cards.ToList() : pile.Cards.Where(filter).ToList();
        if (eligible.Count == 0)
        {
            return Array.Empty<CardModel>();
        }
        if (eligible.Count == 1)
        {
            CardModel only = eligible[0];
            CardOrder.MoveWithinPile(pile, [only], kind);
            return [only];
        }
        if (context == null || context is ThrowingPlayerChoiceContext)
        {
            CardModel auto = eligible[0];
            CardOrder.MoveWithinPile(pile, [auto], kind);
            return [auto];
        }

        bool canUseLocalContinuous =
            ShouldSelectLocalCard(player)
            && NPlayerHand.Instance != null
            && RunManager.Instance.NetService.Type == NetGameType.Singleplayer
            && RunManager.Instance.CardSelectorStack.GetSelector(player) == null;

        if (!canUseLocalContinuous)
        {
            List<CardModel> movedAll = [];
            CardModel? last = null;
            while (!CombatManager.Instance.IsOverOrEnding)
            {
                IReadOnlyList<CardModel> moved = await SelectAndOrder(context, player, PileType.Hand, 1, kind, filter, source, prompt);
                if (moved.Count == 0)
                {
                    break;
                }
                movedAll.AddRange(moved);
                if (ReferenceEquals(moved[0], last))
                {
                    break;
                }
                last = moved[0];
            }
            return movedAll;
        }

        NPlayerHand? hand = NPlayerHand.Instance;
        if (hand == null)
        {
            return Array.Empty<CardModel>();
        }
        hand.CancelAllCardPlay();
        LocString effectivePrompt = prompt ?? RepeatBackPrompt();
        uint? choiceId = null;
        if (RunManager.Instance.CardSelectorStack.GetSelector(player) == null)
        {
            choiceId = RunManager.Instance.PlayerChoiceSynchronizer.ReserveChoiceId(player);
            await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.CancelPlayCardActions);
        }
        HandOrderSelectSession? session = HandOrderSelectSession.Start(hand, player, kind, 1, eligible, effectivePrompt, repeatUntilSame: true);
        IReadOnlyList<CardModel> movedCards = session == null ? Array.Empty<CardModel>() : await session.Result;
        if (choiceId.HasValue)
        {
            List<int> indexes = movedCards.Select(c => eligible.IndexOf(c)).Where(i => i >= 0).ToList();
            RunManager.Instance.PlayerChoiceSynchronizer.SyncLocalChoice(
                player, choiceId.Value, PlayerChoiceResult.FromIndexes(indexes));
            await context.SignalPlayerChoiceEnded();
        }
        HandVisualSync.SyncNow(force: true);
        return movedCards;
    }

    private static LocString RepeatBackPrompt()
    {
        LocString prompt = new("static_hover_tips", RepeatBackPromptKey);
        prompt.Add("Amount", 1);
        return prompt;
    }

    // ============ 通用：指定牌堆 ============

    /// <summary>前置 N 张牌（牌堆顶）。<paramref name="pileType"/> = Hand 时走自定义手牌 UI，其它战斗牌堆走原版选牌网格。</summary>
    public static Task<IReadOnlyList<CardModel>> Front(
        PlayerChoiceContext? context, Player player, PileType pileType, int count,
        Func<CardModel, bool>? filter = null, AbstractModel? source = null, LocString? prompt = null)
        => SelectAndOrder(context, player, pileType, count, OrderKind.Front, filter, source, prompt);

    /// <summary>后置 N 张牌（牌堆底）。<paramref name="pileType"/> = Hand 时走自定义手牌 UI，其它战斗牌堆走原版选牌网格。</summary>
    public static Task<IReadOnlyList<CardModel>> Back(
        PlayerChoiceContext? context, Player player, PileType pileType, int count,
        Func<CardModel, bool>? filter = null, AbstractModel? source = null, LocString? prompt = null)
        => SelectAndOrder(context, player, pileType, count, OrderKind.Back, filter, source, prompt);

    private static async Task<IReadOnlyList<CardModel>> SelectAndOrder(
        PlayerChoiceContext? context, Player player, PileType pileType, int count, OrderKind kind,
        Func<CardModel, bool>? filter, AbstractModel? source, LocString? prompt)
    {
        if (player.PlayerCombatState is not { } combatState || count <= 0)
        {
            return Array.Empty<CardModel>();
        }
        if (CombatManager.Instance.IsOverOrEnding)
        {
            return Array.Empty<CardModel>();
        }

        CardPile pile = pileType == PileType.Hand ? combatState.Hand : pileType.GetPile(player);
        List<CardModel> eligible = filter == null ? pile.Cards.ToList() : pile.Cards.Where(filter).ToList();
        int target = Math.Min(count, eligible.Count);
        if (target <= 0 || eligible.Count == 0)
        {
            return Array.Empty<CardModel>();
        }

        // 候选恰好 1 张：无需排序，直接完成（不弹界面）
        if (eligible.Count == 1)
        {
            List<CardModel> single = [eligible[0]];
            CardOrder.MoveWithinPile(pile, single, kind);
            return single;
        }

        LocString effectivePrompt = prompt ?? DefaultPrompt(kind, target);

        if (pileType != PileType.Hand)
        {
            return await SelectFromOtherPile(context, player, pile, target, kind, filter, effectivePrompt);
        }

        // 非交互上下文（hook 的 ThrowingPlayerChoiceContext / 测试）：按手牌顺序取前 target 张，避免弹屏/NotImplemented
        if (context == null || context is ThrowingPlayerChoiceContext)
        {
            List<CardModel> auto = eligible.Take(target).ToList();
            CardOrder.MoveWithinPile(pile, auto, kind);
            return auto;
        }

        if (ShouldSelectLocalCard(player))
        {
            NPlayerHand.Instance?.CancelAllCardPlay();
        }

        uint? choiceId = null;
        ICardSelector? selector = RunManager.Instance.CardSelectorStack.GetSelector(player);
        if (selector == null)
        {
            choiceId = RunManager.Instance.PlayerChoiceSynchronizer.ReserveChoiceId(player);
            await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.CancelPlayCardActions);
        }

        List<CardModel> chosen;
        if (selector != null)
        {
            chosen = (await selector.GetSelectedCards(eligible, target, target)).ToList();
        }
        else if (ShouldSelectLocalCard(player) && RunManager.Instance.CardSelectorStack.LocalSelector is { } localSelector)
        {
            chosen = (await localSelector.GetSelectedCards(eligible, target, target)).ToList();
        }
        else if (ShouldSelectLocalCard(player))
        {
            chosen = (await ShowLocal(player, kind, target, eligible, effectivePrompt)).ToList();
            List<int> indexes = chosen.Select(c => eligible.IndexOf(c)).Where(i => i >= 0).ToList();
            RunManager.Instance.PlayerChoiceSynchronizer.SyncLocalChoice(
                player, choiceId!.Value, PlayerChoiceResult.FromIndexes(indexes));
        }
        else
        {
            List<int> indexes = (await RunManager.Instance.PlayerChoiceSynchronizer.WaitForRemoteChoice(player, choiceId!.Value)).AsIndexes();
            chosen = indexes.Where(i => i >= 0 && i < eligible.Count).Select(i => eligible[i]).ToList();
        }

        if (choiceId.HasValue)
        {
            await context.SignalPlayerChoiceEnded();
        }

        // 选择期间牌可能被移走：只保留仍在牌堆里的，并按选择顺序去重
        List<CardModel> ordered = [];
        foreach (CardModel card in chosen)
        {
            if (card.Pile == pile && !ordered.Contains(card))
            {
                ordered.Add(card);
            }
        }
        if (ordered.Count == 0)
        {
            if (pile.Type == PileType.Hand)
            {
                HandVisualSync.SyncNow(force: true);
            }
            return Array.Empty<CardModel>();
        }
        CardOrder.MoveWithinPile(pile, ordered, kind);
        return ordered;
    }

    private static async Task<IReadOnlyList<CardModel>> SelectFromOtherPile(
        PlayerChoiceContext? context, Player player, CardPile pile, int target, OrderKind kind,
        Func<CardModel, bool>? filter, LocString prompt)
    {
        List<CardModel> eligible = filter == null ? pile.Cards.ToList() : pile.Cards.Where(filter).ToList();
        if (eligible.Count == 0)
        {
            return Array.Empty<CardModel>();
        }

        if (context == null || context is ThrowingPlayerChoiceContext)
        {
            List<CardModel> auto = eligible.Take(target).ToList();
            CardOrder.MoveWithinPile(pile, auto, kind);
            return auto;
        }
        if (!pile.IsCombatPile)
        {
            GD.PushWarning($"[RosmontisOrder] 暂不支持从非战斗牌堆 {pile.Type} 触发前置/后置选择");
            return Array.Empty<CardModel>();
        }

        CardSelectorPrefs prefs = new(prompt, target);
        List<CardModel> chosen = (await CardSelectCmd.FromCombatPile(context, pile, player, prefs, filter)).ToList();
        if (chosen.Count == 0)
        {
            return Array.Empty<CardModel>();
        }
        CardOrder.MoveWithinPile(pile, chosen, kind);
        return chosen;
    }

    private static LocString DefaultPrompt(OrderKind kind, int amount)
    {
        LocString prompt = new("static_hover_tips", kind == OrderKind.Front ? FrontPromptKey : BackPromptKey);
        prompt.Add("Amount", amount);
        return prompt;
    }

    private static Task<IReadOnlyList<CardModel>> ShowLocal(
        Player player, OrderKind kind, int target, List<CardModel> eligible, LocString prompt)
    {
        NPlayerHand? hand = NPlayerHand.Instance;
        if (hand == null)
        {
            return Task.FromResult<IReadOnlyList<CardModel>>(Array.Empty<CardModel>());
        }
        HandOrderSelectSession? session = HandOrderSelectSession.Start(hand, player, kind, target, eligible, prompt);
        if (session == null)
        {
            return Task.FromResult<IReadOnlyList<CardModel>>(Array.Empty<CardModel>());
        }
        return session.Result;
    }

    private static bool ShouldSelectLocalCard(Player player)
        => LocalContext.IsMe(player) && RunManager.Instance.NetService.Type != NetGameType.Replay;
}
