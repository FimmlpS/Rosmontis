using BaseLib.Config;
using Godot.Bridge;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using Rosmontisa.Scripts.Effects;
using Rosmontisa.Scripts.Skins;

namespace Rosmontisa.Scripts;

[ModInitializer("Init")]
public class Entry
{
    private static Harmony? _harmony;

    public static void Init()
    {
        ModConfigRegistry.Register("Rosmontisa", new RosmontisModConfig());

        // 三套皮肤的战斗/篝火/商店场景都要登记节点类型转换，否则换肤后实例化拿不到正确的 C# 类型。
        RosmontisSkins.RegisterSceneConversions();
        RosmontisCombatVfx.PreloadStatic();

        _harmony = new Harmony("sts2.fimmlps.rosmontisa");
        _harmony.PatchAll();
        ScriptManagerBridge.LookupScriptsInAssembly(typeof(Entry).Assembly);
        Log.Debug("Rosmontis Mod initialized!");
    }
}
