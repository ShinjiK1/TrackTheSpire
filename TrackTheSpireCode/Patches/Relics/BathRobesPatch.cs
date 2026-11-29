using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//BathRobes heals its owner to full once, at the start of the first boss combat
[HarmonyPatch(typeof(BathRobes), nameof(BathRobes.BeforeCombatStart))]
public static class BathRobesPatch
{
    static void Prefix(BathRobes __instance, out int __state)
    {
        __state = __instance.Owner.Creature.CurrentHp; // Stores previous HP before healing from BathRobes takes effect.
    }

    static void Postfix(BathRobes __instance, int __state)
    {
        if (__instance.Owner.NetId != LocalContext.NetId) { return; }
        if (__instance.Owner.Creature.IsDead) { return; }
        //CreatureCmd.Heal changes the HP before its first await, so the healing has already happened by now
        int healing = __instance.Owner.Creature.CurrentHp - __state;
        if (healing <= 0) { return; }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { healing });
    }
}
