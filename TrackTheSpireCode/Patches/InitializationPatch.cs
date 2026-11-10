using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using TrackTheSpire.TrackTheSpireCode.Core;

namespace TrackTheSpire.TrackTheSpireCode.Patches;

[HarmonyPatch(typeof(OneTimeInitialization), nameof(OneTimeInitialization.ExecuteEssential))]
public static class InitializationPatch
{
    [HarmonyPostfix]
    public static void AfterExecuteEssential()
    {
        RunExtract.CardPopulate();
        RunExtract.RelicPopulate();
        RunExtract.EventPopulate();
        RunExtract.Extract();
    }
    
    
}