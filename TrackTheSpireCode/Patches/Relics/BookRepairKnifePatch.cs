using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(BookRepairKnife), nameof(BookRepairKnife.AfterDiedToDoom))]
public static class BookRepairKnifePatch
{
    public static void Prefix(BookRepairKnife __instance, out int __state)
    {
        __state = __instance.Owner.Creature.CurrentHp; // Stores previous HP before healing from BookRepairKnife takes effect.
    }

    static void Postfix(BookRepairKnife __instance, int __state)
    {
        if (__instance.Owner.NetId != LocalContext.NetId) { return; }
        if (__instance.Owner.Creature.IsDead) { return; }
        int healing = __instance.Owner.Creature.CurrentHp - __state;
        if (healing <= 0) { return; }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { healing });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { healing });
    }
}
