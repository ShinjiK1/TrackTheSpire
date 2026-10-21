using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(BookOfFiveRings), nameof(BookOfFiveRings.AfterCardChangedPiles))]
public static class BookOfFiveRingsPatch
{
    public static void Prefix(BookOfFiveRings __instance, out int __state)
    {
        __state = __instance.Owner.Creature.CurrentHp; // Stores previous HP before healing from BookOfFiveRings takes effect.
    }

    static void Postfix(BookOfFiveRings __instance, int __state)
    {
        if (__instance.Owner.NetId != LocalContext.NetId) { return; }
        if (__instance.Owner.Creature.IsDead) { return; }
        int healing = __instance.Owner.Creature.CurrentHp - __state;
        if (healing <= 0) { return; }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { healing });
    }
}
