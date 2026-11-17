using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//At the start of every combat, DelicateFrond fills its owner's empty potion slots with random potions, stopping early if a potion
//can't be obtained (PotionCmd.TryToProcure), so we count the potions the owner actually gained.
[HarmonyPatch(typeof(DelicateFrond), nameof(DelicateFrond.BeforeCombatStart))]
public static class DelicateFrondPatch
{
    static void Prefix(DelicateFrond __instance, out int __state)
    {
        //Stores how many potions the owner has before DelicateFrond takes effect.
        __state = __instance.Owner.Potions.Count();
    }

    static void Postfix(DelicateFrond __instance, ref Task __result, int __state)
    {
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //The potions are obtained one at a time over several awaits, so wait for it to finish before counting them.
        __result = UpdateStatsAfterCombatStart(__instance, __result, __state);
    }

    private static async Task UpdateStatsAfterCombatStart(DelicateFrond delicateFrond, Task combatStartTask, int previousPotions)
    {
        await combatStartTask;
        int potionsGained = delicateFrond.Owner.Potions.Count() - previousPotions;
        if (potionsGained <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(delicateFrond.Id.Entry, new List<int> { potionsGained });
    }
}
