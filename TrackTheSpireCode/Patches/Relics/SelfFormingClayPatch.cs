using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//SelfFormingClay only applies SelfFormingClayPower, which gives the block at the start of the next turn (and nothing else applies that power).
//So we patch the power to only count block that was actually gained, e.g. not when the combat ended before the next turn.
[HarmonyPatch(typeof(SelfFormingClayPower), nameof(SelfFormingClayPower.AfterBlockCleared))]
public static class SelfFormingClayPatch
{
    static void Prefix(SelfFormingClayPower __instance, Creature creature, out int __state)
    {
        //Sets __state to the block the power will give, or 0 if it won't trigger
        __state = 0;
        if (creature != __instance.Owner)
        {
            return;
        }
        if (!RelicEffectHelpers.CanGainBlock(creature))
        {
            return;
        }
        __state = __instance.Amount;
    }

    static void Postfix(SelfFormingClayPower __instance, int __state)
    {
        if (__state <= 0)
        {
            return;
        }
        SelfFormingClay? selfFormingClay = __instance.Owner.Player?.GetRelic<SelfFormingClay>();
        if (selfFormingClay == null)
        {
            return;
        }
        if (selfFormingClay.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(selfFormingClay.Id.Entry, new List<int> { __state });
        RelicStatsCache.UpdateCombatStats(selfFormingClay.Id.Entry, new List<int> { __state });
    }
}
