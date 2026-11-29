using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(WhiteStar), nameof(WhiteStar.TryModifyRewards))]
public static class WhiteStarPatch
{
    static void Postfix(WhiteStar __instance, bool __result)
    {
        //TryModifyRewards returns true when WhiteStar added its extra rare card reward (after elite fights)
        if (!__result)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1 });
    }
}
