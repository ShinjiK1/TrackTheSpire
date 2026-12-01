using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//MysticLighter adds damage to its owner's attacks from Enchanted cards (ModifyDamageAdditive). DamageModifierTracker counts the damage it
//added to each hit by working the hit out again without it, so this makes it add nothing while it's left out.
[HarmonyPatch(typeof(MysticLighter), nameof(MysticLighter.ModifyDamageAdditive))]
public static class MysticLighterPatch
{
    static void Postfix(MysticLighter __instance, ref decimal __result)
    {
        if (DamageModifierTracker.IsExcluded(__instance))
        {
            __result = 0m;
        }
    }
}
