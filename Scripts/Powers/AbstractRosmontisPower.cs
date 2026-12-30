using BaseLib.Abstracts;
using Godot;

namespace Rosmontisa.Scripts.Powers;

public abstract class AbstractRosmontisPower : CustomPowerModel
{
    private const string FallbackIconPath = "res://Rosmontisa/images/powers/continued_power.png";

    /// <summary>
    /// 能力图标：res://Rosmontisa/images/powers/&lt;去掉 rosmontis- 前缀的小写 Id.Entry&gt;.png；
    /// 对应图片不存在时回退到 continued_power.png。
    /// </summary>
    public override string? CustomPackedIconPath => ResolveIconPath();

    public override string? CustomBigIconPath => ResolveIconPath();

    private string ResolveIconPath()
    {
        string path = $"res://Rosmontisa/images/powers/{replaceID(Id.Entry.ToLowerInvariant())}.png";
        return ResourceLoader.Exists(path) ? path : FallbackIconPath;
    }

    public string replaceID(string path)
    {
        return path.Replace("rosmontisa-", "");
    }
}
