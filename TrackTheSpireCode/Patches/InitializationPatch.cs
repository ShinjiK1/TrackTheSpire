using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace TrackTheSpire.TrackTheSpireCode.Patches;

// Pick rate stats come from the current save profile's runs and are saved in that profile's TrackTheSpire folder, so
// they're rebuilt whenever the game picks a profile: at startup (after ModelDb is ready, which the Populate methods need)
// and when the player switches profiles from the main menu.
[HarmonyPatch]
public static class InitializationPatch
{
    public static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(SaveManager), nameof(SaveManager.InitProfileId));
        yield return AccessTools.Method(typeof(SaveManager), nameof(SaveManager.SwitchProfileId));
    }

    [HarmonyPostfix]
    public static void AfterProfileSet()
    {
        try
        {
            RunExtract.Reset();
            RunExtract.CardPopulate();
            RunExtract.RelicPopulate();
            RunExtract.EventPopulate();
            RunExtract.CharacterPopulate();
            RunExtract.EncounterPopulate();
            RunExtract.Extract();
        }
        catch (Exception e)
        {
            // An exception here would otherwise break the game's own startup or profile switch
            MainFile.Logger.Warn($"Failed to load pick rate stats: {e}");
        }
    }
}

// Adds each run to the pick rate stats as it ends, the way the relic stats are saved at the end of a run (RunEndedPatch).
// Every run history entry is saved through here, both for runs ending in-run (win, death, give up) and for runs abandoned
// from the main menu. The game saves it inside a save batch, so its .run file may not be written yet; the run's stats
// come from the same JSON instead.
[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.SaveRunHistory))]
public static class RunHistorySavedPatch
{
    static void Postfix(RunHistory history)
    {
        try
        {
            RunExtract.AddFinishedRun(JsonSerializationUtility.ToJson(history));
            MainFile.Logger.Info($"Added run {history.StartTime} to the pick rate stats");
        }
        catch (Exception e)
        {
            // An exception here would otherwise break the game's end of run
            MainFile.Logger.Warn($"Failed to add run {history.StartTime} to the pick rate stats: {e}");
        }
    }
}
