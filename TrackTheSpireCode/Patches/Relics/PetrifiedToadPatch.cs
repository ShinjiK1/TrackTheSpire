using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//At the start of every combat, PetrifiedToad tries to give its owner a Potion-Shaped Rock. They don't get it if their potion slots are
//full or something stops them obtaining potions (PotionCmd.TryToProcure, e.g. Sozu), so we count the potions they actually gained.
[HarmonyPatch(typeof(PetrifiedToad), nameof(PetrifiedToad.BeforeCombatStartLate))]
public static class PetrifiedToadPatch
{
    static void Prefix(PetrifiedToad __instance, out int __state)
    {
        //Stores how many potions the owner has before PetrifiedToad takes effect.
        __state = __instance.Owner.Potions.Count();
    }

    static void Postfix(PetrifiedToad __instance, ref Task __result, int __state)
    {
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //The potion is obtained after an await, so wait for it before counting it.
        __result = UpdateStatsAfterCombatStart(__instance, __result, __state);
    }

    private static async Task UpdateStatsAfterCombatStart(PetrifiedToad petrifiedToad, Task combatStartTask, int previousPotions)
    {
        await combatStartTask;
        int potionsGained = petrifiedToad.Owner.Potions.Count() - previousPotions;
        if (potionsGained <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(petrifiedToad.Id.Entry, new List<int> { potionsGained });
    }
}
