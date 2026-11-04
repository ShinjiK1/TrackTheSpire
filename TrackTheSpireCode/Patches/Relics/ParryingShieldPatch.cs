using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//ParryingShield deals its damage by passing its own DamageVar to CreatureCmd.Damage, so we patch that to get the DamageResults,
//which (unlike comparing the enemies' HP) also include damage absorbed by block and overkill damage.
[HarmonyPatch]
public static class ParryingShieldPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.DamageVarOverloads();
    }

    static void Postfix(DamageVar damageVar, Creature? dealer, ref Task<IEnumerable<DamageResult>> __result)
    {
        ParryingShield? parryingShield = RelicEffectHelpers.FindRelicDealingDamage<ParryingShield>(dealer, damageVar);
        if (parryingShield == null)
        {
            return;
        }
        if (parryingShield.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Damage is dealt over several awaits (hit animations), so wait for it to finish before counting it.
        __result = UpdateStatsAfterDamage(parryingShield, __result);
    }

    private static async Task<IEnumerable<DamageResult>> UpdateStatsAfterDamage(ParryingShield parryingShield, Task<IEnumerable<DamageResult>> damageTask)
    {
        IEnumerable<DamageResult> results = await damageTask;
        int damageDealt = RelicEffectHelpers.DamageDealt(results);
        if (damageDealt > 0)
        {
            RelicStatsCache.UpdateRunStats(parryingShield.Id.Entry, new List<int> { damageDealt });
            RelicStatsCache.UpdateCombatStats(parryingShield.Id.Entry, new List<int> { damageDealt });
        }
        return results;
    }
}
