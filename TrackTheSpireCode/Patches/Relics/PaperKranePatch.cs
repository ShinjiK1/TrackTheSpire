using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//PaperKrane lowers the Weak multiplier on attacks against its owner. WeakPower asks it for the multiplier (ModifyWeakMultiplier).
//DamageModifierTracker counts the damage it prevented on each hit by working the hit out again without it,
//so this leaves the multiplier unchanged while it's left out.
[HarmonyPatch(typeof(PaperKrane), nameof(PaperKrane.ModifyWeakMultiplier))]
public static class PaperKranePatch
{
    static void Postfix(PaperKrane __instance, decimal amount, ref decimal __result)
    {
        if (DamageModifierTracker.IsExcluded(__instance))
        {
            __result = amount;
        }
    }
}
