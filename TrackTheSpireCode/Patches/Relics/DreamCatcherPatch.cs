using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//The game only asks for rest site heal rewards right after a real rest site heal (HealRestSiteOption.ExecuteRestSiteHeal),
//including heals that copy one (e.g. an event's Rest option)
[HarmonyPatch(typeof(DreamCatcher), nameof(DreamCatcher.TryModifyRestSiteHealRewards))]
public static class DreamCatcherPatch
{
    static void Postfix(DreamCatcher __instance, bool __result)
    {
        //TryModifyRestSiteHealRewards returns true when DreamCatcher added its card reward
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
