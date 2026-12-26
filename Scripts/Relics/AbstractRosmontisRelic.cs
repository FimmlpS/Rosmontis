using BaseLib.Abstracts;

namespace Rosmontis.Scripts.Relics;

public abstract class AbstractRosmontisRelic : CustomRelicModel
{
    // 小图标
    public override string PackedIconPath => $"res://Rosmontis/images/relics/{replaceID(Id.Entry.ToLowerInvariant())}.png";
    // 轮廓图标
    protected override string PackedIconOutlinePath => $"res://Rosmontis/images/relics/{replaceID(Id.Entry.ToLowerInvariant())}.png";
    // 大图标
    protected override string BigIconPath => $"res://Rosmontis/images/relics/{replaceID(Id.Entry.ToLowerInvariant())}.png";

    public string replaceID(string path)
    {
        return path.Replace("rosmontis-","");
    }
}