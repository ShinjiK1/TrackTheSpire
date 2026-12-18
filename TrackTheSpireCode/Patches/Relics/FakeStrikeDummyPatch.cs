using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//FakeStrikeDummy adds damage to its owner's Strikes (ModifyDamageAdditive). DamageModifierTracker counts the damage it added to each hit
//by working the hit out again without it, so this makes it add nothing while it's left out.
[HarmonyPatch(typeof(FakeStrikeDummy), nameof(FakeStrikeDummy.ModifyDamageAdditive))]
public static class FakeStrikeDummyPatch
{
    static void Postfix(FakeStrikeDummy __instance, ref decimal __result)
    {
        if (DamageModifierTracker.IsExcluded(__instance))
        {
            __result = 0m;
        }
    }
}
