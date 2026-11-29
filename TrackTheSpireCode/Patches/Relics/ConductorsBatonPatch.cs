using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//ConductorsBaton gives its owner ConductorsBatonPower (the only thing that gives it) after they play their 3rd Melody in a turn,
//which lowers the damage of attacks against them until their next turn (ModifyDamageMultiplicative).
//DamageModifierTracker counts the damage it prevented on each hit by working the hit out again without the relic,
//so this makes the power multiply by 1 while its owner's ConductorsBaton is left out.
[HarmonyPatch(typeof(ConductorsBatonPower), nameof(ConductorsBatonPower.ModifyDamageMultiplicative))]
public static class ConductorsBatonPatch
{
    static void Postfix(ConductorsBatonPower __instance, ref decimal __result)
    {
        if (DamageModifierTracker.ExcludedRelic is ConductorsBaton conductorsBaton && __instance.Owner == conductorsBaton.Owner.Creature)
        {
            __result = 1m;
        }
    }
}
