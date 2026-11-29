using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//ForgottenSoul deals its damage by passing its own DamageVar to CreatureCmd.Damage, so we patch that to get the DamageResults,
//which (unlike comparing the enemies' HP) also include damage absorbed by block and overkill damage.
[HarmonyPatch]
public static class ForgottenSoulPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.DamageVarOverloads();
    }

    static void Postfix(DamageVar damageVar, Creature? dealer, ref Task<IEnumerable<DamageResult>> __result)
    {
        RelicEffectHelpers.TrackRelicDamage<ForgottenSoul>(damageVar, dealer, ref __result);
    }
}
