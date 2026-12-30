using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Rosmontisa.Scripts.Effects;

namespace Rosmontisa.Scripts.Patches;

[HarmonyPatch(typeof(AttackCommand), nameof(AttackCommand.Execute))]
internal static class RosmontisAttackHitVfxPatch
{
    [HarmonyPrefix]
    private static void Prefix(AttackCommand __instance)
    {
        try
        {
            RosmontisCombatVfx.EnsureAttackHitVfx(__instance);
        }
        catch (Exception e)
        {
            Log.Warn($"[RosmontisVfx] attack hit vfx failed: {e.Message}");
        }
    }
}

[HarmonyPatch(typeof(NTargetManager), nameof(NTargetManager.StartTargeting),
    new[] { typeof(TargetType), typeof(Control), typeof(TargetMode), typeof(Func<bool>), typeof(Func<Node, bool>) })]
internal static class RosmontisAftershockLockPatch
{
    [HarmonyPrefix]
    private static void Prefix(Control control)
    {
        try
        {
            RosmontisCombatVfx.OnStartTargeting(control);
        }
        catch (Exception e)
        {
            Log.Warn($"[RosmontisVfx] targeting lock failed: {e.Message}");
        }
    }
}
