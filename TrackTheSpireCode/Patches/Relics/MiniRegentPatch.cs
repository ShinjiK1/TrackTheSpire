using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(MiniRegent), nameof(MiniRegent.AfterStarsSpent))]
public static class MiniRegentPatch
{
    static void Prefix(MiniRegent __instance, Player spender, bool ____usedThisTurn, out bool __state)
    {
        //Sets __state to whether MiniRegent will give Strength. Its used flag is set as soon as it triggers, so check it here.
        //Same trigger conditions as MiniRegent.AfterStarsSpent (only the first time stars are spent each turn).
        //Powers can't be applied once combat is ending (PowerCmd.Apply).
        __state = spender == __instance.Owner && !____usedThisTurn && !CombatManager.Instance.IsEnding;
    }

    static void Postfix(MiniRegent __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //RuinedHelmet can double this Strength, but that extra Strength comes from RuinedHelmet so we only count MiniRegent's own amount here
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue });
    }
}
