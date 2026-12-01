using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(BathTowel), nameof(BathTowel.AfterPlayerTurnStartLate))]
public static class BathTowelPatch
{
    static void Prefix(BathTowel __instance, out int __state)
    {
        __state = __instance.Owner.Creature.CurrentHp; // Stores previous HP before healing from BathTowel takes effect.
    }

    static void Postfix(BathTowel __instance, int __state)
    {
        if (__instance.Owner.NetId != LocalContext.NetId) { return; }
        if (__instance.Owner.Creature.IsDead) { return; }
        //CreatureCmd.Heal changes the HP before its first await, so the healing has already happened by now.
        //Comparing HP also leaves out healing past max HP.
        int healing = __instance.Owner.Creature.CurrentHp - __state;
        if (healing <= 0) { return; }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { healing });
    }
}
