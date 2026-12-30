using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace Rosmontisa.Scripts.Enums;

public class RosmontisKeywords
{
    [CustomEnum("FRONT")]
    [KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Front;

    [CustomEnum("BACK")]
    [KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Back;

    [CustomEnum("LEFT")]
    [KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Left;
}
