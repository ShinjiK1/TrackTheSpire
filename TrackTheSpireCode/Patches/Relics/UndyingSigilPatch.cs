using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//UndyingSigil halves the attack damage its owner takes from enemies whose HP is at or below their Doom (ModifyDamageMultiplicative).
//DamageModifierTracker counts the damage it prevented on each hit by working the hit out again without it, so this makes it multiply
//by 1 while it's left out.
[HarmonyPatch(typeof(UndyingSigil), nameof(UndyingSigil.ModifyDamageMultiplicative))]
public static class UndyingSigilPatch
{
    static void Postfix(UndyingSigil __instance, ref decimal __result)
    {
        if (DamageModifierTracker.IsExcluded(__instance))
        {
            __result = 1m;
        }
    }
}
