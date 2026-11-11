<<<<<<< HEAD
﻿using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using TrackTheSpire.TrackTheSpireCode.Core;
=======
﻿using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Saves;
>>>>>>> 5da0d786e143fa738bea5c74d1836c24362a0d8e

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
            RunExtract.Extract();
        }
        catch (Exception e)
        {
            // An exception here would otherwise break the game's own startup or profile switch
            MainFile.Logger.Warn($"Failed to load pick rate stats: {e}");
        }
    }
}
