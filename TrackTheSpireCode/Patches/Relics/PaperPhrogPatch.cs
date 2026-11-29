using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//PaperPhrog raises the Vulnerable multiplier on its owner's attacks. VulnerablePower asks it for the multiplier (ModifyVulnerableMultiplier).
//DamageModifierTracker counts the damage it added to each hit by working the hit out again without it,
//so this leaves the multiplier unchanged while it's left out.
[HarmonyPatch(typeof(PaperPhrog), nameof(PaperPhrog.ModifyVulnerableMultiplier))]
public static class PaperPhrogPatch
{
    static void Postfix(PaperPhrog __instance, decimal amount, ref decimal __result)
    {
        if (DamageModifierTracker.IsExcluded(__instance))
        {
            __result = amount;
        }
    }
}
