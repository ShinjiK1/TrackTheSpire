using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//MerchantDiscountPatch counts the gold TheCourier saves by working the price out again without it, so this makes it leave the price
//unchanged while it's left out.
[HarmonyPatch(typeof(TheCourier), nameof(TheCourier.ModifyMerchantPrice))]
public static class TheCourierPricePatch
{
    static void Postfix(TheCourier __instance, decimal originalPrice, ref decimal __result)
    {
        if (MerchantDiscountPatch.IsExcluded(__instance))
        {
            __result = originalPrice;
        }
    }
}

//The game only asks this right after something is bought from the merchant, and restocks it straight away if the answer is yes
[HarmonyPatch(typeof(TheCourier), nameof(TheCourier.ShouldRefillMerchantEntry))]
public static class TheCourierRestockPatch
{
    static void Postfix(TheCourier __instance, MerchantEntry entry, bool __result)
    {
        if (!__result)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //TheCourier says yes for everything, but only these are actually restocked (e.g. card removal isn't)
        if (entry is not (MerchantCardEntry or MerchantRelicEntry or MerchantPotionEntry))
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 0, 1 });
    }
}
