using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//PumpkinCandle raises its owner's max energy while it's lit (KindleCount > 0), which is given at the start of every turn
//(see RelicEffectHelpers.TurnStartEnergyMethods)
[HarmonyPatch]
public static class PumpkinCandleEnergyPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.TurnStartEnergyMethods();
    }

    static void Prefix(Player ____player)
    {
        RelicEffectHelpers.TrackMaxEnergyRelic<PumpkinCandle>(____player);
    }
}

//The Kindle rest site option is the only way to rekindle PumpkinCandle (PumpkinCandle also lights itself when obtained,
//which isn't counted as a rekindle).
[HarmonyPatch(typeof(KindleRestSiteOption), nameof(KindleRestSiteOption.OnSelect))]
public static class PumpkinCandleRekindlePatch
{
    //RestSiteOption.Owner is protected, so it's read through a delegate
    private static readonly Func<RestSiteOption, Player> GetOwner =
        AccessTools.MethodDelegate<Func<RestSiteOption, Player>>(AccessTools.PropertyGetter(typeof(RestSiteOption), "Owner"));

    static void Postfix(KindleRestSiteOption __instance)
    {
        PumpkinCandle? pumpkinCandle = GetOwner(__instance).GetRelic<PumpkinCandle>();
        if (pumpkinCandle == null)
        {
            return;
        }
        if (pumpkinCandle.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(pumpkinCandle.Id.Entry, new List<int> { 0, 1 });
    }
}
