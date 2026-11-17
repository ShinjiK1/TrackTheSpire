using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//BiiigHug adds a Soot to the draw pile every time its owner shuffles.
//(The game only calls AfterShuffle while combat isn't over or ending, see CardPileCmd.Shuffle.)
[HarmonyPatch(typeof(BiiigHug), nameof(BiiigHug.AfterShuffle))]
public static class BiiigHugPatch
{
    static void Postfix(BiiigHug __instance, Player shuffler)
    {
        if (shuffler != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Generated cards aren't added once combat is no longer in progress (CardPileCmd.AddGeneratedCardsToCombat)
        if (!CombatManager.Instance.IsInProgress)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1 });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { 1 });
    }
}
