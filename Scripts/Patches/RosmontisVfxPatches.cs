using System;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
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

[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom._Ready))]
internal static class RosmontisCombatRoomPrewarmPatch
{
    [HarmonyPostfix]
    private static void Postfix(NCombatRoom __instance)
    {
        try
        {
            if (__instance.Mode != CombatRoomMode.ActiveCombat)
            {
                return;
            }
            if (!__instance.CreatureNodes.Any(n => n != null && GodotObject.IsInstanceValid(n) && RosmontisCombatVfx.IsRosmontis(n.Entity)))
            {
                return;
            }
            RosmontisCombatVfx.PrewarmForCombat(__instance);
        }
        catch (Exception e)
        {
            Log.Warn($"[RosmontisVfx] prewarm failed: {e.Message}");
        }
    }
}
