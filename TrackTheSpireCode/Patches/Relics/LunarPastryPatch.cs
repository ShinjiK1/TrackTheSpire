using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(LunarPastry), nameof(LunarPastry.AfterSideTurnEnd))]
public static class LunarPastryPatch
{
    static void Postfix(LunarPastry __instance, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //PlayerCmd.GainStars does nothing once combat is ending
        if (CombatManager.Instance.IsEnding)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Stars.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Stars.IntValue });
    }
}
