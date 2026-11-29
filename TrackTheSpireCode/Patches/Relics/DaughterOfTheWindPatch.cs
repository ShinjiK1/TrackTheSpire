using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(DaughterOfTheWind), nameof(DaughterOfTheWind.AfterCardPlayed))]
public static class DaughterOfTheWindPatch
{
    static void Prefix(DaughterOfTheWind __instance, CardPlay cardPlay, out bool __state)
    {
        //Same trigger conditions as DaughterOfTheWind.AfterCardPlayed (its owner played an Attack), checked before the block is gained.
        //No block is gained once combat is ending, e.g. if this attack killed the last enemy.
        __state = cardPlay.Card.Type == CardType.Attack && cardPlay.Card.Owner == __instance.Owner && RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature);
    }

    static void Postfix(DaughterOfTheWind __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue });
    }
}
