using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//BrilliantScarf makes the card its owner plays at a set number of cards per turn free, by setting its cost to 0 after every
//other cost modifier (TryModifyEnergyCostInCombatLate). Its energy saved is what the card would have cost without that.

//CardModel.SpendResources is where a played card's energy is spent, so the energy saved is the difference between what it spends
//and what it would have spent with BrilliantScarf ignored.
[HarmonyPatch(typeof(CardModel), nameof(CardModel.SpendResources))]
public static class BrilliantScarfPatch
{
    static void Prefix(CardModel __instance)
    {
        BrilliantScarf? brilliantScarf = __instance.Owner.GetRelic<BrilliantScarf>();
        if (brilliantScarf == null)
        {
            return;
        }
        if (brilliantScarf.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //X cost cards always spend all of the owner's energy, so BrilliantScarf doesn't change what they spend
        int energySpent = __instance.EnergyCost.GetAmountToSpend();
        int energyWithoutScarf;
        BrilliantScarfCostPatch.IgnoreScarf = true;
        try
        {
            energyWithoutScarf = __instance.EnergyCost.GetAmountToSpend();
        }
        finally
        {
            BrilliantScarfCostPatch.IgnoreScarf = false;
        }
        int energySaved = energyWithoutScarf - energySpent;
        if (energySaved <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(brilliantScarf.Id.Entry, new List<int> { energySaved });
        RelicStatsCache.UpdateCombatStats(brilliantScarf.Id.Entry, new List<int> { energySaved });
    }
}

//Lets BrilliantScarfPatch work out a card's cost as if BrilliantScarf weren't there: while IgnoreScarf is set, BrilliantScarf leaves
//energy costs unchanged, the same as when it doesn't apply to a card
[HarmonyPatch(typeof(BrilliantScarf), nameof(BrilliantScarf.TryModifyEnergyCostInCombatLate))]
public static class BrilliantScarfCostPatch
{
    internal static bool IgnoreScarf;

    static bool Prefix(decimal originalCost, ref decimal modifiedCost, ref bool __result)
    {
        if (!IgnoreScarf)
        {
            return true;
        }
        modifiedCost = originalCost;
        __result = false;
        return false;
    }
}
