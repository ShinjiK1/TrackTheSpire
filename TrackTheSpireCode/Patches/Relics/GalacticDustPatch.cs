using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(GalacticDust), nameof(GalacticDust.AfterStarsSpent))]
public static class GalacticDustPatch
{
    static void Prefix(GalacticDust __instance, int amount, Player spender, out int __state)
    {
        //Sets __state to the block GalacticDust will give for these stars, or 0 if it won't trigger.
        __state = 0;
        if (spender != __instance.Owner)
        {
            return;
        }
        //Same as GalacticDust.AfterStarsSpent: one lot of block for every full set of stars spent (the stars spent carry over between combats)
        int starsSpent = __instance.StarsSpent + amount;
        int starsNeeded = __instance.DynamicVars.Stars.IntValue;
        if (starsSpent < starsNeeded)
        {
            return;
        }
        if (!RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature))
        {
            return;
        }
        __state = starsSpent / starsNeeded * __instance.DynamicVars.Block.IntValue;
    }

    static void Postfix(GalacticDust __instance, int __state)
    {
        if (__state <= 0)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __state });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __state });
    }
}
