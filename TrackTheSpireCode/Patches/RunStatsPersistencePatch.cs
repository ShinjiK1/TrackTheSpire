using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using TrackTheSpire.TrackTheSpireCode.Core;

namespace TrackTheSpire.TrackTheSpireCode.Patches;

// Keeps RunStatsLog in step with the game's run lifecycle and save checkpoints.

// Every new or loaded run (singleplayer or multiplayer) goes through here, with the StartTime the game saves the run under
[HarmonyPatch(typeof(RunManager), "InitializeShared")]
public static class RunStartedPatch
{
    // RunManager.State is private. Also used to find the current run for hover tips (StatHoverTip.CategoryToShow).
    internal static readonly Func<RunManager, RunState?> GetState =
        AccessTools.MethodDelegate<Func<RunManager, RunState?>>(AccessTools.PropertyGetter(typeof(RunManager), "State"));

    static void Postfix(RunManager __instance, INetGameService netService, bool shouldSave, long startTime)
    {
        RunStatsLog.StartRun(GetState(__instance), netService.Type, netService.NetId, startTime, shouldSave);
    }
}

// Runs before any BeforeRoomEntered hooks, so every relic trigger in a room lands in that room's record
[HarmonyPatch(typeof(RunState), nameof(RunState.PushRoom))]
public static class RoomPushedPatch
{
    static void Postfix(RunState __instance, AbstractRoom room)
    {
        RunStatsLog.OnRoomPushed(__instance, room);
    }
}

// The game's save checkpoints: entering a room, winning a combat, finishing an event. Called on every player's machine,
// even though only the singleplayer/host machine writes the game's run save.
[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.SaveRun), typeof(AbstractRoom), typeof(bool))]
public static class RunCheckpointPatch
{
    static void Prefix()
    {
        RunStatsLog.SaveCheckpoint();
    }
}

// Both ways a run gets a history entry go through here: ending in-run (win, death, give up) and abandoning a saved run
// from the main menu
[HarmonyPatch(typeof(RunHistoryUtilities), nameof(RunHistoryUtilities.CreateRunHistoryEntry))]
public static class RunEndedPatch
{
    static void Postfix(SerializableRun run)
    {
        RunStatsLog.FinishRun(run.StartTime);
    }
}

// Leaving a run without it ending (save & quit); the stats on disk are what gets loaded next time
[HarmonyPatch(typeof(RunManager), nameof(RunManager.CleanUp))]
public static class RunCleanUpPatch
{
    static void Postfix()
    {
        RunStatsLog.EndSession();
    }
}
