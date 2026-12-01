using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//ChemicalX adds to the X value of every X cost card its owner plays (ModifyXValue), and flashes in BeforeCardPlayed whenever
//such a card is played, so that's where we count it.
[HarmonyPatch(typeof(ChemicalX), nameof(ChemicalX.BeforeCardPlayed))]
public static class ChemicalXPatch
{
    static void Postfix(ChemicalX __instance, CardPlay cardPlay)
    {
        //Same trigger conditions as ChemicalX.BeforeCardPlayed: the owner played an X energy or X star cost card
        if (cardPlay.Card.Owner != __instance.Owner)
        {
            return;
        }
        if (!cardPlay.Card.EnergyCost.CostsX && !cardPlay.Card.HasStarCostX)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars["Increase"].IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars["Increase"].IntValue });
    }
}
