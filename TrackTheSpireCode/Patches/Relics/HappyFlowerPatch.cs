using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(HappyFlower), nameof(HappyFlower.AfterSideTurnStart))]
public static class HappyFlowerPatch
{
    static void Postfix(HappyFlower __instance, IReadOnlyList<Creature> participants)
    {
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //HappyFlower's TurnsSeen counter is updated before the energy is gained, and it only gives energy on the turn where it loops back to 0
        if (__instance.TurnsSeen != 0)
        {
            return;
        }
        // No Energy Gain power prevents energy gain, so if the player has it we do not update the energy gained stats
        if (__instance.Owner.Creature.HasPower<NoEnergyGainPower>())
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Energy.IntValue });
    }
}
