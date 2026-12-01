using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(BlackStar), nameof(BlackStar.TryModifyRewards))]
public static class BlackStarPatch
{
    static void Postfix(BlackStar __instance, bool __result)
    {
        //TryModifyRewards returns true when BlackStar added its extra relic reward (after elite fights)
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
