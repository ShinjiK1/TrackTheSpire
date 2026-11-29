using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(MightyWings), nameof(MightyWings.AfterDamageGiven))]
public static class MightyWingsPatch
{
    static void Prefix(MightyWings __instance, Creature? dealer, DamageResult result, ValueProp props, out bool __state)
    {
        //Same trigger conditions as MightyWings.AfterDamageGiven (its owner or Osty dealt at least the threshold in one attack hit), checked before the Strength is applied.
        //Powers can't be applied once combat is ending (PowerCmd.Apply), e.g. if this hit killed the last enemy.
        __state = props.IsPoweredAttack() && dealer != null && (dealer == __instance.Owner.Creature || dealer == __instance.Owner.Osty)
            && result.TotalDamage >= __instance.DynamicVars["DamageThreshold"].BaseValue
            && !CombatManager.Instance.IsEnding;
    }

    static void Postfix(MightyWings __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //RuinedHelmet can double this Strength, but that extra Strength comes from RuinedHelmet so we only count MightyWings' own amount here
        int strength = __instance.DynamicVars["StrengthPower"].IntValue;
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { strength });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { strength });
    }
}
