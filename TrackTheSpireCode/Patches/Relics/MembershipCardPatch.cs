using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;

//MerchantDiscountPatch counts the gold MembershipCard saves by working the price out again without it, so this makes it leave the price
//unchanged while it's left out.
[HarmonyPatch(typeof(MembershipCard), nameof(MembershipCard.ModifyMerchantPrice))]
public static class MembershipCardPatch
{
    static void Postfix(MembershipCard __instance, decimal originalPrice, ref decimal __result)
    {
        if (MerchantDiscountPatch.IsExcluded(__instance))
        {
            __result = originalPrice;
        }
    }
}
