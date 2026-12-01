using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//MiniatureCannon adds damage to its owner's upgraded attacks (ModifyDamageAdditive). DamageModifierTracker counts the damage it added
//to each hit by working the hit out again without it, so this makes it add nothing while it's left out.
[HarmonyPatch(typeof(MiniatureCannon), nameof(MiniatureCannon.ModifyDamageAdditive))]
public static class MiniatureCannonPatch
{
    static void Postfix(MiniatureCannon __instance, ref decimal __result)
    {
        if (DamageModifierTracker.IsExcluded(__instance))
        {
            __result = 0m;
        }
    }
}
