using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;
using MegaCrit.Sts2.Core.Runs;
using TrackTheSpire.TrackTheSpireCode.Core;

namespace TrackTheSpire.TrackTheSpireCode.Patches;

// Lets relic hovertips on the run history screen show the stats of the run being viewed (see RelicHoverTipsPatch)

// Every run the screen shows goes through here (private, so named by string), before any of its players are selected
[HarmonyPatch(typeof(NRunHistory), "DisplayRun")]
public static class RunHistoryDisplayRunPatch
{
    static void Prefix(RunHistory history)
    {
        RunHistoryStats.ShowRun(history.StartTime);
    }
}

// Called each time a player is selected, with the new Player that will own every relic the screen shows
[HarmonyPatch(typeof(NRelicHistory), nameof(NRelicHistory.LoadRelics))]
public static class RunHistoryLoadRelicsPatch
{
    static void Prefix(Player player)
    {
        RunHistoryStats.ShowPlayer(player);
    }
}
