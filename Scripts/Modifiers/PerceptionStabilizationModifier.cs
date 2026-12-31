using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using Rosmontisa.Scripts.Powers;

namespace Rosmontisa.Scripts.Modifiers;

public class PerceptionStabilizationModifier : CardModifier
{
    public bool IsReplaying { get; private set; }

    public void BeginReplay() => IsReplaying = true;

    public void EndReplay() => IsReplaying = false;

    public override void ModifyDescription(Creature? target, ref string description)
    {
        LocString loc = new("static_hover_tips", "ROSMONTISA-PERCEPTION_STABILIZATION_MODIFIER.text");
        description = loc.GetFormattedText() + "\n" + description;
    }

    public override void AddTips(List<IHoverTip> tips)
    {
        if (Owner?.Owner?.Creature?.GetPower<PerceptionStabilizationPower>() is { } power)
        {
            tips.Add(HoverTipFactory.FromPower(power));
        }
        else
        {
            tips.Add(HoverTipFactory.FromPower<PerceptionStabilizationPower>());
        }
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        return IsReplaying && card == Owner ? playCount + 1 : playCount;
    }
}
