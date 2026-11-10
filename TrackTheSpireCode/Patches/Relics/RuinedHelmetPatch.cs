using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//RuinedHelmet doubles the first Strength the player gains each combat. The game asks every model to modify the power amount (TryModifyPowerAmountReceived),
//then calls AfterModifyingPowerAmountReceived only on the models that changed it, once the power has actually been applied.
//So we work out the extra Strength in the first patch, and only count it once the second confirms it was used.
[HarmonyPatch(typeof(RuinedHelmet), nameof(RuinedHelmet.TryModifyPowerAmountReceived))]
public static class RuinedHelmetModifyPatch
{
    //Extra Strength from RuinedHelmet's most recent TryModifyPowerAmountReceived call that doubled it
    public static int PendingExtraStrength;

    static void Postfix(RuinedHelmet __instance, decimal amount, bool __result)
    {
        //Returns true when RuinedHelmet doubled the Strength
        if (!__result)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Power amounts are rounded down when they're applied (PowerCmd), so only count the extra Strength that's actually gained
        PendingExtraStrength = (int)(amount * 2m) - (int)amount;
    }
}

[HarmonyPatch(typeof(RuinedHelmet), nameof(RuinedHelmet.AfterModifyingPowerAmountReceived))]
public static class RuinedHelmetPatch
{
    static void Postfix(RuinedHelmet __instance)
    {
        int extraStrength = RuinedHelmetModifyPatch.PendingExtraStrength;
        RuinedHelmetModifyPatch.PendingExtraStrength = 0;
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        if (extraStrength <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { extraStrength });
    }
}
