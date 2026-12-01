using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Brimstone), nameof(Brimstone.AfterSideTurnStart))]
public static class BrimstonePatch
{
    static void Prefix(Brimstone __instance, IReadOnlyList<Creature> participants, ICombatState combatState, out (int self, int enemies) __state)
    {
        //Sets __state to the Strength Brimstone gives its owner and the total Strength it gives the enemies this turn.
        __state = (0, 0);
        //Same trigger conditions as Brimstone.AfterSideTurnStart: the start of every one of the owner's turns
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        //Powers can't be applied once combat is ending, or to creatures that can't receive powers (PowerCmd.Apply)
        if (CombatManager.Instance.IsEnding)
        {
            return;
        }
        int selfStrength = __instance.Owner.Creature.CanReceivePowers ? __instance.DynamicVars["SelfStrength"].IntValue : 0;
        //Brimstone gives Strength to every living opponent. Strength doesn't scale in multiplayer, so each one gets the same amount.
        int enemiesGivenStrength = combatState.GetOpponentsOf(__instance.Owner.Creature).Count(c => c.IsAlive && c.CanReceivePowers);
        __state = (selfStrength, enemiesGivenStrength * __instance.DynamicVars["EnemyStrength"].IntValue);
    }

    static void Postfix(Brimstone __instance, (int self, int enemies) __state)
    {
        if (__state.self <= 0 && __state.enemies <= 0)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //RuinedHelmet can double the owner's Strength, but that extra Strength comes from RuinedHelmet so we only count Brimstone's own amount here
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __state.self, __state.enemies });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __state.self, __state.enemies });
    }
}
