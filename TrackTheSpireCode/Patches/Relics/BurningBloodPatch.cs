using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(BurningBlood), nameof(BurningBlood.AfterCombatVictory))]
public static class BurningBloodPatch
{
    public static void Prefix(BurningBlood __instance, out int __state)
    {
        __state = __instance.Owner.Creature.CurrentHp; // Stores previous HP before healing from BurningBlood takes effect.
    }

    static void Postfix(BurningBlood __instance, int __state)
    {
        if (__instance.Owner.Creature.IsDead) { return; }
        int healing = __instance.Owner.Creature.CurrentHp - __state;
        if (healing <= 0) { return; }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { healing });
    }
}