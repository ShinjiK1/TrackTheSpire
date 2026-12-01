using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//The game only calls AfterShuffle while combat isn't over or ending (CardPileCmd.Shuffle)
[HarmonyPatch(typeof(WhittlingKnife), nameof(WhittlingKnife.AfterShuffle))]
public static class WhittlingKnifePatch
{
    static void Postfix(WhittlingKnife __instance, Player shuffler)
    {
        if (shuffler != __instance.Owner)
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
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars["AimPower"].IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars["AimPower"].IntValue });
    }
}
