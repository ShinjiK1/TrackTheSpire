using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using TrackTheSpire.TrackTheSpireCode.Core;

//PhilosophersStone raises its owner's max energy, which is given at the start of every turn (see RelicEffectHelpers.TurnStartEnergyMethods)
[HarmonyPatch]
public static class PhilosophersStoneEnergyPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.TurnStartEnergyMethods();
    }

    static void Prefix(Player ____player)
    {
        RelicEffectHelpers.TrackMaxEnergyRelic<PhilosophersStone>(____player);
    }
}

//Its downside: PhilosophersStone gives Strength to every living enemy when a fight starts (AfterRoomEntered), and to every enemy
//that joins the fight later (AfterCreatureAddedToCombat). Strength doesn't scale in multiplayer, so each enemy gets the same amount.
//The fight is set up (which resets the combat stats) before AfterRoomEntered runs (CombatRoom), so this counts towards the combat stats too.
[HarmonyPatch(typeof(PhilosophersStone), nameof(PhilosophersStone.AfterRoomEntered))]
public static class PhilosophersStoneFightStartPatch
{
    static void Prefix(PhilosophersStone __instance, AbstractRoom room, out int __state)
    {
        //Sets __state to the total Strength PhilosophersStone gives the enemies.
        __state = 0;
        //Same trigger conditions as PhilosophersStone.AfterRoomEntered
        if (room is not CombatRoom)
        {
            return;
        }
        //Powers can't be applied once combat is ending, or to creatures that can't receive powers (PowerCmd.Apply)
        ICombatState? combatState = __instance.Owner.Creature.CombatState;
        if (combatState == null || CombatManager.Instance.IsEnding)
        {
            return;
        }
        int enemiesGivenStrength = combatState.GetOpponentsOf(__instance.Owner.Creature).Count(c => c.IsAlive && c.CanReceivePowers);
        __state = enemiesGivenStrength * __instance.DynamicVars["StrengthPower"].IntValue;
    }

    static void Postfix(PhilosophersStone __instance, int __state)
    {
        if (__state <= 0)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 0, __state });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { 0, __state });
    }
}

[HarmonyPatch(typeof(PhilosophersStone), nameof(PhilosophersStone.AfterCreatureAddedToCombat))]
public static class PhilosophersStoneCreatureAddedPatch
{
    static void Postfix(PhilosophersStone __instance, Creature creature)
    {
        //Same trigger conditions as PhilosophersStone.AfterCreatureAddedToCombat: a creature joined on the other side
        if (creature.Side == __instance.Owner.Creature.Side)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Powers can't be applied once combat is ending, or to creatures that can't receive powers (PowerCmd.Apply)
        if (CombatManager.Instance.IsEnding || !creature.CanReceivePowers)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 0, __instance.DynamicVars["StrengthPower"].IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { 0, __instance.DynamicVars["StrengthPower"].IntValue });
    }
}
