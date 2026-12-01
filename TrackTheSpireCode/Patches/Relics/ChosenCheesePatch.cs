using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//ChosenCheese raises its owner's max HP after every combat (CreatureCmd.GainMaxHp can't be blocked)
[HarmonyPatch(typeof(ChosenCheese), nameof(ChosenCheese.AfterCombatEnd))]
public static class ChosenCheesePatch
{
    static void Postfix(ChosenCheese __instance)
    {
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.MaxHp.IntValue });
    }
}
