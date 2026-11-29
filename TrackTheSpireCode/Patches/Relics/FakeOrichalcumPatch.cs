using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//FakeOrichalcum decides whether to trigger in BeforeSideTurnEndVeryEarly (the player has no block), then gains the block in BeforeSideTurnEnd
//and clears its flag before gaining it, so we check the flag here before the block is gained.
[HarmonyPatch(typeof(FakeOrichalcum), nameof(FakeOrichalcum.BeforeSideTurnEnd))]
public static class FakeOrichalcumPatch
{
    static void Prefix(FakeOrichalcum __instance, bool ____shouldTrigger, out bool __state)
    {
        __state = ____shouldTrigger && RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature);
    }

    static void Postfix(FakeOrichalcum __instance, bool __state)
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
