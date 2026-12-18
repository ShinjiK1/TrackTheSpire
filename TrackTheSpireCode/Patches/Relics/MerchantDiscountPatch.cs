using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//MembershipCard and TheCourier lower the merchant's prices. The gold each one saves on a purchase is how much more it would have cost
//without that relic. Like the relics DamageModifierTracker tracks, each relic is compared on its own, so with both relics each one only
//counts what it took off the price the other had already lowered.

//Every purchase from a merchant goes through this
[HarmonyPatch(typeof(MerchantEntry), nameof(MerchantEntry.OnTryPurchaseUnsynchronized))]
public static class MerchantDiscountPatch
{
    //The relic being left out of the price that's being worked out right now, if any
    private static RelicModel? _excludedRelic;

    internal static bool IsExcluded(RelicModel relic)
    {
        return ReferenceEquals(_excludedRelic, relic);
    }

    static void Prefix(MerchantEntry __instance, bool ignoreCost, out List<(RelicModel relic, int goldSaved)>? __state)
    {
        //Stores the gold each relic will save if the purchase goes through, or null if there's nothing to count.
        //The price has to be checked now: once bought, the entry is emptied or restocked with something else, and buying a MembershipCard
        //lowers prices straight after its own full price is paid.
        __state = null;
        if (__instance.Player.NetId != LocalContext.NetId)
        {
            return;
        }
        //Nothing is paid, so nothing is saved (LordsParasol)
        if (ignoreCost)
        {
            return;
        }
        int cost = __instance.Cost;
        __state = __instance.Player.Relics.Where(relic => relic is MembershipCard or TheCourier)
            .Select(relic => (relic, CostWithout(__instance, relic) - cost))
            .ToList();
    }

    static void Postfix(List<(RelicModel relic, int goldSaved)>? __state, ref Task<bool> __result)
    {
        if (__state == null || __state.Count <= 0)
        {
            return;
        }
        //Buying something can wait on the player (e.g. picking a card to remove) and can still fail or be cancelled
        __result = UpdateStatsAfterPurchase(__state, __result);
    }

    private static async Task<bool> UpdateStatsAfterPurchase(List<(RelicModel relic, int goldSaved)> savings, Task<bool> purchaseTask)
    {
        bool success = await purchaseTask;
        if (!success)
        {
            return success;
        }
        foreach ((RelicModel relic, int goldSaved) in savings)
        {
            if (goldSaved <= 0)
            {
                continue;
            }
            //TheCourier's run stats are { gold saved, items restocked }
            RelicStatsCache.UpdateRunStats(relic.Id.Entry, relic is TheCourier ? new List<int> { goldSaved, 0 } : new List<int> { goldSaved });
        }
        return success;
    }

    private static int CostWithout(MerchantEntry entry, RelicModel relic)
    {
        _excludedRelic = relic;
        try
        {
            return entry.Cost;
        }
        finally
        {
            _excludedRelic = null;
        }
    }
}
