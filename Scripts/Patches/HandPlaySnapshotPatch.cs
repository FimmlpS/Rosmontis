using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using Rosmontisa.Scripts.Helpers;

namespace Rosmontisa.Scripts.Patches;

[HarmonyPatch(typeof(CardModel), nameof(CardModel.OnPlayWrapper))]
internal static class HandPlaySnapshotPatch
{
    [HarmonyPrefix]
    private static void Prefix(CardModel __instance)
    {
        HandPlaySnapshot.Capture(__instance);
    }
}
