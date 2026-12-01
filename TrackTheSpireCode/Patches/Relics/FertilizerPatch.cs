using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Fertilizer), nameof(Fertilizer.AfterCardGeneratedForCombat))]
public static class FertilizerPatch
{
    static void Postfix(Fertilizer __instance, CardModel card, Player? creator)
    {
        //Same trigger conditions as Fertilizer.AfterCardGeneratedForCombat: the owner generated a Sadness
        if (creator != __instance.Owner || card is not Sadness)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Powers can't be applied once combat is ending (PowerCmd.Apply)
        if (CombatManager.Instance.IsEnding)
        {
            return;
        }
        //RuinedHelmet can double this Strength, but that extra Strength comes from RuinedHelmet so we only count Fertilizer's own amount here
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Strength.IntValue });
    }
}
