using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using TrackTheSpire.TrackTheSpireCode.Core;

//Unlike the other damage relics, CharonsAshes passes its damage as a plain number instead of its DamageVar, so we can't tell its damage apart by the DamageVar.
//Instead, CharonsAshesPatch marks CharonsAshes as dealing damage while its hook runs, and the next CreatureCmd.Damage call it makes picks up the mark.
[HarmonyPatch(typeof(CharonsAshes), nameof(CharonsAshes.AfterCardExhausted))]
public static class CharonsAshesPatch
{
    //The CharonsAshes whose damage the next CreatureCmd.Damage call is, or null if CharonsAshes isn't dealing damage right now
    public static CharonsAshes? DealingDamage;

    static void Prefix(CharonsAshes __instance, CardModel card, out CharonsAshes? __state)
    {
        //Stores the previous mark, so it can be restored if this hook runs while another CharonsAshes hook is still dealing its damage
        __state = DealingDamage;
        //Same trigger condition as CharonsAshes.AfterCardExhausted
        if (card.Owner != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        DealingDamage = __instance;
    }

    static void Postfix(CharonsAshes? __state)
    {
        //CharonsAshes calls CreatureCmd.Damage before its first await, so the damage call has already picked up the mark by now
        DealingDamage = __state;
    }
}

[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage), typeof(PlayerChoiceContext), typeof(IEnumerable<Creature>), typeof(decimal), typeof(ValueProp), typeof(Creature))]
public static class CharonsAshesDamagePatch
{
    static void Postfix(Creature dealer, ref Task<IEnumerable<DamageResult>> __result)
    {
        CharonsAshes? charonsAshes = CharonsAshesPatch.DealingDamage;
        if (charonsAshes == null || dealer != charonsAshes.Owner.Creature)
        {
            return;
        }
        //Only the first damage call while the mark is set is CharonsAshes' own
        CharonsAshesPatch.DealingDamage = null;
        //Damage is dealt over several awaits (hit animations), so wait for it to finish before counting it.
        __result = UpdateStatsAfterDamage(charonsAshes, __result);
    }

    private static async Task<IEnumerable<DamageResult>> UpdateStatsAfterDamage(CharonsAshes charonsAshes, Task<IEnumerable<DamageResult>> damageTask)
    {
        IEnumerable<DamageResult> results = await damageTask;
        int damageDealt = RelicEffectHelpers.DamageDealt(results);
        if (damageDealt > 0)
        {
            RelicStatsCache.UpdateRunStats(charonsAshes.Id.Entry, new List<int> { damageDealt });
            RelicStatsCache.UpdateCombatStats(charonsAshes.Id.Entry, new List<int> { damageDealt });
        }
        return results;
    }
}
