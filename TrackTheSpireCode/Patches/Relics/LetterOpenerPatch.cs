using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//LetterOpener deals its damage by passing its own DamageVar to CreatureCmd.Damage, so we patch that to get the DamageResults,
//which (unlike comparing the enemies' HP) also include damage absorbed by block and overkill damage.
[HarmonyPatch]
public static class LetterOpenerPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.DamageVarOverloads();
    }

    static void Postfix(DamageVar damageVar, Creature? dealer, ref Task<IEnumerable<DamageResult>> __result)
    {
        LetterOpener? letterOpener = RelicEffectHelpers.FindRelicDealingDamage<LetterOpener>(dealer, damageVar);
        if (letterOpener == null)
        {
            return;
        }
        if (letterOpener.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Damage is dealt over several awaits (hit animations), so wait for it to finish before counting it.
        __result = UpdateStatsAfterDamage(letterOpener, __result);
    }

    private static async Task<IEnumerable<DamageResult>> UpdateStatsAfterDamage(LetterOpener letterOpener, Task<IEnumerable<DamageResult>> damageTask)
    {
        IEnumerable<DamageResult> results = await damageTask;
        int damageDealt = RelicEffectHelpers.DamageDealt(results);
        if (damageDealt > 0)
        {
            RelicStatsCache.UpdateRunStats(letterOpener.Id.Entry, new List<int> { damageDealt });
            RelicStatsCache.UpdateCombatStats(letterOpener.Id.Entry, new List<int> { damageDealt });
        }
        return results;
    }
}
