using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(FakeAnchor), nameof(FakeAnchor.BeforeCombatStart))]
public static class FakeAnchorPatch
{
    static void Prefix(FakeAnchor __instance, out bool __state)
    {
        //Sets __state to whether FakeAnchor's block will be gained, checked before it gains the block
        __state = RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature);
    }

    static void Postfix(FakeAnchor __instance, bool __state)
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
    }
}
