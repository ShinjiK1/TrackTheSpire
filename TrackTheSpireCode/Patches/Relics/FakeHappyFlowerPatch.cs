using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(FakeHappyFlower), nameof(FakeHappyFlower.AfterPlayerTurnStartEarly))]
public static class FakeHappyFlowerPatch
{
    static void Prefix(FakeHappyFlower __instance, Player player, bool ____grantEnergyThisTurn, out bool __state)
    {
        //Sets __state to whether FakeHappyFlower will give energy this turn.
        //Like HappyFlower, it decides this in BeforeSideTurnStart (TurnsSeen loops back to 0) and clears the flag before gaining the energy, so check it here.
        __state = player == __instance.Owner && ____grantEnergyThisTurn && RelicEffectHelpers.CanGainEnergy(__instance.Owner);
    }

    static void Postfix(FakeHappyFlower __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
    }
}
