using BaseLib.Abstracts;
using Godot;

namespace Rosmontisa.Scripts.Powers;

public abstract class AbstractRosmontisTemporaryPower : CustomTemporaryPowerModel
{
    private const string FallbackIconPath = "res://Rosmontisa/images/powers/continued_power.png";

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
