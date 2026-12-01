using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using System.Collections.Generic;
using TrackTheSpire.TrackTheSpireCode;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(Bread), nameof(Bread.ModifyMaxEnergy))]
public static class BreadEnergyGainPatch
{
    private static int currentRound = 0;
    static void Postfix(Bread __instance, Player player)
    {
        //The game seems to run this function multiple times per turn, so we keep track of if this has been run on this turn already.
        //If so, do not update the stats in the RelicStatsCache.

        if (player != __instance.Owner)
        {
            return;
        }
        //Every machine runs every player's turn setup in multiplayer, so a teammate's Bread also gets here
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null)
        {
            return;
        }
        if (playerCombatState.TurnNumber > 1 && currentRound != playerCombatState.TurnNumber)
        {
            RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 0, __instance.DynamicVars["GainEnergy"].IntValue });
            RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars["GainEnergy"].IntValue, });
        }
        currentRound = playerCombatState.TurnNumber;
    }
}

[HarmonyPatch(typeof(Bread), nameof(Bread.AfterSideTurnStart))]
public static class BreadEnergyLossPatch
{
    static void Postfix(Bread __instance, CombatSide side, IReadOnlyList<Creature> participants)
    {
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        if (side != __instance.Owner.Creature.Side)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Same condition as Bread.AfterSideTurnStart: the player's own turn number, not the round number
        //(they differ when the player takes an extra turn)
        if (__instance.Owner.PlayerCombatState?.TurnNumber == 1)
        {
            //Factor in the lost energy on turn 1 into the total energy gain number.
            RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars["LoseEnergy"].IntValue, -1 * __instance.DynamicVars["LoseEnergy"].IntValue });
            RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { -1 * __instance.DynamicVars["LoseEnergy"].IntValue,});
        }
    }
}