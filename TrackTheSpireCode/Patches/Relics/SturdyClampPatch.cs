using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//The game only calls AfterPreventingBlockClear on the first model that stopped the block from being cleared,
//so if something else (e.g. Barricade) kept the block instead, SturdyClamp didn't do anything.
[HarmonyPatch(typeof(SturdyClamp), nameof(SturdyClamp.AfterPreventingBlockClear))]
public static class SturdyClampPatch
{
    static void Prefix(SturdyClamp __instance, AbstractModel preventer, Creature creature, out int __state)
    {
        //Sets __state to the block SturdyClamp keeps, before it removes anything over its limit.
        __state = 0;
        //Same trigger conditions as SturdyClamp.AfterPreventingBlockClear
        if (preventer != __instance || creature != __instance.Owner.Creature)
        {
            return;
        }
        __state = Math.Min(creature.Block, __instance.DynamicVars.Block.IntValue);
    }

    static void Postfix(SturdyClamp __instance, int __state)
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
