using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Rosmontisa.Scripts.Helpers;

namespace Rosmontisa.Scripts.Powers;

public class SequenceGapPower : AbstractRosmontisPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || cardSource == null || cardSource.Owner != Owner.Player)
        {
            return 0m;
        }
        int count;
        int index;
        if (cardPlay != null)
        {
            // 用出牌开始时按这次 CardPlay 缓存的快照，避免 AfterCardPlayed 阶段卡牌快照已被清掉
            count = CardPlayField.handCount[cardPlay];
            index = CardPlayField.handIndex[cardPlay];
            if (index < 0 || count <= 1)
            {
                return 0m;
            }
        }
        else if (!HandPlaySnapshot.TryGet(cardSource, out count, out index))
        {
            IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(cardSource.Owner).Cards;
            index = -1;
            for (int i = 0; i < hand.Count; i++)
            {
                if (ReferenceEquals(hand[i], cardSource))
                {
                    index = i;
                    break;
                }
            }
            if (index < 0)
            {
                return 0m;
            }
            count = hand.Count;
        }
        if (count <= 1)
        {
            return 0m;
        }
        int dist = Math.Abs(index - (count - 1 - index)) / 2;
        return dist * Amount;
    }
}