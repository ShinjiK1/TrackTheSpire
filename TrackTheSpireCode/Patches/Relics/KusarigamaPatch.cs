using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//Kusarigama deals its damage by passing its own DamageVar to CreatureCmd.Damage, so we patch that to get the DamageResults,
//which (unlike comparing the enemies' HP) also include damage absorbed by block and overkill damage.
[HarmonyPatch]
public static class KusarigamaPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.DamageVarOverloads();
    }

    static void Postfix(DamageVar damageVar, Creature? dealer, ref Task<IEnumerable<DamageResult>> __result)
    {
        Kusarigama? kusarigama = RelicEffectHelpers.FindRelicDealingDamage<Kusarigama>(dealer, damageVar);
        if (kusarigama == null)
        {
            return;
        }
        if (kusarigama.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Damage is dealt over several awaits (hit animations), so wait for it to finish before counting it.
        __result = UpdateStatsAfterDamage(kusarigama, __result);
    }

    private static async Task<IEnumerable<DamageResult>> UpdateStatsAfterDamage(Kusarigama kusarigama, Task<IEnumerable<DamageResult>> damageTask)
    {
        IEnumerable<DamageResult> results = await damageTask;
        int damageDealt = RelicEffectHelpers.DamageDealt(results);
        if (damageDealt > 0)
        {
            RelicStatsCache.UpdateRunStats(kusarigama.Id.Entry, new List<int> { damageDealt });
            RelicStatsCache.UpdateCombatStats(kusarigama.Id.Entry, new List<int> { damageDealt });
        }
        return results;
    }
}
