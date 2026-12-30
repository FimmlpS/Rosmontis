using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace Rosmontisa.Scripts.Helpers;

public static class HandPlaySnapshot
{
    public static readonly SpireField<CardModel, int> HandCount = new(() => 0);
    public static readonly SpireField<CardModel, int> HandIndex = new(() => -1);
    public static readonly SpireField<CardModel, List<CardModel>?> HandCards = new(() => null);
    public static readonly SpireField<CardModel, int> LastPlayIndex = new(() => -1);
    public static readonly SpireField<CardModel, int> SeriesPlayCount = new(() => 0);
    private static readonly SpireField<CardModel, Action?> PlayedHandler = new(() => null);

    public static void Capture(CardModel card)
    {
        if (card.Owner == null)
        {
            return;
        }
        IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(card.Owner).Cards;
        int index = -1;
        for (int i = 0; i < hand.Count; i++)
        {
            if (ReferenceEquals(hand[i], card))
            {
                index = i;
                break;
            }
        }
        HandCount[card] = hand.Count;
        HandIndex[card] = index;
        HandCards[card] = index >= 0 ? hand.ToList() : null;

        // Played 触发时只有走到这一次打出的最后一段（含所有重放）才清空快照
        LastPlayIndex[card] = -1;
        SeriesPlayCount[card] = 0;
        if (PlayedHandler[card] is { } oldHandler)
        {
            card.Played -= oldHandler;
        }
        Action handler = () => ClearIfSeriesFinished(card);
        PlayedHandler[card] = handler;
        card.Played += handler;
    }

    private static void ClearIfSeriesFinished(CardModel card)
    {
        int count = SeriesPlayCount[card];
        if (count <= 0 || LastPlayIndex[card] >= count - 1)
        {
            Clear(card);
        }
    }

    public static bool TryGet(CardModel card, out int count, out int index)
    {
        count = HandCount[card];
        index = HandIndex[card];
        return index >= 0 && count > 0;
    }

    /// <summary>打出瞬间 other 是否在 playedCard 的左侧（不要求相邻）。</summary>
    public static bool WasPlayedLeftOf(CardModel playedCard, CardModel other)
    {
        IReadOnlyList<CardModel>? snapshot = HandCards[playedCard];
        if (snapshot == null)
        {
            return false;
        }
        int played = IndexOf(snapshot, playedCard);
        int otherIndex = IndexOf(snapshot, other);
        return played >= 0 && otherIndex > played;
    }

    private static int IndexOf(IReadOnlyList<CardModel> cards, CardModel card)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            if (ReferenceEquals(cards[i], card))
            {
                return i;
            }
        }
        return -1;
    }

    public static void Clear(CardModel card)
    {
        HandCount[card] = 0;
        HandIndex[card] = -1;
        HandCards[card] = null;
        LastPlayIndex[card] = -1;
        SeriesPlayCount[card] = 0;
    }
}
