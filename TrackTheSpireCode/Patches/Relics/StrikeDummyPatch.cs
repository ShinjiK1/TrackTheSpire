using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//StrikeDummy adds damage to its owner's Strikes (ModifyDamageAdditive). DamageModifierTracker counts the damage it added to each hit
//by working the hit out again without it, so this makes it add nothing while it's left out.
[HarmonyPatch(typeof(StrikeDummy), nameof(StrikeDummy.ModifyDamageAdditive))]
public static class StrikeDummyPatch
{
    static void Postfix(StrikeDummy __instance, ref decimal __result)
    {
        if (DamageModifierTracker.IsExcluded(__instance))
        {
            __result = 0m;
        }
    }
}
