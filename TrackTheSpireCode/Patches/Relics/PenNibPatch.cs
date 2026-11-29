using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//PenNib doubles the damage of every hit of its owner's 10th attack (ModifyDamageMultiplicative). DamageModifierTracker counts the damage
//it added to each hit by working the hit out again without it, so this makes it multiply by 1 while it's left out.
[HarmonyPatch(typeof(PenNib), nameof(PenNib.ModifyDamageMultiplicative))]
public static class PenNibPatch
{
    static void Postfix(PenNib __instance, ref decimal __result)
    {
        if (DamageModifierTracker.IsExcluded(__instance))
        {
            __result = 1m;
        }
    }
}
