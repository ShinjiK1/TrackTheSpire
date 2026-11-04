using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(ReptileTrinket), nameof(ReptileTrinket.AfterPotionUsed))]
public static class ReptileTrinketPatch
{
    static void Postfix(ReptileTrinket __instance, PotionModel potion)
    {
        if (potion.Owner != __instance.Owner || !CombatManager.Instance.IsInProgress)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Powers can't be applied once combat is ending (PowerCmd.Apply), e.g. if the potion killed the last enemy
        if (CombatManager.Instance.IsEnding)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue });
    }
}
