using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

[HarmonyPatch(typeof(CrackedCore), nameof(CrackedCore.BeforeSideTurnStart))]
public static class CrackedCorePatch
{
    static void Postfix(CrackedCore __instance, IReadOnlyList<Creature> participants)
    {
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null)
        {
            return;
        }
        if (playerCombatState.TurnNumber > 1)
        {
            return;
        }
        //Orbs can't be channeled with 0 orb slots (characters that don't normally have orbs are given a slot automatically)
        if (playerCombatState.OrbQueue.Capacity == 0 && __instance.Owner.Character.BaseOrbSlotCount != 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars["Lightning"].IntValue });
    }
}
