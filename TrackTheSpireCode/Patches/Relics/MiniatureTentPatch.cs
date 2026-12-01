using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;
using TrackTheSpire.TrackTheSpireCode.Core;

//Normally choosing a rest site option disables the rest. After each option a player successfully takes, the game asks
//ShouldDisableRemainingRestSiteOptions (RestSiteSynchronizer.ChooseOption), and MiniatureTent is the only thing that answers no.
//Each option after the first one taken at a rest site was only possible because of MiniatureTent.
[HarmonyPatch(typeof(MiniatureTent), nameof(MiniatureTent.ShouldDisableRemainingRestSiteOptions))]
public static class MiniatureTentPatch
{
    static void Postfix(MiniatureTent __instance, Player player, bool __result)
    {
        //MiniatureTent only keeps its owner's options enabled
        if (__result || player != __instance.Owner)
        {
            return;
        }
        if (player.NetId != LocalContext.NetId)
        {
            return;
        }
        //The option just taken has already been added to this rest site's history, so this counts it too.
        //The history entry is made when the room is entered, so reloading a rest site starts it again.
        PlayerMapPointHistoryEntry? historyEntry = player.RunState.CurrentMapPointHistoryEntry?.GetEntry(player.NetId);
        if (historyEntry == null || historyEntry.RestSiteChoices.Count <= 1)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1 });
    }
}
