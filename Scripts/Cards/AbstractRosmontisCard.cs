using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace Rosmontisa.Scripts.Cards;

public abstract class AbstractRosmontisCard : CustomCardModel
{
    /// <summary>
    /// 卡面立绘路径：res://Rosmontisa/images/cards/&lt;去掉 rosmontis- 前缀的小写 Id.Entry&gt;.png；
    /// 对应图片不存在时，攻击牌回退到 attack.png，其余类型回退到 defend.png。
    /// </summary>
    public override string PortraitPath
    {
        get
        {
            string path = $"res://Rosmontisa/images/cards/{replaceID(Id.Entry.ToLowerInvariant())}.png";
            if (ResourceLoader.Exists(path))
            {
                return path;
            }
            return Type == CardType.Attack
                ? "res://Rosmontisa/images/cards/attack.png"
                : "res://Rosmontisa/images/cards/defend.png";
        }
    }

    public string replaceID(string path)
    {
        return path.Replace("rosmontisa-", "");
    }

    public AbstractRosmontisCard(int baseCost, CardType type, CardRarity rarity, TargetType target)
        : base(baseCost, type, rarity, target, true, true)
    {
    }

    public AbstractRosmontisCard(int baseCost, CardType type, CardRarity rarity, TargetType target, bool showInCardLibrary, bool autoAdd)
        : base(baseCost, type, rarity, target, showInCardLibrary, autoAdd)
    {
    }
}
