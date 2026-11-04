using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//The game only calls AfterModifyingPowerAmountGiven on SneckoSkull when it actually added Poison to a power the player applied.
[HarmonyPatch(typeof(SneckoSkull), nameof(SneckoSkull.AfterModifyingPowerAmountGiven))]
public static class SneckoSkullPatch
{
    static void Postfix(SneckoSkull __instance)
    {
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Same as BagOfMarbles, Poison blocked by Artifact still counts since SneckoSkull still added to it
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Poison.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Poison.IntValue });
    }
}
