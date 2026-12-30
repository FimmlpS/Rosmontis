using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using Rosmontisa.Scripts.Cards.Attack;
using Rosmontisa.Scripts.Cards.Skill;
using Rosmontisa.Scripts.Pools;
using Rosmontisa.Scripts.Relics;
using Rosmontisa.Scripts.Skins;

namespace Rosmontisa.Scripts.Characters;

public class Rosmontis : PlaceholderCharacterModel
{
    public override Color NameColor => new(0.42f, 0.42f, 1f);

    public override Color EnergyLabelOutlineColor => new(0.51f, 0f, 0.65f);

    public override CharacterGender Gender => CharacterGender.Feminine;

    public override int StartingHp => 70;

    // 人物模型 tscn 路径：皮肤选择器选中的那一套（战斗/篝火/商店三处一起换）。
    public override string CustomVisualPath => RosmontisSkins.Current.ModelPath;
    // 人物头像路径。
    public override string CustomIconTexturePath => "res://Rosmontisa/images/icon/character_icon_rosmontis.png";
    // 人物头像 2 号。
    public override string CustomIconPath => "res://Rosmontisa/scenes/RosmontisIcon.tscn";
    // 能量表盘 tscn 路径。
    public override string CustomEnergyCounterPath => "res://Rosmontisa/scenes/RosmontisEnergy.tscn";
    // 篝火休息动画。
    public override string CustomRestSiteAnimPath => RosmontisSkins.Current.RestPath;
    // 商店人物动画。
    public override string CustomMerchantAnimPath => RosmontisSkins.Current.MerchantPath;

    // 人物选择背景。
    public override string CustomCharacterSelectBg => "res://Rosmontisa/scenes/RosmontisSelectBg.tscn";
    // 人物选择图标。
    public override string CustomCharacterSelectIconPath => "res://Rosmontisa/images/icon/char_select_rosmontis.png";
    // 人物选择图标-锁定状态。
    public override string CustomCharacterSelectLockedIconPath => "res://Rosmontisa/images/icon/char_select_rosmontis_locked.png";
    // 过渡音效。这个不能删。
    public override string CharacterTransitionSfx => "event:/sfx/ui/wipe_ironclad";

    public override CardPoolModel CardPool => ModelDb.CardPool<RosmontisCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<RosmontisRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<RosmontisPotionPool>();

    public override IEnumerable<CardModel> StartingDeck => [
        ModelDb.Card<Strike>(),
        ModelDb.Card<Strike>(),
        ModelDb.Card<Strike>(),
        ModelDb.Card<Strike>(),
        ModelDb.Card<Strike>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Fulfill>(),
        ModelDb.Card<Dying>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [
        ModelDb.Relic<Remember>()
    ];

    public override List<string> GetArchitectAttackVfx()
    {
        return base.GetArchitectAttackVfx();
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller, Creature creature)
        => RosmontisAnimationMode.Build(controller, creature);
}
