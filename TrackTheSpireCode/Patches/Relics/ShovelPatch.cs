using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//Shovel adds the Dig option to its owner's rest sites, and Dig is only added by Shovel. Digging always obtains a relic.
[HarmonyPatch(typeof(DigRestSiteOption), nameof(DigRestSiteOption.OnSelect))]
public static class ShovelPatch
{
    //RestSiteOption.Owner is protected, so it's read through a delegate
    private static readonly Func<RestSiteOption, Player> GetOwner =
        AccessTools.MethodDelegate<Func<RestSiteOption, Player>>(AccessTools.PropertyGetter(typeof(RestSiteOption), "Owner"));

    static void Postfix(DigRestSiteOption __instance)
    {
        Player owner = GetOwner(__instance);
        if (owner.NetId != LocalContext.NetId)
        {
            return;
        }
        Shovel? shovel = owner.GetRelic<Shovel>();
        if (shovel == null)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(shovel.Id.Entry, new List<int> { 1 });
    }
}
