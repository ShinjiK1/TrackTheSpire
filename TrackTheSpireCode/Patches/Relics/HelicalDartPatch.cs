using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(HelicalDart), nameof(HelicalDart.AfterCardPlayed))]
public static class HelicalDartPatch
{
    static void Postfix(HelicalDart __instance, CardPlay cardPlay)
    {
        //Same trigger conditions as HelicalDart.AfterCardPlayed
        if (cardPlay.Card.Owner != __instance.Owner || !cardPlay.Card.Tags.Contains(CardTag.Shiv))
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Powers can't be applied once combat is ending (PowerCmd.Apply), e.g. if this Shiv killed the last enemy
        if (CombatManager.Instance.IsEnding)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Dexterity.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Dexterity.IntValue });
    }
}
